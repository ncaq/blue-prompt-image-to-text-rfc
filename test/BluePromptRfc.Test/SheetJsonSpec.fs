module BluePromptRfc.Test.SheetJsonSpec

open System.Text.Json
open Xunit
open BluePromptRfc
open BluePromptRfc.Test.SheetSpec

/// 文字列の配列のJSONを読む。
let private strings (element: JsonElement) : string list =
    [ for item in element.EnumerateArray() -> item.GetString() ]

/// オブジェクトのJSONのプロパティの名前を、書かれた順に読む。
let private names (element: JsonElement) : string list =
    [ for property in element.EnumerateObject() -> property.Name ]

[<Fact>]
let ``ofSheetはスロットと特殊な見た目に部位と区分を添える`` () =
    let document = SheetJson.ofSheet (List.head sheets)

    let slots: SheetJson.SlotEntry list =
        [ { Part = "頭"
            Slot = "髪色"
            Division = "衣装"
            Tags = [ "black_hair" ] }
          { Part = "胸"
            Slot = "上衣"
            Division = "衣装"
            Tags = [ "black_dress" ] } ]

    let special: SheetJson.SpecialEntry list =
        [ { Part = "顔"
            Kind = "ほくろ"
            Division = "固有"
            Tags = [ "mole_under_eye" ] } ]

    Assert.Equal<SheetJson.SlotEntry list>(slots, document.Slots)
    Assert.Equal<SheetJson.SpecialEntry list>(special, document.Special)
    // 出所はMarkdownのような人が読む名前ではなく、appearance.jsonと同じ名前で書く。
    Assert.Equal<string list>([ "anima"; "lora200" ], document.Sources)
    Assert.Equal<string list>([ "光輪" ], document.MissingRequired)
    Assert.Equal<string list>([ "black_hair"; "black_dress"; "mole_under_eye" ], document.Prompt)
    Assert.Equal(Some 1, document.Variant)

[<Fact>]
let ``renderはJSON Schemaの場所を$schemaに書く`` () =
    use json = JsonDocument.Parse(SheetJson.render (List.head sheets))

    Assert.Equal("../schema.json", json.RootElement.GetProperty("$schema").GetString())

[<Fact>]
let ``JSON Schemaは記入結果の全てのプロパティを必須にする`` () =
    use schema = JsonDocument.Parse(SheetJson.schema template)
    use json = JsonDocument.Parse(SheetJson.render (List.head sheets))

    let required = strings (schema.RootElement.GetProperty "required")

    Assert.Equal<string list>(names json.RootElement, required)
    Assert.Equal<string list>(required, names (schema.RootElement.GetProperty "properties"))

[<Fact>]
let ``JSON Schemaは部位とスロットと種類の名前をテンプレートから列挙する`` () =
    use schema = JsonDocument.Parse(SheetJson.schema template)
    let definitions = schema.RootElement.GetProperty "$defs"

    let enumOf (name: string) : string list =
        strings ((definitions.GetProperty name).GetProperty "enum")

    Assert.Equal<string list>(template.Parts, enumOf "part")
    Assert.Equal<string list>([ "光輪"; "髪色"; "上衣"; "下衣"; "靴" ], enumOf "slotName")
    Assert.Equal<string list>([ "ほくろ" ], enumOf "kindName")
    Assert.Equal<string list>([ "固有"; "衣装" ], enumOf "division")

[<Fact>]
let ``JSON Schemaはスロットごとに部位と区分を1つに決める`` () =
    use schema = JsonDocument.Parse(SheetJson.schema template)

    let branches =
        ((schema.RootElement.GetProperty "$defs").GetProperty "slotEntry").GetProperty "oneOf"

    let constants =
        [ for branch in branches.EnumerateArray() ->
              let properties = branch.GetProperty "properties"

              let constant (name: string) : string =
                  (properties.GetProperty name).GetProperty("const").GetString()

              constant "part", constant "slot", constant "division" ]

    Assert.Contains(("足", "靴", "衣装"), constants)
    Assert.Equal(List.length template.Slots, List.length constants)
