"""Analyze collected Civitai LoRA data for description attribute vocabulary.

Input: data/civitai_models.json
Output: data/ba_tokens.txt, data/ba_tags.txt
"""

import json
import re
from collections import Counter
from pathlib import Path

DATA = Path(__file__).resolve().parent.parent / "data"
BA_LABELS = ("blue_archive_search", "blue_archive_tag", "buruaka_search")


def strip_html(s: str) -> str:
    s = re.sub(r"<[^>]+>", " ", s)
    s = re.sub(r"&[a-z]+;", " ", s)
    return re.sub(r"&#[0-9]+;", " ", s)


def main() -> None:
    data = json.loads((DATA / "civitai_models.json").read_text(encoding="utf-8"))

    # Tag frequency across BA LoRAs.
    tag_counter: Counter[str] = Counter()
    for label in BA_LABELS:
        for m in data[label]:
            for t in m.get("tags", []):
                tag_counter[t.lower()] += 1

    # Collect all BA LoRA descriptions.
    ba_descriptions: list[tuple[str, str]] = []
    seen: set[int] = set()
    for label in BA_LABELS:
        for m in data[label]:
            if m["id"] in seen:
                continue
            seen.add(m["id"])
            d = strip_html(m.get("description", ""))
            if d.strip():
                ba_descriptions.append((m["name"], d))

    print(f"unique BA LoRAs: {len(ba_descriptions)}")
    print(f"total description chars: {sum(len(d) for _, d in ba_descriptions)}")

    # Heuristic: runs of short lowercase english words look like prompt tokens.
    token_counter: Counter[str] = Counter()
    for _name, desc in ba_descriptions:
        for m in re.finditer(r"[a-z][a-z0-9_ ]{4,60}", desc.lower()):
            words = m.group(0).split()
            if not 2 <= len(words) <= 8:
                continue
            if all(3 <= len(w) <= 20 for w in words):
                token_counter[" ".join(words)] += 1

    with (DATA / "ba_tokens.txt").open("w", encoding="utf-8") as f:
        for tok, c in token_counter.most_common(3000):
            f.write(f"{c}\t{tok}\n")

    if tag_counter:
        with (DATA / "ba_tags.txt").open("w", encoding="utf-8") as f:
            for tag, c in tag_counter.most_common(500):
                f.write(f"{c}\t{tag}\n")
    else:
        print("no model tags in civitai_models.json; skip ba_tags.txt")

    print("top 40 model tags:")
    for tag, c in tag_counter.most_common(40):
        print(f"  {c:4d}  {tag}")

    print("top 60 repeated phrase tokens:")
    for tok, c in token_counter.most_common(60):
        print(f"  {c:4d}  {tok}")


if __name__ == "__main__":
    main()
