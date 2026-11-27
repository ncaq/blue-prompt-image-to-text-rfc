/// Anima系のブルーアーカイブのキャラクターLoRAの説明文を構造化する。
///
/// Anima系のLoRAの説明文は、
/// 人物に固有のタグ(Identity tags)と通常衣装のタグ(Canon outfit)を分けて書く、
/// 共通の書式に従っている。
/// HTMLを除いて空白を潰すと、次のように見出しの付いた項目が1行に並ぶ。
///
///     Character LoRA (v1) for the Anima model family.
///     Trained on 212 curated solo images with danbooru-tag captions (4 epochs, 1316 steps).
///     Trigger: hina (blue archive)
///     Identity tags (usually appear on their own): long hair, horns, purple eyes
///     Canon outfit (add these to reproduce it): long sleeves, dress, black gloves
///     Recommended weight: 0.7 to 0.9 (0.8 default).
///     Trained on anima-base-v1.0 (Anima family).
///
/// 項目の並びや前後の文は決まっていないものとして、項目ごとに説明文の中から探して読む。
module BluePromptRfc.AnimaLora

open System
open XParsec
open XParsec.CharParsers
open XParsec.Parsers

/// 説明文から読めたLoRA1件分。
type Lora =
    {
        /// Civitaiのモデルのid。
        Id: int
        /// Civitaiのモデルの名前。
        Name: string
        /// キャラクターのローマ字の名前。
        Romaji: string
        Japanese: string option
        Trigger: string option
        /// 人物に固有のタグ。空白区切りの名前のまま。
        Identity: string list
        /// 通常衣装のタグ。空白区切りの名前のまま。
        Outfit: string list
        /// 推奨するウェイトの範囲。
        Weight: string option
        /// 推奨するウェイトの既定値。
        WeightDefault: string option
        /// 学習に使った画像の枚数。
        Images: int option
        Epochs: int option
        Steps: int option
        /// 学習の土台にしたモデル。
        TrainedOn: string option
    }

/// 項目の値。次の項目の見出しの手前か、説明文の終わりまで続く。
let private value: Parse.TextParser<string> =
    let nextLabel =
        anyString [ "Identity tags"; "Canon outfit"; "Recommended weight"; "Trained on" ]

    Parse.blanks
    >>. Parse.textBefore (Parse.blanks >>. ((nextLabel >>% ()) <|> eof))

/// トリガーワード。
let private trigger: Parse.TextParser<string> = pstring "Trigger:" >>. value

/// タグの並びの項目。見出しは名前の後ろへ補足の括弧を挟んで、コロンで終わる。
///
///     Identity tags (usually appear on their own): long hair, horns, purple eyes
let private tagList (name: string) : Parse.TextParser<string> =
    pstring name >>. skipManySatisfies (fun c -> c <> ':') >>. pchar ':' >>. value

/// 小数。`0.8`のような、数字と小数点の並び。
/// 文末のピリオドを取り込まないように、ピリオドは数字が続く時だけ小数点として読む。
let private decimalNumber: Parse.TextParser<unit> =
    skipMany1Satisfies isDigit
    >>. skipMany (pchar '.' >>. skipMany1Satisfies isDigit)

[<Literal>]
let private weightLabel = "Recommended weight:"

/// 推奨するウェイトの範囲。`0.7 to 0.9`か、単独の`0.8`。
let private weightRange: Parse.TextParser<string> =
    pstring weightLabel
    >>. Parse.blanks
    >>. Parse.matched (
        decimalNumber
        >>. optional (Parse.blanks >>. pstring "to" >>. Parse.blanks >>. decimalNumber)
    )

/// 推奨するウェイトの既定値。範囲の後ろの括弧に`(0.8 default)`と書かれる。
let private weightDefault: Parse.TextParser<string> =
    pstring weightLabel
    >>. skipManySatisfies (fun c -> c <> '(')
    >>. pchar '('
    >>. Parse.blanks
    >>. Parse.matched decimalNumber
    .>> Parse.blanks1
    .>> pstring "default"

/// 学習に使った画像の枚数。
let private images: Parse.TextParser<int> =
    pstring "Trained on " >>. Parse.natural .>> pstring " curated solo images"

/// 学習のエポック数とステップ数。
let private training: Parse.TextParser<int * int> =
    Parse.natural .>> pstring " epochs," .>> Parse.blanks .>>. Parse.natural
    .>> pstring " steps"
    |>> fun struct (epochs, steps) -> epochs, steps

/// 学習の土台にしたモデル。`anima-base-v1.0`のように版の番号で終わる。
let private baseModel: Parse.TextParser<string> =
    pstring "Trained on "
    >>. Parse.matched (
        pstring "anima-base"
        >>. skipManySatisfies (fun c -> c <> '.' && c <> '(' && c <> ')')
        >>. skipMany1 (pchar '.' >>. skipMany1Satisfies isDigit)
    )

/// 名前の末尾に付く作品名。「 - Blue Archive (ブルアカ)」のように書かれる。
let private titleSuffix: Parse.TextParser<unit> =
    Parse.blanks >>. pchar '-' >>. Parse.blanks >>. stringCIReturn "Blue Archive" ()

/// タグの並びを分ける。区切りは半角のカンマと読点。
let splitTags (tags: string) : string list = Str.splitTrimmed [| ','; '、' |] tags

/// Anima系の共通の書式で書かれた説明文かどうか。
let private isStructured (description: string) : bool =
    [ "Anima model family"; "Identity tags"; "Canon outfit" ]
    |> List.forall (fun marker -> description.Contains(marker, StringComparison.Ordinal))

/// モデルの名前から、ローマ字の名前と日本語の名前を読む。
///
///     'Aris (Blue Archive) (天童アリス)'                   -> ('Aris', Some '天童アリス')
///     'Sorasaki Hina (空崎ヒナ) - Blue Archive (ブルアカ)' -> ('Sorasaki Hina', Some '空崎ヒナ')
let parseName (name: string) : string * string option =
    let withoutTitle = (Parse.before titleSuffix name).Trim()

    // ローマ字の名前は最初の括弧より前の部分。括弧から始まる名前は全体をそのまま使う。
    let romaji =
        Str.nonEmpty ((Parse.before Parse.openParen withoutTitle).Trim())
        |> Option.defaultValue withoutTitle

    // 日本語の名前は、かなか漢字を含む最初の括弧の中身。
    let japanese =
        Parse.searchAll Parse.inParens name
        |> List.tryFind Str.hasCjk
        |> Option.map _.Trim()

    romaji, japanese

/// HTMLを除いて空白を潰した説明文から、LoRAの内容を読む。
let parseDescription (id: int) (name: string) (description: string) : Lora =
    let romaji, japanese = parseName name

    /// 説明文の中から項目を探して読む。
    let find (parser: Parse.TextParser<'T>) : 'T option = Parse.search parser description

    let tags (name: string) : string list =
        find (tagList name)
        |> Option.map (fun tags -> splitTags (tags.TrimEnd('.', ' ')))
        |> Option.defaultValue []

    let training = find training

    { Id = id
      Name = name
      Romaji = romaji
      Japanese = japanese
      Trigger = find trigger |> Option.map _.TrimEnd('.')
      Identity = tags "Identity tags"
      Outfit = tags "Canon outfit"
      Weight = find weightRange
      WeightDefault = find weightDefault
      Images = find images
      Epochs = training |> Option.map fst
      Steps = training |> Option.map snd
      TrainedOn = find baseModel }

/// モデルがAnima系の共通の書式の説明文を持つなら、その内容を読む。
let parseModel (model: Civitai.Model) : Lora option =
    let description = Str.squash (Str.stripHtml model.Description)

    if isStructured description then
        Some(parseDescription model.Id model.Name description)
    else
        None

/// 全ての検索の結果から、Anima系のLoRAをローマ字の名前の順に並べる。
/// 複数の検索に現れたモデルは1件にまとめる。
let parseModels (models: Civitai.Models) : Lora list =
    Civitai.queries models
    |> List.concat
    |> List.distinctBy _.Id
    |> List.choose parseModel
    |> List.sortBy _.Romaji.ToLowerInvariant()
