import pytest

from blue_prompt_rfc.models import AnimaLora, CivitaiModel
from blue_prompt_rfc.parse_anima_lora import parse_desc, parse_model, parse_name, split_tags


@pytest.mark.parametrize(
    ("name", "expected"),
    [
        ("Aris (Blue Archive) (天童アリス)", ("Aris", "天童アリス")),
        ("Sorasaki Hina (空崎ヒナ) - Blue Archive (ブルアカ)", ("Sorasaki Hina", "空崎ヒナ")),
        ("Plain Name", ("Plain Name", None)),
    ],
)
def test_parse_name(name: str, expected: tuple[str, str | None]) -> None:
    assert parse_name(name) == expected


def test_split_tags_accepts_japanese_comma() -> None:
    assert split_tags("long hair, horns、 purple eyes ,") == ["long hair", "horns", "purple eyes"]


DESC = (
    "Anima model family. Trigger: hina (blue archive). "
    "Identity tags (always include): long hair, horns, purple eyes. "
    "Canon outfit (for the default look): long sleeves, black skirt. "
    "Recommended weight: 0.8 to 1.0 (0.9 default). "
    "Trained on 120 curated solo images, 10 epochs, 1200 steps. "
    "Trained on anima-base-v1.5."
)


def test_parse_desc() -> None:
    rec: AnimaLora = {"id": 1, "name": "n", "character_romaji": "r", "character_japanese": None}
    parse_desc(DESC, rec)
    assert rec == {
        "id": 1,
        "name": "n",
        "character_romaji": "r",
        "character_japanese": None,
        "identity": ["long hair", "horns", "purple eyes"],
        "outfit": ["long sleeves", "black skirt"],
        "trigger": "hina (blue archive)",
        "weight": "0.8 to 1.0",
        "weight_default": "0.9",
        "images": 120,
        "epochs": 10,
        "steps": 1200,
        "trained_on": "anima-base-v1.5",
    }


def _model(description: str) -> CivitaiModel:
    return {
        "id": 7,
        "name": "Sorasaki Hina (空崎ヒナ) - Blue Archive (ブルアカ)",
        "type": "LORA",
        "description": description,
        "tags": [],
        "baseModel": "",
        "stats": None,
    }


def test_parse_model_skips_unstructured_description() -> None:
    assert parse_model(_model("<p>Just a LoRA.</p>")) is None


def test_parse_model_strips_html() -> None:
    rec = parse_model(_model(f"<p>{DESC}</p>"))
    assert rec is not None
    assert rec["character_japanese"] == "空崎ヒナ"
    assert rec.get("identity") == ["long hair", "horns", "purple eyes"]
