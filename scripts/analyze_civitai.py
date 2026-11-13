"""Analyze collected Civitai LoRA data for description attribute vocabulary."""

import json
import re
from collections import Counter

with open("/tmp/opencode/civitai_models.json") as f:
    data = json.load(f)

# 1. Tag frequency across BA LoRAs
tag_counter = Counter()
for label in ["blue_archive_search", "blue_archive_tag", "buruaka_search"]:
    for m in data[label]:
        for t in m.get("tags", []):
            tag_counter[t.lower()] += 1

# 2. Strip HTML from descriptions
def strip_html(s):
    s = re.sub(r"<[^>]+>", " ", s)
    s = re.sub(r"&[a-z]+;", " ", s)
    s = re.sub(r"&#[0-9]+;", " ", s)
    return s

# Collect all BA LoRA descriptions
ba_descriptions = []
seen = set()
for label in ["blue_archive_search", "blue_archive_tag", "buruaka_search"]:
    for m in data[label]:
        if m["id"] in seen:
            continue
        seen.add(m["id"])
        d = strip_html(m.get("description", ""))
        if d.strip():
            ba_descriptions.append((m["name"], d))

print(f"unique BA LoRAs: {len(ba_descriptions)}")
print(f"total description chars: {sum(len(d) for _, d in ba_descriptions)}")

# 3. Look for trigger/prompt sections: lines listing comma-separated tags
# Heuristic: find runs of comma-separated english words (prompt token style)
token_re = re.compile(r"([a-z_]{3,30}(?:\s[a-z_]{3,30}){0,5})")
token_counter = Counter()
for name, desc in ba_descriptions:
    # lowercase english segments
    for m in re.finditer(r"[a-z][a-z0-9_ ]{4,60}", desc.lower()):
        seg = m.group(0).strip()
        words = seg.split()
        if not 2 <= len(words) <= 8:
            continue
        # only keep if mostly short lowercase words (prompt-like), at least 2 words
        if all(3 <= len(w) <= 20 for w in words):
            token_counter[" ".join(words)] += 1

# Save top tokens
with open("/tmp/opencode/ba_tokens.txt", "w") as f:
    for tok, c in token_counter.most_common(3000):
        f.write(f"{c}\t{tok}\n")

with open("/tmp/opencode/ba_tags.txt", "w") as f:
    for tag, c in tag_counter.most_common(500):
        f.write(f"{c}\t{tag}\n")

print("top 40 model tags:")
for tag, c in tag_counter.most_common(40):
    print(f"  {c:4d}  {tag}")

print("top 60 repeated phrase tokens:")
for tok, c in token_counter.most_common(60):
    print(f"  {c:4d}  {tok}")
