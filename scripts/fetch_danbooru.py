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

import json
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path
from typing import Any

from attributes import parse_attributes

BASE = "https://danbooru.donmai.us"
UA = "blue-prompt-research/1.0 (contact: ncaq@ncaq.net)"
SLEEP = 0.55  # 匿名アクセスのレート制限を超えないための間隔
DATA = Path(__file__).resolve().parent.parent / "data"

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


def get(path: str, params: dict[str, str], retries: int = 4) -> Any:
    url = f"{BASE}{path}?" + urllib.parse.urlencode(params)
    req = urllib.request.Request(url, headers={"User-Agent": UA})
    for attempt in range(retries):
        try:
            with urllib.request.urlopen(req, timeout=60) as r:
                return json.load(r)
        except (urllib.error.URLError, json.JSONDecodeError):
            if attempt == retries - 1:
                raise
            time.sleep(3 * (attempt + 1))
    return None


def search_tags(
    name_matches: str,
    order: str = "count",
    limit: int = 200,
    offset: int = 0,
    hide_empty: bool = True,
) -> Any:
    params = {
        "search[name_matches]": name_matches,
        "search[order]": order,
        "limit": str(limit),
        "offset": str(offset),
    }
    if hide_empty:
        params["search[hide_empty]"] = "true"
    return get("/tags.json", params)


def fetch_pattern(pattern: str, max_pages: int = 3, limit: int = 200) -> list[dict[str, Any]]:
    """ワイルドカードパターンで全ページ取得 (post_count降順)。"""
    out: list[dict[str, Any]] = []
    for page in range(max_pages):
        rows = search_tags(pattern, limit=limit, offset=page * limit)
        if not isinstance(rows, list):
            print(f"    ERROR {pattern}: {rows}")
            break
        out.extend(rows)
        if len(rows) < limit:
            break
        time.sleep(SLEEP)
    return out


def main() -> None:
    out: dict[str, dict[str, Any]] = {"categories": {}, "attribute_values": {}}

    # --- カテゴリ語彙 ---
    for cat, patterns in CATEGORIES.items():
        tags: dict[str, dict[str, Any]] = {}
        for pat in patterns:
            for t in fetch_pattern(pat):
                name = t.get("name")
                if name:
                    tags.setdefault(name, t)
            time.sleep(SLEEP)
        names = sorted(tags.values(), key=lambda t: -t.get("post_count", 0))
        out["categories"][cat] = [t["name"] for t in names]
        top = ", ".join(t["name"] for t in names[:5])
        print(f"  {cat:18} {len(names):4d} tags  top: {top}")

    # --- 00-attributes.mdの属性値の検証 ---
    value_map, _order = parse_attributes()
    print(f"\nvalidating {len(value_map)} unique attribute values from 00-attributes.md ...")
    for val, (_seg, _cat, attr) in value_map.items():
        rows = search_tags(val, limit=1, hide_empty=False)
        if isinstance(rows, list) and rows:
            t = rows[0]
            out["attribute_values"][val] = {
                "attr": attr,
                "id": t["id"],
                "post_count": t.get("post_count", 0),
                "category": t.get("category"),
                "is_deprecated": t.get("is_deprecated", False),
                "exists": True,
            }
        else:
            out["attribute_values"][val] = {"attr": attr, "exists": False}
            print(f"    MISSING [{attr}] {val}")
        time.sleep(SLEEP)

    out_path = DATA / "danbooru_tags.json"
    with out_path.open("w", encoding="utf-8") as f:
        json.dump(out, f, ensure_ascii=False, indent=2)
        f.write("\n")

    n_vals = len(out["attribute_values"])
    n_ok = sum(1 for v in out["attribute_values"].values() if v.get("exists"))
    n_cats = sum(len(v) for v in out["categories"].values())
    print(f"\nsaved {out_path}")
    print(f"categories: {len(out['categories'])}, total tag names: {n_cats}")
    print(f"attribute values: {n_vals}, exist in danbooru: {n_ok}")


if __name__ == "__main__":
    main()
