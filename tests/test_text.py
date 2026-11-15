import pytest

from blue_prompt_rfc.text import base_tag, squash_spaces, strip_html


@pytest.mark.parametrize(
    ("tag", "expected"),
    [
        ("Hina (Blue Archive)", "hina"),
        ("hina (blue archive)", "hina"),
        ("hina_(blue_archive)", "hina"),
        ("Kisaki (blue_archive)", "kisaki"),
        ("Hoshino （Blue Archive）", "hoshino"),  # noqa: RUF001
        ("Pandemonium Society Member (blue archive)", "pandemonium_society_member"),
        ("Sensei", "sensei"),
    ],
)
def test_base_tag(tag: str, expected: str) -> None:
    assert base_tag(tag) == expected


def test_strip_html_replaces_tags_and_entities_with_spaces() -> None:
    assert strip_html("<p>a&amp;b&#39;c</p>") == " a b c "


def test_squash_spaces() -> None:
    assert squash_spaces("  a \n\t b  ") == "a b"
