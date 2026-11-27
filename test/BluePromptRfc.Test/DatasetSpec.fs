module BluePromptRfc.Test.DatasetSpec

open Xunit
open BluePromptRfc

let private entry (tag: string) (display: string option) : CharacterList.Entry =
    { School = Some "Gehenna Academy"
      Section = Some "Prefect Team"
      Tag = tag
      Display = display
      Japanese = Some "空崎 ヒナ" }

let private guide (baseTag: string) (costumes: Guide.Costume list) : Guide.Character =
    { Name = Some "Hina"
      Japanese = Some "ヒナ"
      Note = None
      School = None
      Section = None
      BaseTag = baseTag
      Costumes = costumes }

let private costume (name: string) (tags: string list) : Guide.Costume =
    { Name = name
      Prompt = String.concat "," tags
      Tags = tags }

let private lora (trigger: string option) : AnimaLora.Lora =
    { Id = 1
      Name = "Sorasaki Hina (空崎ヒナ)"
      Romaji = "Sorasaki Hina"
      Japanese = Some "空崎ヒナ"
      Trigger = trigger
      Identity = [ "long hair" ]
      Outfit = [ "black skirt" ]
      Weight = Some "0.8 to 1.0"
      WeightDefault = Some "0.9"
      Images = None
      Epochs = None
      Steps = None
      TrainedOn = None }

[<Fact>]
let ``mergeは基底のタグで出所を突き合わせる`` () =
    let merged =
        Dataset.merge
            [ lora (Some "hina (blue archive)") ]
            [ guide
                  "hina"
                  [ costume "normal" [ "1girl"; "white_hair" ]
                    // 記事の2つ目の一覧に由来する、同じタグ列の繰り返し。
                    costume "normal" [ "1girl"; "white_hair" ]
                    costume "dress" [ "purple_dress" ] ] ]
            [ entry "Hina (Blue Archive)" (Some "Sorasaki Hina") ]

    let expected: Dataset.Character =
        { BaseTag = "hina"
          // 名前と学校と部活はキャラクター一覧のものを使う。
          Name = Some "Sorasaki Hina"
          Japanese = Some "空崎 ヒナ"
          School = Some "Gehenna Academy"
          Section = Some "Prefect Team"
          Anima =
            Some
                { Trigger = "hina (blue archive)"
                  Identity = [ "long hair" ]
                  Outfit = [ "black skirt" ]
                  Weight = Some "0.9" }
          Lora200 =
            Some
                { Trigger = "hina_(blue_archive)"
                  Costumes =
                    [ { Name = "normal"
                        Tags = [ "1girl"; "white_hair" ] }
                      { Name = "dress"
                        Tags = [ "purple_dress" ] } ] } }

    Assert.Equal<Dataset.Character list>([ expected ], merged)

[<Fact>]
let ``mergeはキャラクター一覧に無いキャラクターを含めない`` () =
    Assert.Empty(
        Dataset.merge
            [ lora (Some "doodle sensei (blue archive)") ]
            []
            [ entry "Hina (Blue Archive)" None ]
    )

[<Fact>]
let ``mergeはプロンプトの無いキャラクターをガイド記事の出所として数えない`` () =
    Assert.Empty(Dataset.merge [] [ guide "hina" [] ] [ entry "Hina (Blue Archive)" None ])

[<Fact>]
let ``mergeは一覧に表示名が無ければ出所の名前を使う`` () =
    let merged =
        Dataset.merge
            []
            [ guide "hina" [ costume "normal" [ "1girl" ] ] ]
            [ entry "Hina (Blue Archive)" None ]

    Assert.Equal(Some "Hina", (List.exactlyOne merged).Name)
