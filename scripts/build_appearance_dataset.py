"""Merge the per-source appearance corpora into one dataset.

Sources (a character may have one or both):
    - Anima LoRA (data/ba_anima_structured.json): curated "Identity tags" /
    "Canon outfit" lists, space-separated tag names.
    - 200char guide (data/ba_200char_prompts.json): per-costume prompt tag
    lists, snake_case names.
    - danbooru char list (data/ba_char_list.json): authoritative display
    name / Japanese name / school / section.

A character is included if it has at least one LoRA source and is present
in the char list (the list is the roster of real students; e.g. the
"Arona doodle" Anima entry is excluded).

Per character:
    {
    "base_tag": "hina",
    "character": "Sorasaki Hina",      # char-list display, else 200char name
    "japanese": "空崎 ヒナ",
    "school": "...", "section": "...",
    "sources": ["anima", "lora200"],
    "anima": {"identity": [...], "outfit": [...], "trigger": "..."},
    "costumes": [{"costume": "normal", "tags": [...]}, ...],
    "triggers": {"lora200": "hina_(blue_archive)", "anima": "hina (blue archive)"}
    }

Tag values are kept exactly as the source wrote them (no normalisation),
per 00-attributes.md. Anima's space-separated names stay verbatim.

Output: data/appearance_dataset.json
"""

import json
import re
from pathlib import Path
from typing import Any

DATA = Path(__file__).resolve().parent.parent / "data"


def load_json(name: str) -> Any:
    return json.loads((DATA / name).read_text(encoding="utf-8"))


def norm_base(tag: object) -> str:
    t = str(tag).lower().strip()
    m = re.match(r"^(.*?)\s*[\(（](?:blue[_ ]archive)[\)）]$", t)  # noqa: RUF001
    return (m.group(1) if m else t).replace(" ", "_")


def main() -> None:
    anima = load_json("ba_anima_structured.json")
    p200 = load_json("ba_200char_prompts.json")
    charlist = load_json("ba_char_list.json")

    a_by_base = {norm_base(e["trigger"]): e for e in anima}
    p_by_base = {norm_base(c["base_tag"]): c for c in p200 if c.get("costumes")}
    l_by_base = {norm_base(e["tag"]): e for e in charlist}

    bases = sorted(set(a_by_base) | set(p_by_base))

    out = []
    for base in bases:
        if base not in l_by_base:
            continue  # not a roster student (e.g. doodle_sensei)
        li = l_by_base[base]
        a = a_by_base.get(base)
        p = p_by_base.get(base)

        sources = []
        if a:
            sources.append("anima")
        if p:
            sources.append("lora200")

        character = (
            li.get("display")
            or (p["character"] if p else None)
            or (a["character_romaji"] if a else None)
        )
        # The char list (danbooru) is the authoritative full name; the
        # 200char article tail sometimes splits the Japanese name into
        # separate CJK runs (surname / given name) so it is a fallback.
        japanese = li.get("japanese") or (p["japanese"] if p else None)

        rec = {
            "base_tag": base,
            "character": character,
            "japanese": japanese,
            "school": li.get("school"),
            "section": li.get("section"),
            "sources": sources,
            "costumes": [],
            "triggers": {},
        }

        if a:
            rec["anima"] = {
                "identity": list(a["identity"]),
                "outfit": list(a["outfit"]),
                "weight": a.get("weight_default"),
            }
            rec["triggers"]["anima"] = a["trigger"]

        if p:
            seen = set()
            for c in p["costumes"]:
                key = tuple(c["tags"])
                if key in seen:
                    continue  # identical mention in the article's second list
                seen.add(key)
                rec["costumes"].append({"costume": c["costume"], "tags": list(c["tags"])})
            rec["triggers"]["lora200"] = p["base_tag"] + "_(blue_archive)"

        out.append(rec)

    out_path = DATA / "appearance_dataset.json"
    with out_path.open("w", encoding="utf-8") as f:
        json.dump(out, f, ensure_ascii=False, indent=2)
        f.write("\n")

    n_anima = sum(1 for r in out if "anima" in r["sources"])
    n_200 = sum(1 for r in out if "lora200" in r["sources"])
    n_both = sum(1 for r in out if len(r["sources"]) == 2)
    n_normal = sum(1 for r in out for c in r["costumes"] if c["costume"] == "normal")
    print(f"characters: {len(out)} (anima {n_anima}, lora200 {n_200}, both {n_both})")
    print(f"normal costumes: {n_normal}")
    print(f"-> {out_path}")


if __name__ == "__main__":
    main()
