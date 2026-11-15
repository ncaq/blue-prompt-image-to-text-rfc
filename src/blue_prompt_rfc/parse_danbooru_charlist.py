"""Parse danbooru wiki 'list_of_blue_archive_characters' into JSON.

Source: https://danbooru.donmai.us/wiki_pages/list_of_blue_archive_characters
This is the canonical, frequently-updated list of every Blue Archive
character, with each entry formatted:

    * [[Tag (Blue Archive)|]] / JapaneseName

grouped under school / club section headings (h3, h5, ...).

Input: data/raw/danbooru_list_of_blue_archive_characters.json
    (the wiki page JSON, saved by `fetch-danbooru-charlist`)
Output: data/ba_char_list.json (see `blue_prompt_rfc.models.CharListEntry`),
    deduped by tag keeping the first occurrence.
"""

import re
from collections import Counter
from pathlib import Path
from typing import cast

from blue_prompt_rfc.jsonio import read_json, write_json
from blue_prompt_rfc.models import CharListEntry
from blue_prompt_rfc.paths import Paths
from blue_prompt_rfc.web import get_text

WIKI_URL = "https://danbooru.donmai.us/wiki_pages/list_of_blue_archive_characters.json"
RAW_NAME = "danbooru_list_of_blue_archive_characters.json"

# h3#feds. General Student Council
# h5#foreclosure. [[Foreclosure Task Force (blue archive)|]] [tn]...[/tn]
HEADING_RE = re.compile(r"^h(\d)#\S+\.\s*(.+)$")
# * [[Hoshino (Blue Archive)|Takanashi Hoshino]] / 小鳥遊 ホシノ
# * [[Sensei (Blue Archive)|]] / 先生
# * [[Pandemonium Society Member (blue archive)|]]
CHAR_RE = re.compile(r"^\s*\*\s*\[\[([^\]|]+)(?:\|([^\]]*))?\]\]\s*(?:/\s*(.*?))?\s*$")
LINK_RE = re.compile(r"^\[\[([^\]|]+)(?:\|[^\]]*)?\]\]$")
TN_RE = re.compile(r"\[tn\].*?\[/tn\]")
# Headings up to this level are schools; deeper ones are clubs.
SCHOOL_LEVEL = 3


def heading_title(raw: str) -> str:
    """Strip [tn]...[/tn] notes and a [[...|...]] link wrapper from a heading."""
    title = TN_RE.sub("", raw.strip()).strip()
    m = LINK_RE.match(title)
    return m.group(1).strip() if m else title


def _blank_to_none(s: str | None) -> str | None:
    return (s or "").strip() or None


def parse_wiki(body: str) -> list[CharListEntry]:
    """All character entries in document order, including duplicates."""
    entries: list[CharListEntry] = []
    school: str | None = None
    section: str | None = None
    for line in (raw.rstrip() for raw in body.replace("\r", "").split("\n")):
        if hm := HEADING_RE.match(line):
            title = heading_title(hm.group(2))
            if int(hm.group(1)) <= SCHOOL_LEVEL:
                school, section = title, None
            else:
                section = title
        elif (cm := CHAR_RE.match(line)) and (tag := cm.group(1).strip()):
            entries.append(
                {
                    "school": school,
                    "section": section,
                    "tag": tag,
                    "display": _blank_to_none(cm.group(2)),
                    "japanese": _blank_to_none(cm.group(3)),
                }
            )
    return entries


def dedupe(entries: list[CharListEntry]) -> list[CharListEntry]:
    first: dict[str, CharListEntry] = {}
    for e in entries:
        first.setdefault(e["tag"], e)
    return list(first.values())


def fetch(paths: Paths) -> None:
    """Save the wiki page JSON as the raw input of `run`."""
    out_path = paths.raw_file(RAW_NAME)
    out_path.parent.mkdir(parents=True, exist_ok=True)
    # Keep the response as downloaded, without reformatting the JSON.
    out_path.write_text(get_text(WIKI_URL), encoding="utf-8")
    print(f"saved {out_path}")


def run(paths: Paths, wiki_json: Path | None = None) -> None:
    body = cast(dict[str, str], read_json(wiki_json or paths.raw_file(RAW_NAME)))["body"]
    entries = parse_wiki(body)
    unique = dedupe(entries)
    out_path = paths.data_file("ba_char_list.json")
    write_json(out_path, unique)

    print(f"parsed {len(unique)} unique characters ({len(entries)} raw) -> {out_path}")
    for school, n in Counter(e["school"] or "?" for e in unique).most_common():
        print(f"  {school:45} {n}")
