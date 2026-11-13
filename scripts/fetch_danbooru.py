"""Fetch danbooru tag taxonomy for anime character description attributes."""

import json
import time
import urllib.parse
import urllib.request

BASE = "https://danbooru.donmai.us"
UA = "blue-prompt-research/1.0 (contact: ncaq@ncaq.net)"


def get(path, params):
    url = f"{BASE}{path}?" + urllib.parse.urlencode(params)
    req = urllib.request.Request(url, headers={"User-Agent": UA})
    for attempt in range(3):
        try:
            with urllib.request.urlopen(req, timeout=60) as r:
                return json.load(r)
        except Exception as e:
            if attempt == 2:
                raise
            time.sleep(3 * (attempt + 1))


def tag_id(name):
    tags = get("/tags.json", {"name_is": name, "limit": 1})
    if not tags:
        return None
    return tags[0]["id"], tags[0]["name"]


def children(parent_id, limit=200):
    return get("/tags.json", {"parent_id": parent_id, "limit": limit, "order": "count_desc", "sort": "count"})


# Parent tags to expand into subtag vocabularies
parents = [
    "hair",
    "hair_color",
    "eyecolor",
    "eye",
    "face",
    "facial_marking",
    "beauty_mark",
    "expression",
    "body",
    "breast",
    "skin_color",
    "skin",
    "hair_ornament",
    "hair_ribbon",
    "hair_bow",
    "hair_bun",
    "ponytail",
    "twin_tails",
    "braid",
    "bangs",
    "ahoge",
    "animal_ears",
    "cat_ears",
    "fox_ears",
    "tail",
    "horns",
    "wings",
    "demon_girl",
    "angel_girl",
    "clothing",
    "accessory",
    "jewelry",
    "necklace",
    "choker",
    "gloves",
    "stockings",
    "socks",
    "shoes",
    "hat",
    "cap",
    "headwear",
    "glasses",
    "mask",
    "scarf",
    "collar",
    "necktie",
    "ribbon",
    "dress",
    "skirt",
    "shirt",
    "blouse",
    "jacket",
    "coat",
    "uniform",
    "serafuku",
    "sailor_uniform",
    "hoodie",
    "makeup",
    "lipstick",
    "eyelashes",
    "eyebrows",
    "tears",
    "blush",
    "hair_style",
    "hair_length",
    "hair_texture",
    "hair_highlight",
    "colored_hair",
    "multicolored_hair",
    "gradient_hair",
]

out = {}
for p in parents:
    try:
        if p in ("hair_style", "hair_length", "hair_texture"):
            continue
        hit = tag_id(p)
        if not hit:
            out[p] = None
            print(f"  {p:20} not found")
            continue
        tid, tname = hit
        kids = children(tid)
        names = [k["name"] for k in kids if k.get("name")]
        out[tname] = names
        print(f"  {p:20} -> {len(names)} subtags (id {tid})")
    except Exception as e:
        out[p] = f"ERROR {e}"
        print(f"  {p:20} ERROR {e}")
    time.sleep(1.3)

with open("/tmp/opencode/danbooru_tags.json", "w") as f:
    json.dump(out, f, ensure_ascii=False, indent=1)

print("saved /tmp/opencode/danbooru_tags.json")
print("total subtags:", sum(len(v) for v in out.values() if v is not None and not str(v).startswith("ERROR")))
