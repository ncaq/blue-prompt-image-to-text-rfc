"""Read the WD14 Tagger tag dictionary (selected_tags.csv)."""

import csv
from collections.abc import Iterable
from dataclasses import dataclass
from pathlib import Path

GENERAL_CATEGORY = "0"
# Rating pseudo-tags are listed in the CSV but are not general tags.
RATING_TAGS = frozenset({"general", "sensitive", "questionable", "explicit"})


@dataclass(frozen=True)
class TagRow:
    name: str
    category: str
    count: int


def read_tags(path: Path) -> list[TagRow]:
    with path.open(encoding="utf-8", newline="") as f:
        return [TagRow(r["name"], r["category"], int(r["count"] or 0)) for r in csv.DictReader(f)]


def general_tags(rows: Iterable[TagRow]) -> list[TagRow]:
    return [r for r in rows if r.category == GENERAL_CATEGORY and r.name not in RATING_TAGS]
