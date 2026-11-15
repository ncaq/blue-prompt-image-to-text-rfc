"""Fetch the full description of specific Civitai LoRA models.

Output: data/civitai_details.json (model id -> detail)
"""

import json
import time
import urllib.error
from collections.abc import Sequence

from blue_prompt_rfc.civitai import fetch_detail
from blue_prompt_rfc.jsonio import write_json
from blue_prompt_rfc.models import CivitaiDetail
from blue_prompt_rfc.paths import Paths

SLEEP = 1.2
DEFAULT_MODEL_IDS = (
    396156,  # All characters Blue Archive (200 characters), the source of ba_char_blocks.json
    57382,  # Hatsune Miku (Blue Archive)
    2318415,  # Kei
    2790332,  # Sorasaki Hina, an Anima family LoRA
    2371881,  # Kei (new body)
)


def run(paths: Paths, model_ids: Sequence[int] = DEFAULT_MODEL_IDS) -> None:
    out: dict[str, CivitaiDetail] = {}
    for mid in model_ids:
        try:
            detail = out[str(mid)] = fetch_detail(mid)
            print(f"  {mid}: {len(detail['description'])} chars - {detail['name'][:60]}")
        except (urllib.error.URLError, json.JSONDecodeError, TimeoutError) as e:
            print(f"  {mid}: ERROR {e}")
        time.sleep(SLEEP)

    out_path = paths.data_file("civitai_details.json")
    write_json(out_path, out)
    print(f"saved {out_path}")
