"""Parse the 200-char Blue Archive LoRA 'Comprehensive Guide' (Civitai
article 4893) into per-character prompt lists.

The article page embeds its HTML body double-escaped (JSON string escape
applied twice). Unescape twice, then parse in document order:

    h3 ... <a ...><strong>School</strong></a>    (school heading)
    <p><a ...><strong>Club</strong></a></p>      (club heading)
    <p><a href="https://danbooru.donmai.us/wiki_pages/<tag>_(blue_archive)">
        Romaji Name</a> / 日本語名 (note)</p>    (name line)
    <pre><code>base_\\(blue_archive\\),1girl,...</code></pre>
    <hr />
    <pre><code>1girl,...,base_\\(version\\)_\\(blue_archive\\),...</code></pre>

Every real character name line contains a danbooru wiki link to
`<tag>_(blue_archive)`, which is the anchor: the tag in the URL is the
character's base trigger tag. Header prose, legend lines and the
trigger-word list (which has no wiki links) are therefore excluded
automatically.

Name-line tail shapes after the link:
    / 空崎 ヒナ (-)
    / 空崎 ヒナ
    アロナ 阿罗娜            (Japanese + Chinese, no slash)
    (empty: link only)

The Japanese name is the CJK run that contains kana; pure-hanzi runs
are Chinese translations and are skipped.

Each <pre><code> is one costume's prompt. The costume is inferred from
the version trigger tag inside the prompt:
    - only base_(blue_archive)        -> "normal"
    - base_(version)_(blue_archive)   -> that version name

School/section is taken from the article's own heading order. The
article lists every character twice (once in the "character list"
section and once in the school/club section), so mentions are merged
by base tag: the first occurrence sets school/section and the second
supplements note/japanese.

Input: the saved HTML page of https://civitai.com/articles/4893 (not committed),
        data/ba_char_list.json
Output: data/ba_200char_prompts.json
    [{character, japanese, note, school, section, base_tag,
        costumes: [{costume, prompt, tags}]}, ...]

Usage: parse_200char_guide.py ARTICLE_HTML
"""

import json
import re
import sys
import urllib.parse
from pathlib import Path
from typing import Any

DATA = Path(__file__).resolve().parent.parent / "data"
CHARDATA = DATA / "ba_char_list.json"
OUT = DATA / "ba_200char_prompts.json"

WIKI_LINK_RE = re.compile(
    r'<a[^>]*href="https://danbooru\.donmai\.us/wiki_pages/([^"]*)"'
    r"[^>]*>(.*?)</a>",
    re.S,
)
SCHOOL_RE = re.compile(r"<h3[^>]*>(.*?)</h3>", re.S)
CLUB_RE = re.compile(r"<p>\s*<a[^>]*>\s*<strong>([^<]+)</strong>\s*</a>\s*</p>", re.S)
PROMPT_RE = re.compile(r"<pre>\s*<code>(.*?)</code>\s*</pre>", re.S)
# note: <p> must not also match <pre>; require '>' or whitespace after 'p'
PARA_RE = re.compile(r"<p(?:\s[^>]*)?>(.*?)</p>", re.S)
KANA = re.compile(r"[\u3040-\u309F\u30A0-\u30FF]")
CJK_RUN = re.compile(r"[\u3040-\u30FF\u4E00-\u9FFF]+")
NOTE_RE = re.compile(r"^(.*?)\s*[（(]([?!-])[)）]\s*$")  # noqa: RUF001


ESCAPES = {"n": "\n", "t": "\t", "r": "\r", '"': '"', "\\": "\\"}


def unescape_once(s: str) -> str:
    def sub(m: re.Match[str]) -> str:
        hex4 = m.group(2)
        if hex4 is not None:
            return chr(int(hex4, 16))
        return ESCAPES.get(m.group(1), m.group(1))

    return re.sub(r"\\(u([0-9a-fA-F]{4})|.)", sub, s)


def get_article_html(raw_path: Path) -> str:
    raw = raw_path.read_text(encoding="utf-8", errors="replace")
    return unescape_once(unescape_once(raw))


def clean(s: str) -> str:
    s = re.sub(r"<[^>]+>", "", s)
    s = s.replace("&amp;", "&").replace("&quot;", '"')
    return re.sub(r"\s+", " ", s).strip()


def extract_japanese(text: str) -> str | None:
    """Pick the CJK run that contains kana (the Japanese name)."""
    runs: list[str] = CJK_RUN.findall(text)
    for run in runs:
        if KANA.search(run):
            return run
    if runs:
        return runs[0]
    return None


def detect_costume(clean_prompt: str, base_tag: str) -> str:
    """Infer the costume version from the prompt's version trigger tag."""
    m = re.search(re.escape(base_tag) + r"_\(([^)]+)\)_\(blue_archive\)", clean_prompt)
    if m:
        return m.group(1)
    return "normal"


def main() -> None:
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    body = get_article_html(Path(sys.argv[1]))

    # Document-order tokens: school / club / name / prompt
    tokens: list[tuple[int, str, Any]] = []
    for m in SCHOOL_RE.finditer(body):
        tokens.append((m.start(), "school", clean(m.group(1))))
    for m in CLUB_RE.finditer(body):
        tokens.append((m.start(), "club", m.group(1).strip()))
    for m in PARA_RE.finditer(body):
        inner = m.group(1)
        if "<strong>" in inner:
            continue
        lm = WIKI_LINK_RE.search(inner)
        if not lm:
            continue
        urltag = urllib.parse.unquote(lm.group(1).strip())
        if not urltag.lower().endswith("_(blue_archive)"):
            continue  # not a character wiki link
        tag = urltag[: -len("_(blue_archive)")].strip()
        if not tag:
            continue
        romaji = clean(lm.group(2))
        tail = inner[lm.end() :]
        tail = re.sub(r"<[^>]+>", " ", tail)
        tail = re.sub(r"\s+", " ", tail).strip()
        tail = re.sub(r"^/\s*", "", tail).strip()
        note = None
        nm = NOTE_RE.match(tail)
        if nm:
            tail = nm.group(1).strip()
            note = nm.group(2)
        japanese = extract_japanese(tail)
        tokens.append((m.start(), "name", (tag, romaji, japanese, note)))
    for m in PROMPT_RE.finditer(body):
        tokens.append((m.start(), "prompt", m.group(1)))
    tokens.sort(key=lambda t: t[0])

    by_base: dict[str, dict[str, Any]] = {}
    order: list[str] = []
    school: str | None = None
    section: str | None = None
    cur_base: str | None = None

    for _pos, kind, payload in tokens:
        if kind == "school":
            school = payload
            section = None
            cur_base = None
            continue
        if kind == "club":
            section = payload
            cur_base = None
            continue
        if kind == "name":
            tag, romaji, japanese, note = payload
            base_tag = tag.lower().replace(" ", "_")
            rec = by_base.get(base_tag)
            if rec is None:
                rec = {
                    "character": romaji,
                    "japanese": japanese,
                    "note": note,
                    "school": school,
                    "section": section,
                    "base_tag": base_tag,
                    "costumes": [],
                }
                by_base[base_tag] = rec
                order.append(base_tag)
            else:
                # duplicate mention: keep richer metadata
                if note and not rec["note"]:
                    rec["note"] = note
                if japanese and not rec["japanese"]:
                    rec["japanese"] = japanese
                if romaji and (not rec["character"] or romaji.lower() != rec["character"].lower()):
                    rec["character"] = romaji
                if not rec["school"]:
                    rec["school"] = school
                    rec["section"] = section
            cur_base = base_tag
            continue
        if kind == "prompt" and cur_base:
            prompt = payload.replace("\\", "")
            prompt = re.sub(r"\s+", " ", prompt).strip().rstrip(",")
            if not prompt:
                continue
            tags = [t.strip() for t in prompt.split(",") if t.strip()]
            rec = by_base[cur_base]
            costume = detect_costume(prompt, rec["base_tag"])
            rec["costumes"].append({"costume": costume, "prompt": prompt, "tags": tags})

    chars = [by_base[b] for b in order]

    # Backfill japanese names from the danbooru char list for name lines
    # that had no Japanese tail (link-only mentions).
    charlist = json.loads(CHARDATA.read_text(encoding="utf-8"))
    jp_by_base: dict[str, str] = {}
    disp_by_base: dict[str, str] = {}
    for e in charlist:
        m = re.match(r"^(.*?)\s*\(blue archive\)$", e["tag"].lower(), flags=re.IGNORECASE)
        base = (m.group(1) if m else e["tag"].lower()).replace(" ", "_")
        if e.get("japanese"):
            jp_by_base[base] = e["japanese"]
        if e.get("display"):
            disp_by_base[base] = e["display"]
    for rec in chars:
        base = rec["base_tag"]
        if not rec["japanese"] and base in jp_by_base:
            rec["japanese"] = jp_by_base[base]
        if not rec["character"] and base in disp_by_base:
            rec["character"] = disp_by_base[base]

    n_chars = len(chars)
    n_cost = sum(len(c["costumes"]) for c in chars)
    n_noprompt = sum(1 for c in chars if not c["costumes"])
    n_nojp = sum(1 for c in chars if not c["japanese"])
    n_noschool = sum(1 for c in chars if not c["school"])
    with OUT.open("w", encoding="utf-8") as f:
        json.dump(chars, f, ensure_ascii=False, indent=2)
        f.write("\n")
    print(f"parsed {n_chars} characters, {n_cost} costume prompts")
    print(f"no prompt: {n_noprompt}, no japanese: {n_nojp}, no school: {n_noschool}")
    print(f"-> {OUT}")
    for c in chars[:6]:
        print(
            f"  {str(c['character'])[:22]:22} "
            f"school={str(c['school'])[:18]:18} "
            f"costumes={[x['costume'] for x in c['costumes']]}"
        )


if __name__ == "__main__":
    main()
