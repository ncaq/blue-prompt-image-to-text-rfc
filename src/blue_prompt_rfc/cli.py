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

Step = Callable[[Paths], None]

# Steps that download sources into data/ or data/raw/.
FETCH_STEPS: tuple[tuple[str, Step], ...] = (
    ("fetch-danbooru-charlist", parse_danbooru_charlist.fetch),
    ("fetch-guide-article", parse_200char_guide.fetch),
    ("fetch-civitai", fetch_civitai.run),
    ("fetch-civitai-details", fetch_civitai_details.run),
    ("fetch-danbooru", fetch_danbooru.run),
)

# Offline steps that only read committed data, in dependency order.
OFFLINE_STEPS: tuple[tuple[str, Step], ...] = (
    ("parse-danbooru-charlist", parse_danbooru_charlist.run),
    ("parse-200char-guide", parse_200char_guide.run),
    ("analyze-civitai", analyze_civitai.run),
    ("parse-ba-lora", parse_ba_lora.run),
    ("parse-anima-lora", parse_anima_lora.run),
    ("top-by-count", top_by_count.run),
    ("categorize-wd14", categorize_wd14.run),
    ("build-appearance-dataset", build_appearance_dataset.run),
    ("build-appearance-descriptions", build_appearance_descriptions.run),
)


def run_steps(paths: Paths, steps: tuple[tuple[str, Step], ...]) -> None:
    for name, step in steps:
        print(f"== {name}")
        step(paths)


def rebuild(paths: Paths) -> None:
    run_steps(paths, OFFLINE_STEPS)


def _first_line(doc: str | None) -> str:
    return (doc or "").strip().split("\n")[0]


def _doc(step: Step) -> str | None:
    """The function docstring, else the docstring of its module."""
    return step.__doc__ or sys.modules[step.__module__].__doc__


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

    # Steps whose arguments can be overridden on the command line.
    with_args: dict[str, tuple[Handler, Callable[[argparse.ArgumentParser], object]]] = {
        "fetch-civitai-details": (
            lambda paths, args: fetch_civitai_details.run(paths, args.model_ids),
            lambda p: p.add_argument(
                "model_ids",
                type=int,
                nargs="*",
                default=list(fetch_civitai_details.DEFAULT_MODEL_IDS),
                metavar="MODEL_ID",
                help="default: %(default)s",
            ),
        ),
        "parse-200char-guide": (
            lambda paths, args: parse_200char_guide.run(paths, args.article),
            lambda p: p.add_argument(
                "article", type=Path, nargs="?", help="article HTML (default: data/raw/)"
            ),
        ),
        "parse-danbooru-charlist": (
            lambda paths, args: parse_danbooru_charlist.run(paths, args.wiki_json),
            lambda p: p.add_argument(
                "wiki_json", type=Path, nargs="?", help="wiki page JSON (default: data/raw/)"
            ),
        ),
    }
    for name, step in (*FETCH_STEPS, *OFFLINE_STEPS):
        if name in with_args:
            handler, add_arguments = with_args[name]
            add_arguments(add(name, handler, _doc(step)))
        else:
            add(name, lambda paths, _args, step=step: step(paths), _doc(step))

    add("fetch-all", lambda paths, _args: run_steps(paths, FETCH_STEPS), "Run every fetch step.")
    add("rebuild", lambda paths, _args: rebuild(paths), "Run every offline step in order.")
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
