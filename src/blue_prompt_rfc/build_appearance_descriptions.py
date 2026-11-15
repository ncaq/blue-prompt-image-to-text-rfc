"""Resolve the merged LoRA tag corpora into categorized appearance descriptions.

Reads data/appearance_dataset.json (one entry per character; per-costume 200char
tag lists plus the Anima "Identity tags" / "Canon outfit" lists), resolves each
tag with `blue_prompt_rfc.resolution` and writes:

    data/appearance.json              machine-readable, all costume pairs
    data/appearance_descriptions.md   human-readable record

Priority between sources (02-blue-archive-sample.md):
    - 200char normal-costume snake_case tags are primary.
    - Anima identity supplements every costume; Anima outfit (the normal-costume
        outfit) supplements only the normal costume.
    - Exact duplicate tags are collapsed (non-normalization rule keeps a tag once).
"""

from collections import Counter, defaultdict
from collections.abc import Iterable
from dataclasses import dataclass, field
from typing import cast

from blue_prompt_rfc.attributes import AttributeSchema, Target, load_attributes
from blue_prompt_rfc.jsonio import read_json, write_json
from blue_prompt_rfc.models import (
    AppearanceCostume,
    AppearanceRecord,
    DatasetCostume,
    DatasetRecord,
)
from blue_prompt_rfc.paths import Paths
from blue_prompt_rfc.resolution import Look, Meta, Resolver, Trigger


@dataclass
class Summary:
    """Counters accumulated over the whole dataset."""

    kept: int = 0
    dropped: int = 0
    # category-level placements: tag -> occurrences, and where it was placed
    residual_tags: Counter[str] = field(default_factory=Counter[str])
    residual_where: dict[str, str] = field(default_factory=dict[str, str])
    dirt_notes: Counter[str] = field(default_factory=Counter[str])


@dataclass
class CostumeBuilder:
    """Collects the resolved tags of one costume."""

    resolver: Resolver
    summary: Summary
    buckets: defaultdict[Target, list[str]] = field(default_factory=lambda: defaultdict(list))
    triggers: set[str] = field(default_factory=set[str])
    notes: set[str] = field(default_factory=set[str])

    def add(self, raw: str) -> None:
        tag = raw.strip().replace(" ", "_")
        if not tag:
            return
        match self.resolver.resolve(tag):
            case Trigger(tag=trigger):
                self.triggers.add(trigger)
            case Meta(note=note):
                if note:
                    self.summary.dirt_notes[note] += 1
                self.summary.dropped += 1
            case Look(tag=look, target=target, note=note):
                self.summary.kept += 1
                if note:
                    self.summary.dirt_notes[note] += 1
                    self.notes.add(note)
                if look not in self.buckets[target]:
                    self.buckets[target].append(look)
                if target.attribute is None:
                    self.summary.residual_tags[look] += 1
                    self.summary.residual_where[look] = f"{target.segment} / {target.category}"

    def add_all(self, tags: Iterable[str]) -> None:
        for t in tags:
            self.add(t)

    def ordered(self, schema: AttributeSchema, segment: str) -> list[str]:
        targets = sorted((t for t in self.buckets if t.segment == segment), key=schema.rank)
        return list(dict.fromkeys(tag for t in targets for tag in self.buckets[t]))


def build_costume(
    rec: DatasetRecord, costume: DatasetCostume, resolver: Resolver, summary: Summary
) -> AppearanceCostume:
    builder = CostumeBuilder(resolver, summary)
    # 200char tags first (primary), then the Anima supplement.
    builder.add_all(costume["tags"])
    if anima := rec.get("anima"):
        builder.add_all(anima["identity"])
        if costume["costume"] == "normal":
            builder.add_all(anima["outfit"])

    identity = builder.ordered(resolver.schema, "Identity")
    outfit = builder.ordered(resolver.schema, "Outfit")
    return {
        "costume": costume["costume"],
        "trigger": sorted(builder.triggers) or None,
        "identity": identity,
        "outfit": outfit,
        "tags_kept": len(identity) + len(outfit),
        "notes": sorted(builder.notes),
    }


def build(
    dataset: list[DatasetRecord], resolver: Resolver
) -> tuple[list[AppearanceRecord], Summary]:
    summary = Summary()
    out: list[AppearanceRecord] = [
        {
            "base": rec["base_tag"],
            "character": rec["character"],
            "japanese": rec["japanese"],
            "sources": rec["sources"],
            "costumes": [build_costume(rec, c, resolver, summary) for c in rec["costumes"]],
        }
        for rec in dataset
    ]
    return out, summary


def _by_count(counter: Counter[str]) -> list[tuple[str, int]]:
    return sorted(counter.items(), key=lambda kv: (-kv[1], kv[0]))


def render_markdown(out: list[AppearanceRecord], summary: Summary) -> str:
    n_pairs = sum(len(c["costumes"]) for c in out)
    md = [
        "# 外見記述の生成結果",
        "",
        "`00-attributes.md`の分類体系に`data/appearance_dataset.json`のタグを当てはめた結果です。",
        "`blue-prompt-rfc build-appearance-descriptions`で生成しています。",
        "",
        f"- キャラ: {len(out)}",
        f"- 衣装: {n_pairs}",
        f"- 保持したタグ: {summary.kept}",
        f"- 除外したタグ(トリガー以外のメタタグなど): {summary.dropped}",
        "",
        "記述はIdentityセグメント、Outfitセグメントの順に並べます。",
        "",
        "---",
        "",
    ]
    for rec in out:
        japanese = " ".join(str(rec["japanese"]).split())
        md += [f"## {japanese} ({rec['base']})", ""]
        for c in rec["costumes"]:
            md += [f"### {c['costume']}", ""]
            for label, tags in (("Identity", c["identity"]), ("Outfit", c["outfit"])):
                md.append(f"- {label}: `{', '.join(tags)}`" if tags else f"- {label}: 無し")
            if c["notes"]:
                md.append(f"- 注記: {', '.join(f'`{n}`' for n in c['notes'])}")
            md.append("")
    md += [
        "---",
        "",
        "## 未分類のロングテールタグ",
        "",
        "カテゴリには解決できたものの、`00-attributes.md`の値リストに無いタグです。",
        "正規化しないルールに従い、原文のままカテゴリの末尾に置いています。",
        "",
    ]
    residual = _by_count(summary.residual_tags)
    md += [f"- `{t}`: {n}件 ({summary.residual_where[t]})" for t, n in residual] or [
        "該当するタグはありません。"
    ]
    md += ["", "## パース由来の汚れ", ""]
    md += [f"- `{note}`: {n}件" for note, n in _by_count(summary.dirt_notes)]
    return "\n".join(md) + "\n"


def load_wd14_category(paths: Paths) -> dict[str, str]:
    """Map each wd14 tag to the first category listing it."""
    wd14 = cast(dict[str, list[str]], read_json(paths.data_file("wd14_categorized.json")))
    mapping: dict[str, str] = {}
    for cat, tags in wd14.items():
        for t in tags:
            mapping.setdefault(t, cat)
    return mapping


def run(paths: Paths) -> None:
    resolver = Resolver(load_attributes(paths.attributes), load_wd14_category(paths))
    dataset = cast(list[DatasetRecord], read_json(paths.data_file("appearance_dataset.json")))
    out, summary = build(dataset, resolver)

    write_json(paths.data_file("appearance.json"), out)
    paths.data_file("appearance_descriptions.md").write_text(
        render_markdown(out, summary), encoding="utf-8"
    )
    n_pairs = sum(len(c["costumes"]) for c in out)
    print(
        f"chars={len(out)} pairs={n_pairs} kept={summary.kept} "
        f"dropped={summary.dropped} residual={len(summary.residual_tags)}"
    )
