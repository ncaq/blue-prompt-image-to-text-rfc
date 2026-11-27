/// コミット済みのデータだけを読んで、加工したデータを再生成する処理。
/// ネットワークは使わない。
module BluePromptRfc.Build

open System
open System.IO

/// danbooruのwikiのキャラクター一覧から、キャラクターごとの所属と名前を読む。
let private characterList (repository: Repository) : unit =
    let page =
        File.ReadAllText(Repository.rawCharacterList repository)
        |> JsonCodec.deserialize<CharacterList.WikiPage>

    let entries = CharacterList.parse page.Body
    let unique = CharacterList.dedupe entries
    JsonFile.write (Repository.characterList repository) unique

    printfn $"parsed %d{List.length unique} unique characters (%d{List.length entries} raw)"

    let schools =
        unique
        |> List.map (fun entry -> entry.School |> Option.defaultValue "?")
        |> Frequency.count

    for school, count in schools do
        printfn $"  %-45s{school} %d{count}"

/// 200キャラLoRAのガイド記事から、キャラクターごとの衣装別のプロンプトを読む。
let private guidePrompts (repository: Repository) : unit =
    let characters =
        File.ReadAllText(Repository.rawGuideArticle repository)
        |> Guide.articleHtml
        |> Guide.parseArticle
        |> Guide.backfillNames (JsonFile.read (Repository.characterList repository))

    JsonFile.write (Repository.guidePrompts repository) characters

    let count (predicate: Guide.Character -> bool) : int =
        characters |> List.filter predicate |> List.length

    let costumes =
        characters |> List.sumBy (fun character -> List.length character.Costumes)

    let noPrompt = count (fun character -> List.isEmpty character.Costumes)
    let noJapanese = count (fun character -> Option.isNone character.Japanese)
    let noSchool = count (fun character -> Option.isNone character.School)

    printfn $"parsed %d{List.length characters} characters, %d{costumes} costume prompts"
    printfn $"no prompt: %d{noPrompt}, no japanese: %d{noJapanese}, no school: %d{noSchool}"

/// 集計の上位として標準出力へ見せる件数。
[<Literal>]
let private preview = 20

/// ブルーアーカイブのLoRAに付けられたタグと、説明文に繰り返し現れる語句を数える。
let private loraPhrases (repository: Repository) : unit =
    let models =
        JsonFile.read (Repository.civitaiModels repository) |> Civitai.blueArchiveModels

    let descriptions =
        [ for model in models do
              if not (String.IsNullOrWhiteSpace(Str.stripHtml model.Description)) then
                  yield model.Description ]

    printfn $"unique BA LoRAs: %d{List.length descriptions}"

    let phrases =
        descriptions |> List.collect LoraDescription.phrases |> Frequency.count

    TextFile.writeLines (Repository.phraseCounts repository) (Frequency.lines 3000 phrases)

    let tags =
        models
        |> List.collect _.Tags
        |> List.map _.ToLowerInvariant()
        |> Frequency.count

    TextFile.writeLines (Repository.modelTagCounts repository) (Frequency.lines 500 tags)

    printfn $"top %d{preview} model tags:"

    for tag, count in List.truncate preview tags do
        printfn $"  %4d{count}  %s{tag}"

    printfn $"top %d{preview} repeated phrases:"

    for phrase, count in List.truncate preview phrases do
        printfn $"  %4d{count}  %s{phrase}"

/// 全キャラLoRAの説明文から、キャラクターごとのタグの並びを取り出す。
let private tagBlocks (repository: Repository) : unit =
    let detail =
        JsonFile.read (Repository.civitaiDetails repository)
        |> List.find (fun detail -> detail.Id = Civitai.allCharactersModelId)

    let blocks = LoraDescription.tagBlocks detail.Description
    let unique = List.distinct blocks
    JsonFile.write (Repository.tagBlocks repository) unique

    printfn $"tag blocks found: %d{List.length blocks}, unique: %d{List.length unique}"
    printfn $"top %d{preview} attribute tags:"

    let attributes =
        blocks
        |> List.concat
        |> List.filter LoraDescription.isAttribute
        |> Frequency.count

    for tag, count in List.truncate preview attributes do
        printfn $"  %3d{count}  %s{tag}"

/// Anima系LoRAの説明文を構造化する。
let private animaLoras (repository: Repository) : unit =
    let loras =
        AnimaLora.parseModels (JsonFile.read (Repository.civitaiModels repository))

    JsonFile.write (Repository.animaLoras repository) loras

    printfn $"parsed %d{List.length loras} Anima LoRAs"

    for lora in loras do
        let identity = List.length lora.Identity
        let outfit = List.length lora.Outfit
        printfn $"  %-20s{lora.Romaji} id=%d{lora.Id} identity=%d{identity} outfit=%d{outfit}"

/// 上位この件数までを順位表に載せる。
[<Literal>]
let private rankingSize = 200

/// WD14のgeneralのタグを使用回数の多い順に並べる。実際によく使われる語彙の優先度が分かる。
let private wd14Ranking (repository: Repository) : unit =
    let ranked =
        File.ReadAllText(Repository.wd14Tags repository)
        |> Wd14.parse
        |> Wd14.generalTags
        |> Wd14.rankByCount

    TextFile.writeLines
        (Repository.wd14Ranking repository)
        (ranked |> List.truncate rankingSize |> List.map Wd14.rankingLine)

    printfn $"general tags: %d{List.length ranked}"

    for point, share in Wd14.coverage [ 10; 20; 50; 100; 200; 500 ] ranked do
        printfn $"top %d{point}: %.1f{share * 100.}%% of usage"

/// カテゴリごとに辞書へ載せるタグの件数の上限。
[<Literal>]
let private categorySamples = 400

/// WD14のgeneralのタグを、見た目の属性のグループへ振り分ける。
let private wd14Categories (repository: Repository) : unit =
    let names =
        File.ReadAllText(Repository.wd14Tags repository)
        |> Wd14.parse
        |> Wd14.generalTags
        |> List.map _.Name

    let categorized = Wd14Category.categorize names

    categorized
    |> List.map (fun (category, names) -> category, List.truncate categorySamples names)
    |> Map.ofList
    |> JsonFile.write (Repository.wd14Categories repository)

    printfn $"total general tags: %d{List.length names}"

    for category, categoryNames in categorized do
        let count = List.length categoryNames
        let share = float count / float (List.length names) * 100.
        printfn $"  %-18s{category} %5d{count}  (%.1f{share}%%)"

/// 出所ごとのタグを、キャラクターごとの1つのデータセットへまとめる。
let private appearanceDataset (repository: Repository) : unit =
    let dataset =
        Dataset.merge
            (JsonFile.read (Repository.animaLoras repository))
            (JsonFile.read (Repository.guidePrompts repository))
            (JsonFile.read (Repository.characterList repository))

    JsonFile.write (Repository.appearanceDataset repository) dataset

    let count (predicate: Dataset.Character -> bool) : int =
        dataset |> List.filter predicate |> List.length

    let anima = count (fun character -> Option.isSome character.Anima)
    let lora200 = count (fun character -> Option.isSome character.Lora200)
    printfn $"characters: %d{List.length dataset} (anima %d{anima}, lora200 %d{lora200})"

/// タグを`00-attributes.md`の分類へ解決するための辞書を読む。
let private resolverOf (repository: Repository) : Resolution.Resolver =
    // タグごとに、そのタグを載せているカテゴリを引けるようにする。
    let wd14Category =
        JsonFile.read (Repository.wd14Categories repository)
        |> Map.toList
        |> List.collect (fun (category, names) -> names |> List.map (fun name -> name, category))
        |> Map.ofList

    { Schema = Attributes.parse (File.ReadAllText(Repository.attributes repository))
      Wd14Category = wd14Category }

/// データセットのタグを解決して、分類済みの外見記述にする。
let private appearance (repository: Repository) : unit =
    let resolver = resolverOf repository

    let characters, summary =
        JsonFile.read (Repository.appearanceDataset repository)
        |> Appearance.build resolver

    JsonFile.write (Repository.appearance repository) characters

    TextFile.write
        (Repository.appearanceDescriptions repository)
        (Appearance.renderMarkdown characters summary)

    let costumes =
        characters |> List.sumBy (fun character -> List.length character.Costumes)

    let residual = List.length summary.Residual

    printfn $"characters: %d{List.length characters}, costumes: %d{costumes}"
    printfn $"kept: %d{summary.Kept}, dropped: %d{summary.Dropped}, residual: %d{residual}"

/// 外見記述を見た目のテンプレートに当てはめて、衣装ごとのファイルへ書き出す。
/// 人が読むMarkdownと機械が読むJSONを衣装ごとに並べ、JSONの形を定めるJSON Schemaも書く。
let private appearanceSheets (repository: Repository) : unit =
    let template =
        Template.parse (File.ReadAllText(Repository.appearanceTemplate repository))

    let resolver = resolverOf repository
    Placement.validate template resolver.Schema

    let sheets =
        JsonFile.read (Repository.appearance repository)
        |> Sheet.build template resolver

    let files =
        [ Repository.appearanceSheetsIndex, Sheet.renderIndex template sheets
          Sheet.schemaPath, SheetJson.schema template
          for sheet in sheets do
              Sheet.path sheet Sheet.markdownExtension, Sheet.render sheet
              Sheet.path sheet Sheet.jsonExtension, SheetJson.render sheet ]

    TextFile.replaceDirectory (Repository.appearanceSheets repository) files

    let count (pick: Sheet.Sheet -> string list) : int =
        sheets |> List.sumBy (pick >> List.length)

    printfn $"sheets: %d{List.length sheets}, excluded: %d{count _.Excluded}"
    printfn $"unplaced: %d{count _.Unplaced}, missing required slots: %d{count _.Missing}"

/// 体の特徴のスロットごとに、その特徴を持つキャラクターの人数を数える。
let private slotCoverage (repository: Repository) : unit =
    let report =
        JsonFile.read (Repository.danbooruRelatedTags repository) |> SlotCoverage.report

    JsonFile.write (Repository.slotCoverage repository) report

    printfn $"characters: %d{report.Characters}"

    for slot in report.Slots do
        printfn $"  %4d{slot.Characters} %5.1f{slot.Share * 100.}%%  %s{slot.Slot}"

/// 全ての処理を依存の順に実行する。
/// 前の処理が書き出したファイルを後の処理が読むので、並べ替える時は読み書きの関係を確かめる。
let all (repository: Repository) : unit =
    let steps: (string * (Repository -> unit)) list =
        [ "character-list", characterList
          "guide-prompts", guidePrompts
          "lora-phrases", loraPhrases
          "tag-blocks", tagBlocks
          "anima-loras", animaLoras
          "wd14-ranking", wd14Ranking
          "wd14-categories", wd14Categories
          "appearance-dataset", appearanceDataset
          "appearance", appearance
          "appearance-sheets", appearanceSheets
          "slot-coverage", slotCoverage ]

    for name, step in steps do
        printfn $"== %s{name}"
        step repository
