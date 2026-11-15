"""HTTP GET with retries."""

import json
import time
import urllib.error
import urllib.parse
import urllib.request
from collections.abc import Callable, Mapping
from dataclasses import dataclass
from typing import Any

USER_AGENT = "blue-prompt-research/1.0"

# Errors that may be transient. HTTPError is a subclass of URLError.
TRANSIENT_ERRORS = (urllib.error.URLError, json.JSONDecodeError, TimeoutError)


def _is_retryable(e: Exception) -> bool:
    if isinstance(e, urllib.error.HTTPError):
        # Client errors other than rate limiting will not succeed on retry.
        return e.code == 429 or e.code >= 500
    return isinstance(e, TRANSIENT_ERRORS)


@dataclass(frozen=True)
class Retry:
    """Try `times` times in total, waiting `backoff * attempt` seconds in between."""

    times: int = 3
    backoff: float = 2


def read_url(req: urllib.request.Request, timeout: float) -> bytes:
    """Send the request and return the body. Tests replace this to avoid the network."""
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        body: bytes = resp.read()
        return body


def make_request(
    url: str,
    params: Mapping[str, str | int] | None = None,
    headers: Mapping[str, str] | None = None,
) -> urllib.request.Request:
    if params:
        url = f"{url}?{urllib.parse.urlencode(params)}"
    return urllib.request.Request(url, headers={"User-Agent": USER_AGENT, **(headers or {})})


def get[T](
    req: urllib.request.Request, decode: Callable[[bytes], T], timeout: float, retry: Retry
) -> T:
    """Send a GET request and decode the body.

    Transient failures, including decoding errors, are retried.
    The last error, or a non-retryable HTTP error, is raised to the caller.
    """
    for attempt in range(1, retry.times + 1):
        try:
            return decode(read_url(req, timeout))
        except TRANSIENT_ERRORS as e:
            if attempt == retry.times or not _is_retryable(e):
                raise
            time.sleep(retry.backoff * attempt)
    raise AssertionError("unreachable")


def get_json(
    url: str,
    *,
    params: Mapping[str, str | int] | None = None,
    headers: Mapping[str, str] | None = None,
    timeout: float = 60,
    retry: Retry = Retry(),  # noqa: B008 # immutable
) -> Any:
    return get(make_request(url, params, headers), json.loads, timeout, retry)


def get_text(
    url: str,
    *,
    headers: Mapping[str, str] | None = None,
    timeout: float = 60,
    retry: Retry = Retry(),  # noqa: B008 # immutable
) -> str:
    return get(make_request(url, headers=headers), lambda b: b.decode("utf-8"), timeout, retry)
