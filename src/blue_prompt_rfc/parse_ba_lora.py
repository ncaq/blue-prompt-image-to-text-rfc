"""Extract character tag lists from the BA 200-char LoRA description and count attribute usage.

Input: data/civitai_details.json (model 396156)
Output: data/ba_char_blocks.json
"""

import re
from collections import Counter
from typing import cast

from blue_prompt_rfc.jsonio import read_json, write_json
from blue_prompt_rfc.models import CivitaiDetail
from blue_prompt_rfc.paths import Paths
from blue_prompt_rfc.text import strip_html

MODEL_ID = "396156"
TAG = r"[a-z][a-z0-9_]{2,40}"
# Runs of at least five comma-separated lowercase tokens look like prompts.
PROMPT_RUN_RE = re.compile(rf"{TAG}(?:\s*,\s*{TAG}){{4,}}")
MIN_BLOCK_TAGS = 4
# Character-trigger and person-count tokens are not appearance attributes.
NON_ATTRIBUTES = frozenset({"1girl", "1boy", "solo", "multiple_girls"})


def is_char(tok: str) -> bool:
    return "blue_archive" in tok or tok in NON_ATTRIBUTES


def extract_blocks(description: str) -> list[list[str]]:
    """All prompt-like tag lists in the description, in document order."""
    s = strip_html(description).replace(":", " ")
    blocks: list[list[str]] = []
    for run in PROMPT_RUN_RE.findall(s):
        tags = [t for t in (t.strip() for t in run.split(",")) if re.fullmatch(TAG, t)]
        if len(tags) >= MIN_BLOCK_TAGS:
            blocks.append(tags)
    return blocks


def unique_blocks(blocks: list[list[str]]) -> list[list[str]]:
    """Identical blocks collapsed, keeping the first occurrence."""
    return [list(b) for b in dict.fromkeys(tuple(b) for b in blocks)]


def run(paths: Paths) -> None:
    details = cast(dict[str, CivitaiDetail], read_json(paths.data_file("civitai_details.json")))
    blocks = extract_blocks(details[MODEL_ID]["description"])
    uniq = unique_blocks(blocks)
    counter = Counter(t for b in blocks for t in b)

    print(f"character blocks found: {len(blocks)}, unique: {len(uniq)}")
    print(f"unique attribute tokens: {len(counter)}")
    print()
    print("=== ATTRIBUTE FREQUENCY (excl character triggers) ===")
    for t, c in counter.most_common(400):
        if not is_char(t):
            print(f"{c:3d}  {t}")

    out_path = paths.data_file("ba_char_blocks.json")
    write_json(out_path, uniq)
    print(f"\nsaved {out_path}")
