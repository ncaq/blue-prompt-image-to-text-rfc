module BluePromptRfc.Test.SheetSpec

open System
open System.IO
open Xunit
open BluePromptRfc
open BluePromptRfc.Attributes
open BluePromptRfc.Template

let private slot
    (part: string)
    (name: string)
    (requirement: Requirement)
    (examples: string list)
    : Slot =
    { Part = part
      Name = name
      Division = Worn
      Requirement = requirement
      Examples = examples }

/// 記入結果のテストに使う小さな枠。SheetJsonSpecからも使う。
let template: Template =
    { Parts = [ "頭"; "顔"; "胸"; "腰"; "足" ]
      Slots =
        [ slot "頭" "光輪" (Required(Some "ブルアカの生徒")) [ "halo" ]
          slot "頭" "髪色" (Required None) [ "black_hair" ]
          slot "胸" "上衣" (Required None) [ "white_shirt"; "black_dress" ]
          slot "腰" "下衣" (Required(Some "一続きの衣服の時は不要")) [ "black_skirt" ]
          // 写っているかどうかはデータから分からないので、無くても数えない。
          slot "足" "靴" (Required(Some "写っている時")) [ "loafers" ] ]
      Kinds =
        [ { Name = "ほくろ"
            Location = EachPart
            Division = Innate
            Examples = [ "mole_under_eye" ] } ] }

let private resolver: Resolution.Resolver =
    { Schema =
        { Order = []
          Values = Map [ "grin", attribute Identity "顔" "表情" ] }
      Wd14Category = Map.empty }

let private character: Appearance.Character =
    { BaseTag = "hina"
      Name = Some "Sorasaki Hina"
      Japanese = Some "空崎  ヒナ"
      Sources = [ "anima"; "lora200" ]
      Costumes =
        [ { Name = "dress"
            Triggers = [ "hina_(blue_archive)"; "hina_(dress)_(blue_archive)" ]
            Identity = [ "mole_under_eye"; "black_hair" ]
            Outfit = [ "black_dress" ]
            Notes = [] }
          { Name = "dress"
            Triggers = [ "hina_(dress)_(blue_archive)" ]
            Identity = [ "grin"; "halo" ]
            Outfit = [ "white_shirt" ]
            Notes = [ "hab -> habit (truncated)" ] } ] }

/// 同じ名前の2つの衣装の記入結果。SheetJsonSpecからも使う。
let sheets = Sheet.build template resolver [ character ]

[<Fact>]
let ``同じ名前の衣装は何番目かを添えたファイルに分ける`` () =
    Assert.Equal<string list>(
        [ Path.Combine("hina", "dress_1.md"); Path.Combine("hina", "dress_2.md") ],
        sheets |> List.map (fun sheet -> Sheet.path sheet Sheet.markdownExtension)
    )

[<Fact>]
let ``renderはテンプレートの記入用の形で書く`` () =
    let expected =
        [ "# 空崎 ヒナ (dress)"
          ""
          "- キャラクター: `hina`"
          "- 衣装: `dress` (同じ名前の衣装の1つ目)"
          "- トリガー: `hina_(blue_archive), hina_(dress)_(blue_archive)`"
          "- 出所: Anima系LoRA, 200キャラLoRA"
          // 一続きの衣服を着ているので下衣は要らず、写っているか分からない靴も数えない。
          "- 元のデータに無い必須のスロット: 光輪"
          ""
          "## 見た目"
          ""
          "- 頭"
          "  - 髪色: `black_hair`"
          "- 胸"
          "  - 上衣: `black_dress`"
          "- 特殊"
          "  - 顔: `mole_under_eye`"
          ""
          "## プロンプトの外見部分"
          ""
          "`black_hair, black_dress, mole_under_eye`"
          "" ]
        |> String.concat "\n"

    Assert.Equal(expected, Sheet.render (List.head sheets))

[<Fact>]
let ``書かなかったタグと注記と、値の無い必須のスロットを並べる`` () =
    let sheet = List.last sheets

    Assert.Equal<string list>([ "grin" ], sheet.Excluded)
    Assert.Equal<string list>([ "髪色"; "下衣" ], sheet.Missing)

    let rendered = Sheet.render sheet
    Assert.Contains("- 衣装: `dress` (同じ名前の衣装の2つ目)\n", rendered, StringComparison.Ordinal)
    Assert.Contains("- テンプレートの対象外: `grin`\n", rendered, StringComparison.Ordinal)
    Assert.Contains("- 注記: `hab -> habit (truncated)`\n", rendered, StringComparison.Ordinal)

[<Fact>]
let ``renderIndexは件数と値の無い必須のスロットと各ファイルへのリンクを並べる`` () =
    let index = Sheet.renderIndex template sheets

    Assert.Contains("- 衣装: 2\n", index, StringComparison.Ordinal)
    Assert.Contains("- テンプレートの対象外として書かなかったタグ: 1件\n", index, StringComparison.Ordinal)
    Assert.Contains("- 光輪: 1衣装\n", index, StringComparison.Ordinal)
    Assert.Contains("- 下衣: 1衣装\n", index, StringComparison.Ordinal)

    Assert.Contains(
        "- 空崎 ヒナ (`hina`): [dress_1](hina/dress_1.md), [dress_2](hina/dress_2.md)\n",
        index,
        StringComparison.Ordinal
    )
