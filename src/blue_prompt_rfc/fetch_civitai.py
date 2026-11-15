"""Collect Civitai LoRA data for anime character description research.

Output: data/civitai_models.json (query label -> models)
"""

import json
import time

from blue_prompt_rfc.civitai import SLEEP, fetch_models
from blue_prompt_rfc.jsonio import write_json
from blue_prompt_rfc.models import CivitaiModels
from blue_prompt_rfc.paths import Paths

QUERIES: dict[str, dict[str, str]] = {
    # Top rated / most downloaded LoRAs overall.
    "top_rated": {"sort": "Highest Rated"},
    "top_downloads": {"sort": "Most Downloaded"},
    # Blue Archive related.
    "blue_archive_search": {"query": "blue archive", "sort": "Most Downloaded"},
    "blue_archive_tag": {"query": "blue_archive", "sort": "Most Downloaded"},
    "buruaka_search": {"query": "ブルアカ", "sort": "Most Downloaded"},
}


def run(paths: Paths) -> None:
    results: CivitaiModels = {}
    for label, params in QUERIES.items():
        print(f"fetching {label}")
        results[label] = fetch_models(params)
        time.sleep(SLEEP)

    out_path = paths.data_file("civitai_models.json")
    write_json(out_path, results)
    print(json.dumps({k: len(v) for k, v in results.items()}))
    print(f"saved {out_path}")
