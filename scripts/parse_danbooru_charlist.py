"""Parse danbooru wiki 'list_of_blue_archive_characters' into JSON.

Source: https://danbooru.donmai.us/wiki_pages/list_of_blue_archive_characters
This is the canonical, frequently-updated list of every Blue Archive
character, with each entry formatted:

    * [[Tag (Blue Archive)|]] / JapaneseName

grouped under school / club section headings (h3, h5, ...).

Input: the wiki page JSON saved from
        https://danbooru.donmai.us/wiki_pages/list_of_blue_archive_characters.json
        (not committed)
Output: data/ba_char_list.json
    {school, section, tag, display, japanese} per character (deduped by tag).

Usage: parse_danbooru_charlist.py WIKI_JSON
"""

import json
import re
import sys
from collections import Counter
from pathlib import Path

OUT_PATH = Path(__file__).resolve().parent.parent / "data" / "ba_char_list.json"


def main() -> None:
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    body: str = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8"))["body"]
    body = body.replace("\r", "")

    entries: list[dict[str, str | None]] = []
    school: str | None = None
    section: str | None = None

    # heading: h3#feds. General Student Council
    #          h5#foreclosure. [[Foreclosure Task Force (blue archive)|]] [tn]...[/tn]
    heading_re = re.compile(r"^h(\d)#\S+\.\s*(.+)$")
    # character: * [[Hoshino (Blue Archive)|Takanashi Hoshino]] / 小鳥遊 ホシノ
    #            * [[Sensei (Blue Archive)|]] / 先生
    #            * [[Pandemonium Society Member (blue archive)|]]
    char_re = re.compile(r"^\s*\*\s*\[\[([^\]|]+)(?:\|([^\]]*))?\]\]\s*(?:/\s*(.*?))?\s*$")

    for line in body.split("\n"):
        line = line.rstrip()
        hm = heading_re.match(line)
        if hm:
            level = int(hm.group(1))
            title = hm.group(2).strip()
            # strip [tn]...[/tn] notes and [[...|...]] link wrappers
            title = re.sub(r"\[tn\].*?\[/tn\]", "", title).strip()
            m = re.match(r"^\[\[([^\]|]+)(?:\|[^\]]*)?\]\]$", title)
            if m:
                title = m.group(1).strip()
            if level <= 3:  # school-level heading
                school = title
                section = None
            else:  # club-level heading
                section = title
            continue

        cm = char_re.match(line)
        if cm:
            tag = cm.group(1).strip()
            display = (cm.group(2) or "").strip() or None
            japanese = (cm.group(3) or "").strip() or None
            if tag:
                entries.append(
                    {
                        "school": school,
                        "section": section,
                        "tag": tag,
                        "display": display,
                        "japanese": japanese,
                    }
                )
            continue

    # dedupe by tag (keep first)
    seen: set[str | None] = set()
    unique: list[dict[str, str | None]] = []
    for e in entries:
        if e["tag"] in seen:
            continue
        seen.add(e["tag"])
        unique.append(e)

    with OUT_PATH.open("w", encoding="utf-8") as f:
        json.dump(unique, f, ensure_ascii=False, indent=2)
        f.write("\n")

    # summary by school
    c = Counter(e["school"] or "?" for e in unique)
    print(f"parsed {len(unique)} unique characters ({len(entries)} raw) -> {OUT_PATH}")
    for k, v in c.most_common():
        print(f"  {k:45} {v}")


if __name__ == "__main__":
    main()
