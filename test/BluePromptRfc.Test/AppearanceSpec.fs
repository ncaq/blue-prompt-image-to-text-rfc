module BluePromptRfc.Test.AppearanceSpec

open Xunit
open BluePromptRfc
open BluePromptRfc.Attributes

let private hairColor = attribute Identity "髪" "髪色"
let private hairLength = attribute Identity "髪" "髪の長さ"
let private top = attribute Outfit "上衣" "上衣"

let private resolver: Resolution.Resolver =
    { Schema =
        { Order = [ hairColor; hairLength; top ]
          Values =
            Map
                [ "white_hair", hairColor
                  "long_hair", hairLength
                  "white_shirt", top
                  "black_skirt", top ] }
      Wd14Category = Map [ "red_choker", "jewelry" ] }

let private dataset: Dataset.Character list =
    [ { BaseTag = "hina"
        Name = Some "Sorasaki Hina"
        Japanese = Some "空崎  ヒナ"
        School = None
        Section = None
        Anima =
          Some
              { Trigger = "hina (blue archive)"
                Identity = [ "long hair"; "white hair" ]
                Outfit = [ "black skirt" ]
                Weight = None }
        Lora200 =
          Some
              { Trigger = "hina_(blue_archive)"
                Costumes =
                  [ { Name = "normal"
                      Tags = [ "hina_(blue_archive)"; "1girl"; "white_shirt"; "long_hair"; "hab" ] }
                    { Name = "dress"
                      Tags = [ "hina_(dress)_(blue_archive)"; "red_choker"; "white_hair" ] } ] } } ]

[<Fact>]
let ``buildは出所のタグを分類して記述の順に並べる`` () =
    let characters, _ = Appearance.build resolver dataset

    let expected: Appearance.Character =
        { BaseTag = "hina"
          Name = Some "Sorasaki Hina"
          Japanese = Some "空崎  ヒナ"
          Sources = [ "anima"; "lora200" ]
          Costumes =
            [ { Name = "normal"
                Triggers = [ "hina_(blue_archive)" ]
                // 文書の属性の順に並べ、Anima系LoRAの空白区切りの名前はsnake_caseへ揃えて重複を除く。
                Identity = [ "white_hair"; "long_hair" ]
                // 通常衣装にはAnima系LoRAの衣装のタグも補う。
                Outfit = [ "white_shirt"; "habit"; "black_skirt" ]
                Notes = [ "hab -> habit (truncated)" ] }
              { Name = "dress"
                Triggers = [ "hina_(dress)_(blue_archive)" ]
                Identity = [ "white_hair"; "long_hair" ]
                // 通常衣装ではない衣装には、人物に固有のタグだけを補う。
                Outfit = [ "red_choker" ]
                Notes = [] } ] }

    Assert.Equal<Appearance.Character list>([ expected ], characters)

[<Fact>]
let ``buildは残したタグと除いたタグを延べ数で数える`` () =
    let _, summary = Appearance.build resolver dataset

    // normalは white_shirt, long_hair, habit, long_hair, white_hair, black_skirt の6つ、
    // dressは red_choker, white_hair, long_hair, white_hair の4つ。
    Assert.Equal(10, summary.Kept)
    // 1girlだけ。トリガータグは除いた数に含めない。
    Assert.Equal(1, summary.Dropped)
    Assert.Equal<(string * int) list>([ "hab -> habit (truncated)", 1 ], summary.Dirt)

    Assert.Equal<(string * int * Target) list>(
        [ "red_choker", 1, category Outfit "小物 (Outfit)" ],
        summary.Residual
    )

[<Fact>]
let ``renderMarkdownはキャラクターと衣装ごとに記述を並べる`` () =
    let markdown = Appearance.build resolver dataset ||> Appearance.renderMarkdown

    // 見出しの日本語の名前は空白の連なりを1つへ潰す。
    Assert.Contains("## 空崎 ヒナ (hina)\n\n### normal\n\n", markdown)
    Assert.Contains("- Identity: `white_hair, long_hair`\n", markdown)
    Assert.Contains("- 注記: `hab -> habit (truncated)`\n", markdown)
    Assert.Contains("- `red_choker`: 1件 (Outfit / 小物 (Outfit))\n", markdown)
    Assert.EndsWith("- `hab -> habit (truncated)`: 1件\n", markdown)
