from pathlib import Path

import pytest

from blue_prompt_rfc.cli import build_parser
from blue_prompt_rfc.paths import ROOT_MARKER, RepositoryNotFoundError, find_root


def test_find_root_walks_up(tmp_path: Path) -> None:
    (tmp_path / ROOT_MARKER).write_text("", encoding="utf-8")
    nested = tmp_path / "a" / "b"
    nested.mkdir(parents=True)
    assert find_root(nested) == tmp_path


def test_find_root_fails_outside_repository(tmp_path: Path) -> None:
    with pytest.raises(RepositoryNotFoundError):
        find_root(tmp_path)


def test_parser_accepts_arguments() -> None:
    args = build_parser().parse_args(["--root", "x", "fetch-civitai-details", "1", "2"])
    assert args.root == Path("x")
    assert args.model_ids == [1, 2]


def test_parser_requires_command() -> None:
    with pytest.raises(SystemExit):
        build_parser().parse_args([])
