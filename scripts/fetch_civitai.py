"""Collect Civitai LoRA data for anime character description research.

Reads CIVITAI_API_KEY from environment and writes JSON results to output
directory. No plaintext secrets are printed.
"""

import json
import os
import sys
import time
import urllib.parse
import urllib.request

BASE = "https://civitai.red/api/v1"
KEY = os.environ.get("CIVITAI_API_KEY", "")
OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/opencode"


def get(url, retries=3):
    req = urllib.request.Request(url, headers={
        "Authorization": f"Bearer {KEY}",
        "User-Agent": "blue-prompt-research/1.0",
    })
    for attempt in range(retries):
        try:
            with urllib.request.urlopen(req, timeout=60) as resp:
                return json.load(resp)
        except (urllib.error.URLError, json.JSONDecodeError) as e:
            if attempt == retries - 1:
                raise
            time.sleep(2 * (attempt + 1))
        except urllib.error.HTTPError as e:
            body = b""
            try:
                body = e.read()
            except Exception:
                pass
            print(f"  HTTP {e.code}: {body[:200]!r}")
            return None
    return None


def fetch_models(params, max_items=200):
    """Fetch model items. Uses cursor-based pagination for query search."""
    items = []
    page = 1
    limit = 50
    cursor = None
    while len(items) < max_items:
        q = {"type": "LoRA"}
        q.update(params)
        q["limit"] = limit
        use_query = bool(params.get("query"))
        if use_query:
            if cursor is not None:
                q["cursor"] = cursor
        else:
            q["page"] = page
        url = f"{BASE}/models?" + urllib.parse.urlencode(q)
        data = get(url)
        if data is None:
            break
        batch = data.get("items", [])
        items.extend(batch)
        print(f"  page {page}: {len(batch)} items (fetched {len(items)})")
        if not batch:
            break
        page += 1
        if use_query:
            meta = data.get("metadata") or {}
            cursor = meta.get("nextCursor")
            if not cursor:
                break
        time.sleep(1.1)
    return items[:max_items]


def slim(m):
    base = m.get("baseModel") or ""
    if isinstance(m.get("baseModels"), list) and m["baseModels"]:
        base = ", ".join(m["baseModels"])
    return {
        "id": m.get("id"),
        "name": m.get("name"),
        "type": m.get("type"),
        "description": m.get("description", "") or "",
        "tags": [t.get("name") for t in m.get("modelTags", []) if t.get("name")],
        "baseModel": base,
        "stats": m.get("stats"),
    }


os.makedirs(OUT, exist_ok=True)
results = {}

# Top rated LoRAs overall (anime base models)
print("fetching top rated LoRAs")
results["top_rated"] = [slim(m) for m in fetch_models({
    "sort": "Highest Rated",
})]
time.sleep(1.1)

# Most downloaded LoRAs
print("fetching most downloaded LoRAs")
results["top_downloads"] = [slim(m) for m in fetch_models({
    "sort": "Most Downloaded",
})]
time.sleep(1.1)

# Blue Archive related
for label, query in [
    ("blue_archive_search", "blue archive"),
    ("blue_archive_tag", "blue_archive"),
    ("buruaka_search", "ブルアカ"),
]:
    print(f"fetching {label}")
    results[label] = [slim(m) for m in fetch_models({
        "query": query,
        "sort": "Most Downloaded",
    })]
    time.sleep(1.1)

with open(f"{OUT}/civitai_models.json", "w") as f:
    json.dump(results, f, ensure_ascii=False, indent=1)

counts = {k: len(v) for k, v in results.items()}
print(json.dumps(counts))
print(f"saved {OUT}/civitai_models.json")
