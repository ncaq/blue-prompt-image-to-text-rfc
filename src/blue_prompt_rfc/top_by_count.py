"""List the WD14 general tags by usage count, the de-facto practical attribute vocabulary.

Input: data/wd14_tags.csv
Output: data/wd14_top_by_count.txt
"""

from itertools import accumulate

from blue_prompt_rfc.jsonio import write_lines
from blue_prompt_rfc.paths import Paths
from blue_prompt_rfc.wd14 import TagRow, general_tags, read_tags

TOP_N = 200
COVERAGE_POINTS = (10, 20, 50, 100, 200, 500)


def coverage(top: list[TagRow], points: tuple[int, ...]) -> dict[int, float]:
    """Share of the total usage taken by the first n tags, for each n in `points`."""
    total = sum(r.count for r in top)
    cum = list(accumulate(r.count for r in top))
    return {n: cum[n - 1] / total for n in points if n <= len(cum)}


def run(paths: Paths) -> None:
    general = general_tags(read_tags(paths.data_file("wd14_tags.csv")))
    print(f"general tags: {len(general)}")

    top = sorted(general, key=lambda r: r.count, reverse=True)
    write_lines(
        paths.data_file("wd14_top_by_count.txt"),
        (f"{r.count:>10}  {r.name}" for r in top[:TOP_N]),
    )
    for n, share in coverage(top, COVERAGE_POINTS).items():
        print(f"top {n}: {share * 100:.1f}% of usage")
