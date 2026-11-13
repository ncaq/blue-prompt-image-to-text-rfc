"""Generate the final practical attribute list: top tags by usage count from WD14 CSV."""

import csv
import re
from collections import Counter

with open("/tmp/opencode/wd14_tags.csv") as f:
    rows = [r for r in csv.DictReader(f)]

general = [r for r in rows if r["category"] == "0"
           and r["name"] not in ("general", "sensitive", "questionable", "explicit")]
print(f"general tags: {len(general)}")

# Top by count - these are the de-facto practical attribute vocabulary
top = sorted(general, key=lambda r: -int(r["count"] if r["count"] else 0))

with open("/home/ncaq/Downloads/blue-prompt-rfc/data/wd14_top_by_count.txt", "w") as f:
    for r in top[:200]:
        f.write(f"{r['count']:>10}  {r['name']}\n")

# Cumulative coverage check
total = sum(int(r["count"] or 0) for r in general)
cum = 0
for i, r in enumerate(top, 1):
    cum += int(r["count"] or 0)
    if i in (10, 20, 50, 100, 200, 500):
        print(f"top {i}: {cum/total*100:.1f}% of usage")
