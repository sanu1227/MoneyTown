"""Print the genre appendix for the pinned Steam survey. No network access."""

import sqlite3
from collections import defaultdict
from statistics import mean, median

from collect import DB

TAGS = [
    "Management",
    "Simulation",
    "Co-op",
    "Deckbuilding",
    "Roguelite",
    "Action Roguelike",
    "Horror",
    "Puzzle",
    "Platformer",
    "Visual Novel",
    "Strategy",
    "RPG",
    "Incremental",
    "Idler",
    "Automation",
    "Resource Management",
    "Tower Defense",
    "Turn-Based Strategy",
    "Survival",
    "City Builder",
    "Detective",
    "Puzzle Platformer",
    "Walking Simulator",
    "Narrative",
    "Farming Sim",
    "Card Game",
    "Sandbox",
    "Bullet Heaven",
    "Point & Click",
    "Rhythm",
]


def main():
    db = sqlite3.connect(DB.as_uri() + "?mode=ro", uri=True)
    # Sensitivity check for prominent tags, included above the main appendix.
    print("상위 5개 태그 한정, 2025년 출시작 중 리뷰 100건 이상")
    print()
    for tag, hits, total in db.execute("""
        select tag,sum(n>=100),count(*) from profiles join labels using(id)
        where month like '2025-%' and rank<=5
        and tag in ('Automation','Management','Deckbuilding','Puzzle')
        group by tag order by tag"""):
        print(f"- {tag} {hits}/{total} ({hits / total:.1%})")
    print()
    labels = defaultdict(set)
    for key, tag in db.execute("select id,tag from labels"):
        labels[key].add(tag)
    groups = defaultdict(list)
    for key, m, band, n, size in db.execute(
        "select id,month,band,n,claimed_size from profiles"
    ):
        tags = labels[key]
        row = (m, band, n, size)
        groups["전체"].append(row)
        for t in tags:
            groups[t].append(row)
        for a, b in [
            ("Automation", "Idler"),
            ("Idler", "Automation"),
            ("Management", "Automation"),
            ("Deckbuilding", "Roguelite"),
            ("Horror", "Detective"),
        ]:
            if a in tags:
                sign = "+" if b in tags else "−"
                groups[f"{a} {sign} {b} ††"].append(row)
        for t in (
            "Management",
            "Deckbuilding",
            "Horror",
            "Puzzle",
            "Simulation",
            "Roguelite",
        ):
            if t in tags and not tags.intersection(
                {"Co-op", "Multiplayer", "Online Co-Op", "Online PvP"}
            ):
                groups[t + " †"].append(row)

    def year(rows, y):
        return [r for r in rows if r[0][:4] == str(y)]

    def freq(rows):
        return mean(r[2] >= 100 for r in rows)

    def cell(r):
        return r[0], r[1]

    base = defaultdict(list)
    for r in year(groups["전체"], 2025):
        base[cell(r)].append(r)
    rates = {k: freq(v) for k, v in base.items()}

    def ratio(rows):
        return f"{sum(r[2] >= 100 for r in rows)}/{len(rows)}"

    def supply(rows, y):
        return sum(r[0][:4] == str(y) and r[0][-2:] != "12" for r in rows)

    def share(rows):
        return supply(rows, 2026) / supply(groups["전체"], 2026) - supply(
            rows, 2025
        ) / supply(groups["전체"], 2025)

    print(
        "| 태그 | 25년 출시 | 중앙값 | 10건 미만 | 100건 이상 | 24년 비율 | 25년 비율 | 보정 차이(pp) | 25→26 동기 출시 | 점유 변화(pp) | 1인 | 2~8인 |"
    )
    print("|---|" + "---:|" * 11)
    for t in ["전체", *TAGS, *sorted(k for k in groups if k.endswith("†"))]:
        rows = groups[t]
        a = year(rows, 2025)
        if not a or not year(rows, 2024):
            continue
        small = [r for r in rows if r[0] <= "2026-08" and r[3]]
        solo = [r for r in small if r[3] == 1]
        team = [r for r in small if r[3] > 1]
        delta = freq(a) - mean(rates[cell(r)] for r in a)
        print(
            f"| {t} | {len(a):,} | {median(r[2] for r in a):g} | {mean(r[2] < 10 for r in a):.1%} | {sum(r[2] >= 100 for r in a)} | {freq(year(rows, 2024)):.1%} | {freq(a):.1%} | {100 * delta:+.1f} | {supply(rows, 2025)}→{supply(rows, 2026)} | {100 * share(rows):+.2f} | {ratio(solo)} | {ratio(team)} |"
        )


if __name__ == "__main__":
    main()
