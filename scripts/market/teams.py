"""Extract contextual team self-reports. Never interpret developer credit counts as people."""

import html
import re
import sqlite3

from collect import DB, RAW, records

pattern = re.compile(
    r"""\b(?:
 (?:solo|lone|single|sole|one)[ -](?:indie[ -]|game[ -])?(?:developer|dev|creator)\b
 |(?:solo[ -]developed|developed[ -]solo|solo[ -]dev\s+project)
 |(?:one|two|three|four|five|six|seven|eight|[1-8])[ -](?:person|man|people|member|girl|woman)[ -](?:dev\s+|indie\s+|development\s+|game\s+)*(?:studio|team|project|production|operation)
 |(?:small|indie|dev|development|tiny|our)\s+team\s+of\s+(?:just\s+|only\s+)?(?:one|two|three|four|five|six|seven|eight|[1-8])\b
 |(?:created|built|developed|made|designed)\s+by\s+(?:just\s+|only\s+)?(?:(?:a\s+)?team\s+of\s+)?(?:one|two|three|four|five|six|seven|eight|[1-8])\s+(?:people|friends|brothers|developers|persons|individuals|guys|students|artists|devs|man|person)
 |(?:small|tiny)\s+(?:independent\s+|indie\s+|game\s+|dev\s+|development\s+)*(?:team|studio)\b
)\b""",
    re.IGNORECASE | re.VERBOSE,
)
nums = ["zero", "one", "two", "three", "four", "five", "six", "seven", "eight"]


def extract(a):
    text = " ".join(
        html.unescape(
            re.sub(
                "<[^>]*>",
                " ",
                a.get("detailed_description", "")
                + " "
                + a.get("short_description", ""),
            )
        ).split()
    )
    results = []
    for m in pattern.finditer(text):
        phrase = m.group().lower()
        size = next(
            (
                i
                for i in range(1, 9)
                if re.search(r"\b(" + nums[i] + "|" + str(i) + r")\b", phrase)
            ),
            None,
        )
        if not size and re.search("solo|single|lone|sole", phrase):
            size = 1
        if re.match(
            r"(?:solo|single|one|sole|lone)[ -](?:(?:indie|game)[ -])?creator", phrase
        ):
            continue
        if re.search(
            r"(?:team of |team of just |team of only )\w+$", phrase
        ) and re.match(
            " (?:heroes|players|characters|warriors|units|adventurers|mercenaries|fighters|soldiers|survivors|robots|agents|explorers|investigators|monsters|animals|dogs|cats|mages|operatives|pirates|dwarves|knights|champions|aliens|pilots|hunters|vampires|wizards|adventurers|ninjas|friends to)",
            text[m.end() :],
            re.IGNORECASE,
        ):
            continue
        results.append((size, phrase, text[max(0, m.start() - 75) : m.end() + 80]))
    return next((r for r in results if r[0]), results[0] if results else None)


if __name__ == "__main__":
    db = sqlite3.connect(DB)
    ids = {x[0] for x in db.execute("select id from cohort")}
    rows = []
    for k, a in records(RAW):
        if k in ids and (r := extract(a)):
            rows.append((k, *r))
    with db:
        db.execute("drop table if exists team_evidence")
        db.execute(
            "create table team_evidence(id integer primary key,claimed_size integer,phrase,context)"
        )
        db.executemany("insert into team_evidence values(?,?,?,?)", rows)
    print(
        db.execute(
            "select claimed_size,count(*) from team_evidence group by 1"
        ).fetchall()
    )
