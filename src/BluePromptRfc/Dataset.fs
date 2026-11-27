/// 出所ごとの外見のタグを、キャラクターごとの1つのデータセットへまとめる。
///
/// キャラクターはLoRAの出所を片方か両方持つ。
///
/// - Anima系LoRA: 選別された人物に固有のタグと通常衣装のタグ。名前は空白区切り
/// - 200キャラLoRAのガイド記事: 衣装ごとのプロンプトのタグ。名前はsnake_case
///
/// 名前と学校と部活は、正規の一覧であるdanbooruのキャラクター一覧から取る。
/// LoRAの出所が1つも無いキャラクターと、一覧に載っていないキャラクターは含めない。
/// 一覧は実在の生徒の名簿なので、落書き風の先生のようなLoRAはここで外れる。
///
/// タグの値は正規化せず、出所が書いた通りに残す。
module BluePromptRfc.Dataset

/// Anima系LoRAが持つ、通常衣装の時のタグ。
type Anima =
    {
        Trigger: string
        Identity: string list
        Outfit: string list
        /// 推奨するウェイトの既定値。
        Weight: string option
    }

/// 衣装1つ分のタグ。
type Costume = { Name: string; Tags: string list }

/// 200キャラLoRAのガイド記事が持つ、衣装ごとのタグ。
type Lora200 =
    { Trigger: string
      Costumes: Costume list }

/// キャラクター1人分。
type Character =
    {
        BaseTag: string
        /// ローマ字の名前。
        Name: string option
        Japanese: string option
        School: string option
        Section: string option
        Anima: Anima option
        Lora200: Lora200 option
    }

/// ガイド記事の衣装から、記事の2つ目の一覧に由来する同じタグ列の繰り返しを除く。
let private uniqueCostumes (guide: Guide.Character) : Costume list =
    guide.Costumes
    |> List.distinctBy _.Tags
    |> List.map (fun costume ->
        { Name = costume.Name
          Tags = costume.Tags })

/// animaはトリガーと、そのトリガーを持つLoRAの組。
let private mergeCharacter
    (baseTag: string)
    (entry: CharacterList.Entry)
    (anima: (string * AnimaLora.Lora) option)
    (guide: Guide.Character option)
    : Character =
    { BaseTag = baseTag
      Name =
        entry.Display
        |> Option.orElse (guide |> Option.bind _.Name)
        |> Option.orElse (anima |> Option.map (fun (_, lora) -> lora.Romaji))
      // ガイド記事の日本語の名前は姓と名が別の並びへ分かれて欠けることがあるため、
      // フルネームを持つキャラクター一覧を優先する。
      Japanese = entry.Japanese |> Option.orElse (guide |> Option.bind _.Japanese)
      School = entry.School
      Section = entry.Section
      Anima =
        anima
        |> Option.map (fun (trigger, lora) ->
            { Trigger = trigger
              Identity = lora.Identity
              Outfit = lora.Outfit
              Weight = lora.WeightDefault })
      Lora200 =
        guide
        |> Option.map (fun guide ->
            { Trigger = guide.BaseTag + "_(blue_archive)"
              Costumes = uniqueCostumes guide }) }

/// 3つの出所を基底のタグで突き合わせて、基底のタグの順に並べる。
let merge
    (anima: AnimaLora.Lora list)
    (guide: Guide.Character list)
    (characterList: CharacterList.Entry list)
    : Character list =
    // トリガーを読めなかったLoRAは、どのキャラクターのものか決められないので使わない。
    let animaByBase =
        anima
        |> List.choose (fun lora ->
            lora.Trigger |> Option.map (fun trigger -> Str.baseTag trigger, (trigger, lora)))
        |> Map.ofList

    // プロンプトが1つも無いキャラクターは、ガイド記事を出所として数えない。
    let guideByBase =
        Map
            [ for character in guide do
                  if not (List.isEmpty character.Costumes) then
                      yield Str.baseTag character.BaseTag, character ]

    let entryByBase =
        characterList
        |> List.map (fun entry -> Str.baseTag entry.Tag, entry)
        |> Map.ofList

    Set.union (Map.keys animaByBase |> Set.ofSeq) (Map.keys guideByBase |> Set.ofSeq)
    |> Set.toList
    |> List.choose (fun baseTag ->
        Map.tryFind baseTag entryByBase
        |> Option.map (fun entry ->
            mergeCharacter
                baseTag
                entry
                (Map.tryFind baseTag animaByBase)
                (Map.tryFind baseTag guideByBase)))
