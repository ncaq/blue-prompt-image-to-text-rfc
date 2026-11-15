"""Collect Civitai LoRA data for anime character description research.

Reads CIVITAI_API_KEY from the environment and writes civitai_models.json
to the output directory (default: data/). No plaintext secrets are printed.

Usage: fetch_civitai.py [OUT_DIR]
"""

import json
import os
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path
from typing import Any

BASE = "https://civitai.red/api/v1"
DATA = Path(__file__).resolve().parent.parent / "data"
SLEEP = 1.1


def get(url: str, key: str, retries: int = 3) -> Any:
    req = urllib.request.Request(
        url,
        headers={
            "Authorization": f"Bearer {key}",
            "User-Agent": "blue-prompt-research/1.0",
        },
    )
    for attempt in range(retries):
        try:
            with urllib.request.urlopen(req, timeout=60) as resp:
                return json.load(resp)
        except urllib.error.HTTPError as e:
            # HTTPError is a subclass of URLError, so it must be handled first.
            body = e.read()
            print(f"  HTTP {e.code}: {body[:200]!r}")
            return None
        except (urllib.error.URLError, json.JSONDecodeError):
            if attempt == retries - 1:
                raise
            time.sleep(2 * (attempt + 1))
    return None


def fetch_models(params: dict[str, str], key: str, max_items: int = 200) -> list[dict[str, Any]]:
    """Fetch model items. Uses cursor-based pagination for query search."""
    items: list[dict[str, Any]] = []
    page = 1
    limit = 50
    cursor = None
    use_query = bool(params.get("query"))
    while len(items) < max_items:
        q: dict[str, str | int] = {"type": "LoRA", **params, "limit": limit}
        if use_query:
            if cursor is not None:
                q["cursor"] = cursor
        else:
            q["page"] = page
        data = get(f"{BASE}/models?" + urllib.parse.urlencode(q), key)
        if data is None:
            break
        batch = data.get("items", [])
        items.extend(batch)
        print(f"  page {page}: {len(batch)} items (fetched {len(items)})")
        if not batch:
            break
        page += 1
        if use_query:
            cursor = (data.get("metadata") or {}).get("nextCursor")
            if not cursor:
                break
        time.sleep(SLEEP)
    return items[:max_items]


def slim(m: dict[str, Any]) -> dict[str, Any]:
    base = m.get("baseModel") or ""
    if isinstance(m.get("baseModels"), list) and m["baseModels"]:
        base = ", ".join(m["baseModels"])
    # The models endpoint returns tags as a list of strings.
    tags = [t if isinstance(t, str) else t.get("name") for t in m.get("tags", [])]
    return {
        "id": m.get("id"),
        "name": m.get("name"),
        "type": m.get("type"),
        "description": m.get("description", "") or "",
        "tags": [t for t in tags if t],
        "baseModel": base,
        "stats": m.get("stats"),
    }


def main() -> None:
    key = os.environ.get("CIVITAI_API_KEY", "")
    out_dir = Path(sys.argv[1]) if len(sys.argv) > 1 else DATA
    out_dir.mkdir(parents=True, exist_ok=True)

    queries: list[tuple[str, dict[str, str]]] = [
        # Top rated / most downloaded LoRAs overall.
        ("top_rated", {"sort": "Highest Rated"}),
        ("top_downloads", {"sort": "Most Downloaded"}),
        # Blue Archive related.
        ("blue_archive_search", {"query": "blue archive", "sort": "Most Downloaded"}),
        ("blue_archive_tag", {"query": "blue_archive", "sort": "Most Downloaded"}),
        ("buruaka_search", {"query": "ブルアカ", "sort": "Most Downloaded"}),
    ]
    results: dict[str, list[dict[str, Any]]] = {}
    for label, params in queries:
        print(f"fetching {label}")
        results[label] = [slim(m) for m in fetch_models(params, key)]
        time.sleep(SLEEP)

    out_path = out_dir / "civitai_models.json"
    with out_path.open("w", encoding="utf-8") as f:
        json.dump(results, f, ensure_ascii=False, indent=2)
        f.write("\n")

    print(json.dumps({k: len(v) for k, v in results.items()}))
    print(f"saved {out_path}")


if __name__ == "__main__":
    main()
