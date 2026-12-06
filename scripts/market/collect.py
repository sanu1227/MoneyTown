"""Steam study. Python 3.11+, standard library. Local data only; no account identifiers."""

import argparse
import concurrent.futures
import datetime as dt
import hashlib
import json
import re
import sqlite3
import threading
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BASE = ROOT / "build/market"
DB = BASE / "steam.sqlite"
RAW = BASE / "games.json"
REV = "6ec2f2cdf8e64bf2cd812ff0336023d95fdf285b"
SOURCE = f"https://huggingface.co/datasets/FronkonGames/steam-games-dataset/resolve/{REV}/games.json"
SHA = "ddaae1ec95efbeca9b859330d3c51cc42ca1a23e327fddd28d5399907150892f"
API = "https://api.steampowered.com/IUserReviewsService/GetAppReviews/v1/"
months = {
    m: i
    for i, m in enumerate(
        [
            "Jan",
            "Feb",
            "Mar",
            "Apr",
            "May",
            "Jun",
            "Jul",
            "Aug",
            "Sep",
            "Oct",
            "Nov",
            "Dec",
        ],
        1,
    )
}


def digest(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()


def records(path):
    # Pinned upstream layout, one top-level entry per indented block.
    with path.open("rb") as f:
        for line in f:
            if line.startswith(b'    "') and line.rstrip().endswith(b": {"):
                key = int(line.split(b'"')[1])
                lines = [b"{"]
                for line in f:
                    if line.rstrip() in (b"    },", b"    }"):
                        break
                    lines.append(line)
                yield key, json.loads(b"".join(lines) + b"}")


def date(v):
    try:
        m, d, y = v.replace(",", "").split()
        return dt.date(int(y), months[m], int(d)).isoformat()
    except (ValueError, KeyError, AttributeError):
        return None


def values():
    for key, a in records(RAW):
        price = round(a["price"] * 100)
        pack = (a.get("packages") or [{}])[0]
        sub = (pack.get("subs") or [{}])[0]
        prices = re.findall(r"\$(\d+\.\d\d)\b", sub.get("text", ""))
        base = None
        if prices and round(float(prices[-1]) * 100) == price and len(prices) <= 2:
            base = round(float(prices[0]) * 100)
            if base < price:
                base = None
        dev, pub = a["developers"], a["publishers"]
        desc = " ".join((a.get("short_description") or "").split())
        solo = int(
            bool(
                re.search(
                    r"\b(solo (developer|dev|project|developed)|one[- ](man|person|developer) (team|studio|project)|single developer)\b",
                    desc,
                    re.IGNORECASE,
                )
            )
        )
        yield (
            key,
            a["name"],
            date(a["release_date"]),
            price,
            base,
            int(a["windows"]),
            json.dumps(dev, ensure_ascii=False),
            json.dumps(pub, ensure_ascii=False),
            int(dev == pub) if dev and pub else None,
            int("Korean" in a["supported_languages"]),
            solo,
            desc,
            "|".join(a["genres"]),
            "|".join(a["categories"]),
            "|".join(a["tags"] or []),
            hashlib.sha256(f"mt-2026-12-07/{key}".encode()).hexdigest(),
        )


def catalog():
    BASE.mkdir(parents=True, exist_ok=True)
    if not RAW.exists():
        tmp = RAW.with_suffix(".part")
        urllib.request.urlretrieve(SOURCE, tmp)
        if digest(tmp) != SHA:
            raise ValueError("unexpected download")
        tmp.replace(RAW)
    if digest(RAW) != SHA:
        raise ValueError("catalog checksum mismatch")
    db = sqlite3.connect(DB)
    db.execute("BEGIN")
    db.execute("DROP TABLE IF EXISTS games")
    db.execute("""create table games(id integer primary key,name,released,price_cents,base_cents,windows,
    developers,publishers,same_credit,korean,solo_hint,description,genres,categories,legacy_tags,draw)""")
    db.executemany("insert into games values(" + ",".join("?" * 16) + ")", values())
    db.execute("drop table if exists cohort")
    db.execute("""create table cohort as select id,substr(released,1,7) month,
      row_number() over(partition by substr(released,1,7) order by draw) rn from games
      where released between '2023-12-01' and '2026-11-30' and price_cents>0 and windows=1
      and instr('|'||genres||'|','|Indie|')>0 and lower(name) not like '%playtest%'
      and lower(name) not like '% demo' and lower(name) not like '% dedicated server'
      and instr('|'||genres||'|','|Free to Play|')=0""")
    db.execute("create unique index cohort_id on cohort(id)")
    n = db.execute("select count(*) from games").fetchone()[0]
    if n < 140000:
        raise ValueError(n)
    print(
        "catalog",
        n,
        db.execute("select count(*),count(distinct month) from cohort").fetchone(),
        flush=True,
    )
    db.commit()
    db.close()


lock = threading.Lock()
next_request = 0.0


def fetch(url, delay=0.20):
    global next_request
    for attempt in range(4):
        with lock:
            time.sleep(max(0, next_request - time.monotonic()))
            next_request = time.monotonic() + delay
        try:
            with urllib.request.urlopen(url, timeout=18) as r:
                return json.load(r)
        except (OSError, ValueError) as ex:
            if attempt == 3:
                raise
            if getattr(ex, "code", None) == 429:
                with lock:
                    next_request = max(
                        next_request,
                        time.monotonic() + int(ex.headers.get("Retry-After", "30")),
                    )
            time.sleep(2**attempt)


def api(endpoint, params):
    return fetch(
        endpoint
        + "?input_json="
        + urllib.parse.quote(json.dumps(params, separators=(",", ":")))
    )["response"]


def get_reviews(key):
    path = BASE / "reviews" / f"{key}.json"
    if path.exists():
        return "cached"
    params = {
        "appid": key,
        "filter": 1,
        "num_per_page": 100,
        "languages": ["all"],
        "purchase_type": 0,
    }
    r = api(API, params)
    summary = r["query_summary"]
    rows = []
    for x in r.get("reviews", []):
        rows.append(
            [
                int(x["recommendationid"]),
                x["timestamp_created"],
                x["language"],
                int(x["voted_up"]),
                x.get("author", {}).get("playtime_at_review"),
                x.get("received_for_free"),
                x.get("written_during_early_access"),
                x.get("refunded"),
                x.get("review", ""),
            ]
        )
    result = {
        "appid": key,
        "utc": dt.datetime.now(dt.UTC).isoformat(),
        "summary": summary,
        "rows": rows,
    }
    tmp = path.with_suffix(".part")
    tmp.write_text(json.dumps(result, ensure_ascii=False), "utf8")
    tmp.replace(path)
    return "ok"


def gather(count):
    (BASE / "reviews").mkdir(exist_ok=True)
    with sqlite3.connect(DB) as db:
        ids = [
            r[0]
            for r in db.execute(
                "select id from cohort where rn<=? order by rn,month", (count,)
            )
        ]
    with concurrent.futures.ThreadPoolExecutor(4) as pool:
        tasks = {pool.submit(get_reviews, k): k for k in ids}
        errors = 0
        for i, f in enumerate(concurrent.futures.as_completed(tasks), 1):
            if f.exception():
                errors += 1
                if errors <= 5:
                    print(tasks[f], str(f.exception())[:110], flush=True)
            if i % 100 == 0 or i == len(ids):
                print(i, len(ids), "errors", errors, flush=True)


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("--catalog", action="store_true")
    p.add_argument("--per-month", type=int, default=0)
    a = p.parse_args()
    if a.catalog:
        catalog()
    if a.per_month:
        gather(a.per_month)
