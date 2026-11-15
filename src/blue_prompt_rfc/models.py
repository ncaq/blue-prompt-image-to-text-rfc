"""Schemas of the JSON files under data/."""

from typing import Any, NotRequired, TypedDict


class CivitaiModel(TypedDict):
    """One entry of data/civitai_models.json."""

    id: int
    name: str
    type: str | None
    description: str
    tags: list[str]
    baseModel: str
    stats: Any


# data/civitai_models.json: query label -> models
CivitaiModels = dict[str, list[CivitaiModel]]


class CivitaiDetail(TypedDict):
    """One value of data/civitai_details.json (keyed by model id)."""

    id: int
    name: str
    description: str


class CharListEntry(TypedDict):
    """One entry of data/ba_char_list.json."""

    school: str | None
    section: str | None
    tag: str
    display: str | None
    japanese: str | None


class AnimaLora(TypedDict):
    """One entry of data/ba_anima_structured.json."""

    id: int
    name: str
    character_romaji: str
    character_japanese: str | None
    identity: NotRequired[list[str]]
    outfit: NotRequired[list[str]]
    trigger: NotRequired[str]
    weight: NotRequired[str]
    weight_default: NotRequired[str]
    images: NotRequired[int]
    epochs: NotRequired[int]
    steps: NotRequired[int]
    trained_on: NotRequired[str]


class GuideCostume(TypedDict):
    costume: str
    prompt: str
    tags: list[str]


class GuideCharacter(TypedDict):
    """One entry of data/ba_200char_prompts.json."""

    character: str | None
    japanese: str | None
    note: str | None
    school: str | None
    section: str | None
    base_tag: str
    costumes: list[GuideCostume]


class DatasetCostume(TypedDict):
    costume: str
    tags: list[str]


class DatasetAnima(TypedDict):
    identity: list[str]
    outfit: list[str]
    weight: str | None


class DatasetRecord(TypedDict):
    """One entry of data/appearance_dataset.json."""

    base_tag: str
    character: str | None
    japanese: str | None
    school: str | None
    section: str | None
    sources: list[str]
    costumes: list[DatasetCostume]
    triggers: dict[str, str]
    anima: NotRequired[DatasetAnima]


class AppearanceCostume(TypedDict):
    costume: str
    trigger: list[str] | None
    identity: list[str]
    outfit: list[str]
    tags_kept: int
    notes: list[str]


class AppearanceRecord(TypedDict):
    """One entry of data/appearance.json."""

    base: str
    character: str | None
    japanese: str | None
    sources: list[str]
    costumes: list[AppearanceCostume]
