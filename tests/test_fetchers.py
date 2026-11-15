import email.message
import urllib.error
from pathlib import Path
from typing import cast

import pytest

from blue_prompt_rfc import (
    civitai,
    fetch_civitai_details,
    fetch_danbooru,
    parse_200char_guide,
    parse_danbooru_charlist,
)
from blue_prompt_rfc.jsonio import read_json
from blue_prompt_rfc.paths import ROOT_MARKER, Paths

from .conftest import FakeHttp

CIVITAI_MODELS = f"{civitai.BASE}/models"
DANBOORU_TAGS = f"{fetch_danbooru.BASE}/tags.json"


@pytest.fixture
def paths(tmp_path: Path) -> Paths:
    lines = [
        "## Identity セグメント",
        "### 髪",
        "#### 髪色",
        "- 値:",
        "    - `black_hair`",
        "    - `no_such_tag`",
    ]
    (tmp_path / ROOT_MARKER).write_text("\n".join(lines) + "\n", encoding="utf-8")
    return Paths(tmp_path)


def raw_model(model_id: int, **extra: object) -> dict[str, object]:
    return {"id": model_id, "name": f"model {model_id}", "description": "<p>d</p>", **extra}


def test_slim() -> None:
    m = civitai.slim(
        raw_model(
            1,
            type="LORA",
            tags=["anime", {"name": "character"}, ""],
            baseModel="SDXL",
            baseModels=["Illustrious", "Pony"],
            stats={"downloadCount": 3},
            ignored="x",
        )
    )
    assert m == {
        "id": 1,
        "name": "model 1",
        "type": "LORA",
        "description": "<p>d</p>",
        "tags": ["anime", "character"],
        "baseModel": "Illustrious, Pony",
        "stats": {"downloadCount": 3},
    }


def page(*ids: int, cursor: str | None = None) -> dict[str, object]:
    return {
        "items": [raw_model(i) for i in ids],
        "metadata": {"nextCursor": cursor} if cursor else {},
    }


@pytest.mark.parametrize("params", [{"query": "blue archive"}, {"sort": "Highest Rated"}])
def test_fetch_models_follows_cursor(fake_http: FakeHttp, params: dict[str, str]) -> None:
    fake_http.route_sequence(CIVITAI_MODELS, [page(1, cursor="c1"), page(2)])
    assert [m["id"] for m in civitai.fetch_models(params)] == [1, 2]
    queries = fake_http.queries()
    assert "cursor" not in queries[0]
    assert queries[1]["cursor"] == ["c1"]
    # The API ignores page numbers, so they must not be relied on.
    assert all("page" not in q for q in queries)


def test_fetch_models_dedupes_and_limits(fake_http: FakeHttp) -> None:
    fake_http.route_sequence(
        CIVITAI_MODELS, [page(1, 2, cursor="c1"), page(2, 3, cursor="c2"), page(4, 5)]
    )
    models = civitai.fetch_models({"sort": "Most Downloaded"}, max_items=3)
    assert [m["id"] for m in models] == [1, 2, 3]
    assert len(fake_http.requests) == 2


def test_fetch_models_stops_on_empty_page(fake_http: FakeHttp) -> None:
    fake_http.route_sequence(CIVITAI_MODELS, [page(1, cursor="c1"), page(cursor="c2")])
    assert [m["id"] for m in civitai.fetch_models({"sort": "Newest"})] == [1]
    assert len(fake_http.requests) == 2


def test_fetch_models_stops_on_http_error(fake_http: FakeHttp) -> None:
    error = urllib.error.HTTPError(
        CIVITAI_MODELS, 401, "unauthorized", email.message.Message(), None
    )
    fake_http.route_sequence(CIVITAI_MODELS, [page(1, cursor="c1"), error])
    assert [m["id"] for m in civitai.fetch_models({"sort": "Highest Rated"})] == [1]


def test_api_key_is_sent_only_when_set(
    fake_http: FakeHttp, monkeypatch: pytest.MonkeyPatch
) -> None:
    fake_http.route(f"{civitai.BASE}/models/5", lambda _url, _query: raw_model(5))
    monkeypatch.delenv(civitai.API_KEY_ENV, raising=False)
    civitai.fetch_detail(5)
    monkeypatch.setenv(civitai.API_KEY_ENV, "secret")
    civitai.fetch_detail(5)
    assert [r.get_header("Authorization") for r in fake_http.requests] == [None, "Bearer secret"]


def test_fetch_civitai_details_keeps_going_after_error(fake_http: FakeHttp, paths: Paths) -> None:
    fake_http.route(f"{civitai.BASE}/models/1", lambda _url, _query: raw_model(1))
    fake_http.route(f"{civitai.BASE}/models/2", lambda _url, _query: urllib.error.URLError("down"))
    fetch_civitai_details.run(paths, [2, 1])
    assert read_json(paths.data_file("civitai_details.json")) == {
        "1": {"id": 1, "name": "model 1", "description": "<p>d</p>"}
    }


def danbooru_tag(name: str, post_count: int, tag_id: int = 1) -> dict[str, object]:
    return {
        "id": tag_id,
        "name": name,
        "post_count": post_count,
        "category": 0,
        "is_deprecated": False,
    }


def danbooru_responder(url: str, query: dict[str, list[str]]) -> object:
    del url
    pattern = query["search[name_matches]"][0]
    return {
        "*_hair": [danbooru_tag("long_hair", 10), danbooru_tag("short_hair", 5)],
        "hair_*": [danbooru_tag("hair_ornament", 7), danbooru_tag("long_hair", 10)],
        "black_hair": [danbooru_tag("black_hair", 3, tag_id=42)],
        "no_such_tag": [],
        "broken*": {"success": False},
    }[pattern]


def test_fetch_category_dedupes_and_sorts(fake_http: FakeHttp) -> None:
    fake_http.route(DANBOORU_TAGS, danbooru_responder)
    assert fetch_danbooru.fetch_category(["*_hair", "hair_*"]) == [
        "long_hair",
        "hair_ornament",
        "short_hair",
    ]


def test_fetch_pattern_stops_on_unexpected_response(fake_http: FakeHttp) -> None:
    fake_http.route(DANBOORU_TAGS, danbooru_responder)
    assert fetch_danbooru.fetch_pattern("broken*") == []


def test_fetch_danbooru_run(
    fake_http: FakeHttp, paths: Paths, monkeypatch: pytest.MonkeyPatch
) -> None:
    fake_http.route(DANBOORU_TAGS, danbooru_responder)
    monkeypatch.setattr(fetch_danbooru, "CATEGORIES", {"hair": ["*_hair", "hair_*"]})
    fetch_danbooru.run(paths)
    out = cast(dict[str, object], read_json(paths.data_file("danbooru_tags.json")))
    assert out == {
        "categories": {"hair": ["long_hair", "hair_ornament", "short_hair"]},
        "attribute_values": {
            "black_hair": {
                "attr": "髪色",
                "id": 42,
                "post_count": 3,
                "category": 0,
                "is_deprecated": False,
                "exists": True,
            },
            "no_such_tag": {"attr": "髪色", "exists": False},
        },
    }


def test_fetch_raw_sources(fake_http: FakeHttp, paths: Paths) -> None:
    fake_http.route(parse_danbooru_charlist.WIKI_URL, lambda _url, _query: {"body": "h3#a. A"})
    fake_http.route(parse_200char_guide.ARTICLE_URL, lambda _url, _query: "<p>記事</p>".encode())
    parse_danbooru_charlist.fetch(paths)
    parse_200char_guide.fetch(paths)
    assert read_json(paths.raw_file(parse_danbooru_charlist.RAW_NAME)) == {"body": "h3#a. A"}
    assert paths.raw_file(parse_200char_guide.RAW_NAME).read_text(encoding="utf-8") == (
        "<p>記事</p>"
    )
