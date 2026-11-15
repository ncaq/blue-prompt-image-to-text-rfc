"""Resolve a single source tag into the 00-attributes.md classification.

Resolution order for every tag, first match wins:
    - trigger tag         -> dropped, recorded on the costume as its trigger
    - meta / non-look     -> dropped (person count, quality, official_alternate, ...)
    - parse dirt          -> clean tag recovered, corruption noted
    - 00-attributes value -> exact (segment, category, attribute)
    - residual table      -> hand-mapped (segment, category, attribute)
    - wd14 category       -> category-level (segment, category) fallback
    - else                -> category-level placement of a guessed segment
"""

from dataclasses import dataclass

from blue_prompt_rfc.attributes import AttributeSchema, Target

# wd14 category -> (segment, category); None means the category is not appearance.
# Category names must match the ### headings in 00-attributes.md.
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
    "background": None,
    "camera": None,
    "pose": None,
    "person_count": None,
    "misc": None,
}

# Tags that are not part of the look: person count, quality, markers, settings, poses.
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
        # non-appearance tags that fall into the wd14 misc/pose/background buckets
        "outdoors",
        "water",
        "white_background",
        "simple_background",
        "feet_out_of_frame",
        "sitting",
        "standing",
    }
)


@dataclass(frozen=True)
class Dirt:
    """A token corrupted while parsing the source article.

    `clean` is the recovered tag, or None when the token is dropped.
    `shown` overrides how the recovery is described in the note.
    """

    clean: str | None
    reason: str
    shown: str | None = None

    def note(self, dirty: str) -> str:
        if self.clean is None:
            return f"{dirty} ({self.reason})"
        return f"{dirty} -> {self.shown or self.clean} ({self.reason})"


DIRT: dict[str, Dirt] = {
    "+_+": Dirt(None, "closed-eye emoticon substitute"),
    "j": Dirt(None, "1-char fragment, dropped"),
    "hao": Dirt(None, "fragment, dropped"),
    "hab": Dirt("habit", "truncated"),
    "s_large_breasts": Dirt("large_breasts", "leading char dropped"),
    "l_feathered_wings": Dirt("feathered_wings", "leading char dropped"),
    "coat_on_shouldersd": Dirt("coat_on_shoulders", "stray d"),
    "absurdresrown_pantyhose": Dirt("brown_pantyhose", "run-on", "absurdres + brown_pantyhose"),
    "bare_ar": Dirt("bare_arms", "truncated"),
    "side-tie_bikini_bottomni": Dirt("side-tie_bikini_bottom", "stray ni"),
}

# Real look tags absent from the 00-attributes.md value lists, mapped by hand.
# Targets use the exact (segment, category, attribute) names of 00-attributes.md.
RESIDUAL_GROUPS: dict[Target, tuple[str, ...]] = {
    Target("Identity", "種族部位", "翼"): (
        "low_wings",
        "single_head_wing",
        "feathered_wings",
        "head_wings",
    ),
    Target("Identity", "種族部位", "角"): ("brown_horns",),
    Target("Identity", "種族部位", "尾"): ("two_tails",),
    Target("Identity", "種族部位", "光輪"): (
        "purple_halo",
        "winged_halo",
        "mechanical_halo",
    ),
    Target("Identity", "種族部位", "種族 (メタ)"): (
        "nun",
        "miko",
        "ninja",
        "policewoman",
        "raccoon_girl",
        "tiger_girl",
        "weasel_girl",
        "mouse_girl",
        "dog_girl",
        "rabbit_girl",
        "playboy_bunny",
    ),
    Target("Identity", "種族部位", "耳"): (
        "tiger_ears",
        "animal_ear_headwear",
        "animal_hood",
        "ear_tag",
    ),
    Target("Identity", "種族部位", "牙 / 爪"): ("skin_fang",),
    Target("Identity", "体", "胸のサイズ"): ("oppai_loli",),
    Target("Identity", "体", "露出"): (
        "breast_curtain",
        "sideboob",
        "midriff",
        "covered_navel",
        "stomach",
        "ass",
        "thighs",
    ),
    Target("Identity", "体", "谷間"): ("see-through_cleavage",),
    Target("Identity", "体", "肌の付加"): (
        "mole_on_breast",
        "bandaged_neck",
        "sweat",
    ),
    Target("Identity", "顔", "目元装具"): (
        "black-framed_eyewear",
        "red-framed_eyewear",
        "blue-framed_eyewear",
        "ski_goggles",
        "eyewear_on_head",
        "fox_mask",
    ),
    Target("Identity", "顔", "顔の刻印"): ("forehead_jewel",),
    Target("Identity", "顔", "頬"): ("blush_stickers",),
    Target("Identity", "顔", "化粧"): ("fake_mustache",),
    Target("Identity", "顔", "表情"): ("parted_lips",),
    Target("Identity", "目", "瞳色"): ("pink_pupils",),
    Target("Identity", "髪", "髪飾り"): (
        "kanzashi",
        "striped_hairband",
        "black_scrunchie",
        "hairclip",
        "hair_scrunchie",
        "white_flower",
        "blue_flower",
        "pink_flower",
        "purple_flower",
        "purple_hairband",
        "white_hairband",
        "leaf",
        "headphones",
        "headphones_around_neck",
        "star_hat_ornament",
        "blue_hairband",
    ),
    Target("Identity", "髪", "帽子・頭飾り"): (
        "maid_headdress",
        "black_hat",
        "white_hat",
        "cabbie_hat",
        "shako_cap",
        "police_hat",
        "hard_hat",
        "bucket_hat",
        "hat_on_back",
        "beanie",
        "beret",
        "helmet",
        "headgear",
    ),
    Target("Identity", "髪", "目にかかる髪"): ("long_hair_between_eyes",),
    Target("Identity", "髪", "髪柄"): (
        "hair_intakes",
        "sidelocks",
    ),
    Target("Identity", "髪", "編み"): ("braid",),
    Target("Identity", "髪", "束ね"): ("two_side_up",),
    Target("Outfit", "上衣", "上衣"): (
        "frilled_bikini",
        "white_one-piece_swimsuit",
        "black_one-piece_swimsuit",
        "blue_one-piece_swimsuit",
        "frilled_one-piece_swimsuit",
        "casual_one-piece_swimsuit",
        "off-shoulder_one-piece_swimsuit",
        "competition_swimsuit",
        "multicolored_swimsuit",
        "white_sports_bra",
        "rash_guard",
        "zipper_biki",
        "off-shoulder_bikini",
        "red_bikini",
        "blue_bikini",
        "yellow_bikini",
        "print_bikini",
        "striped_bikini",
        "string_bikini",
        "old_school_swimsuit",
        "red_bra",
        "frilled_apron",
        "blue_apron",
        "coat_on_shoulders",
        "shirt_tucked_in",
        "double-breasted",
        "sideless_outfit",
        "fur-trimmed_kimono",
        "fur-trimmed_coat",
        "frilled_kimono",
        "sideless_kimono",
        "grey_serafuku",
        "lab_coat",
        "sukajan",
        "bath_yukata",
        "yukata",
        "habit",
        "dress",
        "shirt",
        "jacket",
        "coat",
        "blazer",
        "gym_shirt",
        "crop_top",
        "black_vest",
        "blue_vest",
        "pink_jacket",
        "grey_jacket",
        "blue_hoodie",
        "red_sweater",
        "white_cardigan",
        "grey_cardigan",
        "purple_cardigan",
        "white_leotard",
        "blue_leotard",
        "strapless_leotard",
        "highleg_leotard",
        "latex_leotard",
        "backless_dress",
        "hooded_coat",
        "white_kimono",
        "pink_kimono",
        "purple_kimono",
        "obi",
        "school_uniform",
        "military_uniform",
        "chinese_clothes",
        "cycling_uniform",
        "tour_guide",
        "button_gap",
        "center_opening",
        "cleavage_cutout",
        "revealing_clothes",
        "valentine",
        "pink_pajamas",
        "blue_serafuku",
        "brown_cardigan",
        "yellow_cardigan",
    ),
    Target("Outfit", "下衣", "下衣"): (
        "multi-strapped_bikini_bottom",
        "side-tie_bikini_bottom",
        "bikini_bottom_only",
        "yoga_pants",
        "high-waist_pants",
        "red_hakama",
        "denim_shorts",
        "miniskirt",
        "skirt",
        "pants",
        "shorts",
    ),
    Target("Outfit", "上衣", "生地柄"): (
        "striped_clothes",
        "vertical-striped_clothes",
        "vertical-striped_coat",
        "vertical-striped_dress",
        "two-tone_shirt",
        "frills",
        "fur_trim",
        "star_(symbol)",
        "polka_dot_pajamas",
        "paw_print",
        "dragon_print",
    ),
    Target("Outfit", "上衣", "袖"): (
        "puffy_short_sleeves",
        "white_sleeves",
    ),
    Target("Outfit", "上衣", "襟"): (
        "detached_collar",
        "criss-cross_halter",
        "blue_sailor_collar",
    ),
    Target("Outfit", "レッグウェア / 靴", "レッグウェア"): (
        "pantyhose",
        "brown_pantyhose",
        "red_pantyhose",
        "knee_up",
    ),
    Target("Outfit", "レッグウェア / 靴", "靴"): ("boots",),
    Target("Outfit", "小物 (Outfit)", "首"): (
        "necktie",
        "necklace",
        "choker",
        "green_choker",
        "black_neckerchief",
        "blue_neckerchief",
        "pink_neckerchief",
        "yellow_neckerchief",
        "bead_necklace",
        "black_bowtie",
        "red_bowtie",
        "pink_bowtie",
        "necktie_between_breasts",
        "white_scarf",
        "black_scarf",
        "purple_scarf",
        "green_neckerchief",
        "pendant",
    ),
    Target("Outfit", "小物 (Outfit)", "胸 / 腰"): (
        "rope_belt",
        "lanyard",
        "id_card",
        "white_bow",
        "red_bow",
        "black_bow",
        "green_bow",
        "ribbon",
        "pink_ribbon",
        "red_ribbon",
        "white_ribbon",
        "tassel",
        "black_ribbon",
        "blue_ribbon",
    ),
    Target("Outfit", "小物 (Outfit)", "腕 / 手"): (
        "gloves",
        "red_gloves",
        "purple_gloves",
        "green_gloves",
        "black_nails",
        "nail_polish",
        "armband",
        "red_armband",
        "wrist_scrunchie",
        "bridal_gauntlets",
        "handcuffs",
        "thigh_strap",
    ),
    Target("Outfit", "小物 (Outfit)", "耳 (イヤリング等)"): (
        "dangle_earrings",
        "cross_earrings",
        "earclip",
    ),
    Target("Outfit", "小物 (Outfit)", "持物"): (
        "randoseru",
        "holding_megaphone",
        "holding_food",
        "holding_book",
        "holding_pom_poms",
        "holding_stylus",
        "holding_hose",
        "doughnut",
        "popsicle",
        "potato_chips",
        "bag_of_chips",
    ),
}

RESIDUAL: dict[str, Target] = {
    tag: target for target, tags in RESIDUAL_GROUPS.items() for tag in tags
}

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
class Trigger:
    tag: str


@dataclass(frozen=True)
class Meta:
    note: str | None = None


@dataclass(frozen=True)
class Look:
    tag: str
    target: Target
    note: str | None = None


Resolution = Trigger | Meta | Look


def is_trigger(tag: str) -> bool:
    return "_(blue_archive)" in tag


def guess_target(tag: str) -> Target:
    """Heuristic category-level placement for a look tag we have not curated."""
    if any(k in tag for k in IDENTITY_KEYWORDS):
        return Target("Identity", "髪") if "hair" in tag else Target("Identity", "体")
    return Target("Outfit", "上衣")


class Resolver:
    def __init__(self, schema: AttributeSchema, wd14_category: dict[str, str]) -> None:
        self.schema = schema
        self.wd14_category = wd14_category

    def _wd14_target(self, tag: str) -> Target | None:
        seg_cat = WD14_SEGMENT.get(self.wd14_category[tag])
        return None if seg_cat is None else Target(*seg_cat)

    def place(self, tag: str) -> Target:
        """Place a tag known to be a look tag."""
        if tag in self.schema.value_map:
            return self.schema.value_map[tag]
        if tag in RESIDUAL:
            return RESIDUAL[tag]
        if tag in self.wd14_category and (target := self._wd14_target(tag)) is not None:
            return target
        return guess_target(tag)

    def resolve(self, tag: str) -> Resolution:
        if is_trigger(tag):
            return Trigger(tag)
        if tag.lower() in META:
            return Meta()
        if tag in DIRT:
            dirt = DIRT[tag]
            note = dirt.note(tag)
            if dirt.clean is None:
                return Meta(note)
            return Look(dirt.clean, self.place(dirt.clean), note)
        if (
            tag not in self.schema.value_map
            and tag not in RESIDUAL
            and tag in self.wd14_category
            and self._wd14_target(tag) is None
        ):
            # wd14 knows the tag but files it under a non-appearance category.
            return Meta()
        return Look(tag, self.place(tag))
