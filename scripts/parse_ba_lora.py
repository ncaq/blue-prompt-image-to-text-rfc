"""Extract character tag lists from the BA 200-char LoRA description and count attribute usage.

Input: data/civitai_details.json (model 396156)
Output: data/ba_char_blocks.json
"""

import json
import re
from collections import Counter
from pathlib import Path

DATA = Path(__file__).resolve().parent.parent / "data"
MODEL_ID = "396156"
TAG = r"[a-z][a-z0-9_]{2,40}"
# Character-trigger and person-count tokens are not appearance attributes.
NON_ATTRIBUTES = ("1girl", "1boy", "solo", "multiple_girls")


def is_char(tok: str) -> bool:
    return "blue_archive" in tok or tok in NON_ATTRIBUTES


def main() -> None:
    details = json.loads((DATA / "civitai_details.json").read_text(encoding="utf-8"))
    desc = details[MODEL_ID]["description"]
    s = re.sub(r"<[^>]+>", " ", desc)
    s = re.sub(r"&[a-z]+;", " ", s)
    s = re.sub(r"&#\d+;", " ", s)
    s = s.replace(":", " ")

    # Runs of at least five comma-separated lowercase tokens look like prompts.
    runs = re.findall(rf"({TAG}(?:\s*,\s*{TAG}){{4,}})", s)

    attr_counter: Counter[str] = Counter()
    char_blocks: list[list[str]] = []
    for run in runs:
        cleaned = [t for t in (t.strip() for t in run.split(",")) if re.fullmatch(TAG, t)]
        if len(cleaned) >= 4:
            char_blocks.append(cleaned)
            attr_counter.update(cleaned)

    # Dedupe identical blocks, keeping the first occurrence.
    uniq = [list(b) for b in dict.fromkeys(tuple(b) for b in char_blocks)]

    print(f"character blocks found: {len(char_blocks)}, unique: {len(uniq)}")
    print(f"unique attribute tokens: {len(attr_counter)}")
    print()

    print("=== ATTRIBUTE FREQUENCY (excl character triggers) ===")
    for t, c in attr_counter.most_common(400):
        if not is_char(t):
            print(f"{c:3d}  {t}")

    out_path = DATA / "ba_char_blocks.json"
    with out_path.open("w", encoding="utf-8") as f:
        json.dump(uniq, f, ensure_ascii=False, indent=2)
        f.write("\n")
    print(f"\nsaved {out_path}")


if __name__ == "__main__":
    main()
