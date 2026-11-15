"""Merge the per-source appearance corpora into one dataset.

Sources (a character may have one or both LoRA sources):
    - Anima LoRA (data/ba_anima_structured.json): curated "Identity tags" /
        "Canon outfit" lists, space-separated tag names.
    - 200char guide (data/ba_200char_prompts.json): per-costume prompt tag
        lists, snake_case names.
    - danbooru char list (data/ba_char_list.json): authoritative display
        name / Japanese name / school / section.

A character is included if it has at least one LoRA source and is present
in the char list (the list is the roster of real students; e.g. the
"Arona doodle" Anima entry is excluded).

Per character (see `blue_prompt_rfc.models.DatasetRecord`):
    {
        "base_tag": "hina",
        "character": "Sorasaki Hina",      # char-list display, else 200char name
        "japanese": "空崎 ヒナ",
        "school": "...", "section": "...",
        "sources": ["anima", "lora200"],
        "costumes": [{"costume": "normal", "tags": [...]}, ...],
        "triggers": {"anima": "hina (blue archive)", "lora200": "hina_(blue_archive)"},
        "anima": {"identity": [...], "outfit": [...], "weight": "..."}
    }

Tag values are kept exactly as the source wrote them (no normalisation),
per 00-attributes.md. Anima's space-separated names stay verbatim.

Output: data/appearance_dataset.json
"""

from typing import cast

from blue_prompt_rfc.jsonio import read_json, write_json
from blue_prompt_rfc.models import (
    AnimaLora,
    CharListEntry,
    DatasetCostume,
    DatasetRecord,
    GuideCharacter,
)
from blue_prompt_rfc.paths import Paths
from blue_prompt_rfc.text import base_tag


def unique_costumes(guide: GuideCharacter) -> list[DatasetCostume]:
    """The guide's costumes, skipping identical repeats from the article's second list."""
    seen: set[tuple[str, ...]] = set()
    out: list[DatasetCostume] = []
    for c in guide["costumes"]:
        key = tuple(c["tags"])
        if key not in seen:
            seen.add(key)
            out.append({"costume": c["costume"], "tags": list(c["tags"])})
    return out


def merge_character(
    base: str, entry: CharListEntry, anima: AnimaLora | None, guide: GuideCharacter | None
) -> DatasetRecord:
    character = (
        entry["display"]
        or (guide["character"] if guide else None)
        or (anima["character_romaji"] if anima else None)
    )
    # The char list (danbooru) is the authoritative full name; the 200char article
    # tail sometimes splits the Japanese name into separate CJK runs
    # (surname / given name), so it is only a fallback.
    japanese = entry["japanese"] or (guide["japanese"] if guide else None)

    rec: DatasetRecord = {
        "base_tag": base,
        "character": character,
        "japanese": japanese,
        "school": entry["school"],
        "section": entry["section"],
        "sources": [s for s, present in (("anima", anima), ("lora200", guide)) if present],
        "costumes": [],
        "triggers": {},
    }
    if anima:
        rec["anima"] = {
            "identity": list(anima.get("identity", [])),
            "outfit": list(anima.get("outfit", [])),
            "weight": anima.get("weight_default"),
        }
        rec["triggers"]["anima"] = anima.get("trigger", "")
    if guide:
        rec["costumes"] = unique_costumes(guide)
        rec["triggers"]["lora200"] = guide["base_tag"] + "_(blue_archive)"
    return rec


def merge(
    anima: list[AnimaLora], guide: list[GuideCharacter], charlist: list[CharListEntry]
) -> list[DatasetRecord]:
    a_by_base = {base_tag(e.get("trigger", "")): e for e in anima}
    g_by_base = {base_tag(c["base_tag"]): c for c in guide if c["costumes"]}
    l_by_base = {base_tag(e["tag"]): e for e in charlist}
    return [
        merge_character(base, l_by_base[base], a_by_base.get(base), g_by_base.get(base))
        for base in sorted(a_by_base.keys() | g_by_base.keys())
        # Characters missing from the roster (e.g. doodle_sensei) are not students.
        if base in l_by_base
    ]


def run(paths: Paths) -> None:
    out = merge(
        cast(list[AnimaLora], read_json(paths.data_file("ba_anima_structured.json"))),
        cast(list[GuideCharacter], read_json(paths.data_file("ba_200char_prompts.json"))),
        cast(list[CharListEntry], read_json(paths.data_file("ba_char_list.json"))),
    )
    out_path = paths.data_file("appearance_dataset.json")
    write_json(out_path, out)

    n_anima = sum(1 for r in out if "anima" in r["sources"])
    n_200 = sum(1 for r in out if "lora200" in r["sources"])
    n_both = sum(1 for r in out if len(r["sources"]) == 2)
    n_normal = sum(1 for r in out for c in r["costumes"] if c["costume"] == "normal")
    print(f"characters: {len(out)} (anima {n_anima}, lora200 {n_200}, both {n_both})")
    print(f"normal costumes: {n_normal}")
    print(f"-> {out_path}")
