import json

from blue_prompt_rfc.models import CharListEntry, GuideCharacter
from blue_prompt_rfc.parse_200char_guide import (
    backfill_names,
    detect_costume,
    extract_japanese,
    parse_article,
    unescape_once,
)

WIKI = "https://danbooru.donmai.us/wiki_pages"

ARTICLE = f"""
<h3><a href="#"><strong>Gehenna Academy</strong></a></h3>
<p><a href="#"><strong>Prefect Team</strong></a></p>
<p><a href="{WIKI}/hina_(blue_archive)">Sorasaki Hina</a> / 空崎 ヒナ (-)</p>
<pre><code>hina_\\(blue_archive\\),1girl,white_hair,</code></pre>
<hr />
<pre><code>1girl,hina_\\(dress\\)_\\(blue_archive\\),purple_dress</code></pre>
<p><a href="{WIKI}/arona_(blue_archive)">Arona</a> アロナ 阿罗娜</p>
<p>Legend without a wiki link</p>
<p><a href="{WIKI}/hina_(blue_archive)">Sorasaki Hina</a></p>
"""


def double_escape(s: str) -> str:
    """Embed the HTML the way the article page does: JSON-escaped twice."""
    return json.dumps(json.dumps(s))


def test_unescape_once() -> None:
    backslash = "\\"
    escaped_hiragana_a = f"{backslash}u3042"
    assert unescape_once(r"a\"b\\c\nd" + escaped_hiragana_a) == 'a"b\\c\nd' + chr(0x3042)


def test_extract_japanese_prefers_kana_run() -> None:
    assert extract_japanese("阿罗娜 アロナ") == "アロナ"
    assert extract_japanese("阿罗娜") == "阿罗娜"
    assert extract_japanese("") is None


def test_detect_costume() -> None:
    assert detect_costume("1girl,hina_(dress)_(blue_archive)", "hina") == "dress"
    assert detect_costume("hina_(blue_archive),1girl", "hina") == "normal"


def test_parse_article() -> None:
    chars = parse_article(double_escape(ARTICLE))
    assert chars == [
        {
            "character": "Sorasaki Hina",
            # The kana run only; the surname is lost, which is why the char list
            # is the primary source of Japanese names.
            "japanese": "ヒナ",
            "note": "-",
            "school": "Gehenna Academy",
            "section": "Prefect Team",
            "base_tag": "hina",
            "costumes": [
                {
                    "costume": "normal",
                    "prompt": "hina_(blue_archive),1girl,white_hair",
                    "tags": ["hina_(blue_archive)", "1girl", "white_hair"],
                },
                {
                    "costume": "dress",
                    "prompt": "1girl,hina_(dress)_(blue_archive),purple_dress",
                    "tags": ["1girl", "hina_(dress)_(blue_archive)", "purple_dress"],
                },
            ],
        },
        {
            "character": "Arona",
            "japanese": "アロナ",
            "note": None,
            "school": "Gehenna Academy",
            "section": "Prefect Team",
            "base_tag": "arona",
            "costumes": [],
        },
    ]


def test_backfill_names() -> None:
    chars: list[GuideCharacter] = [
        {
            "character": None,
            "japanese": None,
            "note": None,
            "school": None,
            "section": None,
            "base_tag": "kisaki",
            "costumes": [],
        }
    ]
    charlist: list[CharListEntry] = [
        {
            "school": None,
            "section": None,
            "tag": "Kisaki (blue_archive)",
            "display": "Ryuuge Kisaki",
            "japanese": "竜華 キサキ",
        }
    ]
    backfill_names(chars, charlist)
    assert chars[0]["character"] == "Ryuuge Kisaki"
    assert chars[0]["japanese"] == "竜華 キサキ"
