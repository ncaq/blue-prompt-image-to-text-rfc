import pytest

from blue_prompt_rfc.attributes import AttributeSchema, Target
from blue_prompt_rfc.resolution import (
    DIRT,
    RESIDUAL,
    RESIDUAL_GROUPS,
    Look,
    Meta,
    Resolver,
    Trigger,
    guess_target,
)

HAIR_COLOR = Target("Identity", "髪", "髪色")


@pytest.fixture
def resolver() -> Resolver:
    schema = AttributeSchema([HAIR_COLOR], {"black_hair": HAIR_COLOR})
    return Resolver(schema, {"indoors": "background", "red_choker": "jewelry"})


def test_trigger(resolver: Resolver) -> None:
    assert resolver.resolve("hina_(blue_archive)") == Trigger("hina_(blue_archive)")


@pytest.mark.parametrize("tag", ["1girl", "SOLO", "official_alternate_costume", "standing"])
def test_meta(resolver: Resolver, tag: str) -> None:
    assert resolver.resolve(tag) == Meta()


def test_value_from_document(resolver: Resolver) -> None:
    assert resolver.resolve("black_hair") == Look("black_hair", HAIR_COLOR)


def test_residual(resolver: Resolver) -> None:
    assert resolver.resolve("braid") == Look("braid", Target("Identity", "髪", "編み"))


def test_wd14_non_appearance_category_is_meta(resolver: Resolver) -> None:
    assert resolver.resolve("indoors") == Meta()


def test_wd14_category_level(resolver: Resolver) -> None:
    assert resolver.resolve("red_choker") == Look("red_choker", Target("Outfit", "小物 (Outfit)"))


def test_guess(resolver: Resolver) -> None:
    assert resolver.resolve("mystery_hairpiece") == Look(
        "mystery_hairpiece", Target("Identity", "髪")
    )


def test_dirt_recovered(resolver: Resolver) -> None:
    assert resolver.resolve("hab") == Look("habit", RESIDUAL["habit"], "hab -> habit (truncated)")


def test_dirt_dropped(resolver: Resolver) -> None:
    assert resolver.resolve("j") == Meta("j (1-char fragment, dropped)")


def test_dirt_note_with_shown_override() -> None:
    assert (
        DIRT["absurdresrown_pantyhose"].note("absurdresrown_pantyhose")
        == "absurdresrown_pantyhose -> absurdres + brown_pantyhose (run-on)"
    )


def test_residual_groups_have_no_duplicate_tags() -> None:
    n_tags = sum(len(tags) for tags in RESIDUAL_GROUPS.values())
    assert n_tags == len(RESIDUAL)


@pytest.mark.parametrize(
    ("tag", "expected"),
    [
        ("odd_hair_thing", Target("Identity", "髪")),
        ("glowing_eye", Target("Identity", "体")),
        ("plain_thing", Target("Outfit", "上衣")),
    ],
)
def test_guess_target(tag: str, expected: Target) -> None:
    assert guess_target(tag) == expected
