/// 文字列を扱うための部品。
module BluePromptRfc.Str

open System
open System.Text.RegularExpressions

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

/// 正規表現が一致した時に、全体の一致を除いた各グループの文字列を取り出す。
/// 一致に加わらなかった省略可能なグループは空文字になる。
[<return: Struct>]
let (|Matched|_|) (pattern: Regex) (input: string) : string list voption =
    let matched = pattern.Match input

    if matched.Success then
        ValueSome [ for group in Seq.tail matched.Groups -> group.Value ]
    else
        ValueNone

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

[<Literal>]
let private blueArchiveSuffix = "_(blue_archive)"

/// 括弧は全角で書かれることもあるので、全角括弧(U+FF08とU+FF09)も受ける。
let private blueArchiveBracketPattern =
    Regex @"^(.*?)\s*[(\uFF08]blue[_ ]archive[)\uFF09]$"

/// キャラクターのタグをsnake_caseの基底名へ揃える。
/// `Hina (Blue Archive)`も`hina_(blue_archive)`も`Kisaki (blue_archive)`も、
/// `hina`や`kisaki`になる。
/// 接尾辞の無いタグは小文字のsnake_caseにするだけ。
let baseTag (tag: string) : string =
    let lowered = tag.ToLowerInvariant().Trim()

    let stripped =
        if lowered.EndsWith(blueArchiveSuffix, StringComparison.Ordinal) then
            lowered.Substring(0, lowered.Length - blueArchiveSuffix.Length)
        else
            lowered

    let name =
        match stripped with
        | Matched blueArchiveBracketPattern [ name ] -> name
        | name -> name

    name.Replace(' ', '_')
