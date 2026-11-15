"""Small text helpers shared by the parsers."""

import re

HIRAGANA = (0x3040, 0x309F)
KATAKANA = (0x30A0, 0x30FF)
CJK_UNIFIED_IDEOGRAPHS = (0x4E00, 0x9FFF)


def char_class(*ranges: tuple[int, int]) -> str:
    """A regex character class of the given code point ranges, both ends inclusive."""
    return "[" + "".join(f"{chr(lo)}-{chr(hi)}" for lo, hi in ranges) + "]"


KANA_CLASS = char_class(HIRAGANA, KATAKANA)
CJK_CLASS = char_class(HIRAGANA, KATAKANA, CJK_UNIFIED_IDEOGRAPHS)

_TAG_RE = re.compile(r"<[^>]+>")
_ENTITY_RE = re.compile(r"&[a-z]+;|&#[0-9]+;")
_BLUE_ARCHIVE_SUFFIX_RE = re.compile(r"^(.*?)\s*[\(（]blue[_ ]archive[\)）]$")  # noqa: RUF001


def strip_html(s: str) -> str:
    """Replace HTML tags and entities with spaces, keeping the text layout otherwise."""
    return _ENTITY_RE.sub(" ", _TAG_RE.sub(" ", s))


def squash_spaces(s: str) -> str:
    return re.sub(r"\s+", " ", s).strip()


def base_tag(tag: str) -> str:
    """Normalize a character tag to its snake_case base name.

    `Hina (Blue Archive)`, `hina_(blue_archive)` and `Kisaki (blue_archive)` all become
    `hina` / `kisaki`; tags without the suffix are only lowercased and snake_cased.
    """
    t = tag.lower().strip()
    t = t.removesuffix("_(blue_archive)")
    m = _BLUE_ARCHIVE_SUFFIX_RE.match(t)
    return (m.group(1) if m else t).replace(" ", "_")
