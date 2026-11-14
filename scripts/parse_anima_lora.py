"""Parse Anima-family Blue Archive character LoRA descriptions into JSON.

Source: data/civitai_models.json (Civitai /api/v1 models, 'blue archive' search).
Target: the 20 Anima family character LoRAs whose descriptions use the
standard "Identity tags / Canon outfit" two-segment format.

Output: data/ba_anima_structured.json
  [{id, name, character, trigger, identity, outfit, weight, trained_on,
    images, steps}, ...]
"""

import json
import re

MODELS_PATH = "/home/ncaq/Downloads/blue-prompt-rfc/data/civitai_models.json"
OUT_PATH = "/home/ncaq/Downloads/blue-prompt-rfc/data/ba_anima_structured.json"


def strip_html(s):
    s = re.sub(r"<[^>]+>", " ", s or "")
    s = re.sub(r"&[a-z]+;|&#\d+;", " ", s)
    return re.sub(r"\s+", " ", s).strip()


def split_tags(s):
    return [t.strip() for t in re.split(r",|、", s) if t.strip()]


def parse_desc(desc):
    d = {}
    m = re.search(r"Identity tags[^:]*:\s*(.+?)(?:\s+Canon outfit|\s*Recommended|$)", desc, re.S)
    if m:
        d["identity"] = split_tags(m.group(1).rstrip(". "))
    m = re.search(r"Canon outfit[^:]*:\s*(.+?)(?:\s*Recommended|$)", desc, re.S)
    if m:
        d["outfit"] = split_tags(m.group(1).rstrip(". "))
    m = re.search(r"Trigger:\s*(.+?)(?:Identity|Canon|$)", desc)
    if m:
        d["trigger"] = m.group(1).strip().rstrip(".")
    m = re.search(r"Recommended weight:\s*([\d.]+(?:\s*to\s*[\d.]+)?)", desc)
    if m:
        d["weight"] = m.group(1).strip()
    m = re.search(r"Recommended weight:[^(]*\(\s*([\d.]+)\s+default", desc)
    if m:
        d["weight_default"] = m.group(1).strip()
    m = re.search(r"Trained on (\d+) curated solo images", desc)
    if m:
        d["images"] = int(m.group(1))
    m = re.search(r"(\d+) epochs,\s*(\d+) steps", desc)
    if m:
        d["epochs"] = int(m.group(1))
        d["steps"] = int(m.group(2))
    m = re.search(r"Trained on (anima-base[^.()]*\.[\d.]+)", desc)
    if m:
        d["trained_on"] = m.group(1).strip()
    return d


def parse_name(name):
    """Extract (romaji, japanese) from a Civitai model name.

    Formats:
      'Aris (Blue Archive) (天童アリス)'          -> ('Aris', '天童アリス')
      'Sorasaki Hina (空崎ヒナ) - Blue Archive (ブルアカ)' -> ('Sorasaki Hina', '空崎ヒナ')
    """
    # drop the trailing ' - Blue Archive (ブルアカ)' suffix if present
    s = re.sub(r"\s*-\s*Blue Archive.*$", "", name, flags=re.I).strip()
    romaji = None
    japanese = None
    # romaji part before the first bracket
    m = re.match(r"^(?P<romaji>[^(（]+)", s)
    if m:
        romaji = m.group("romaji").strip()
    # japanese part: the bracket that contains CJK characters
    for grp in re.findall(r"[（(]([^)）]+)[)）]", name):
        if re.search(r"[\u3040-\u30ff\u4e00-\u9fff]", grp):
            japanese = grp.strip()
            break
    if romaji is None:
        romaji = s
    return romaji, japanese


def main():
    data = json.load(open(MODELS_PATH))
    allm = {}
    for label in data:
        for m in data[label]:
            allm[str(m["id"])] = m

    out = []
    for mid, m in allm.items():
        desc = strip_html(m.get("description") or "")
        if not re.search(r"Anima model family", desc):
            continue
        if not re.search(r"Identity tags", desc) or not re.search(r"Canon outfit", desc):
            continue
        parsed = parse_desc(desc)
        romaji, japanese = parse_name(m.get("name") or "")
        rec = {
            "id": int(mid),
            "name": m.get("name"),
            "character_romaji": romaji,
            "character_japanese": japanese,
            **parsed,
        }
        out.append(rec)

    out.sort(key=lambda r: (r.get("character_romaji") or "").lower())
    with open(OUT_PATH, "w") as f:
        json.dump(out, f, ensure_ascii=False, indent=1)

    print(f"parsed {len(out)} Anima LoRAs -> {OUT_PATH}")
    for r in out:
        print(
            f"  {r['character_romaji'][:20]:20} "
            f"id={r['id']} "
            f"identity={len(r.get('identity', []))} "
            f"outfit={len(r.get('outfit', []))} "
            f"imgs={r.get('images', '?')}"
        )


if __name__ == "__main__":
    main()
