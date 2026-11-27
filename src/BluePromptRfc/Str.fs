/// 文字列を扱うための部品。
module BluePromptRfc.Str

open System
open System.Text.RegularExpressions
open XParsec
open XParsec.CharParsers
open XParsec.Parsers

/// 空文字を、値を持たないケースとしてnullと一緒に受ける。
///
/// `match s with | null | "" -> ...`と直に書くと、
/// IONIDE-005がパターンマッチの展開した空文字との`=`を見て、
/// String.IsNullOrEmptyを使えという指摘を出す。
/// 分岐の形はmatchのままが読みやすいので、
/// 判定だけをString.IsNullOrEmptyでここへ閉じ込める。
let (|NullOrEmpty|NonEmpty|) (value: string) =
    if String.IsNullOrEmpty value then
        NullOrEmpty
    else
        NonEmpty value

/// 空文字を値が無いものとして読む。
let nonEmpty (value: string) : string option =
    match value with
    | NullOrEmpty -> None
    | NonEmpty value -> Some value

/// 空白の連なりを1つの空白へ潰して、前後の空白を落とす。
let squash (value: string) : string =
    Regex.Replace(value, @"\s+", " ").Trim()

/// 空白で区切った語の列。空の語は作らない。
let words (value: string) : string list =
    // 区切り文字に空の配列を渡すと空白で区切る。
    value.Split(Array.empty<char>, StringSplitOptions.RemoveEmptyEntries)
    |> List.ofArray

/// 区切り文字で分けて前後の空白を落とし、空になったものを除く。
let splitTrimmed (separators: char array) (value: string) : string list =
    value.Split(
        separators,
        StringSplitOptions.RemoveEmptyEntries ||| StringSplitOptions.TrimEntries
    )
    |> List.ofArray

let private htmlTagPattern = Regex "<[^>]+>"

let private htmlEntityPattern = Regex "&[a-z]+;|&#[0-9]+;"

/// HTMLのタグと実体参照を空白へ置き換える。
/// 語と語が繋がらないことだけを保証する粗い除去で、
/// LoRAの説明文からプロンプトらしい並びを拾う用途に使う。
let stripHtml (html: string) : string =
    htmlEntityPattern.Replace(htmlTagPattern.Replace(html, " "), " ")

/// ひらがなとカタカナの文字クラスの中身。
[<Literal>]
let private kanaRanges = @"\u3040-\u309F\u30A0-\u30FF"

/// CJK統合漢字の文字クラスの中身。
[<Literal>]
let private ideographRanges = @"\u4E00-\u9FFF"

let private kanaPattern = Regex("[" + kanaRanges + "]")

/// かなを1文字でも含むかどうか。
/// 漢字だけの並びは中国語訳なので、日本語の名前と見分けるのに使う。
let hasKana (value: string) : bool = kanaPattern.IsMatch value

let private cjkPattern = Regex("[" + kanaRanges + ideographRanges + "]")

/// かなか漢字を1文字でも含むかどうか。
let hasCjk (value: string) : bool = cjkPattern.IsMatch value

let private cjkRunPattern = Regex("[" + kanaRanges + ideographRanges + "]+")

/// かなと漢字が連なった部分を前から順に取り出す。
let cjkRuns (value: string) : string list =
    [ for run in cjkRunPattern.Matches value -> run.Value ]

/// タグの末尾に付く作品名。
/// `_(blue_archive)`か、空白を挟むこともある`(blue archive)`や`(blue_archive)`。
let private blueArchiveSuffix: Parse.TextParser<unit> =
    (pstring "_(blue_archive)" >>% ())
    <|> (Parse.blanks
         >>. Parse.openParen
         >>. pstring "blue"
         >>. anyOf "_ "
         >>. pstring "archive"
         >>. Parse.closeParen
         >>% ())

/// キャラクターのタグをsnake_caseの基底名へ揃える。
/// `Hina (Blue Archive)`も`hina_(blue_archive)`も`Kisaki (blue_archive)`も、
/// `hina`や`kisaki`になる。
/// 接尾辞の無いタグは小文字のsnake_caseにするだけ。
let baseTag (tag: string) : string =
    let lowered = tag.ToLowerInvariant().Trim()

    // 作品名が末尾に付いていなければ、どこでも成功しないので全体が名前になる。
    (Parse.before (blueArchiveSuffix .>> eof) lowered).Replace(' ', '_')
