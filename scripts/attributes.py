"""Parse the attribute value lists of 00-attributes.md.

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
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
ATTRIBUTES_PATH = ROOT / "00-attributes.md"

# (segment, category, attribute); attribute is None for a category-level placement.
Target = tuple[str, str, str | None]


def parse_attributes(path: Path = ATTRIBUTES_PATH) -> tuple[dict[str, Target], list[Target]]:
    """Return a map from value to its first attribute, and all attributes in document order."""
    segment: str | None = None
    category: str | None = None
    attribute: str | None = None
    value_map: dict[str, Target] = {}
    order: list[Target] = []

    for line in path.read_text(encoding="utf-8").split("\n"):
        if line.startswith("## "):
            m = re.match(r"^## (Identity|Outfit) セグメント$", line)
            segment = m.group(1) if m else None
            category = attribute = None
            continue
        if segment is None:
            continue
        m = re.match(r"^### (.+)$", line)
        if m:
            category, attribute = m.group(1).strip(), None
            continue
        m = re.match(r"^#### (.+)$", line)
        if m and category is not None:
            attribute = m.group(1).strip()
            order.append((segment, category, attribute))
            continue
        m = re.match(r"^\s+- `([^`]+)`$", line)
        if m and category is not None and attribute is not None:
            value_map.setdefault(m.group(1), (segment, category, attribute))

    return value_map, order
