/// Anima系のブルーアーカイブのキャラクターLoRAの説明文を構造化する。
///
/// Anima系のLoRAの説明文は、
/// 人物に固有のタグ(Identity tags)と通常衣装のタグ(Canon outfit)を分けて書く、
/// 共通の書式に従っている。
module BluePromptRfc.AnimaLora

open System
open System.Text.RegularExpressions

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

let private identityPattern =
    Regex(
        @"Identity tags[^:]*:\s*(.+?)(?:\s+Canon outfit|\s*Recommended|$)",
        RegexOptions.Singleline
    )

let private outfitPattern =
    Regex(@"Canon outfit[^:]*:\s*(.+?)(?:\s*Recommended|$)", RegexOptions.Singleline)

let private triggerPattern = Regex @"Trigger:\s*(.+?)(?:Identity|Canon|$)"

let private weightPattern =
    Regex @"Recommended weight:\s*([\d.]+(?:\s*to\s*[\d.]+)?)"

let private weightDefaultPattern =
    Regex @"Recommended weight:[^(]*\(\s*([\d.]+)\s+default"

let private imagesPattern = Regex @"Trained on (\d+) curated solo images"

let private epochsStepsPattern = Regex @"(\d+) epochs,\s*(\d+) steps"

/// 文末のピリオドを取り込まないように、バージョンは数字で終わるものとする。
let private trainedOnPattern = Regex @"Trained on (anima-base[^.()]*\.[\d.]*\d)"

/// 末尾に付く「 - Blue Archive (ブルアカ)」のような作品名。
let private titleSuffixPattern =
    Regex(@"\s*-\s*Blue Archive.*$", RegexOptions.IgnoreCase ||| RegexOptions.CultureInvariant)

/// 最初の括弧より前の部分。括弧は全角(U+FF08)でも書かれる。
let private romajiPattern = Regex @"^[^(\uFF08]+"

/// 括弧の中身。
let private bracketPattern = Regex @"[\uFF08(]([^)\uFF09]+)[)\uFF09]"

/// タグの並びを分ける。区切りは半角のカンマと読点。
let splitTags (tags: string) : string list = Str.splitTrimmed [| ','; '、' |] tags

/// Anima系の共通の書式で書かれた説明文かどうか。
let private isStructured (description: string) : bool =
    [ "Anima model family"; "Identity tags"; "Canon outfit" ]
    |> List.forall (fun marker -> description.Contains(marker, StringComparison.Ordinal))

/// パターンの最初のグループ。一致しなければNone。
let private capture (pattern: Regex) (text: string) : string option =
    match text with
    | Str.Matched pattern (first :: _) -> Some first
    | _ -> None

/// モデルの名前から、ローマ字の名前と日本語の名前を読む。
///
///     'Aris (Blue Archive) (天童アリス)'                   -> ('Aris', Some '天童アリス')
///     'Sorasaki Hina (空崎ヒナ) - Blue Archive (ブルアカ)' -> ('Sorasaki Hina', Some '空崎ヒナ')
let parseName (name: string) : string * string option =
    let withoutTitle = titleSuffixPattern.Replace(name, "").Trim()

    let romaji =
        let matched = romajiPattern.Match withoutTitle

        if matched.Success then
            matched.Value.Trim()
        else
            withoutTitle

    // 日本語の名前は、かなか漢字を含む最初の括弧の中身。
    let japanese =
        bracketPattern.Matches name
        |> Seq.map _.Groups[1].Value
        |> Seq.tryFind Str.hasCjk
        |> Option.map _.Trim()

    romaji, japanese

/// HTMLを除いて空白を潰した説明文から、LoRAの内容を読む。
let parseDescription (id: int) (name: string) (description: string) : Lora =
    let romaji, japanese = parseName name

    let tags (pattern: Regex) : string list =
        capture pattern description
        |> Option.map (fun tags -> splitTags (tags.TrimEnd('.', ' ')))
        |> Option.defaultValue []

    let epochs, steps =
        match description with
        | Str.Matched epochsStepsPattern [ epochs; steps ] -> Some(int epochs), Some(int steps)
        | _ -> None, None

    { Id = id
      Name = name
      Romaji = romaji
      Japanese = japanese
      Trigger =
        capture triggerPattern description
        |> Option.map (fun trigger -> trigger.Trim().TrimEnd '.')
      Identity = tags identityPattern
      Outfit = tags outfitPattern
      Weight = capture weightPattern description |> Option.map _.Trim()
      WeightDefault = capture weightDefaultPattern description |> Option.map _.Trim()
      Images = capture imagesPattern description |> Option.map int
      Epochs = epochs
      Steps = steps
      TrainedOn = capture trainedOnPattern description |> Option.map _.Trim() }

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
