"""Shared fixtures. Tests never touch the network: `read_url` is replaced by `FakeHttp`."""

import json
import time
import urllib.parse
import urllib.request
from collections.abc import Callable
from dataclasses import dataclass, field

import pytest

from blue_prompt_rfc import web

# A response is a JSON-serializable value, raw bytes, or an exception to raise.
Response = object
Responder = Callable[[str, dict[str, list[str]]], Response]


@dataclass
class FakeHttp:
    """Answers requests by URL path with canned responses, recording every request."""

    routes: dict[str, Responder] = field(default_factory=dict[str, Responder])
    requests: list[urllib.request.Request] = field(default_factory=list[urllib.request.Request])
    sleeps: list[float] = field(default_factory=list[float])

    def route(self, url: str, responder: Responder) -> None:
        self.routes[url] = responder

    def route_sequence(self, url: str, responses: list[Response]) -> None:
        """Answer successive requests to `url` with `responses` in order."""
        it = iter(responses)
        self.route(url, lambda _url, _query: next(it))

    def read_url(self, req: urllib.request.Request, timeout: float) -> bytes:
        del timeout
        self.requests.append(req)
        parsed = urllib.parse.urlsplit(req.full_url)
        base = f"{parsed.scheme}://{parsed.netloc}{parsed.path}"
        response = self.routes[base](base, urllib.parse.parse_qs(parsed.query))
        if isinstance(response, BaseException):
            raise response
        if isinstance(response, bytes):
            return response
        return json.dumps(response).encode()

    def queries(self) -> list[dict[str, list[str]]]:
        return [
            urllib.parse.parse_qs(urllib.parse.urlsplit(r.full_url).query) for r in self.requests
        ]


@pytest.fixture
def fake_http(monkeypatch: pytest.MonkeyPatch) -> FakeHttp:
    fake = FakeHttp()
    monkeypatch.setattr(web, "read_url", fake.read_url)
    monkeypatch.setattr(time, "sleep", fake.sleeps.append)
    return fake
