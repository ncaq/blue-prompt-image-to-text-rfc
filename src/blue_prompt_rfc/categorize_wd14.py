"""Categorize WD14 general tags into appearance attribute groups.

Input: data/wd14_tags.csv
Output: data/wd14_categorized.json (category -> up to MAX_SAMPLES tags in CSV order)
"""

from collections import Counter

from blue_prompt_rfc.jsonio import write_json
from blue_prompt_rfc.paths import Paths
from blue_prompt_rfc.wd14 import general_tags, read_tags
from blue_prompt_rfc.wd14_rules import CATEGORIES, classify

MAX_SAMPLES = 400


def categorize(tags: list[str]) -> tuple[dict[str, int], dict[str, list[str]]]:
    counts = dict.fromkeys(CATEGORIES, 0)
    samples: dict[str, list[str]] = {cat: [] for cat in CATEGORIES}
    for t in tags:
        cat = classify(t)
        counts[cat] += 1
        if len(samples[cat]) < MAX_SAMPLES:
            samples[cat].append(t)
    return counts, samples


def run(paths: Paths) -> None:
    rows = read_tags(paths.data_file("wd14_tags.csv"))
    print("category distribution:", dict(Counter(r.category for r in rows)))

    tags = [r.name for r in general_tags(rows)]
    counts, samples = categorize(tags)
    print(f"total general tags: {len(tags)}")
    for cat, c in counts.items():
        print(f"  {cat:18} {c:5d}  ({c / len(tags) * 100:.1f}%)")

    out_path = paths.data_file("wd14_categorized.json")
    write_json(out_path, samples)
    print(f"saved {out_path}")
