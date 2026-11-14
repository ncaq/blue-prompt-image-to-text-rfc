"""Parse danbooru wiki 'list_of_blue_archive_characters' into JSON.

Source: https://danbooru.donmai.us/wiki_pages/list_of_blue_archive_characters
This is the canonical, frequently-updated list of every Blue Archive
character, with each entry formatted:

    * [[Tag (Blue Archive)|]] / JapaneseName

grouped under school / club section headings (h3, h5, ...).

Output: data/ba_char_list.json
  {school, section, tag, japanese} per character (deduped by tag).
"""

import json
import re

WIKI_JSON = "/tmp/opencode/ba_char_list.json"
OUT_PATH = "/home/ncaq/Downloads/blue-prompt-rfc/data/ba_char_list.json"


def main():
    with open(WIKI_JSON, encoding="utf-8") as f:
        body = json.load(f)["body"]
    body = body.replace("\r", "")

    entries = []
    school = None
    section = None

    # heading: h3#feds. General Student Council
    #          h5#foreclosure. [[Foreclosure Task Force (blue archive)|]] [tn]...[/tn]
    heading_re = re.compile(r"^h(\d)#\S+\.\s*(.+)$")
    # character: * [[Hoshino (Blue Archive)|Takanashi Hoshino]] / 小鳥遊 ホシノ
    #            * [[Sensei (Blue Archive)|]] / 先生
    #            * [[Pandemonium Society Member (blue archive)|]]
    char_re = re.compile(
        r"^\s*\*\s*\[\[([^\]|]+)(?:\|([^\]]*))?\]\]\s*(?:/\s*(.*?))?\s*$"
    )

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
    seen = set()
    unique = []
    for e in entries:
        if e["tag"] in seen:
            continue
        seen.add(e["tag"])
        unique.append(e)

    with open(OUT_PATH, "w") as f:
        json.dump(unique, f, ensure_ascii=False, indent=1)

    # summary by school
    from collections import Counter
    c = Counter(e["school"] or "?" for e in unique)
    print(f"parsed {len(unique)} unique characters "
          f"({len(entries)} raw) -> {OUT_PATH}")
    for k, v in c.most_common():
        print(f"  {k:45} {v}")


if __name__ == "__main__":
    main()
