"""Fetch full description of specific Civitai LoRA models (BA collection + key chars)."""

import json
import os
import sys
import time
import urllib.parse
import urllib.request

BASE = "https://civitai.red/api/v1"
KEY = os.environ.get("CIVITAI_API_KEY", "")
OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/opencode"

IDS = [int(x) for x in sys.argv[2].split(",")]


def get(url):
    req = urllib.request.Request(url, headers={
        "Authorization": f"Bearer {KEY}",
        "User-Agent": "blue-prompt-research/1.0",
    })
    for attempt in range(3):
        try:
            with urllib.request.urlopen(req, timeout=90) as resp:
                return json.load(resp)
        except Exception as e:
            if attempt == 2:
                raise
            time.sleep(3 * (attempt + 1))


out = {}
for mid in IDS:
    try:
        m = get(f"{BASE}/models/{mid}")
        out[mid] = {
            "id": m.get("id"),
            "name": m.get("name"),
            "description": m.get("description") or "",
        }
        print(f"  {mid}: {len(out[mid]['description'])} chars - {out[mid]['name'][:60]}")
    except Exception as e:
        print(f"  {mid}: ERROR {e}")
    time.sleep(1.2)

with open(f"{OUT}/civitai_details.json", "w") as f:
    json.dump(out, f, ensure_ascii=False, indent=1)
print(f"saved {OUT}/civitai_details.json")
