from pathlib import Path

import pytest

from blue_prompt_rfc.top_by_count import coverage
from blue_prompt_rfc.wd14 import TagRow, general_tags, read_tags
from blue_prompt_rfc.wd14_rules import CATEGORIES, FALLBACK_CATEGORY, RULES, classify


@pytest.mark.parametrize(
    ("tag", "category"),
    [
        ("long_hair", "hair_style"),
        ("blonde_hair", "hair_color"),
        ("blue_eyes", "eye_color"),
        ("long_sleeves", "clothing_top"),
        # Colored items fall through to the colored-item rule.
        ("white_shirt", "clothing_detail"),
        ("pleated_skirt", "clothing_bottom"),
        ("fox_ears", "creature"),
        ("outdoors", "background"),
        ("upper_body", "camera"),
        ("1girl", "person_count"),
        ("navy_dress", "clothing_detail"),
        ("absolutely_unknown", FALLBACK_CATEGORY),
    ],
)
def test_classify(tag: str, category: str) -> None:
    assert classify(tag) == category


def test_patterns_are_unique_across_rules() -> None:
    patterns = [p for _, chunks in RULES for chunk in chunks for p in chunk.split()]
    assert len(patterns) == len(set(patterns))


def test_fallback_is_a_category() -> None:
    assert CATEGORIES[-1] == FALLBACK_CATEGORY


def test_read_and_filter_tags(tmp_path: Path) -> None:
    csv = tmp_path / "tags.csv"
    csv.write_text(
        "tag_id,name,category,count\n"
        "1,general,9,10\n"
        "2,long_hair,0,5\n"
        "3,hina_(blue_archive),4,3\n"
        "4,general,0,1\n"
        "5,empty_count,0,\n",
        encoding="utf-8",
    )
    rows = read_tags(csv)
    assert rows[4] == TagRow("empty_count", "0", 0)
    assert [r.name for r in general_tags(rows)] == ["long_hair", "empty_count"]


def test_coverage() -> None:
    rows = [TagRow(str(i), "0", c) for i, c in enumerate([5, 3, 2])]
    assert coverage(rows, (1, 2, 10)) == {1: 0.5, 2: 0.8}
