/// まとめたデータセットのタグを解決して、分類済みの外見記述にする。
///
/// 出所の優先順位は次の通り。
///
/// - 200キャラLoRAのガイド記事のsnake_caseのタグを主とする
/// - Anima系LoRAの人物に固有のタグは、全ての衣装へ補う
/// - Anima系LoRAの衣装のタグは通常衣装のものなので、通常衣装にだけ補う
/// - 完全に同じタグの重複は1つにまとめる
module BluePromptRfc.Appearance

open BluePromptRfc.Attributes
open BluePromptRfc.Resolution

/// 衣装1つ分の外見記述。
type Costume =
    {
        Name: string
        /// この衣装のプロンプトに書かれていたトリガータグ。
        Triggers: string list
        /// 人物に固有の見た目のタグ。記述の順に並ぶ。
        Identity: string list
        /// 衣装で変わる見た目のタグ。記述の順に並ぶ。
        Outfit: string list
        /// 出所の記事の解析で壊れていたトークンを直した記録。
        Notes: string list
    }

/// キャラクター1人分の外見記述。
type Character =
    {
        BaseTag: string
        /// ローマ字の名前。
        Name: string option
        Japanese: string option
        /// タグの出所。`anima`と`lora200`。
        Sources: string list
        Costumes: Costume list
    }

/// データセット全体の集計。
type Summary =
    {
        /// 外見として残したタグの延べ数。
        Kept: int
        /// 見た目ではないものとして除いたタグの延べ数。
        Dropped: int
        /// カテゴリまでしか決まらなかったタグと、その回数と置き場所。回数の多い順。
        Residual: (string * int * Target) list
        /// 壊れていたトークンの注記と、その回数。回数の多い順。
        Dirt: (string * int) list
    }

/// 通常衣装の名前。
[<Literal>]
let private normalCostume = "normal"

/// 衣装1つ分のタグを、出所の優先順位の順に並べて解決する。
let private resolveCostume
    (resolver: Resolver)
    (anima: Dataset.Anima option)
    (costume: Dataset.Costume)
    : Resolution list =
    let supplement =
        match anima with
        | Some anima when costume.Name = normalCostume -> anima.Identity @ anima.Outfit
        | Some anima -> anima.Identity
        | None -> []

    costume.Tags @ supplement
    // Anima系LoRAは名前を空白区切りで書くので、snake_caseへ揃える。
    |> List.choose (fun tag -> Str.nonEmpty (tag.Trim().Replace(' ', '_')))
    |> List.map (resolve resolver)

/// 外見として残したタグ1つ。
type private Kept =
    { Tag: string
      Target: Target
      Note: string option }

/// 解決の結果から、外見として残したタグだけを現れた順に取り出す。
let private keptOf (resolutions: Resolution list) : Kept list =
    resolutions
    |> List.choose (fun resolution ->
        match resolution with
        | Look(tag, target, note) ->
            Some
                { Tag = tag
                  Target = target
                  Note = note }
        | Trigger _
        | Meta _ -> None)

/// 指定したセグメントのタグを記述の順に並べる。
/// 置き場所ごとにまとめて`00-attributes.md`の順に並べ、同じ置き場所の中は現れた順のまま。
let private ordered (schema: Schema) (segment: Segment) (kept: Kept list) : string list =
    kept
    |> List.filter (fun look -> look.Target.Segment = segment)
    |> List.groupBy _.Target
    |> List.sortBy (fst >> rank schema)
    |> List.collect (snd >> List.map _.Tag)
    |> List.distinct

let private costumeOf (schema: Schema) (name: string) (resolutions: Resolution list) : Costume =
    let kept = keptOf resolutions

    { Name = name
      Triggers =
        resolutions
        |> List.choose (fun resolution ->
            match resolution with
            | Trigger tag -> Some tag
            | Look _
            | Meta _ -> None)
        |> List.distinct
        |> List.sort
      Identity = ordered schema Identity kept
      Outfit = ordered schema Outfit kept
      Notes = kept |> List.choose _.Note |> List.distinct |> List.sort }

let private summarize (resolutions: Resolution list) : Summary =
    let kept = keptOf resolutions

    /// 除いたタグごとの、壊れたトークンを捨てた時の注記。
    let dropped =
        resolutions
        |> List.choose (fun resolution ->
            match resolution with
            | Meta note -> Some note
            | Look _
            | Trigger _ -> None)

    let residual = kept |> List.filter (fun look -> Option.isNone look.Target.Attribute)

    let placement =
        residual |> List.map (fun look -> look.Tag, look.Target) |> Map.ofList

    { Kept = List.length kept
      Dropped = List.length dropped
      Residual =
        residual
        |> List.map _.Tag
        |> Frequency.countByName
        |> List.map (fun (tag, count) -> tag, count, placement[tag])
      Dirt = List.choose id dropped @ List.choose _.Note kept |> Frequency.countByName }

/// データセットの全てのキャラクターの外見記述と、全体の集計を作る。
let build (resolver: Resolver) (dataset: Dataset.Character list) : Character list * Summary =
    /// キャラクターごとの、衣装の名前と解決の結果の組。
    let resolved =
        dataset
        |> List.map (fun character ->
            character,
            character.Lora200
            |> Option.map _.Costumes
            |> Option.defaultValue []
            |> List.map (fun costume ->
                costume.Name, resolveCostume resolver character.Anima costume))

    let characters =
        resolved
        |> List.map (fun (character, costumes) ->
            { BaseTag = character.BaseTag
              Name = character.Name
              Japanese = character.Japanese
              Sources =
                [ if Option.isSome character.Anima then
                      "anima"
                  if Option.isSome character.Lora200 then
                      "lora200" ]
              Costumes =
                costumes |> List.map (fun costume -> costume ||> costumeOf resolver.Schema) })

    characters, summarize (resolved |> List.collect (snd >> List.collect snd))

/// 見出しに使うキャラクターの名前。
/// 日本語の名前が無いキャラクターは、ローマ字の名前か基底のタグにする。
let title (character: Character) : string =
    character.Japanese
    |> Option.map Str.squash
    |> Option.orElse character.Name
    |> Option.defaultValue character.BaseTag

/// タグの並びをインラインコードにする。
let private code (tags: string list) : string =
    tags |> List.map (fun tag -> $"`%s{tag}`") |> String.concat ", "

/// 人が読むための生成結果のMarkdown。
let renderMarkdown (characters: Character list) (summary: Summary) : string =
    let costumeCount =
        characters |> List.sumBy (fun character -> List.length character.Costumes)

    let segmentLine (label: string) (tags: string list) : string =
        match tags with
        | [] -> $"- %s{label}: 無し"
        | tags -> $"""- %s{label}: `%s{String.concat ", " tags}`"""

    let characterLines (character: Character) : string list =
        [ $"## %s{title character} (%s{character.BaseTag})"; "" ]
        @ (character.Costumes
           |> List.collect (fun costume ->
               [ $"### %s{costume.Name}"
                 ""
                 segmentLine "Identity" costume.Identity
                 segmentLine "Outfit" costume.Outfit
                 if not (List.isEmpty costume.Notes) then
                     $"- 注記: %s{code costume.Notes}"
                 "" ]))

    let residualLines =
        match summary.Residual with
        | [] -> [ "該当するタグはありません。" ]
        | residual ->
            residual
            |> List.map (fun (tag, count, target) ->
                $"- `%s{tag}`: %d{count}件 (%s{segmentName target.Segment} / %s{target.Category})")

    [ [ "# 外見記述の生成結果"
        ""
        "`00-attributes.md`の分類体系に`data/appearance_dataset.json`のタグを当てはめた結果です。"
        "`blue-prompt-rfc build`で生成しています。"
        ""
        $"- キャラ: %d{List.length characters}"
        $"- 衣装: %d{costumeCount}"
        $"- 保持したタグ: %d{summary.Kept}"
        $"- 除外したタグ(トリガー以外のメタタグなど): %d{summary.Dropped}"
        ""
        "記述はIdentityセグメント、Outfitセグメントの順に並べます。"
        ""
        "---"
        "" ]
      List.collect characterLines characters
      [ "---"
        ""
        "## 未分類のロングテールタグ"
        ""
        "カテゴリには解決できたものの、`00-attributes.md`の値リストに無いタグです。"
        "正規化しないルールに従い、原文のままカテゴリの末尾に置いています。"
        "" ]
      residualLines
      [ ""; "## パース由来の汚れ"; "" ]
      summary.Dirt |> List.map (fun (note, count) -> $"- `%s{note}`: %d{count}件") ]
    |> List.concat
    |> List.map (fun line -> line + "\n")
    |> String.concat ""
