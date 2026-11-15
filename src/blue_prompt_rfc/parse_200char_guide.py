"""Parse the 200-char LoRA guide article into per-character prompt lists.

The article is Civitai article 4893, the 200-char Blue Archive LoRA
'Comprehensive Guide'.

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

Input: data/raw/civitai_article_4893.html (the article page, saved by
    `fetch-guide-article`), data/ba_char_list.json
Output: data/ba_200char_prompts.json (see `blue_prompt_rfc.models.GuideCharacter`)
"""

import re
import urllib.parse
from dataclasses import dataclass
from pathlib import Path
from typing import cast

from blue_prompt_rfc.jsonio import read_json, write_json
from blue_prompt_rfc.models import CharListEntry, GuideCharacter
from blue_prompt_rfc.paths import Paths
from blue_prompt_rfc.text import CJK_CLASS, KANA_CLASS, base_tag, squash_spaces
from blue_prompt_rfc.web import get_text

ARTICLE_URL = "https://civitai.com/articles/4893"
RAW_NAME = "civitai_article_4893.html"

TRIGGER_SUFFIX = "_(blue_archive)"
WIKI_LINK_RE = re.compile(
    r'<a[^>]*href="https://danbooru\.donmai\.us/wiki_pages/([^"]*)"[^>]*>(.*?)</a>', re.S
)
SCHOOL_RE = re.compile(r"<h3[^>]*>(.*?)</h3>", re.S)
CLUB_RE = re.compile(r"<p>\s*<a[^>]*>\s*<strong>([^<]+)</strong>\s*</a>\s*</p>", re.S)
PROMPT_RE = re.compile(r"<pre>\s*<code>(.*?)</code>\s*</pre>", re.S)
# <p> must not also match <pre>; require '>' or whitespace after 'p'.
PARA_RE = re.compile(r"<p(?:\s[^>]*)?>(.*?)</p>", re.S)
KANA_RE = re.compile(KANA_CLASS)
CJK_RUN_RE = re.compile(CJK_CLASS + "+")
NOTE_RE = re.compile(r"^(.*?)\s*[（(]([?!-])[)）]\s*$")  # noqa: RUF001
ESCAPE_RE = re.compile(r"\\(u([0-9a-fA-F]{4})|.)")
ESCAPES = {"n": "\n", "t": "\t", "r": "\r", '"': '"', "\\": "\\"}


def unescape_once(s: str) -> str:
    """Undo one level of JSON string escaping."""

    def sub(m: re.Match[str]) -> str:
        if (hex4 := m.group(2)) is not None:
            return chr(int(hex4, 16))
        return ESCAPES.get(m.group(1), m.group(1))

    return ESCAPE_RE.sub(sub, s)


def clean(s: str) -> str:
    s = re.sub(r"<[^>]+>", "", s)
    return squash_spaces(s.replace("&amp;", "&").replace("&quot;", '"'))


def extract_japanese(text: str) -> str | None:
    """Pick the CJK run that contains kana (the Japanese name), else the first run."""
    runs: list[str] = CJK_RUN_RE.findall(text)
    return next((r for r in runs if KANA_RE.search(r)), runs[0] if runs else None)


def detect_costume(prompt: str, base: str) -> str:
    """Infer the costume version from the prompt's version trigger tag."""
    m = re.search(re.escape(base) + r"_\(([^)]+)\)_\(blue_archive\)", prompt)
    return m.group(1) if m else "normal"


@dataclass(frozen=True)
class School:
    name: str


@dataclass(frozen=True)
class Club:
    name: str


@dataclass(frozen=True)
class NameLine:
    base: str
    romaji: str
    japanese: str | None
    note: str | None


@dataclass(frozen=True)
class Prompt:
    text: str


Token = School | Club | NameLine | Prompt


def parse_name_line(inner: str) -> NameLine | None:
    """Parse the inside of a <p> that may be a character name line."""
    if "<strong>" in inner:
        return None
    lm = WIKI_LINK_RE.search(inner)
    if not lm:
        return None
    url_tag = urllib.parse.unquote(lm.group(1).strip())
    if not url_tag.lower().endswith(TRIGGER_SUFFIX):
        return None  # not a character wiki link
    tag = url_tag[: -len(TRIGGER_SUFFIX)].strip()
    if not tag:
        return None
    tail = squash_spaces(re.sub(r"<[^>]+>", " ", inner[lm.end() :]))
    tail = re.sub(r"^/\s*", "", tail).strip()
    note = None
    if nm := NOTE_RE.match(tail):
        tail, note = nm.group(1).strip(), nm.group(2)
    return NameLine(tag.lower().replace(" ", "_"), clean(lm.group(2)), extract_japanese(tail), note)


def tokenize(body: str) -> list[Token]:
    """School / club headings, name lines and prompts in document order."""
    found: list[tuple[int, Token]] = []
    found += [(m.start(), School(clean(m.group(1)))) for m in SCHOOL_RE.finditer(body)]
    found += [(m.start(), Club(m.group(1).strip())) for m in CLUB_RE.finditer(body)]
    for m in PARA_RE.finditer(body):
        if (line := parse_name_line(m.group(1))) is not None:
            found.append((m.start(), line))
    found += [(m.start(), Prompt(m.group(1))) for m in PROMPT_RE.finditer(body)]
    found.sort(key=lambda t: t[0])
    return [t for _, t in found]


def merge_tokens(tokens: list[Token]) -> list[GuideCharacter]:
    by_base: dict[str, GuideCharacter] = {}
    school: str | None = None
    section: str | None = None
    current: GuideCharacter | None = None

    for token in tokens:
        match token:
            case School(name=name):
                school, section, current = name, None, None
            case Club(name=name):
                section, current = name, None
            case NameLine(base=base, romaji=romaji, japanese=japanese, note=note):
                rec = by_base.get(base)
                if rec is None:
                    rec = by_base[base] = {
                        "character": romaji,
                        "japanese": japanese,
                        "note": note,
                        "school": school,
                        "section": section,
                        "base_tag": base,
                        "costumes": [],
                    }
                else:
                    # A duplicate mention supplements the missing metadata.
                    if note and not rec["note"]:
                        rec["note"] = note
                    if japanese and not rec["japanese"]:
                        rec["japanese"] = japanese
                    if romaji and (
                        not rec["character"] or romaji.lower() != rec["character"].lower()
                    ):
                        rec["character"] = romaji
                    if not rec["school"]:
                        rec["school"], rec["section"] = school, section
                current = rec
            case Prompt(text=text):
                prompt = squash_spaces(text.replace("\\", "")).rstrip(",")
                if current is None or not prompt:
                    continue
                current["costumes"].append(
                    {
                        "costume": detect_costume(prompt, current["base_tag"]),
                        "prompt": prompt,
                        "tags": [t.strip() for t in prompt.split(",") if t.strip()],
                    }
                )
    return list(by_base.values())


def backfill_names(chars: list[GuideCharacter], charlist: list[CharListEntry]) -> None:
    """Fill missing names of link-only name lines from the danbooru char list."""
    japanese = {base_tag(e["tag"]): j for e in charlist if (j := e["japanese"])}
    display = {base_tag(e["tag"]): d for e in charlist if (d := e["display"])}
    for rec in chars:
        base = rec["base_tag"]
        rec["japanese"] = rec["japanese"] or japanese.get(base, rec["japanese"])
        rec["character"] = rec["character"] or display.get(base, rec["character"])


def parse_article(raw: str) -> list[GuideCharacter]:
    return merge_tokens(tokenize(unescape_once(unescape_once(raw))))


def fetch(paths: Paths) -> None:
    """Save the article page as the raw input of `run`."""
    out_path = paths.raw_file(RAW_NAME)
    out_path.parent.mkdir(parents=True, exist_ok=True)
    out_path.write_text(get_text(ARTICLE_URL), encoding="utf-8")
    print(f"saved {out_path}")


def run(paths: Paths, article: Path | None = None) -> None:
    raw = (article or paths.raw_file(RAW_NAME)).read_text(encoding="utf-8", errors="replace")
    chars = parse_article(raw)
    backfill_names(
        chars, cast(list[CharListEntry], read_json(paths.data_file("ba_char_list.json")))
    )
    out_path = paths.data_file("ba_200char_prompts.json")
    write_json(out_path, chars)

    n_cost = sum(len(c["costumes"]) for c in chars)
    n_noprompt = sum(1 for c in chars if not c["costumes"])
    n_nojp = sum(1 for c in chars if not c["japanese"])
    n_noschool = sum(1 for c in chars if not c["school"])
    print(f"parsed {len(chars)} characters, {n_cost} costume prompts")
    print(f"no prompt: {n_noprompt}, no japanese: {n_nojp}, no school: {n_noschool}")
    print(f"-> {out_path}")
    for c in chars[:6]:
        print(
            f"  {str(c['character'])[:22]:22} school={str(c['school'])[:18]:18} "
            f"costumes={[x['costume'] for x in c['costumes']]}"
        )
