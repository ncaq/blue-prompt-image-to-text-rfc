import email.message
import json
import urllib.error

import pytest

from blue_prompt_rfc.web import USER_AGENT, Retry, get_json, get_text

from .conftest import FakeHttp

URL = "https://example.test/api"


def http_error(code: int) -> urllib.error.HTTPError:
    return urllib.error.HTTPError(URL, code, "error", email.message.Message(), None)


def test_sends_params_and_user_agent(fake_http: FakeHttp) -> None:
    fake_http.route(URL, lambda _url, query: {"query": query})
    assert get_json(URL, params={"q": "blue archive", "limit": 2}) == {
        "query": {"q": ["blue archive"], "limit": ["2"]}
    }
    assert fake_http.requests[0].get_header("User-agent") == USER_AGENT


def test_headers_override_user_agent(fake_http: FakeHttp) -> None:
    fake_http.route(URL, lambda _url, _query: {})
    get_json(URL, headers={"User-Agent": "custom", "Authorization": "Bearer k"})
    req = fake_http.requests[0]
    assert req.get_header("User-agent") == "custom"
    assert req.get_header("Authorization") == "Bearer k"


@pytest.mark.parametrize(
    "transient",
    [
        urllib.error.URLError("down"),
        TimeoutError(),
        http_error(429),
        http_error(503),
        b"not json",
    ],
)
def test_retries_transient_errors(fake_http: FakeHttp, transient: object) -> None:
    fake_http.route_sequence(URL, [transient, transient, {"ok": True}])
    assert get_json(URL, retry=Retry(times=3, backoff=1.5)) == {"ok": True}
    assert fake_http.sleeps == [1.5, 3.0]


def test_raises_after_last_attempt(fake_http: FakeHttp) -> None:
    fake_http.route_sequence(URL, [http_error(500)] * 2)
    with pytest.raises(urllib.error.HTTPError):
        get_json(URL, retry=Retry(times=2))
    assert len(fake_http.requests) == 2


def test_client_error_is_not_retried(fake_http: FakeHttp) -> None:
    fake_http.route_sequence(URL, [http_error(404)])
    with pytest.raises(urllib.error.HTTPError):
        get_json(URL)
    assert len(fake_http.requests) == 1
    assert fake_http.sleeps == []


def test_get_text_decodes_utf8(fake_http: FakeHttp) -> None:
    fake_http.route(URL, lambda _url, _query: "<p>ヒナ</p>".encode())
    assert get_text(URL) == "<p>ヒナ</p>"


def test_get_json_decodes_unicode(fake_http: FakeHttp) -> None:
    fake_http.route(URL, lambda _url, _query: json.dumps({"name": "ヒナ"}).encode())
    assert get_json(URL) == {"name": "ヒナ"}
