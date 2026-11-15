"""Resolve the merged LoRA tag corpora into categorized appearance descriptions.

Reads data/appearance_dataset.json (one entry per character; per-costume 200char
tag lists plus the Anima "Identity tags" / "Canon outfit" lists) and resolves each
tag into the 00-attributes.md classification, emitting:

    data/appearance.json          machine-readable, all costume pairs
    data/appearance_descriptions.md  human-readable record

Resolution order for every tag (see 00-attributes.md), first match wins:
    - trigger tag         -> dropped, recorded on the costume as its trigger
    - meta / non-look     -> dropped (person count, quality, official_alternate, ...)
    - parse dirt          -> clean tag recovered, corruption noted
    - 00-attributes value -> exact (segment, category, attribute)
    - residual table      -> hand-mapped (segment, category, attribute)
    - wd14 category       -> category-level (segment, category) fallback
    - else                -> residual of a guessed segment, noted

Priority between sources (02-blue-archive-sample.md):
    - 200char normal-costume snake_case tags are primary.
    - Anima identity supplements every costume; Anima outfit (the normal-costume
    outfit) supplements only the normal costume.
    - Exact duplicate tags are collapsed (non-normalization rule keeps a tag once).
"""

import collections
import json
from collections.abc import Callable
from dataclasses import dataclass, field
from pathlib import Path
from typing import Any

from attributes import Target, parse_attributes

DATA = Path(__file__).resolve().parent.parent / "data"


# --- wd14 category -> (segment, category) ------------------------------------
# category names must match the ### headings in 00-attributes.md
WD14_SEGMENT: dict[str, tuple[str, str] | None] = {
    "hair_style": ("Identity", "髪"),
    "hair_color": ("Identity", "髪"),
    "hair_detail": ("Identity", "髪"),
    "eye_color": ("Identity", "目"),
    "eye_face_detail": ("Identity", "目"),
    "skin": ("Identity", "体"),
    "body": ("Identity", "体"),
    "accessory_head": ("Identity", "髪"),
    "face_accessory": ("Identity", "顔"),
    "clothing_top": ("Outfit", "上衣"),
    "clothing_bottom": ("Outfit", "下衣"),
    "jewelry": ("Outfit", "小物 (Outfit)"),
    "creature": ("Identity", "種族部位"),
    "clothing_detail": ("Outfit", "上衣"),
    # background / camera / pose / person_count / misc are not appearance
    "background": None,
    "camera": None,
    "pose": None,
    "person_count": None,
    "misc": None,
}

# non-appearance tags that fall into the wd14 misc/pose/background buckets
NON_LOOK = {
    "outdoors",
    "water",
    "white_background",
    "simple_background",
    "feet_out_of_frame",
    "sitting",
    "standing",
}

# --- residual table: real look tags absent from both value lists --------------
# keys use the exact (segment, category, attribute) names of 00-attributes.md
RESIDUAL: dict[str, Target] = {
    # Identity / 種族部位
    "low_wings": ("Identity", "種族部位", "翼"),
    "single_head_wing": ("Identity", "種族部位", "翼"),
    "feathered_wings": ("Identity", "種族部位", "翼"),
    "head_wings": ("Identity", "種族部位", "翼"),
    "brown_horns": ("Identity", "種族部位", "角"),
    "two_tails": ("Identity", "種族部位", "尾"),
    "purple_halo": ("Identity", "種族部位", "光輪"),
    "winged_halo": ("Identity", "種族部位", "光輪"),
    "mechanical_halo": ("Identity", "種族部位", "光輪"),
    "nun": ("Identity", "種族部位", "種族 (メタ)"),
    "miko": ("Identity", "種族部位", "種族 (メタ)"),
    "ninja": ("Identity", "種族部位", "種族 (メタ)"),
    "policewoman": ("Identity", "種族部位", "種族 (メタ)"),
    "raccoon_girl": ("Identity", "種族部位", "種族 (メタ)"),
    "tiger_girl": ("Identity", "種族部位", "種族 (メタ)"),
    "weasel_girl": ("Identity", "種族部位", "種族 (メタ)"),
    "mouse_girl": ("Identity", "種族部位", "種族 (メタ)"),
    "dog_girl": ("Identity", "種族部位", "種族 (メタ)"),
    "rabbit_girl": ("Identity", "種族部位", "種族 (メタ)"),
    "playboy_bunny": ("Identity", "種族部位", "種族 (メタ)"),
    "tiger_ears": ("Identity", "種族部位", "耳"),
    "animal_ear_headwear": ("Identity", "種族部位", "耳"),
    "animal_hood": ("Identity", "種族部位", "耳"),
    "ear_tag": ("Identity", "種族部位", "耳"),
    "skin_fang": ("Identity", "種族部位", "牙 / 爪"),
    # Identity / 体
    "oppai_loli": ("Identity", "体", "胸のサイズ"),
    "breast_curtain": ("Identity", "体", "露出"),
    "sideboob": ("Identity", "体", "露出"),
    "midriff": ("Identity", "体", "露出"),
    "covered_navel": ("Identity", "体", "露出"),
    "stomach": ("Identity", "体", "露出"),
    "ass": ("Identity", "体", "露出"),
    "see-through_cleavage": ("Identity", "体", "谷間"),
    "mole_on_breast": ("Identity", "体", "肌の付加"),
    "bandaged_neck": ("Identity", "体", "肌の付加"),
    "sweat": ("Identity", "体", "肌の付加"),
    # Identity / 顔
    "black-framed_eyewear": ("Identity", "顔", "目元装具"),
    "red-framed_eyewear": ("Identity", "顔", "目元装具"),
    "blue-framed_eyewear": ("Identity", "顔", "目元装具"),
    "ski_goggles": ("Identity", "顔", "目元装具"),
    "eyewear_on_head": ("Identity", "顔", "目元装具"),
    "forehead_jewel": ("Identity", "顔", "顔の刻印"),
    "blush_stickers": ("Identity", "顔", "頬"),
    "fake_mustache": ("Identity", "顔", "化粧"),
    "parted_lips": ("Identity", "顔", "表情"),
    # Identity / 目
    "pink_pupils": ("Identity", "目", "瞳色"),
    # Identity / 髪
    "kanzashi": ("Identity", "髪", "髪飾り"),
    "striped_hairband": ("Identity", "髪", "髪飾り"),
    "black_scrunchie": ("Identity", "髪", "髪飾り"),
    "hairclip": ("Identity", "髪", "髪飾り"),
    "hair_scrunchie": ("Identity", "髪", "髪飾り"),
    "white_flower": ("Identity", "髪", "髪飾り"),
    "blue_flower": ("Identity", "髪", "髪飾り"),
    "pink_flower": ("Identity", "髪", "髪飾り"),
    "purple_flower": ("Identity", "髪", "髪飾り"),
    "purple_hairband": ("Identity", "髪", "髪飾り"),
    "white_hairband": ("Identity", "髪", "髪飾り"),
    "leaf": ("Identity", "髪", "髪飾り"),
    "headphones": ("Identity", "髪", "髪飾り"),
    "headphones_around_neck": ("Identity", "髪", "髪飾り"),
    "star_hat_ornament": ("Identity", "髪", "髪飾り"),
    "maid_headdress": ("Identity", "髪", "帽子・頭飾り"),
    "black_hat": ("Identity", "髪", "帽子・頭飾り"),
    "white_hat": ("Identity", "髪", "帽子・頭飾り"),
    "cabbie_hat": ("Identity", "髪", "帽子・頭飾り"),
    "shako_cap": ("Identity", "髪", "帽子・頭飾り"),
    "police_hat": ("Identity", "髪", "帽子・頭飾り"),
    "hard_hat": ("Identity", "髪", "帽子・頭飾り"),
    "bucket_hat": ("Identity", "髪", "帽子・頭飾り"),
    "hat_on_back": ("Identity", "髪", "帽子・頭飾り"),
    "beanie": ("Identity", "髪", "帽子・頭飾り"),
    "beret": ("Identity", "髪", "帽子・頭飾り"),
    "helmet": ("Identity", "髪", "帽子・頭飾り"),
    "headgear": ("Identity", "髪", "帽子・頭飾り"),
    "long_hair_between_eyes": ("Identity", "髪", "目にかかる髪"),
    "hair_intakes": ("Identity", "髪", "髪柄"),
    "sidelocks": ("Identity", "髪", "髪柄"),
    "braid": ("Identity", "髪", "編み"),
    "two_side_up": ("Identity", "髪", "束ね"),
    # Outfit / 上衣
    "frilled_bikini": ("Outfit", "上衣", "上衣"),
    "white_one-piece_swimsuit": ("Outfit", "上衣", "上衣"),
    "black_one-piece_swimsuit": ("Outfit", "上衣", "上衣"),
    "blue_one-piece_swimsuit": ("Outfit", "上衣", "上衣"),
    "frilled_one-piece_swimsuit": ("Outfit", "上衣", "上衣"),
    "casual_one-piece_swimsuit": ("Outfit", "上衣", "上衣"),
    "off-shoulder_one-piece_swimsuit": ("Outfit", "上衣", "上衣"),
    "competition_swimsuit": ("Outfit", "上衣", "上衣"),
    "multicolored_swimsuit": ("Outfit", "上衣", "上衣"),
    "white_sports_bra": ("Outfit", "上衣", "上衣"),
    "rash_guard": ("Outfit", "上衣", "上衣"),
    "zipper_biki": ("Outfit", "上衣", "上衣"),
    "off-shoulder_bikini": ("Outfit", "上衣", "上衣"),
    "red_bikini": ("Outfit", "上衣", "上衣"),
    "blue_bikini": ("Outfit", "上衣", "上衣"),
    "yellow_bikini": ("Outfit", "上衣", "上衣"),
    "print_bikini": ("Outfit", "上衣", "上衣"),
    "striped_bikini": ("Outfit", "上衣", "上衣"),
    "string_bikini": ("Outfit", "上衣", "上衣"),
    "old_school_swimsuit": ("Outfit", "上衣", "上衣"),
    "red_bra": ("Outfit", "上衣", "上衣"),
    "multi-strapped_bikini_bottom": ("Outfit", "下衣", "下衣"),
    "side-tie_bikini_bottom": ("Outfit", "下衣", "下衣"),
    "bikini_bottom_only": ("Outfit", "下衣", "下衣"),
    "frilled_apron": ("Outfit", "上衣", "上衣"),
    "blue_apron": ("Outfit", "上衣", "上衣"),
    "striped_clothes": ("Outfit", "上衣", "生地柄"),
    "vertical-striped_clothes": ("Outfit", "上衣", "生地柄"),
    "vertical-striped_coat": ("Outfit", "上衣", "生地柄"),
    "vertical-striped_dress": ("Outfit", "上衣", "生地柄"),
    "two-tone_shirt": ("Outfit", "上衣", "生地柄"),
    "frills": ("Outfit", "上衣", "生地柄"),
    "fur_trim": ("Outfit", "上衣", "生地柄"),
    "star_(symbol)": ("Outfit", "上衣", "生地柄"),
    "polka_dot_pajamas": ("Outfit", "上衣", "生地柄"),
    "paw_print": ("Outfit", "上衣", "生地柄"),
    "dragon_print": ("Outfit", "上衣", "生地柄"),
    "coat_on_shoulders": ("Outfit", "上衣", "上衣"),
    "shirt_tucked_in": ("Outfit", "上衣", "上衣"),
    "double-breasted": ("Outfit", "上衣", "上衣"),
    "sideless_outfit": ("Outfit", "上衣", "上衣"),
    "fur-trimmed_kimono": ("Outfit", "上衣", "上衣"),
    "fur-trimmed_coat": ("Outfit", "上衣", "上衣"),
    "frilled_kimono": ("Outfit", "上衣", "上衣"),
    "sideless_kimono": ("Outfit", "上衣", "上衣"),
    "grey_serafuku": ("Outfit", "上衣", "上衣"),
    "lab_coat": ("Outfit", "上衣", "上衣"),
    "sukajan": ("Outfit", "上衣", "上衣"),
    "bath_yukata": ("Outfit", "上衣", "上衣"),
    "yukata": ("Outfit", "上衣", "上衣"),
    "habit": ("Outfit", "上衣", "上衣"),
    "dress": ("Outfit", "上衣", "上衣"),
    "shirt": ("Outfit", "上衣", "上衣"),
    "jacket": ("Outfit", "上衣", "上衣"),
    "coat": ("Outfit", "上衣", "上衣"),
    "blazer": ("Outfit", "上衣", "上衣"),
    "gym_shirt": ("Outfit", "上衣", "上衣"),
    "crop_top": ("Outfit", "上衣", "上衣"),
    "black_vest": ("Outfit", "上衣", "上衣"),
    "blue_vest": ("Outfit", "上衣", "上衣"),
    "pink_jacket": ("Outfit", "上衣", "上衣"),
    "grey_jacket": ("Outfit", "上衣", "上衣"),
    "blue_hoodie": ("Outfit", "上衣", "上衣"),
    "red_sweater": ("Outfit", "上衣", "上衣"),
    "white_cardigan": ("Outfit", "上衣", "上衣"),
    "grey_cardigan": ("Outfit", "上衣", "上衣"),
    "purple_cardigan": ("Outfit", "上衣", "上衣"),
    "white_leotard": ("Outfit", "上衣", "上衣"),
    "blue_leotard": ("Outfit", "上衣", "上衣"),
    "strapless_leotard": ("Outfit", "上衣", "上衣"),
    "highleg_leotard": ("Outfit", "上衣", "上衣"),
    "latex_leotard": ("Outfit", "上衣", "上衣"),
    "backless_dress": ("Outfit", "上衣", "上衣"),
    "hooded_coat": ("Outfit", "上衣", "上衣"),
    "white_kimono": ("Outfit", "上衣", "上衣"),
    "pink_kimono": ("Outfit", "上衣", "上衣"),
    "purple_kimono": ("Outfit", "上衣", "上衣"),
    "obi": ("Outfit", "上衣", "上衣"),
    "school_uniform": ("Outfit", "上衣", "上衣"),
    "military_uniform": ("Outfit", "上衣", "上衣"),
    "chinese_clothes": ("Outfit", "上衣", "上衣"),
    "cycling_uniform": ("Outfit", "上衣", "上衣"),
    "tour_guide": ("Outfit", "上衣", "上衣"),
    "button_gap": ("Outfit", "上衣", "上衣"),
    "center_opening": ("Outfit", "上衣", "上衣"),
    "cleavage_cutout": ("Outfit", "上衣", "上衣"),
    "revealing_clothes": ("Outfit", "上衣", "上衣"),
    "valentine": ("Outfit", "上衣", "上衣"),
    "pink_pajamas": ("Outfit", "上衣", "上衣"),
    "puffy_short_sleeves": ("Outfit", "上衣", "袖"),
    "white_sleeves": ("Outfit", "上衣", "袖"),
    "detached_collar": ("Outfit", "上衣", "襟"),
    "criss-cross_halter": ("Outfit", "上衣", "襟"),
    # Outfit / 下衣
    "yoga_pants": ("Outfit", "下衣", "下衣"),
    "high-waist_pants": ("Outfit", "下衣", "下衣"),
    "red_hakama": ("Outfit", "下衣", "下衣"),
    "denim_shorts": ("Outfit", "下衣", "下衣"),
    "miniskirt": ("Outfit", "下衣", "下衣"),
    "skirt": ("Outfit", "下衣", "下衣"),
    "pants": ("Outfit", "下衣", "下衣"),
    "shorts": ("Outfit", "下衣", "下衣"),
    # Outfit / レッグウェア / 靴
    "pantyhose": ("Outfit", "レッグウェア / 靴", "レッグウェア"),
    "brown_pantyhose": ("Outfit", "レッグウェア / 靴", "レッグウェア"),
    "red_pantyhose": ("Outfit", "レッグウェア / 靴", "レッグウェア"),
    "knee_up": ("Outfit", "レッグウェア / 靴", "レッグウェア"),
    "boots": ("Outfit", "レッグウェア / 靴", "靴"),
    # Outfit / 小物 (Outfit)
    "necktie": ("Outfit", "小物 (Outfit)", "首"),
    "necklace": ("Outfit", "小物 (Outfit)", "首"),
    "choker": ("Outfit", "小物 (Outfit)", "首"),
    "green_choker": ("Outfit", "小物 (Outfit)", "首"),
    "black_neckerchief": ("Outfit", "小物 (Outfit)", "首"),
    "blue_neckerchief": ("Outfit", "小物 (Outfit)", "首"),
    "pink_neckerchief": ("Outfit", "小物 (Outfit)", "首"),
    "yellow_neckerchief": ("Outfit", "小物 (Outfit)", "首"),
    "bead_necklace": ("Outfit", "小物 (Outfit)", "首"),
    "black_bowtie": ("Outfit", "小物 (Outfit)", "首"),
    "red_bowtie": ("Outfit", "小物 (Outfit)", "首"),
    "pink_bowtie": ("Outfit", "小物 (Outfit)", "首"),
    "necktie_between_breasts": ("Outfit", "小物 (Outfit)", "首"),
    "rope_belt": ("Outfit", "小物 (Outfit)", "胸 / 腰"),
    "lanyard": ("Outfit", "小物 (Outfit)", "胸 / 腰"),
    "id_card": ("Outfit", "小物 (Outfit)", "胸 / 腰"),
    "white_bow": ("Outfit", "小物 (Outfit)", "胸 / 腰"),
    "red_bow": ("Outfit", "小物 (Outfit)", "胸 / 腰"),
    "black_bow": ("Outfit", "小物 (Outfit)", "胸 / 腰"),
    "green_bow": ("Outfit", "小物 (Outfit)", "胸 / 腰"),
    "ribbon": ("Outfit", "小物 (Outfit)", "胸 / 腰"),
    "pink_ribbon": ("Outfit", "小物 (Outfit)", "胸 / 腰"),
    "red_ribbon": ("Outfit", "小物 (Outfit)", "胸 / 腰"),
    "white_ribbon": ("Outfit", "小物 (Outfit)", "胸 / 腰"),
    "tassel": ("Outfit", "小物 (Outfit)", "胸 / 腰"),
    "gloves": ("Outfit", "小物 (Outfit)", "腕 / 手"),
    "red_gloves": ("Outfit", "小物 (Outfit)", "腕 / 手"),
    "purple_gloves": ("Outfit", "小物 (Outfit)", "腕 / 手"),
    "green_gloves": ("Outfit", "小物 (Outfit)", "腕 / 手"),
    # neckwear / bows (long-tail colours not in value lists)
    "white_scarf": ("Outfit", "小物 (Outfit)", "首"),
    "black_scarf": ("Outfit", "小物 (Outfit)", "首"),
    "purple_scarf": ("Outfit", "小物 (Outfit)", "首"),
    "green_neckerchief": ("Outfit", "小物 (Outfit)", "首"),
    "blue_sailor_collar": ("Outfit", "上衣", "襟"),
    "blue_serafuku": ("Outfit", "上衣", "上衣"),
    "black_ribbon": ("Outfit", "小物 (Outfit)", "胸 / 腰"),
    "blue_ribbon": ("Outfit", "小物 (Outfit)", "胸 / 腰"),
    "blue_hairband": ("Identity", "髪", "髪飾り"),
    "brown_cardigan": ("Outfit", "上衣", "上衣"),
    "yellow_cardigan": ("Outfit", "上衣", "上衣"),
    "pendant": ("Outfit", "小物 (Outfit)", "首"),
    "thighs": ("Identity", "体", "露出"),
    "fox_mask": ("Identity", "顔", "目元装具"),
    "black_nails": ("Outfit", "小物 (Outfit)", "腕 / 手"),
    "nail_polish": ("Outfit", "小物 (Outfit)", "腕 / 手"),
    "armband": ("Outfit", "小物 (Outfit)", "腕 / 手"),
    "red_armband": ("Outfit", "小物 (Outfit)", "腕 / 手"),
    "wrist_scrunchie": ("Outfit", "小物 (Outfit)", "腕 / 手"),
    "bridal_gauntlets": ("Outfit", "小物 (Outfit)", "腕 / 手"),
    "handcuffs": ("Outfit", "小物 (Outfit)", "腕 / 手"),
    "thigh_strap": ("Outfit", "小物 (Outfit)", "腕 / 手"),
    "dangle_earrings": ("Outfit", "小物 (Outfit)", "耳 (イヤリング等)"),
    "cross_earrings": ("Outfit", "小物 (Outfit)", "耳 (イヤリング等)"),
    "earclip": ("Outfit", "小物 (Outfit)", "耳 (イヤリング等)"),
    "randoseru": ("Outfit", "小物 (Outfit)", "持物"),
    "holding_megaphone": ("Outfit", "小物 (Outfit)", "持物"),
    "holding_food": ("Outfit", "小物 (Outfit)", "持物"),
    "holding_book": ("Outfit", "小物 (Outfit)", "持物"),
    "holding_pom_poms": ("Outfit", "小物 (Outfit)", "持物"),
    "holding_stylus": ("Outfit", "小物 (Outfit)", "持物"),
    "holding_hose": ("Outfit", "小物 (Outfit)", "持物"),
    "doughnut": ("Outfit", "小物 (Outfit)", "持物"),
    "popsicle": ("Outfit", "小物 (Outfit)", "持物"),
    "potato_chips": ("Outfit", "小物 (Outfit)", "持物"),
    "bag_of_chips": ("Outfit", "小物 (Outfit)", "持物"),
}

# --- parse corruption: map the dirty token to (clean tag or None, note) -------
DIRT: dict[str, tuple[str | None, str]] = {
    "+_+": (None, "+_+ (closed-eye emoticon substitute)"),
    "j": (None, "j (1-char fragment, dropped)"),
    "hao": (None, "hao (1-char fragment, dropped)"),
    "hab": ("habit", "hab -> habit (truncated)"),
    "s_large_breasts": ("large_breasts", "s_large_breasts -> large_breasts (leading char dropped)"),
    "l_feathered_wings": (
        "feathered_wings",
        "l_feathered_wings -> feathered_wings (leading char dropped)",
    ),
    "coat_on_shouldersd": (
        "coat_on_shoulders",
        "coat_on_shouldersd -> coat_on_shoulders (stray d)",
    ),
    "absurdresrown_pantyhose": (
        "brown_pantyhose",
        "absurdresrown_pantyhose -> absurdres + brown_pantyhose (run-on)",
    ),
    "bare_ar": ("bare_arms", "bare_ar -> bare_arms (truncated)"),
    "side-tie_bikini_bottomni": (
        "side-tie_bikini_bottom",
        "side-tie_bikini_bottomni -> side-tie_bikini_bottom (stray ni)",
    ),
}


META = frozenset(
    {
        "1girl",
        "2girls",
        "solo",
        "highres",
        "absurdres",
        "irl",
        "low_quality",
        "worst_quality",
        "negative_prompt:_nsfw",
        "official_alternate_costume",
        "official_alternate_hairstyle",
        "alternate_costume",  # a marker, not a look
        "no_eyewear",  # a negation, not a look
        "onsen",  # a setting, not a look
        "between_legs",  # a pose, not a look
        "on_side",  # ambiguous single occurrence, dropped
    }
    | NON_LOOK
)

# Keywords that make an uncurated tag look like an Identity tag.
IDENTITY_KEYWORDS = (
    "hair",
    "eye",
    "ear",
    "halo",
    "horn",
    "wing",
    "tail",
    "skin",
    "breast",
    "chest",
    "cleavage",
    "body",
    "mole",
    "scar",
    "fang",
    "mark",
    "glasses",
    "goggle",
    "mask",
    "eyewear",
    "blush",
    "hairclip",
    "headband",
)


@dataclass(frozen=True)
class Resolution:
    """How a single source tag is handled."""

    kind: str  # "trigger", "meta" or "ok"
    target: Target | None = None
    note: str | None = None
    emit: str | None = None  # the tag recorded in the output


@dataclass
class Summary:
    """Counters accumulated over the whole dataset."""

    kept: int = 0
    dropped: int = 0
    residual_tags: collections.Counter[str] = field(default_factory=collections.Counter)
    residual_where: dict[str, str] = field(default_factory=dict[str, str])
    dirt_notes: collections.Counter[str] = field(default_factory=collections.Counter)


class Resolver:
    def __init__(self, value_map: dict[str, Target], wd14_map: dict[str, str]) -> None:
        self.value_map = value_map
        self.wd14_map = wd14_map

    def resolve(self, tag: str) -> Resolution:
        if "_(blue_archive)" in tag:
            return Resolution("trigger", emit=tag)
        if tag.lower() in META:
            return Resolution("meta")
        if tag in DIRT:
            clean, note = DIRT[tag]
            if clean is None:
                return Resolution("meta", note=note)
            return Resolution("ok", self.place(clean), note, clean)
        if tag in self.value_map:
            return Resolution("ok", self.value_map[tag], emit=tag)
        if tag in RESIDUAL:
            return Resolution("ok", RESIDUAL[tag], emit=tag)
        if tag in self.wd14_map:
            seg_cat = WD14_SEGMENT.get(self.wd14_map[tag])
            if seg_cat is None:
                return Resolution("meta")
            return Resolution("ok", (*seg_cat, None), emit=tag)  # category-level
        return Resolution("ok", guess_segment(tag), emit=tag)

    def place(self, clean: str) -> Target:
        if clean in self.value_map:
            return self.value_map[clean]
        if clean in RESIDUAL:
            return RESIDUAL[clean]
        if clean in self.wd14_map:
            seg_cat = WD14_SEGMENT.get(self.wd14_map[clean])
            if seg_cat is not None:
                return (*seg_cat, None)
        return guess_segment(clean)


def guess_segment(tag: str) -> Target:
    """Heuristic segment/category for a look tag we have not curated."""
    if any(k in tag for k in IDENTITY_KEYWORDS):
        return ("Identity", "髪", None) if "hair" in tag else ("Identity", "体", None)
    return ("Outfit", "上衣", None)


def make_rank(order: list[Target]) -> Callable[[Target], tuple[int, int]]:
    """Canonical ordering: attributes in document order, then category residuals."""
    attr_rank = {key: i for i, key in enumerate(order)}

    def first_cat_rank(seg: str, cat: str) -> int:
        for i, k in enumerate(order):
            if k[0] == seg and k[1] == cat:
                return i
        return len(order)

    def rank(target: Target) -> tuple[int, int]:
        seg, cat, attr = target
        if attr is not None:
            if target in attr_rank:
                return 0, attr_rank[target]
            # a residual attribute inside a known category
            return 1, first_cat_rank(seg, cat)
        # category-level (wd14 fallback or unclassified): after all attributes
        return 2, first_cat_rank(seg, cat)

    return rank


def build_costume(
    rec: dict[str, Any],
    costume: dict[str, Any],
    resolver: Resolver,
    rank: Callable[[Target], tuple[int, int]],
    summary: Summary,
) -> dict[str, Any]:
    bucket: dict[Target, list[str]] = collections.defaultdict(list)
    triggers: list[str] = []
    notes: list[str] = []

    def add(tag_raw: str) -> None:
        tag = tag_raw.strip().replace(" ", "_")
        if not tag:
            return
        r = resolver.resolve(tag)
        if r.kind == "trigger":
            if r.emit is not None:
                triggers.append(r.emit)
            return
        if r.kind == "meta":
            if r.note:
                summary.dirt_notes[r.note] += 1
            summary.dropped += 1
            return
        assert r.target is not None
        assert r.emit is not None
        summary.kept += 1
        if r.note:
            summary.dirt_notes[r.note] += 1
            notes.append(r.note)
        if r.emit not in bucket[r.target]:
            bucket[r.target].append(r.emit)
        seg, cat, attr = r.target
        if attr is None:
            summary.residual_tags[r.emit] += 1
            summary.residual_where[r.emit] = f"{seg} / {cat}"

    # 200char tags first (primary), then Anima supplement.
    # Anima identity is character-specific, so it supplements every costume.
    # Anima outfit is the normal-costume outfit, so it only supplements normal.
    for t in costume["tags"]:
        add(t)
    anima = rec.get("anima")
    if anima:
        for t in anima["identity"]:
            add(t)
        if costume["costume"] == "normal":
            for t in anima["outfit"]:
                add(t)

    def ordered(seg: str) -> list[str]:
        keys = sorted((k for k in bucket if k[0] == seg), key=rank)
        return list(dict.fromkeys(t for k in keys for t in bucket[k]))

    identity = ordered("Identity")
    outfit = ordered("Outfit")
    return {
        "costume": costume["costume"],
        "trigger": sorted(set(triggers)) or None,
        "identity": identity,
        "outfit": outfit,
        "tags_kept": len(identity) + len(outfit),
        "notes": sorted(set(notes)),
    }


def render_markdown(out: list[dict[str, Any]], summary: Summary) -> str:
    n_pairs = sum(len(c["costumes"]) for c in out)
    md = [
        "# 外見記述の生成結果",
        "",
        "`00-attributes.md`の分類体系に`data/appearance_dataset.json`のタグを当てはめた結果です。",
        "`scripts/build_appearance_descriptions.py`で生成しています。",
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
            for label, key in (("Identity", "identity"), ("Outfit", "outfit")):
                tags = c[key]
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
    residual = sorted(summary.residual_tags.items(), key=lambda kv: (-kv[1], kv[0]))
    if residual:
        for tag, n in residual:
            md.append(f"- `{tag}`: {n}件 ({summary.residual_where.get(tag, '?')})")
    else:
        md.append("該当するタグはありません。")
    md += ["", "## パース由来の汚れ", ""]
    for note, n in sorted(summary.dirt_notes.items(), key=lambda kv: (-kv[1], kv[0])):
        md.append(f"- `{note}`: {n}件")
    return "\n".join(md) + "\n"


def main() -> None:
    value_map, order = parse_attributes()
    wd14: dict[str, list[str]] = json.loads(
        (DATA / "wd14_categorized.json").read_text(encoding="utf-8")
    )
    wd14_map: dict[str, str] = {}
    for cat, tags in wd14.items():
        for t in tags:
            wd14_map.setdefault(t, cat)
    data = json.loads((DATA / "appearance_dataset.json").read_text(encoding="utf-8"))

    resolver = Resolver(value_map, wd14_map)
    rank = make_rank(order)
    summary = Summary()
    out = [
        {
            "base": rec["base_tag"],
            "character": rec["character"],
            "japanese": rec["japanese"],
            "sources": rec["sources"],
            "costumes": [
                build_costume(rec, costume, resolver, rank, summary) for costume in rec["costumes"]
            ],
        }
        for rec in data
    ]

    with (DATA / "appearance.json").open("w", encoding="utf-8") as f:
        json.dump(out, f, ensure_ascii=False, indent=2)
        f.write("\n")
    (DATA / "appearance_descriptions.md").write_text(
        render_markdown(out, summary), encoding="utf-8"
    )

    n_pairs = sum(len(c["costumes"]) for c in out)
    print(
        f"chars={len(out)} pairs={n_pairs} kept={summary.kept} "
        f"dropped={summary.dropped} residual={len(summary.residual_tags)}"
    )


if __name__ == "__main__":
    main()
