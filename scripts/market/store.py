"""Collect Steam store summaries in batches; omit marketing assets and account information."""

from collections import Counter

from collect import BASE, DB, api, concurrent, dt, fetch, hashlib, json, sqlite3

STORE = "https://api.steampowered.com/IStoreBrowseService/GetItems/v1/"
TAGS = "https://api.steampowered.com/IStoreService/GetTagList/v1/?language=english"
FOLDER = BASE / "store"


def batch(ids):
    path = FOLDER / (hashlib.sha256(str(ids).encode()).hexdigest()[:20] + ".json")
    if path.exists():
        return json.loads(path.read_text("utf8"))["items"]
    data = api(
        STORE,
        {
            "ids": [{"appid": k} for k in ids],
            "context": {"language": "english", "country_code": "US"},
            "data_request": {
                "include_tag_count": 20,
                "include_related_items": True,
                "include_reviews": True,
                "include_release": True,
            },
        },
    )
    items = {}
    for a in data["store_items"]:
        k = a["id"]
        if k not in ids:
            raise ValueError("unexpected item")
        sale = a.get("best_purchase_option", {})
        rel = a.get("related_items", {})
        summary = a.get("reviews", {}).get("summary_filtered", {})
        items[str(k)] = {
            "status": a.get("success"),
            "kind": a.get("type"),
            "visible": a.get("visible"),
            "released": a.get("release", {}).get("steam_release_date"),
            "early": a.get("release", {}).get("is_early_access"),
            "count": summary.get("review_count"),
            "pct": summary.get("percent_positive"),
            "tags": a.get("tagids", []),
            "demos": sorted(
                set(rel.get("demo_appid", []) + rel.get("standalone_demo_appid", []))
            ),
            "usd": sale.get(
                "original_price_in_cents", sale.get("final_price_in_cents")
            ),
            "free": a.get("is_free", False),
        }
    if len(items) != len(ids):
        raise ValueError(f"{len(items)} vs {len(ids)}")
    tmp = path.with_suffix(".part")
    tmp.write_text(
        json.dumps(
            {"utc": dt.datetime.now(dt.timezone.utc).isoformat(), "items": items}
        ),
        "utf8",
    )
    tmp.replace(path)
    return items


def chunks():
    with sqlite3.connect(DB) as db:
        ids = [x[0] for x in db.execute("select id from cohort order by id")]
    for i in range(0, len(ids), 100):
        yield ids[i : i + 100]


if __name__ == "__main__":
    FOLDER.mkdir(exist_ok=True)
    if not (BASE / "tags.json").exists():
        (BASE / "tags.json").write_text(json.dumps(fetch(TAGS)["response"]), "utf8")
    stats = Counter()
    with concurrent.futures.ThreadPoolExecutor(3) as pool:
        for i, b in enumerate(pool.map(batch, chunks()), 1):
            stats.update(
                (x["status"], x["kind"], x["count"] is None) for x in b.values()
            )
            if i % 50 == 0:
                print(i, stats.most_common(5), flush=True)
    print(stats)
