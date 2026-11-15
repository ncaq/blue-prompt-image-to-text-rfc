"""Civitai API client.

The API key is read from the CIVITAI_API_KEY environment variable and is never printed.
"""

import os
import time
import urllib.error
from typing import Any

from blue_prompt_rfc.models import CivitaiDetail, CivitaiModel
from blue_prompt_rfc.web import Retry, get_json

BASE = "https://civitai.red/api/v1"
API_KEY_ENV = "CIVITAI_API_KEY"
PAGE_LIMIT = 50
SLEEP = 1.1


def _headers() -> dict[str, str]:
    key = os.environ.get(API_KEY_ENV, "")
    return {"Authorization": f"Bearer {key}"} if key else {}


def slim(m: dict[str, Any]) -> CivitaiModel:
    """Keep only the fields used by the analysis."""
    base = m.get("baseModel") or ""
    if isinstance(m.get("baseModels"), list) and m["baseModels"]:
        base = ", ".join(m["baseModels"])
    # The models endpoint returns tags as a list of strings.
    tags = [t if isinstance(t, str) else t.get("name") for t in m.get("tags", [])]
    return {
        "id": m["id"],
        "name": m["name"],
        "type": m.get("type"),
        "description": m.get("description") or "",
        "tags": [t for t in tags if t],
        "baseModel": base,
        "stats": m.get("stats"),
    }


def fetch_models(params: dict[str, str], max_items: int = 200) -> list[CivitaiModel]:
    """Fetch LoRA models, following `metadata.nextCursor`.

    The models endpoint ignores the `page` parameter and always returns the first page
    without a cursor, so cursor pagination is the only way to go further.
    Models repeated across pages are kept once.
    """
    items: dict[int, dict[str, Any]] = {}
    cursor: str | None = None
    page = 1
    while len(items) < max_items:
        q: dict[str, str | int] = {"type": "LoRA", **params, "limit": PAGE_LIMIT}
        if cursor is not None:
            q["cursor"] = cursor
        try:
            data = get_json(f"{BASE}/models", params=q, headers=_headers())
        except urllib.error.HTTPError as e:
            print(f"  HTTP {e.code}: {e.read()[:200]!r}")
            break
        batch: list[dict[str, Any]] = data.get("items", [])
        for m in batch:
            items.setdefault(m["id"], m)
        print(f"  page {page}: {len(batch)} items (fetched {len(items)})")
        metadata: dict[str, Any] = data.get("metadata") or {}
        cursor = metadata.get("nextCursor")
        if not batch or not cursor:
            break
        page += 1
        time.sleep(SLEEP)
    return [slim(m) for m in list(items.values())[:max_items]]


def fetch_detail(model_id: int) -> CivitaiDetail:
    m = get_json(
        f"{BASE}/models/{model_id}", headers=_headers(), timeout=90, retry=Retry(backoff=3)
    )
    return {"id": m["id"], "name": m["name"], "description": m.get("description") or ""}
