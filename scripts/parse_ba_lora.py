"""Extract all character tag lists from the BA 200-char LoRA description and count attribute usage."""

import json
import re
from collections import Counter

with open("/tmp/opencode/civitai_details.json") as f:
    d = json.load(f)

desc = d["396156"]["description"]
s = re.sub(r"<[^>]+>", " ", desc)
s = re.sub(r"&[a-z]+;", " ", s)
s = re.sub(r"&#\d+;", " ", s)
s = s.replace(":", " ")

# Split into lines, normalize
lines = [re.sub(r"\s+", " ", l).strip() for l in s.split("\n")]

# Simpler: capture maximal comma-separated runs of lowercase underscore words
token_re = re.compile(r"[a-z][a-z0-9_]{2,40}")

# We'll scan the whole text for runs of comma-separated tokens that look like prompts
runs = re.findall(
    r"([a-z][a-z0-9_]{2,40}(?:\s*,\s*[a-z][a-z0-9_]{2,40}){4,})", s
)

attr_counter = Counter()
char_blocks = []
for run in runs:
    toks = [t.strip() for t in run.split(",")]
    toks = [t for t in toks if t and token_re.fullmatch(t) or True]
    # keep only plausible tags
    cleaned = []
    for t in toks:
        if re.fullmatch(r"[a-z][a-z0-9_]{2,40}", t):
            cleaned.append(t)
    if len(cleaned) >= 4:
        char_blocks.append(cleaned)
        for t in cleaned:
            attr_counter[t] += 1

# dedupe identical blocks
seen = set()
uniq = []
for b in char_blocks:
    key = tuple(b)
    if key not in seen:
        seen.add(key)
        uniq.append(b)

print(f"character blocks found: {len(char_blocks)}, unique: {len(uniq)}")
print(f"unique attribute tokens: {len(attr_counter)}")
print()

# Separate "character trigger" tokens (ending blue_archive or known char names) from attributes
def is_char(tok):
    return "blue_archive" in tok or tok in ("1girl","1boy","solo","multiple_girls")

print("=== ATTRIBUTE FREQUENCY (excl character triggers) ===")
for t, c in attr_counter.most_common(400):
    if is_char(t):
        continue
    print(f"{c:3d}  {t}")

# Save unique blocks as a corpus
with open("/tmp/opencode/ba_char_blocks.json", "w") as f:
    json.dump(uniq, f, ensure_ascii=False, indent=1)
print("\nsaved /tmp/opencode/ba_char_blocks.json")
