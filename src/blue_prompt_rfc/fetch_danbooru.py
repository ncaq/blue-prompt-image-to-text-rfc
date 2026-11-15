"""Fetch danbooru tag vocabulary for anime character description attributes.

danbooruのタグ検索は`search[name_matches]`などの`search[...]`パラメータで行う。
danbooruにはタグの親子階層(tag tree)が存在しないため、
親タグから子タグを辿る代わりに、
`*_hair`や`*_eyes`のようなワイルドカードで語彙を収集する。

出力 data/danbooru_tags.json:
    - categories: カテゴリ名 -> タグ名リスト (post_count降順、重複除去済み)
    - attribute_values: 00-attributes.mdの属性値 -> 実在確認結果
    {attr, id, post_count, category, is_deprecated, exists}
"""

import time
from typing import Any, cast

from blue_prompt_rfc.attributes import load_attributes
from blue_prompt_rfc.jsonio import write_json
from blue_prompt_rfc.paths import Paths
from blue_prompt_rfc.web import Retry, get_json

BASE = "https://danbooru.donmai.us"
USER_AGENT = "blue-prompt-research/1.0 (contact: ncaq@ncaq.net)"
SLEEP = 0.55  # 匿名アクセスのレート制限を超えないための間隔
PAGE_LIMIT = 200


class UnexpectedResponseError(Exception):
    def __init__(self, query: str, response: object) -> None:
        super().__init__(f"unexpected response for {query!r}: {response!r}")


# カテゴリ -> ワイルドカードパターン群 (search[name_matches]はwhere_like)
CATEGORIES = {
    "hair": ["*_hair", "hair_*"],
    "eye": ["*_eye", "*_eyes"],
    "face": ["face_*", "*_face", "mole*", "scar*", "freckle*", "freckles"],
    "facial_marking": ["*_marking", "forehead_*"],
    "expression": [
        "*smile",
        "*grin",
        "*laugh",
        "*frown",
        "*scared",
        "*surprise",
        "*shy",
        "*angry",
        "*sad",
        "*sleep",
        "*panting",
        "*mouth",
        "*tongue",
        "*teeth",
        "*drool",
    ],
    "gaze": ["looking_*"],
    "body": ["body_*", "tall*", "short*", "small_*", "large_*", "fat*", "thin*"],
    "breast": ["*_breast", "*_buttock"],
    "skin": ["skin_*", "pale_*", "tan*"],
    "hair_style": [
        "*ponytail*",
        "*twintail*",
        "*twin_tail*",
        "*bun*",
        "*braid*",
        "*bang*",
        "*ahoge*",
        "updo*",
        "half_*",
        "tied_*",
        "bob_*",
        "*updo",
        "ahoge",
    ],
    "hair_ornament": [
        "hair_ornament*",
        "hair_ribbon*",
        "hair_bow*",
        "hair_flower*",
        "hair_bead*",
        "hairpin*",
        "headband*",
        "hair_tie*",
        "*scrunchie",
        "hair_bobble*",
        "hair_stick*",
        "hair_bell*",
        "*hair_ornament",
        "hair_wreath*",
        "hair_tube*",
        "leaf_on_head",
    ],
    "headwear": [
        "hat*",
        "*cap",
        "headwear*",
        "hood*",
        "tiara",
        "crown*",
        "circlet",
        "diadem",
        "laurel_crown",
        "wimple*",
    ],
    "eyewear": [
        "glasses*",
        "eyewear*",
        "sunglass*",
        "goggle*",
        "eye_mask*",
        "domino_mask*",
        "mask*",
        "eyepatch",
        "headset*",
    ],
    "ear": ["*_ear", "*_ears"],
    "tail": ["*_tail", "*_tail*", "animal_tail"],
    "horn": ["*horn*", "demon_horn*"],
    "wing": ["*wing*"],
    "species": [
        "demon_*",
        "angel_*",
        "dragon_*",
        "fairy*",
        "vampire*",
        "ghost_*",
        "mermaid*",
        "elf_*",
        "nymph*",
        "chibi",
    ],
    "clothing_top": [
        "shirt*",
        "blouse*",
        "jacket*",
        "coat*",
        "sweater*",
        "hoodie*",
        "dress*",
        "one_piece*",
        "bodice*",
        "vest*",
        "cardigan*",
        "camisole*",
        "off_shoulder",
        "turtleneck*",
        "crop_top*",
    ],
    "clothing_bottom": [
        "skirt*",
        "pant*",
        "shorts*",
        "leggings",
        "stocking*",
        "thighhigh*",
        "sock*",
        "garter*",
        "diaper",
    ],
    "uniform": [
        "uniform*",
        "serafuku*",
        "sailor_*",
        "military_*",
        "student_uniform*",
        "school_uniform*",
    ],
    "shoes": ["shoe*", "*boots", "*heels", "slipper*", "sandals*"],
    "accessory": [
        "accessor*",
        "jewel*",
        "necklace*",
        "choker*",
        "necktie*",
        "ribbon*",
        "bangle*",
        "bracelet*",
        "earring*",
        "ring*",
        "brooch*",
        "pin_",
        "badge",
    ],
    "glove": ["glove*", "*mitten"],
    "scarf": ["scarf*", "cape*", "cloak*"],
    "makeup": ["makeup*", "lipstick*", "*lip*", "eyeliner*", "eyeshadow*", "eyelash*"],
    "hair_color_extra": ["multicolor*", "gradient*", "rainbow_*", "ombré*", "colored_*"],
    "mark": ["tattoo*", "whisker*"],
}


def search_tags(
    name_matches: str, *, limit: int = PAGE_LIMIT, offset: int = 0, hide_empty: bool = True
) -> list[dict[str, Any]]:
    params: dict[str, str | int] = {
        "search[name_matches]": name_matches,
        "search[order]": "count",
        "limit": limit,
        "offset": offset,
    }
    if hide_empty:
        params["search[hide_empty]"] = "true"
    rows = get_json(
        f"{BASE}/tags.json",
        params=params,
        headers={"User-Agent": USER_AGENT},
        retry=Retry(times=4, backoff=3),
    )
    if not isinstance(rows, list):
        raise UnexpectedResponseError(name_matches, rows)
    return cast(list[dict[str, Any]], rows)


def fetch_pattern(pattern: str, max_pages: int = 3) -> list[dict[str, Any]]:
    """All tags matching a wildcard pattern, by post_count descending."""
    out: list[dict[str, Any]] = []
    for page in range(max_pages):
        try:
            rows = search_tags(pattern, offset=page * PAGE_LIMIT)
        except UnexpectedResponseError as e:
            print(f"    ERROR {e}")
            break
        out.extend(rows)
        if len(rows) < PAGE_LIMIT:
            break
        time.sleep(SLEEP)
    return out


def fetch_category(patterns: list[str]) -> list[str]:
    """Tag names matching any of the patterns, deduplicated, by post_count descending."""
    tags: dict[str, dict[str, Any]] = {}
    for pat in patterns:
        for t in fetch_pattern(pat):
            if name := t.get("name"):
                tags.setdefault(name, t)
        time.sleep(SLEEP)
    return [t["name"] for t in sorted(tags.values(), key=lambda t: -t.get("post_count", 0))]


def validate_value(value: str, attribute: str) -> dict[str, Any]:
    try:
        rows = search_tags(value, limit=1, hide_empty=False)
    except UnexpectedResponseError:
        rows = []
    if not rows:
        return {"attr": attribute, "exists": False}
    t = rows[0]
    return {
        "attr": attribute,
        "id": t["id"],
        "post_count": t.get("post_count", 0),
        "category": t.get("category"),
        "is_deprecated": t.get("is_deprecated", False),
        "exists": True,
    }


def run(paths: Paths) -> None:
    categories: dict[str, list[str]] = {}
    for cat, patterns in CATEGORIES.items():
        names = categories[cat] = fetch_category(patterns)
        print(f"  {cat:18} {len(names):4d} tags  top: {', '.join(names[:5])}")

    schema = load_attributes(paths.attributes)
    print(f"\nvalidating {len(schema.value_map)} unique attribute values from 00-attributes.md ...")
    attribute_values: dict[str, dict[str, Any]] = {}
    for value, target in schema.value_map.items():
        attr = target.attribute or target.category
        result = attribute_values[value] = validate_value(value, attr)
        if not result["exists"]:
            print(f"    MISSING [{attr}] {value}")
        time.sleep(SLEEP)

    out_path = paths.data_file("danbooru_tags.json")
    write_json(out_path, {"categories": categories, "attribute_values": attribute_values})

    n_ok = sum(1 for v in attribute_values.values() if v["exists"])
    n_names = sum(len(v) for v in categories.values())
    print(f"\nsaved {out_path}")
    print(f"categories: {len(categories)}, total tag names: {n_names}")
    print(f"attribute values: {len(attribute_values)}, exist in danbooru: {n_ok}")
