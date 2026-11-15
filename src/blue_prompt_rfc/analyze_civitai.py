"""Count model tags and prompt-like phrases across the Blue Archive LoRA descriptions.

Input: data/civitai_models.json
Output: data/ba_tokens.txt, data/ba_tags.txt (only when the models have tags)
"""

import re
from collections import Counter
from collections.abc import Iterable
from typing import cast

from blue_prompt_rfc.jsonio import read_json, write_lines
from blue_prompt_rfc.models import CivitaiModel, CivitaiModels
from blue_prompt_rfc.paths import Paths
from blue_prompt_rfc.text import strip_html

BA_LABELS = ("blue_archive_search", "blue_archive_tag", "buruaka_search")
SEGMENT_RE = re.compile(r"[a-z][a-z0-9_ ]{4,60}")


def unique_models(data: CivitaiModels) -> list[CivitaiModel]:
    """Blue Archive models from all queries, without duplicates, in query order."""
    first: dict[int, CivitaiModel] = {}
    for label in BA_LABELS:
        for m in data[label]:
            first.setdefault(m["id"], m)
    return list(first.values())


def count_tags(data: CivitaiModels) -> Counter[str]:
    return Counter(t.lower() for label in BA_LABELS for m in data[label] for t in m["tags"])


def count_phrases(descriptions: Iterable[str]) -> Counter[str]:
    """Count runs of 2 to 8 short lowercase words; they look like prompt tokens."""
    counter: Counter[str] = Counter()
    for desc in descriptions:
        for m in SEGMENT_RE.finditer(desc.lower()):
            words = m.group(0).split()
            if 2 <= len(words) <= 8 and all(3 <= len(w) <= 20 for w in words):
                counter[" ".join(words)] += 1
    return counter


def counted_lines(counter: Counter[str], n: int) -> list[str]:
    return [f"{c}\t{key}" for key, c in counter.most_common(n)]


def run(paths: Paths) -> None:
    data = cast(CivitaiModels, read_json(paths.data_file("civitai_models.json")))
    descriptions = [
        d for d in (strip_html(m["description"]) for m in unique_models(data)) if d.strip()
    ]
    print(f"unique BA LoRAs: {len(descriptions)}")
    print(f"total description chars: {sum(len(d) for d in descriptions)}")

    tags = count_tags(data)
    phrases = count_phrases(descriptions)
    write_lines(paths.data_file("ba_tokens.txt"), counted_lines(phrases, 3000))
    if tags:
        write_lines(paths.data_file("ba_tags.txt"), counted_lines(tags, 500))
    else:
        print("no model tags in civitai_models.json; skip ba_tags.txt")

    print("top 40 model tags:")
    for tag, c in tags.most_common(40):
        print(f"  {c:4d}  {tag}")
    print("top 60 repeated phrase tokens:")
    for phrase, c in phrases.most_common(60):
        print(f"  {c:4d}  {phrase}")
