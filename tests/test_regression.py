"""Rerun the offline pipeline on a copy of the committed data and compare the results.

JSON files are compared by value because the committed files are reformatted by prettier.
"""

import shutil
from pathlib import Path

import pytest

from blue_prompt_rfc.cli import rebuild
from blue_prompt_rfc.jsonio import read_json
from blue_prompt_rfc.paths import ROOT_MARKER, Paths, find_root

ROOT = find_root(Path(__file__).parent)

JSON_OUTPUTS = [
    "appearance.json",
    "appearance_dataset.json",
    "ba_200char_prompts.json",
    "ba_anima_structured.json",
    "ba_char_list.json",
    "ba_char_blocks.json",
    "wd14_categorized.json",
]
TEXT_OUTPUTS = [
    "appearance_descriptions.md",
    "ba_tags.txt",
    "ba_tokens.txt",
    "wd14_top_by_count.txt",
]


@pytest.fixture(scope="module")
def rebuilt(tmp_path_factory: pytest.TempPathFactory) -> Paths:
    root = tmp_path_factory.mktemp("repo")
    paths = Paths(root)
    # Copy only the contents: the source may be read-only, as in the Nix sandbox.
    shutil.copyfile(ROOT / ROOT_MARKER, paths.attributes)
    shutil.copytree(ROOT / "data", paths.data, copy_function=shutil.copyfile)
    for d in (paths.data, *(p for p in paths.data.rglob("*") if p.is_dir())):
        d.chmod(0o755)
    rebuild(paths)
    return paths


@pytest.mark.parametrize("name", JSON_OUTPUTS)
def test_json_output_matches_committed(rebuilt: Paths, name: str) -> None:
    assert read_json(rebuilt.data_file(name)) == read_json(ROOT / "data" / name)


@pytest.mark.parametrize("name", TEXT_OUTPUTS)
def test_text_output_matches_committed(rebuilt: Paths, name: str) -> None:
    expected = (ROOT / "data" / name).read_text(encoding="utf-8")
    assert rebuilt.data_file(name).read_text(encoding="utf-8") == expected
