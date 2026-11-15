"""List the WD14 general tags by usage count, the de-facto practical attribute vocabulary.

Input: data/wd14_tags.csv
Output: data/wd14_top_by_count.txt
"""

import csv
from pathlib import Path

DATA = Path(__file__).resolve().parent.parent / "data"
RATING_TAGS = ("general", "sensitive", "questionable", "explicit")
TOP_N = 200
COVERAGE_POINTS = (10, 20, 50, 100, 200, 500)


def main() -> None:
    with (DATA / "wd14_tags.csv").open(encoding="utf-8", newline="") as f:
        rows = list(csv.DictReader(f))

    general = [r for r in rows if r["category"] == "0" and r["name"] not in RATING_TAGS]
    print(f"general tags: {len(general)}")

    def count(r: dict[str, str]) -> int:
        return int(r["count"] or 0)

    top = sorted(general, key=count, reverse=True)

    with (DATA / "wd14_top_by_count.txt").open("w", encoding="utf-8") as f:
        for r in top[:TOP_N]:
            f.write(f"{r['count']:>10}  {r['name']}\n")

    # Cumulative coverage check.
    total = sum(count(r) for r in general)
    cum = 0
    for i, r in enumerate(top, 1):
        cum += count(r)
        if i in COVERAGE_POINTS:
            print(f"top {i}: {cum / total * 100:.1f}% of usage")


if __name__ == "__main__":
    main()
