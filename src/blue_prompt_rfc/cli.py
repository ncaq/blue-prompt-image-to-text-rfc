"""Command line interface: `blue-prompt-rfc <command>`."""

import argparse
import sys
from collections.abc import Callable, Sequence
from pathlib import Path

from blue_prompt_rfc import (
    analyze_civitai,
    build_appearance_dataset,
    build_appearance_descriptions,
    categorize_wd14,
    fetch_civitai,
    fetch_civitai_details,
    fetch_danbooru,
    parse_200char_guide,
    parse_anima_lora,
    parse_ba_lora,
    parse_danbooru_charlist,
    top_by_count,
)
from blue_prompt_rfc.paths import Paths, RepositoryNotFoundError, find_root

Handler = Callable[[Paths, argparse.Namespace], None]

# Offline steps that only read committed data, in dependency order.
OFFLINE_STEPS: tuple[tuple[str, Callable[[Paths], None]], ...] = (
    ("analyze-civitai", analyze_civitai.run),
    ("parse-ba-lora", parse_ba_lora.run),
    ("parse-anima-lora", parse_anima_lora.run),
    ("top-by-count", top_by_count.run),
    ("categorize-wd14", categorize_wd14.run),
    ("build-appearance-dataset", build_appearance_dataset.run),
    ("build-appearance-descriptions", build_appearance_descriptions.run),
)


def rebuild(paths: Paths) -> None:
    for name, step in OFFLINE_STEPS:
        print(f"== {name}")
        step(paths)


def _first_line(doc: str | None) -> str:
    return (doc or "").strip().split("\n")[0]


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(prog="blue-prompt-rfc", description=__doc__)
    parser.add_argument(
        "--root",
        type=Path,
        help="repository root (default: found by walking up from the current directory)",
    )
    sub = parser.add_subparsers(dest="command", required=True, metavar="COMMAND")

    def add(name: str, handler: Handler, doc: str | None) -> argparse.ArgumentParser:
        p = sub.add_parser(
            name,
            help=_first_line(doc),
            description=doc,
            formatter_class=argparse.RawDescriptionHelpFormatter,
        )
        p.set_defaults(handler=handler)
        return p

    for name, step in OFFLINE_STEPS:
        add(name, lambda paths, _args, step=step: step(paths), sys.modules[step.__module__].__doc__)

    add("rebuild", lambda paths, _args: rebuild(paths), "Run every offline step in order.")
    add("fetch-civitai", lambda paths, _args: fetch_civitai.run(paths), fetch_civitai.__doc__)
    add("fetch-danbooru", lambda paths, _args: fetch_danbooru.run(paths), fetch_danbooru.__doc__)
    add(
        "fetch-civitai-details",
        lambda paths, args: fetch_civitai_details.run(paths, args.model_ids),
        fetch_civitai_details.__doc__,
    ).add_argument("model_ids", type=int, nargs="+", metavar="MODEL_ID")
    add(
        "parse-200char-guide",
        lambda paths, args: parse_200char_guide.run(paths, args.article),
        parse_200char_guide.__doc__,
    ).add_argument("article", type=Path, help="saved HTML page of the guide article")
    add(
        "parse-danbooru-charlist",
        lambda paths, args: parse_danbooru_charlist.run(paths, args.wiki_json),
        parse_danbooru_charlist.__doc__,
    ).add_argument("wiki_json", type=Path, help="saved JSON of the wiki page")
    return parser


def main(argv: Sequence[str] | None = None) -> None:
    parser = build_parser()
    args = parser.parse_args(argv)
    try:
        root: Path = args.root.resolve() if args.root else find_root(Path.cwd())
    except RepositoryNotFoundError as e:
        parser.error(str(e))
    handler: Handler = args.handler
    handler(Paths(root), args)
