/// 記入結果の機械可読な形式と、その形を定めるJSON Schema。
///
/// Markdownの記入結果と同じ内容を、衣装ごとに1つのJSONファイルとして書き出す。
/// JSON Schemaは`03-appearance-template.md`から読んだ枠をもとに作るので、
/// 部位とスロットと特殊な見た目の種類の名前、その組み合わせと区分が文書と一致する。
module BluePromptRfc.SheetJson

open System.Text.Json.Nodes
open System.Text.Json.Serialization
open BluePromptRfc.Template

/// 値のあるスロット1つ分。
type SlotEntry =
    {
        Part: string
        Slot: string
        /// 文書の区分の名前。`固有`か`衣装`。
        Division: string
        Tags: string list
    }

/// 特殊な見た目の、部位と種類の組1つ分。
type SpecialEntry =
    {
        Part: string
        Kind: string
        /// 文書の区分の名前。`固有`か`衣装`。
        Division: string
        Tags: string list
    }

/// 衣装1つ分の記入結果。
type Document =
    {
        /// JSON Schemaの、このファイルからの相対パス。
        [<JsonPropertyName("$schema")>]
        Schema: string
        BaseTag: string
        Name: string option
        Title: string
        Costume: string
        Variant: int option
        Triggers: string list
        Sources: string list
        Notes: string list
        Slots: SlotEntry list
        Special: SpecialEntry list
        Belongings: string list
        Excluded: string list
        Unplaced: string list
        MissingRequired: string list
        Prompt: string list
    }

/// 記入結果をJSONに書く形にする。
/// 記入結果のファイルはキャラクターごとのディレクトリにあるので、JSON Schemaは1つ上を指す。
let ofSheet (sheet: Sheet.Sheet) : Document =
    { Schema = "../" + Sheet.schemaPath
      BaseTag = sheet.BaseTag
      Name = sheet.Name
      Title = sheet.Title
      Costume = sheet.Costume
      Variant = sheet.Variant
      Triggers = sheet.Triggers
      Sources = sheet.Sources
      Notes = sheet.Notes
      Slots =
        sheet.Slots
        |> List.map (fun filled ->
            { Part = filled.Slot.Part
              Slot = filled.Slot.Name
              Division = divisionName filled.Slot.Division
              Tags = filled.Tags })
      Special =
        sheet.Special
        |> List.map (fun marked ->
            { Part = marked.Part
              Kind = marked.Kind.Name
              Division = divisionName marked.Kind.Division
              Tags = marked.Tags })
      Belongings = sheet.Belongings
      Excluded = sheet.Excluded
      Unplaced = sheet.Unplaced
      MissingRequired = sheet.Missing
      Prompt = Sheet.prompt sheet }

/// 記入結果のJSON。
let render (sheet: Sheet.Sheet) : string = JsonCodec.serialize (ofSheet sheet)

// JSON Schemaを組み立てる部品。
// 1つのノードは1つの親にしか付けられないので、使う場所ごとに新しく作る。

let private text (value: string) : JsonNode = JsonValue.Create value

let private number (value: int) : JsonNode = JsonValue.Create value

let private flag (value: bool) : JsonNode = JsonValue.Create value

let private texts (values: string list) : JsonNode =
    JsonArray(values |> List.map text |> Array.ofList)

let private nodes (values: JsonNode list) : JsonNode = JsonArray(Array.ofList values)

let private jsonObject (properties: (string * JsonNode) list) : JsonNode =
    let node = JsonObject()

    for name, value in properties do
        node[name] <- value

    node

/// `$defs`の定義を指す`$ref`。
let private reference (name: string) : string * JsonNode = "$ref", text $"#/$defs/%s{name}"

/// 説明と、定義を指す`$ref`だけを持つスキーマ。
let private described (description: string) (definition: string) : JsonNode =
    jsonObject [ "description", text description; reference definition ]

/// 説明と、要素の形を持つ配列のスキーマ。
let private arrayOf (description: string) (items: (string * JsonNode) list) : JsonNode =
    jsonObject
        [ "description", text description
          "type", text "array"
          "items", jsonObject items ]

/// 説明と、値か`null`のどちらかになる型を持つスキーマ。
let private nullable (kind: string) (description: string) : JsonNode =
    jsonObject [ "description", text description; "type", texts [ kind; "null" ] ]

/// 決まった名前のプロパティだけを、全て必ず持つオブジェクトのスキーマの項目。
let private closedObject (properties: (string * JsonNode) list) : (string * JsonNode) list =
    [ "type", text "object"
      "additionalProperties", flag false
      "required", texts (List.map fst properties)
      "properties", jsonObject properties ]

/// プロパティの値を決めた、`oneOf`の候補の1つ。
let private branch (values: (string * JsonNode) list) : JsonNode =
    jsonObject [ "properties", jsonObject values ]

let private constant (value: string) : JsonNode = jsonObject [ "const", text value ]

/// 記入結果のJSON Schema。
let schema (template: Template) : string =
    /// スロットごとに、属する部位と区分を決める。
    let slotBranch (slot: Slot) : JsonNode =
        branch
            [ "part", constant slot.Part
              "slot", constant slot.Name
              "division", constant (divisionName slot.Division) ]

    /// 特殊な見た目の種類ごとに、書ける部位と区分を決める。
    let kindBranch (kind: Kind) : JsonNode =
        let parts =
            match kind.Location with
            | EachPart -> template.Parts
            | Among parts -> parts

        branch
            [ "kind", constant kind.Name
              "part", jsonObject [ "enum", texts parts ]
              "division", constant (divisionName kind.Division) ]

    /// 1つ以上のタグの並び。
    let someTags (description: string) : JsonNode =
        jsonObject [ "description", text description; reference "tags"; "minItems", number 1 ]

    let slotEntry =
        closedObject
            [ "part", described "スロットが属する部位。" "part"
              "slot", described "スロットの名前。" "slotName"
              "division", described "スロットの区分。" "division"
              "tags", someTags "スロットに書くタグ。書く順に並ぶ。" ]
        @ [ "oneOf", nodes (List.map slotBranch template.Slots) ]

    let specialEntry =
        closedObject
            [ "part", described "特殊な見た目を書く部位。" "part"
              "kind", described "特殊な見た目の種類の名前。" "kindName"
              "division", described "特殊な見た目の種類の区分。" "division"
              "tags", someTags "部位と種類の組に書くタグ。書く順に並ぶ。" ]
        @ [ "oneOf", nodes (List.map kindBranch template.Kinds) ]

    let properties =
        [ "$schema",
          jsonObject [ "description", text "このJSON Schemaの、ファイルからの相対パス。"; "type", text "string" ]
          "baseTag", described "キャラクターの基底のタグ。`hina_(blue_archive)`なら`hina`。" "tag"
          "name", nullable "string" "ローマ字の名前。"
          "title", described "見出しに使う名前。日本語の名前が無ければローマ字の名前か基底のタグ。" "tag"
          "costume", described "衣装の名前。通常の衣装は`normal`。" "tag"
          "variant",
          jsonObject
              [ "description", text "同じ名前の衣装が複数ある時の、何番目か。1から数える。"
                "type", texts [ "integer"; "null" ]
                "minimum", number 1 ]
          "triggers", described "衣装のプロンプトに書かれていたトリガータグ。" "tags"
          "sources",
          jsonObject
              [ "description", text "タグの出所。`anima`はAnima系LoRA、`lora200`は200キャラLoRA。"
                "type", text "array"
                "items", jsonObject [ "enum", texts Sheet.sources ]
                "uniqueItems", flag true ]
          "notes", arrayOf "出所の記事の解析で壊れていたトークンを直した記録。" [ "type", text "string" ]
          "slots", arrayOf "値のある汎用テンプレートのスロット。テンプレートの順に並ぶ。" [ reference "slotEntry" ]
          "special", arrayOf "特殊な見た目。部位の上下の順、同じ部位の中は種類の順に並ぶ。" [ reference "specialEntry" ]
          "belongings", described "持ち物。" "tags"
          "excluded", described "表情や姿勢のように、テンプレートの対象外として書かなかったタグ。" "tags"
          "unplaced", described "置き場所を決められなかったタグ。" "tags"
          "missingRequired",
          jsonObject
              [ "description", text "必須なのに元のデータに値が無いスロット。テンプレートの順に並ぶ。"
                "type", text "array"
                "items", jsonObject [ reference "slotName" ]
                "uniqueItems", flag true ]
          "prompt", described "全てのタグを上から順に繋げたもの。生成プロンプトの外見部分になる。" "tags" ]

    let definitions =
        [ "tag", jsonObject [ "type", text "string"; "minLength", number 1 ]
          "tags", jsonObject [ "type", text "array"; "items", jsonObject [ reference "tag" ] ]
          "part", jsonObject [ "description", text "汎用テンプレートの部位。"; "enum", texts template.Parts ]
          "slotName",
          jsonObject
              [ "description", text "汎用テンプレートのスロットの名前。"
                "enum", texts (template.Slots |> List.map _.Name) ]
          "kindName",
          jsonObject
              [ "description", text "特殊な見た目の種類の名前。"
                "enum", texts (template.Kinds |> List.map _.Name) ]
          "division",
          jsonObject
              [ "description", text "固有は衣装を替えても変わらない体の特徴、衣装は衣装ごとに変わるもの。"
                "enum", texts [ divisionName Innate; divisionName Worn ] ]
          "slotEntry", jsonObject slotEntry
          "specialEntry", jsonObject specialEntry ]

    [ "$schema", text "https://json-schema.org/draft/2020-12/schema"
      "title", text "見た目のテンプレートの記入結果"
      "description", text "03-appearance-template.mdのテンプレートに、衣装1つ分のタグを当てはめた結果。" ]
    @ closedObject properties
    @ [ "$defs", jsonObject definitions ]
    |> jsonObject
    |> JsonCodec.serialize
