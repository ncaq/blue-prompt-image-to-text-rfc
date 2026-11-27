/// danbooruのwiki「list_of_blue_archive_characters」の解析。
///
/// ブルーアーカイブの全てのキャラクターを載せた、頻繁に更新される正規の一覧で、
/// 学校と部活の見出しの下に、1人ずつ次の形で並んでいる。
///
///     * [[Tag (Blue Archive)|]] / 日本語名
module BluePromptRfc.CharacterList

open System
open XParsec
open XParsec.CharParsers
open XParsec.Parsers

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

/// wikiのリンクの、リンク先と表示名。表示名は省略されるか空のことがある。
///
///     [[Hoshino (Blue Archive)|Takanashi Hoshino]]
///     [[Sensei (Blue Archive)|]]
let private wikiLink: Parse.TextParser<string * string> =
    pstring "[[" >>. many1Chars (satisfy (fun c -> c <> ']' && c <> '|'))
    .>>. (pchar '|' >>. manyChars (satisfy (fun c -> c <> ']')) <|>% "")
    .>> pstring "]]"
    |>> fun struct (target, display) -> target, display

/// 見出しの行の、階層と題名。階層とアンカーの後ろへ題名が続く。
///
///     h3#feds. General Student Council
///     h5#foreclosure. [[Foreclosure Task Force (blue archive)|]] [tn]...[/tn]
let private heading: Parse.TextParser<int * string> =
    pchar 'h' >>. Parse.matched digit
    .>> pchar '#'
    .>> skipMany1Satisfies (fun c -> c <> '.' && not (Char.IsWhiteSpace c))
    .>> pchar '.'
    .>> Parse.blanks
    .>>. many1Chars anyChar
    |>> fun struct (level, title) -> int level, title

/// キャラクターの行の、リンクと日本語の名前。日本語の名前は斜線の後ろに続き、省略されることがある。
///
///     * [[Hoshino (Blue Archive)|Takanashi Hoshino]] / 小鳥遊 ホシノ
///     * [[Pandemonium Society Member (blue archive)|]]
let private character: Parse.TextParser<(string * string) * string> =
    Parse.blanks >>. pchar '*' >>. Parse.blanks >>. wikiLink .>> Parse.blanks
    .>>. (pchar '/' >>. Parse.rest <|>% "")
    |>> fun struct (link, japanese) -> link, japanese

/// 訳注。`[tn]`と`[/tn]`で囲まれる。
let private translatorNote: Parse.TextParser<string> =
    pstring "[tn]" >>. Parse.textUntil (pstring "[/tn]") |>> fst

/// この階層までの見出しを学校とし、それより深い見出しを部活とする。
[<Literal>]
let private schoolLevel = 3

/// 見出しから訳注とリンクの記法を取り除く。
let headingTitle (raw: string) : string =
    let title = (Parse.remove translatorNote raw).Trim()

    Parse.whole wikiLink title
    |> Option.map (fun (target, _) -> target.Trim())
    |> Option.defaultValue title

/// 空白だけの文字列を値が無いものとして読む。
let private blankToNone (value: string) : string option = Str.nonEmpty (value.Trim())

/// 重複も含めて、全てのキャラクターを文書の順に並べる。
let parse (body: string) : Entry list =
    let step (school: string option, section: string option, entries: Entry list) (line: string) =
        match Parse.whole heading line, Parse.whole character line with
        | Some(level, title), _ when level <= schoolLevel -> Some(headingTitle title), None, entries
        | Some(_, title), _ -> school, Some(headingTitle title), entries
        | None, Some((tag, display), japanese) ->
            match blankToNone tag with
            | Some tag ->
                school,
                section,
                { School = school
                  Section = section
                  Tag = tag
                  Display = blankToNone display
                  Japanese = blankToNone japanese }
                :: entries
            | None -> school, section, entries
        | None, None -> school, section, entries

    let _, _, entries =
        body.Replace("\r", "").Split '\n'
        |> Array.map _.TrimEnd()
        |> Array.fold step (None, None, [])

    List.rev entries

/// 同じタグが複数回現れた時は、最初の1件だけを残す。
let dedupe (entries: Entry list) : Entry list = List.distinctBy _.Tag entries

/// danbooruの検索に使える形のタグ。
/// 一覧は`Hina (Blue Archive)`のように書くが、タグの実体は`hina_(blue_archive)`。
let danbooruTag (entry: Entry) : string =
    entry.Tag.Trim().ToLowerInvariant().Replace(' ', '_')
