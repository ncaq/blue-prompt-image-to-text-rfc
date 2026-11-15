"""Fetch the full description of specific Civitai LoRA models.

Reads CIVITAI_API_KEY from the environment and writes civitai_details.json
to the output directory.

Usage: fetch_civitai_details.py OUT_DIR MODEL_ID[,MODEL_ID...]
Example: fetch_civitai_details.py data 396156
"""

import json
import os
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path
from typing import Any

BASE = "https://civitai.red/api/v1"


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
            with urllib.request.urlopen(req, timeout=90) as resp:
                return json.load(resp)
        except (urllib.error.URLError, json.JSONDecodeError):
            if attempt == retries - 1:
                raise
            time.sleep(3 * (attempt + 1))
    return None


def main() -> None:
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    key = os.environ.get("CIVITAI_API_KEY", "")
    out_dir = Path(sys.argv[1])
    ids = [int(x) for x in sys.argv[2].split(",")]

    out: dict[int, dict[str, Any]] = {}
    for mid in ids:
        try:
            m = get(f"{BASE}/models/{mid}", key)
            out[mid] = {
                "id": m.get("id"),
                "name": m.get("name"),
                "description": m.get("description") or "",
            }
            print(f"  {mid}: {len(out[mid]['description'])} chars - {out[mid]['name'][:60]}")
        except (urllib.error.URLError, json.JSONDecodeError) as e:
            print(f"  {mid}: ERROR {e}")
        time.sleep(1.2)

    out_dir.mkdir(parents=True, exist_ok=True)
    out_path = out_dir / "civitai_details.json"
    with out_path.open("w", encoding="utf-8") as f:
        json.dump(out, f, ensure_ascii=False, indent=2)
        f.write("\n")
    print(f"saved {out_path}")


if __name__ == "__main__":
    main()
