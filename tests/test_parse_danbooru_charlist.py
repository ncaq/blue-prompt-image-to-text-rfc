from blue_prompt_rfc.parse_danbooru_charlist import dedupe, heading_title, parse_wiki

BODY = "\r\n".join(
    [
        "h3#feds. General Student Council",
        "* [[Rin (Blue Archive)|Nanagami Rin]] / 七神 リン",
        "h5#foreclosure. [[Foreclosure Task Force (blue archive)|]] [tn]note[/tn]",
        "* [[Hoshino (Blue Archive)|]] / 小鳥遊 ホシノ",
        "* [[Pandemonium Society Member (blue archive)|]]",
        "Some prose line",
        "h3#abydos. Abydos",
        "* [[Hoshino (Blue Archive)|Takanashi Hoshino]]",
    ]
)


def test_heading_title() -> None:
    assert heading_title(" [[Foo (blue archive)|]] [tn]x[/tn] ") == "Foo (blue archive)"
    assert heading_title("Plain") == "Plain"


def test_parse_wiki() -> None:
    assert parse_wiki(BODY) == [
        {
            "school": "General Student Council",
            "section": None,
            "tag": "Rin (Blue Archive)",
            "display": "Nanagami Rin",
            "japanese": "七神 リン",
        },
        {
            "school": "General Student Council",
            "section": "Foreclosure Task Force (blue archive)",
            "tag": "Hoshino (Blue Archive)",
            "display": None,
            "japanese": "小鳥遊 ホシノ",
        },
        {
            "school": "General Student Council",
            "section": "Foreclosure Task Force (blue archive)",
            "tag": "Pandemonium Society Member (blue archive)",
            "display": None,
            "japanese": None,
        },
        {
            "school": "Abydos",
            "section": None,
            "tag": "Hoshino (Blue Archive)",
            "display": "Takanashi Hoshino",
            "japanese": None,
        },
    ]


def test_dedupe_keeps_first() -> None:
    unique = dedupe(parse_wiki(BODY))
    assert [e["tag"] for e in unique] == [
        "Rin (Blue Archive)",
        "Hoshino (Blue Archive)",
        "Pandemonium Society Member (blue archive)",
    ]
    assert unique[1]["school"] == "General Student Council"
