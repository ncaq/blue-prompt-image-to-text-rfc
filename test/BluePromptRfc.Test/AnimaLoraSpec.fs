module BluePromptRfc.Test.AnimaLoraSpec

open Xunit
open BluePromptRfc
open BluePromptRfc.AnimaLora

[<Fact>]
let ``parseNameはローマ字の名前と日本語の名前を読む`` () =
    Assert.Equal(("Aris", Some "天童アリス"), parseName "Aris (Blue Archive) (天童アリス)")

    Assert.Equal(
        ("Sorasaki Hina", Some "空崎ヒナ"),
        parseName "Sorasaki Hina (空崎ヒナ) - Blue Archive (ブルアカ)"
    )

    Assert.Equal(("Plain Name", None), parseName "Plain Name")

[<Fact>]
let ``splitTagsは読点でも区切る`` () =
    Assert.Equal<string list>(
        [ "long hair"; "horns"; "purple eyes" ],
        splitTags "long hair, horns、 purple eyes ,"
    )

let private description =
    "Anima model family. Trigger: hina (blue archive). "
    + "Identity tags (always include): long hair, horns, purple eyes. "
    + "Canon outfit (for the default look): long sleeves, black skirt. "
    + "Recommended weight: 0.8 to 1.0 (0.9 default). "
    + "Trained on 120 curated solo images, 10 epochs, 1200 steps. "
    + "Trained on anima-base-v1.5."

[<Fact>]
let ``parseDescriptionは説明文の各項目を読む`` () =
    Assert.Equal(
        { Id = 1
          Name = "Hina (空崎ヒナ)"
          Romaji = "Hina"
          Japanese = Some "空崎ヒナ"
          Trigger = Some "hina (blue archive)"
          Identity = [ "long hair"; "horns"; "purple eyes" ]
          Outfit = [ "long sleeves"; "black skirt" ]
          Weight = Some "0.8 to 1.0"
          WeightDefault = Some "0.9"
          Images = Some 120
          Epochs = Some 10
          Steps = Some 1200
          // 文末のピリオドは取り込まない。
          TrainedOn = Some "anima-base-v1.5" },
        parseDescription 1 "Hina (空崎ヒナ)" description
    )

let private model (description: string) : Civitai.Model =
    { Id = 7
      Name = "Sorasaki Hina (空崎ヒナ) - Blue Archive (ブルアカ)"
      Type = Some "LORA"
      Description = description
      Tags = []
      BaseModel = ""
      Stats = None }

[<Fact>]
let ``parseModelは共通の書式ではない説明文を読まない`` () =
    Assert.Equal(None, parseModel (model "<p>Just a LoRA.</p>"))

[<Fact>]
let ``parseModelはHTMLを除いてから読む`` () =
    match parseModel (model $"<p>%s{description}</p>") with
    | Some lora ->
        Assert.Equal(Some "空崎ヒナ", lora.Japanese)
        Assert.Equal<string list>([ "long hair"; "horns"; "purple eyes" ], lora.Identity)
    | None -> failwith "共通の書式の説明文が読めませんでした"

[<Fact>]
let ``parseModelsは複数の検索に現れたモデルをまとめて名前の順に並べる`` () =
    let hina = model description

    let aris =
        { hina with
            Id = 8
            Name = "Aris (Blue Archive) (天童アリス)" }

    let models: Civitai.Models =
        { TopRated = []
          TopDownloads = []
          BlueArchiveSearch = [ hina; aris ]
          BlueArchiveTag = [ hina ]
          BuruakaSearch = [ aris ] }

    Assert.Equal<string list>([ "Aris"; "Sorasaki Hina" ], parseModels models |> List.map _.Romaji)
