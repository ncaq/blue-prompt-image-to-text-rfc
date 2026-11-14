"""Fetch danbooru tag vocabulary for anime character description attributes.

2026-11 以降の danbooru API はタグ検索を `search[...]` 名前空間に統合し、
旧 `name_is` / `parent_id` パラメータは廃止された。
また danbooru にはタグの親子階層 (tag tree) が存在しないため、
「親タグの子タグ語彙」の代わりにカテゴリ接尾辞ワイルドカード
(`*_hair`, `*_eyes` など) で語彙を収集する。

出力 data/danbooru_tags.json:
  - categories: カテゴリ名 -> タグ名リスト (post_count 降順、重複除去済み)
  - attribute_values: 00-attributes.md の属性値 -> 実在確認結果
    {name, id, post_count, category, is_deprecated, exists}
"""

import json
import re
import time
import urllib.parse
import urllib.request

BASE = "https://danbooru.donmai.us"
UA = "blue-prompt-research/1.0 (contact: ncaq@ncaq.net)"
SLEEP = 0.55  # danbooru anonymous rate limit 下

# カテゴリ -> ワイルドカードパターン群 (search[name_matches] は where_like)
CATEGORIES = {
    "hair": ["*_hair", "hair_*"],
    "eye": ["*_eye", "*_eyes"],
    "face": ["face_*", "*_face", "mole*", "scar*", "freckle*", "freckles"],
    "facial_marking": ["*_marking", "forehead_*"],
    "expression": [
        "*smile", "*grin", "*laugh", "*frown", "*scared", "*surprise",
        "*shy", "*angry", "*sad", "*sleep", "*panting",
        "*mouth", "*tongue", "*teeth", "*drool",
    ],
    "gaze": ["looking_*"],
    "body": ["body_*", "tall*", "short*", "small_*", "large_*", "fat*", "thin*"],
    "breast": ["*_breast", "*_buttock"],
    "skin": ["skin_*", "pale_*", "tan*"],
    "hair_style": [
        "*ponytail*", "*twintail*", "*twin_tail*", "*bun*", "*braid*",
        "*bang*", "*ahoge*", "updo*", "half_*", "tied_*", "bob_*",
        "*updo", "ahoge",
    ],
    "hair_ornament": [
        "hair_ornament*", "hair_ribbon*", "hair_bow*", "hair_flower*",
        "hair_bead*", "hairpin*", "headband*", "hair_tie*", "*scrunchie",
        "hair_bobble*", "hair_stick*", "hair_bell*", "*hair_ornament",
        "hair_wreath*", "hair_tube*", "leaf_on_head",
    ],
    "headwear": [
        "hat*", "*cap", "headwear*", "hood*", "tiara", "crown*",
        "circlet", "diadem", "laurel_crown", "wimple*",
    ],
    "eyewear": [
        "glasses*", "eyewear*", "sunglass*", "goggle*", "eye_mask*",
        "domino_mask*", "mask*", "eyepatch", "headset*",
    ],
    "ear": ["*_ear", "*_ears"],
    "tail": ["*_tail", "*_tail*", "animal_tail"],
    "horn": ["*horn*", "demon_horn*"],
    "wing": ["*wing*"],
    "species": [
        "demon_*", "angel_*", "dragon_*", "fairy*", "vampire*",
        "ghost_*", "mermaid*", "elf_*", "nymph*", "chibi",
    ],
    "clothing_top": [
        "shirt*", "blouse*", "jacket*", "coat*", "sweater*", "hoodie*",
        "dress*", "one_piece*", "bodice*", "vest*", "cardigan*",
        "camisole*", "off_shoulder", "turtleneck*", "crop_top*",
    ],
    "clothing_bottom": [
        "skirt*", "pant*", "shorts*", "leggings", "stocking*",
        "thighhigh*", "sock*", "garter*", "diaper",
    ],
    "uniform": [
        "uniform*", "serafuku*", "sailor_*", "military_*",
        "student_uniform*", "school_uniform*",
    ],
    "shoes": ["shoe*", "*boots", "*heels", "slipper*", "sandals*"],
    "accessory": [
        "accessor*", "jewel*", "necklace*", "choker*", "necktie*",
        "ribbon*", "bangle*", "bracelet*", "earring*", "ring*",
        "brooch*", "pin_", "badge",
    ],
    "glove": ["glove*", "*mitten"],
    "scarf": ["scarf*", "cape*", "cloak*"],
    "makeup": ["makeup*", "lipstick*", "*lip*", "eyeliner*", "eyeshadow*", "eyelash*"],
    "hair_color_extra": ["multicolor*", "gradient*", "rainbow_*", "ombré*", "colored_*"],
    "mark": ["tattoo*", "whisker*"],
}


def get(path, params):
    url = f"{BASE}{path}?" + urllib.parse.urlencode(params)
    req = urllib.request.Request(url, headers={"User-Agent": UA})
    for attempt in range(4):
        try:
            with urllib.request.urlopen(req, timeout=60) as r:
                return json.load(r)
        except Exception as e:
            if attempt == 3:
                raise
            time.sleep(3 * (attempt + 1))


def search_tags(name_matches, order="count", limit=200, offset=0, hide_empty=True):
    params = {
        "search[name_matches]": name_matches,
        "search[order]": order,
        "limit": str(limit),
        "offset": str(offset),
    }
    if hide_empty:
        params["search[hide_empty]"] = "true"
    return get("/tags.json", params)


def fetch_pattern(pattern, max_pages=3, limit=200):
    """ワイルドカードパターンで全ページ取得 (post_count 降順)。"""
    out = []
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


def parse_attribute_values(path):
    """00-attributes.md の属性テーブルからタグ値列を抽出。"""
    values = []
    row_re = re.compile(r"^\|\s*([^|]+?)\s*\|\s*([^|]+?)\s*\|\s*([^|]+?)\s*\|\s*([^|]+?)\s*\|")
    tag_re = re.compile(r"^[a-z][a-z0-9_]*$")
    with open(path, encoding="utf-8") as f:
        for line in f:
            if not line.startswith("|"):
                continue
            m = row_re.match(line)
            if not m:
                continue
            attr, _sel, _prio, valcol = m.groups()
            if attr in ("属性", "---") or set(valcol) <= {"-", " "}:
                continue
            for v in valcol.split(","):
                v = v.strip()
                if v and tag_re.match(v):
                    values.append((attr, v))
    # 重複除去 (attr, value)
    seen = set()
    out = []
    for attr, v in values:
        if (attr, v) in seen:
            continue
        seen.add((attr, v))
        out.append((attr, v))
    return out


def main():
    out = {"categories": {}, "attribute_values": {}}

    # --- カテゴリ語彙 ---
    for cat, patterns in CATEGORIES.items():
        tags = {}
        for pat in patterns:
            rows = fetch_pattern(pat)
            for t in rows:
                name = t.get("name")
                if not name:
                    continue
                if name not in tags:
                    tags[name] = t
            time.sleep(SLEEP)
        names = sorted(tags.values(), key=lambda t: -t.get("post_count", 0))
        out["categories"][cat] = [t["name"] for t in names]
        print(f"  {cat:18} {len(names):4d} tags  top: "
              f"{', '.join(t['name'] for t in names[:5])}")

    # --- 00-attributes.md 属性値の検証 ---
    values = parse_attribute_values(
        "/home/ncaq/Downloads/blue-prompt-rfc/00-attributes.md")
    # 一意の value を検証 (value -> attr 1件で代表)
    unique = {}
    for attr, val in values:
        unique.setdefault(val, attr)
    print(f"\nvalidating {len(unique)} unique attribute values "
          f"({len(values)} pairs) from 00-attributes.md ...")
    for val, attr in unique.items():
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
        if not (isinstance(rows, list) and rows):
            print(f"    MISSING [{attr}] {val}")
        time.sleep(SLEEP)

    with open("/home/ncaq/Downloads/blue-prompt-rfc/data/danbooru_tags.json", "w") as f:
        json.dump(out, f, ensure_ascii=False, indent=1)

    n_vals = len(out["attribute_values"])
    n_ok = sum(1 for v in out["attribute_values"].values() if v.get("exists"))
    n_cats = sum(len(v) for v in out["categories"].values())
    print(f"\nsaved data/danbooru_tags.json")
    print(f"categories: {len(out['categories'])}, total tag names: {n_cats}")
    print(f"attribute values: {n_vals}, exist in danbooru: {n_ok}")


if __name__ == "__main__":
    main()
