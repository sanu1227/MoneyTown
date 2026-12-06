"""Steam purchaser review-time snapshots for selected design case studies."""

import datetime as dt
import json
import time
from statistics import median

from collect import API, BASE, api

GAMES = {
    221640: "Super Hexagon",
    422970: "Devil Daggers",
    287980: "Mini Metro",
    1046030: "ISLANDERS",
    360740: "Downwell",
    2311990: "Rack and Slay",
    1404850: "Luck be a Landlord",
    2379780: "Balatro",
    2653790: "The Exit 8",
    1455840: "Dorfromantik",
}


def snapshot(k):
    path = BASE / "replay_followup" / f"{k}.json"
    path.parent.mkdir(parents=True, exist_ok=True)
    if not path.exists():
        rows = {}
        cursor = "*"
        for _ in range(3):
            data = api(
                API,
                {
                    "appid": k,
                    "filter": 1,
                    "languages": ["all"],
                    "purchase_type": 0,
                    "num_per_page": 100,
                    "cursor": cursor,
                },
            )
            for r in data.get("reviews", []):
                a = r.get("author", {})
                rows[r["recommendationid"]] = [
                    r["timestamp_created"],
                    a.get("playtime_at_review"),
                    r["voted_up"],
                    r["language"],
                    r.get("review", ""),
                    a.get("last_played"),
                    a.get("playtime_forever"),
                ]
            if not data.get("cursor") or data["cursor"] == cursor:
                break
            cursor = data["cursor"]
        if not rows:
            raise ValueError(k)
        path.write_text(
            json.dumps(
                {"utc": int(time.time()), "rows": list(rows.values())},
                ensure_ascii=False,
            ),
            "utf8",
        )
    return json.loads(path.read_bytes())


def day(ts):
    return dt.datetime.fromtimestamp(ts, dt.UTC).date()


if __name__ == "__main__":
    print(
        "game | reviews | timed | first UTC | last UTC | median hours | 10h+ | 30h+ | negative | 45–89 days old | later activity"
    )
    for k, name in GAMES.items():
        data = snapshot(k)
        rows = data["rows"]
        eligible = [
            r
            for r in rows
            if 45 * 86400 <= data["utc"] - r[0] < 90 * 86400
            and all(r[i] is not None for i in (1, 5, 6))
        ]
        back = sum(r[5] - r[0] >= 30 * 86400 and r[6] - r[1] >= 120 for r in eligible)
        mins = [r[1] for r in rows if r[1] is not None]
        print(
            name,
            len(rows),
            len(mins),
            day(min(r[0] for r in rows)),
            day(max(r[0] for r in rows)),
            round(median(mins) / 60, 2),
            sum(m >= 600 for m in mins),
            sum(m >= 1800 for m in mins),
            sum(not r[2] for r in rows),
            len(eligible),
            back,
            sep=" | ",
            flush=True,
        )
