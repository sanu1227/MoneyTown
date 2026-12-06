"""Recalculate release, price, tag, match and language statistics from SQLite."""

import sqlite3
from statistics import median

from collect import DB

db = sqlite3.connect(DB.as_uri() + "?mode=ro", uri=True)
db.executescript("""create temp table profiles as select * from main.profiles;
create unique index temp.idx on profiles(id);""")


def show(label, q):
    print(label, *db.execute(q), sep="\n")


def dist(label, where):
    ns = [r[0] for r in db.execute("select n from profiles where " + where)]
    print(
        label,
        len(ns),
        median(ns),
        *(f"{sum(n < x for n in ns) / len(ns):.1%}" for x in (1, 10)),
        *(f"{sum(n >= x for n in ns) / len(ns):.1%}" for x in (100, 1000)),
    )


y = "month like '2025-%'"
print("group N median zero <10 >=100 >=1000")
dist("all", "1")
for year in (2024, 2025, 2026):
    dist(year, f"month between '{year - 1}-12' and '{year}-11'")
dist("2025", y)
for i in range(6):
    dist(i, y + f" and band={i}")
for tag in [
    "Horror",
    "Puzzle",
    "Simulation",
    "Management",
    "Strategy",
    "Action Roguelike",
    "Visual Novel",
    "Platformer",
    "Co-op",
    "Multiplayer",
    "2D",
    "3D",
    "Pixel Graphics",
    "Roguelite",
    "Incremental",
    "Deckbuilding",
]:
    dist(tag, y + f" and id in (select id from labels where tag='{tag}')")
for expr in (
    "demo=0",
    "demo=1",
    "claimed_size=1",
    "claimed_size>=2",
    "same_credit=1",
    "same_credit=0",
):
    dist(expr, y + " and " + expr)
for expr in ("claimed_size=1", "claimed_size>=2"):
    dist("all " + expr, expr)
show(
    "cases",
    """select tier,count(*),sum(demo),sum(korean),sum(same_credit),sum(same_credit is null),
round(avg(cents)),sum(claimed_size>0) from cases join profiles using(id) group by tier""",
)
show(
    "sample",
    """select count(*),sum(n=total),sum(abs(n-total)>10),sum(loaded),sum(loaded=total),
count(distinct case when loaded>0 then id end) from samples join profiles using(id)""",
)
show(
    "90d",
    """select count(*),sum(lo=hi),sum(lo>=10),sum(hi>=10),sum(lo>=100),sum(hi>=100)
from first90""",
)
show(
    "languages",
    """select lang,positive,count(*),count(distinct id) from reviews join profiles using(id)
where lang in ('koreana','english') group by 1,2""",
)
show(
    "mentions",
    """select theme,lang,sum(positive),sum(1-positive) from reviews join profiles using(id)
join mentions using(rid) group by 1,2 order by 2,1""",
)
show(
    "themes by game",
    """with t as (select id,positive,count(*) num,
sum(theme is not null)*1.0/count(*) rate from reviews join profiles using(id)
left join mentions on reviews.rid=mentions.rid and theme='technical'
where lang='english' group by 1,2 having count(*)>=3)
select count(*),avg(a.rate),avg(b.rate),sum(a.rate>b.rate) from t a join t b using(id)
where a.positive=0 and b.positive=1""",
)
show(
    "triples",
    """select trio,group_concat(name||' ('||n||')',' / '),month,top_tag from cases join profiles using(id)
group by trio limit 5""",
)

# Standardize by weighting each shared cell by its combined number of games.
show(
    "demo within month, price band and top tag",
    """
with cells as (
select month,band,top_tag,count(*) w, sum(demo) yes,
avg(n>=100) filter(where demo=1) a, avg(n>=100) filter(where demo=0) b
from profiles where month like '2025-%' and top_tag is not null
group by 1,2,3 having sum(demo)>0 and sum(demo)<count(*))
select count(*),sum(w),sum(yes),sum(w*a)/sum(w),sum(w*b)/sum(w) from cells""",
)
show(
    "2025 price band 5-9.99",
    """select tag,count(*),sum(n>=100),sum(n<10)
from profiles join labels using(id) where month like '2025-%' and band=2
and tag in ('Management','Co-op','Deckbuilding','Horror','Platformer','Puzzle','2D','3D','Simulation')
group by tag""",
)

show(
    "same shared cells before weighting",
    """with cells as (
select month,band,top_tag,count(*) w, sum(demo) yes,
sum(n>=100 and demo=1) a,sum(n>=100 and demo=0) b
from profiles where month like '2025-%' and top_tag is not null
group by 1,2,3 having sum(demo)>0 and sum(demo)<count(*))
select sum(a),sum(yes),sum(b),sum(w-yes) from cells""",
)
show(
    "Korean repetition per game",
    """with t as (
select id,positive,avg(theme is not null) rate from reviews join profiles using(id)
left join mentions on reviews.rid=mentions.rid and theme='repetition'
where lang='koreana' group by 1,2)
select count(*),avg(a.rate),avg(b.rate),sum(a.rate>b.rate) from t a join t b using(id)
where a.positive=0 and b.positive=1""",
)
