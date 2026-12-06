"""Build queryable tables from local snapshots. No live calls."""

import json
import re
import sqlite3
from bisect import bisect_right
from collections import defaultdict

from collect import BASE, DB


def storefront(db):
    tags = {
        t["tagid"]: t["name"]
        for t in json.loads((BASE / "tags.json").read_text("utf8"))["tags"]
    }
    db.executescript("""
    drop view if exists profiles;
    drop table if exists storefront;
    drop table if exists labels;
    create table storefront(id integer primary key, utc, status, kind, visible, launch, cents, free,
      n, pct, demo, demo_ids, band, top_tag);
    create table labels(id integer, tag text, rank integer, primary key(id,tag)) without rowid;
    """)
    for p in (BASE / "store").glob("*.json"):
        a = json.loads(p.read_bytes())
        for key, v in a["items"].items():
            k = int(key)
            cents = int(v["usd"] or 0)
            names = [tags.get(t, str(t)) for t in v["tags"]]
            db.execute(
                "insert into storefront values(?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
                (
                    k,
                    a["utc"],
                    v["status"],
                    v["kind"],
                    v["visible"],
                    v["released"],
                    cents,
                    v["free"],
                    v["count"],
                    v["pct"],
                    int(bool(v["demos"])),
                    json.dumps(v["demos"]),
                    bisect_right([300, 500, 1000, 1500, 2000], cents),
                    next(iter(names), None),
                ),
            )
            db.executemany(
                "insert into labels values(?,?,?)",
                [(k, t, i) for i, t in enumerate(names, 1)],
            )
    db.executescript("""
    create index tag_idx on labels(tag,id);
    create view profiles as
      select g.id,g.name,g.released,c.month,c.rn,g.genres,g.korean,g.same_credit,g.draw,
      s.launch,s.cents,s.band,s.n,s.pct,s.demo,s.top_tag,t.claimed_size,
      case when s.n<10 then 'low' when s.n>=1000 then 'high' when s.n>=100 then 'mid' else 'other' end tier
      from games g join cohort c using(id) join storefront s using(id) left join team_evidence t using(id)
      where status=1 and kind=0 and visible=1 and free=0 and cents>0 and n is not null;
    """)
    assert not db.execute(
        "select id from cohort except select id from storefront"
    ).fetchall()


def match(db):
    groups = defaultdict(lambda: defaultdict(list))
    for (
        k,
        m,
        b,
        tag,
        tier,
    ) in db.execute("""select id,month,band,top_tag,tier from profiles
       where month<='2026-08' and top_tag is not null and tier!='other'
       and abs(julianday(released)-julianday(launch,'unixepoch'))<=31 order by draw"""):
        groups[m, b, tag][tier].append(k)
    triples = [
        row for g in groups.values() for row in zip(g["low"], g["mid"], g["high"])
    ]
    import hashlib

    triples.sort(key=lambda r: hashlib.sha256(str(r).encode()).digest())
    print("available triples", len(triples))
    db.execute("drop table if exists cases")
    db.execute("create table cases(trio integer, id integer primary key)")
    db.executemany(
        "insert into cases values(?,?)",
        [(i, k) for i, r in enumerate(triples[:100], 1) for k in r],
    )


themes = {
    "technical": r"\b(?:bugs?|buggy|crash\w*|glitch\w*|stutter\w*|laggy|lag|fps|optimization|performance)\b|버그|튕|최적화|프레임|렉이|멈춤",
    "repetition": r"\b(?:repetiti\w*|grind\w*|tedious|repetitive|monoton\w*)\b|반복|노가다|단조|지루",
    "value": r"\b(?:price\w*|expensive|cheap|worth|overpriced|money|costs?)\b|가격|가성비|비싸|돈값|돈이|아깝",
    "control": r"\b(?:controls?|keyboard|controller|keybind\w*|mouse)\b|조작|키보드|마우스|키설정",
    "story": r"\b(?:story\w*|plot|narrative|characters?)\b|스토리|서사|캐릭터|이야기",
    "sound": r"\b(?:soundtrack|music|audio|ost)\b|사운드|음악|브금",
}


def reviews(db):
    db.executescript("""
    drop table if exists reviews;
    drop table if exists samples;
    drop table if exists mentions;
    create table samples(id integer primary key, utc, total, loaded);
    create table reviews(rid integer primary key,id integer,created,lang,positive,minutes,free,early,refunded,body);
    create index bygame on reviews(id);
    create table mentions(rid integer,theme text,primary key(rid,theme)) without rowid;
    """)
    patterns = {t: re.compile(p, re.IGNORECASE) for t, p in themes.items()}
    for (k,) in db.execute("select id from cohort where rn<=40"):
        f = BASE / "reviews" / f"{k}.json"
        if not f.exists():
            continue
        a = json.loads(f.read_bytes())
        assert k == a["appid"]
        rows = a["rows"]
        db.execute(
            "insert into samples values(?,?,?,?)",
            (k, a["utc"], a["summary"]["total_reviews"], len(rows)),
        )
        for r in rows:
            db.execute(
                "insert into reviews values(?,?,?,?,?,?,?,?,?,?)", (r[0], k, *r[1:])
            )
            if r[2] in ("english", "koreana"):
                db.executemany(
                    "insert into mentions values(?,?)",
                    [(r[0], t) for t, p in patterns.items() if p.search(r[-1])],
                )


WINDOW = """
drop view if exists first90;
create view first90 as
with obs as (
select p.id, p.month,p.demo,p.band,p.top_tag,s.total,s.loaded,
sum(case when r.created>=p.launch and r.created<p.launch+90*86400 then 1 else 0 end) as lo
from profiles p join samples s using(id) left join reviews r using(id)
where p.month<='2026-08' and p.launch>0 and p.launch+90*86400<=unixepoch(s.utc)
and abs(julianday(p.released)-julianday(p.launch,'unixepoch'))<=31
group by p.id)
select *,lo+total-loaded hi from obs;
"""
if __name__ == "__main__":
    with sqlite3.connect(DB) as db:
        storefront(db)
        match(db)
        reviews(db)
        db.executescript(WINDOW)
        for t in ("profiles", "cases", "samples", "reviews", "mentions"):
            print(t, db.execute("select count(*) from " + t).fetchone()[0])
        assert db.execute("pragma quick_check").fetchone() == ("ok",)
