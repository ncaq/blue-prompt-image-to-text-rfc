"""Parse Anima-family Blue Archive character LoRA descriptions into JSON.

Source: data/civitai_models.json (Civitai /api/v1 models, all queries).
Target: the Anima family character LoRAs whose descriptions use the standard
"Identity tags / Canon outfit" two-segment format.

Output: data/ba_anima_structured.json (see `blue_prompt_rfc.models.AnimaLora`)
"""

import re
from typing import cast

from blue_prompt_rfc.jsonio import read_json, write_json
from blue_prompt_rfc.models import AnimaLora, CivitaiModel, CivitaiModels
from blue_prompt_rfc.paths import Paths
from blue_prompt_rfc.text import CJK_CLASS, squash_spaces, strip_html

IDENTITY_RE = re.compile(r"Identity tags[^:]*:\s*(.+?)(?:\s+Canon outfit|\s*Recommended|$)", re.S)
OUTFIT_RE = re.compile(r"Canon outfit[^:]*:\s*(.+?)(?:\s*Recommended|$)", re.S)
TRIGGER_RE = re.compile(r"Trigger:\s*(.+?)(?:Identity|Canon|$)")
WEIGHT_RE = re.compile(r"Recommended weight:\s*([\d.]+(?:\s*to\s*[\d.]+)?)")
WEIGHT_DEFAULT_RE = re.compile(r"Recommended weight:[^(]*\(\s*([\d.]+)\s+default")
IMAGES_RE = re.compile(r"Trained on (\d+) curated solo images")
EPOCHS_STEPS_RE = re.compile(r"(\d+) epochs,\s*(\d+) steps")
# The version ends with a digit so that a sentence-ending period is not captured.
TRAINED_ON_RE = re.compile(r"Trained on (anima-base[^.()]*\.[\d.]*\d)")
CJK_RE = re.compile(CJK_CLASS)
BRACKET_RE = re.compile(r"[（(]([^)）]+)[)）]")  # noqa: RUF001
ROMAJI_RE = re.compile(r"^[^(（]+")  # noqa: RUF001


def split_tags(s: str) -> list[str]:
    return [t.strip() for t in re.split(r",|、", s) if t.strip()]


def is_structured(desc: str) -> bool:
    return all(k in desc for k in ("Anima model family", "Identity tags", "Canon outfit"))


def parse_desc(desc: str, rec: AnimaLora) -> None:
    """Fill the fields found in the HTML-stripped description into `rec`."""
    if m := IDENTITY_RE.search(desc):
        rec["identity"] = split_tags(m.group(1).rstrip(". "))
    if m := OUTFIT_RE.search(desc):
        rec["outfit"] = split_tags(m.group(1).rstrip(". "))
    if m := TRIGGER_RE.search(desc):
        rec["trigger"] = m.group(1).strip().rstrip(".")
    if m := WEIGHT_RE.search(desc):
        rec["weight"] = m.group(1).strip()
    if m := WEIGHT_DEFAULT_RE.search(desc):
        rec["weight_default"] = m.group(1).strip()
    if m := IMAGES_RE.search(desc):
        rec["images"] = int(m.group(1))
    if m := EPOCHS_STEPS_RE.search(desc):
        rec["epochs"] = int(m.group(1))
        rec["steps"] = int(m.group(2))
    if m := TRAINED_ON_RE.search(desc):
        rec["trained_on"] = m.group(1).strip()


def parse_name(name: str) -> tuple[str, str | None]:
    """Extract (romaji, japanese) from a Civitai model name.

    Formats:
        'Aris (Blue Archive) (天童アリス)'          -> ('Aris', '天童アリス')
        'Sorasaki Hina (空崎ヒナ) - Blue Archive (ブルアカ)' -> ('Sorasaki Hina', '空崎ヒナ')
    """
    # Drop the trailing ' - Blue Archive (ブルアカ)' suffix if present.
    s = re.sub(r"\s*-\s*Blue Archive.*$", "", name, flags=re.IGNORECASE).strip()
    m = ROMAJI_RE.match(s)
    romaji = m.group(0).strip() if m else s
    # The Japanese name is the first bracket that contains CJK characters.
    japanese = next((g.strip() for g in BRACKET_RE.findall(name) if CJK_RE.search(g)), None)
    return romaji, japanese


def parse_model(m: CivitaiModel) -> AnimaLora | None:
    desc = squash_spaces(strip_html(m["description"]))
    if not is_structured(desc):
        return None
    romaji, japanese = parse_name(m["name"])
    rec: AnimaLora = {
        "id": m["id"],
        "name": m["name"],
        "character_romaji": romaji,
        "character_japanese": japanese,
    }
    parse_desc(desc, rec)
    return rec


def run(paths: Paths) -> None:
    data = cast(CivitaiModels, read_json(paths.data_file("civitai_models.json")))
    # The same model may appear in several queries; the last copy wins.
    models: dict[int, CivitaiModel] = {}
    for items in data.values():
        for m in items:
            models[m["id"]] = m

    out = [rec for m in models.values() if (rec := parse_model(m)) is not None]
    out.sort(key=lambda r: r["character_romaji"].lower())
    out_path = paths.data_file("ba_anima_structured.json")
    write_json(out_path, out)

    print(f"parsed {len(out)} Anima LoRAs -> {out_path}")
    for r in out:
        print(
            f"  {r['character_romaji'][:20]:20} id={r['id']} "
            f"identity={len(r.get('identity', []))} outfit={len(r.get('outfit', []))} "
            f"imgs={r.get('images', '?')}"
        )
