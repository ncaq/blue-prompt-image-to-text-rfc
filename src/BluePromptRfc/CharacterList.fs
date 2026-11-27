/// danbooruのwiki「list_of_blue_archive_characters」の解析。
///
/// ブルーアーカイブの全てのキャラクターを載せた、頻繁に更新される正規の一覧で、
/// 学校と部活の見出しの下に、1人ずつ次の形で並んでいる。
///
///     * [[Tag (Blue Archive)|]] / 日本語名
module BluePromptRfc.CharacterList

open System.Text.RegularExpressions

/// 一覧の1人分。
type Entry =
    {
        /// 所属する学校。3階層目までの見出し。
        School: string option
        /// 所属する部活。それより深い見出し。
        Section: string option
        /// danbooruのキャラクターのタグ。
        Tag: string
        /// リンクの表示名として書かれたフルネームのローマ字。
        Display: string option
        Japanese: string option
    }

/// wikiページのJSON。本文だけを読む。
type WikiPage = { Body: string }

/// 見出しの行。
///
///     h3#feds. General Student Council
///     h5#foreclosure. [[Foreclosure Task Force (blue archive)|]] [tn]...[/tn]
let private headingPattern = Regex @"^h(\d)#\S+\.\s*(.+)$"

/// キャラクターの行。
///
///     * [[Hoshino (Blue Archive)|Takanashi Hoshino]] / 小鳥遊 ホシノ
///     * [[Sensei (Blue Archive)|]] / 先生
///     * [[Pandemonium Society Member (blue archive)|]]
let private characterPattern =
    Regex @"^\s*\*\s*\[\[([^\]|]+)(?:\|([^\]]*))?\]\]\s*(?:/\s*(.*?))?\s*$"

let private linkPattern = Regex @"^\[\[([^\]|]+)(?:\|[^\]]*)?\]\]$"

let private translatorNotePattern = Regex @"\[tn\].*?\[/tn\]"

/// この階層までの見出しを学校とし、それより深い見出しを部活とする。
[<Literal>]
let private schoolLevel = 3

/// 見出しから訳注とリンクの記法を取り除く。
let headingTitle (raw: string) : string =
    match translatorNotePattern.Replace(raw.Trim(), "").Trim() with
    | Str.Matched linkPattern [ target ] -> target.Trim()
    | title -> title

/// 空白だけの文字列を値が無いものとして読む。
let private blankToNone (value: string) : string option = Str.nonEmpty (value.Trim())

/// 重複も含めて、全てのキャラクターを文書の順に並べる。
let parse (body: string) : Entry list =
    let step (school: string option, section: string option, entries: Entry list) (line: string) =
        match line with
        | Str.Matched headingPattern [ level; title ] ->
            if int level <= schoolLevel then
                Some(headingTitle title), None, entries
            else
                school, Some(headingTitle title), entries
        | Str.Matched characterPattern [ tag; display; japanese ] when
            not (System.String.IsNullOrWhiteSpace tag)
            ->
            school,
            section,
            { School = school
              Section = section
              Tag = tag.Trim()
              Display = blankToNone display
              Japanese = blankToNone japanese }
            :: entries
        | _ -> school, section, entries

    let _, _, entries =
        body.Replace("\r", "").Split '\n'
        |> Array.map _.TrimEnd()
        |> Array.fold step (None, None, [])

    List.rev entries

/// 同じタグが複数回現れた時は、最初の1件だけを残す。
let dedupe (entries: Entry list) : Entry list = List.distinctBy _.Tag entries
