"""The attribute classification defined by 00-attributes.md.

The document is structured as:

    ## Identity セグメント      (segment)
    ### 髪                     (category)
    #### 髪色                  (attribute)
    - 選択: 単一
    - 優先度: high
    - 値:
        - `black_hair`          (value; may be nested under a group item)
"""

import re
from dataclasses import dataclass, field
from pathlib import Path
from typing import NamedTuple

_SEGMENT_RE = re.compile(r"^## (Identity|Outfit) セグメント$")
_CATEGORY_RE = re.compile(r"^### (.+)$")
_ATTRIBUTE_RE = re.compile(r"^#### (.+)$")
_VALUE_RE = re.compile(r"^\s+- `([^`]+)`$")


class Target(NamedTuple):
    """Where a tag is placed. `attribute` is None for a category-level placement."""

    segment: str
    category: str
    attribute: str | None = None


@dataclass(frozen=True)
class AttributeSchema:
    """The attributes in document order and the attribute each value belongs to."""

    order: list[Target]
    value_map: dict[str, Target]
    _rank: dict[Target, int] = field(init=False, repr=False, compare=False)

    def __post_init__(self) -> None:
        object.__setattr__(self, "_rank", {t: i for i, t in enumerate(self.order)})

    def _first_in_category(self, target: Target) -> int:
        for i, t in enumerate(self.order):
            if t.segment == target.segment and t.category == target.category:
                return i
        return len(self.order)

    def rank(self, target: Target) -> tuple[int, int]:
        """Sort key giving the canonical description order.

        Known attributes come in document order, then residual attributes of a known
        category, then category-level placements.
        """
        if target.attribute is not None:
            if target in self._rank:
                return 0, self._rank[target]
            return 1, self._first_in_category(target)
        return 2, self._first_in_category(target)


def parse_attributes(text: str) -> AttributeSchema:
    """Parse the attribute value lists of the document text.

    A value listed under several attributes belongs to the first one.
    """
    segment: str | None = None
    category: str | None = None
    attribute: str | None = None
    order: list[Target] = []
    value_map: dict[str, Target] = {}

    for line in text.split("\n"):
        if line.startswith("## "):
            m = _SEGMENT_RE.match(line)
            segment = m.group(1) if m else None
            category = attribute = None
        elif segment is None:
            continue
        elif m := _CATEGORY_RE.match(line):
            category, attribute = m.group(1).strip(), None
        elif (m := _ATTRIBUTE_RE.match(line)) and category is not None:
            attribute = m.group(1).strip()
            order.append(Target(segment, category, attribute))
        elif (m := _VALUE_RE.match(line)) and category is not None and attribute is not None:
            value_map.setdefault(m.group(1), Target(segment, category, attribute))

    return AttributeSchema(order, value_map)


def load_attributes(path: Path) -> AttributeSchema:
    return parse_attributes(path.read_text(encoding="utf-8"))
