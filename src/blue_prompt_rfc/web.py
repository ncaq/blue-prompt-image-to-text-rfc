"""Fetch JSON over HTTP with retries."""

import json
import time
import urllib.error
import urllib.parse
import urllib.request
from collections.abc import Mapping
from dataclasses import dataclass
from typing import Any

USER_AGENT = "blue-prompt-research/1.0"


def _is_retryable(e: Exception) -> bool:
    if isinstance(e, urllib.error.HTTPError):
        # Client errors other than rate limiting will not succeed on retry.
        return e.code == 429 or e.code >= 500
    return isinstance(e, urllib.error.URLError | json.JSONDecodeError | TimeoutError)


@dataclass(frozen=True)
class Retry:
    """Try `times` times in total, waiting `backoff * attempt` seconds in between."""

    times: int = 3
    backoff: float = 2


def get_json(
    url: str,
    *,
    params: Mapping[str, str | int] | None = None,
    headers: Mapping[str, str] | None = None,
    timeout: float = 60,
    retry: Retry = Retry(),  # noqa: B008 # immutable
) -> Any:
    """GET `url` and decode the JSON body.

    Transient failures are retried. The last error, or a non-retryable HTTP error,
    is raised to the caller.
    """
    if params:
        url = f"{url}?{urllib.parse.urlencode(params)}"
    req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT, **(headers or {})})
    for attempt in range(1, retry.times + 1):
        try:
            with urllib.request.urlopen(req, timeout=timeout) as resp:
                return json.load(resp)
        except (urllib.error.URLError, json.JSONDecodeError, TimeoutError) as e:
            if attempt == retry.times or not _is_retryable(e):
                raise
            time.sleep(retry.backoff * attempt)
    raise AssertionError("unreachable")
