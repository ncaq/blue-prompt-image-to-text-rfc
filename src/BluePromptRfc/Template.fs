/// `03-appearance-template.md`が定める、見た目のタグを書き込む枠。
///
/// 文書のうち次の2つの節の表を読む。
///
/// - `## 汎用テンプレート`: 部位の見出しごとに置いた、スロットの表
/// - `## 特殊な見た目`: 汎用の枠から離して書く、特殊な見た目の種類の表
///
///     ### 頭
///
///     | スロット | 区分 | 記入                 | 代表的な値          |
///     | -------- | ---- | -------------------- | ------------------- |
///     | 光輪     | 固有 | 必須(ブルアカの生徒) | `halo`, `blue_halo` |
///
/// 部位とスロットの順は、表を上から読んだ順がそのまま記入する順になる。
module BluePromptRfc.Template

open XParsec
open XParsec.CharParsers
open XParsec.Parsers

/// 文書が想定した形で書かれていないか、枠と食い違う使い方をしようとした時の理由。
exception TemplateError of reason: string with
    override this.Message = $"03-appearance-template.md: %s{this.reason}"

/// スロットの区分。
type Division =
    /// 衣装を替えても変わらない体の特徴。文書の「固有」。
    | Innate
    /// 衣装ごとに変わるもの。文書の「衣装」。
    | Worn

/// スロットの記入の条件。
type Requirement =
    /// 当てはまる時だけ書く。文書の「該当時」。
    | WhenApplicable
    /// 写っていれば必ず書く。文書の「必須」で、括弧の中の但し書きがあれば持つ。
    | Required of proviso: string option

/// 汎用テンプレートのスロット1つ。
type Slot =
    {
        /// スロットが属する部位。
        Part: string
        /// スロットの名前。文書の中で重ならない。
        Name: string
        Division: Division
        Requirement: Requirement
        /// 代表的な値として載っているタグ。
        Examples: string list
    }

/// 特殊な見た目を書く部位。
type Location =
    /// 値ごとに、その値が付いている部位へ書く。文書の「部位ごと」。
    | EachPart
    /// 決まった部位のどれかへ書く。
    | Among of parts: string list

/// 特殊な見た目の種類1つ。
type Kind =
    {
        /// 種類の名前。文書の中で重ならない。
        Name: string
        Location: Location
        Division: Division
        /// 値の例として載っているタグ。
        Examples: string list
    }

/// 文書から読んだ枠の全体。
type Template =
    {
        /// 汎用テンプレートの部位。上から下への順。
        Parts: string list
        /// 全ての部位のスロット。記入する順。
        Slots: Slot list
        /// 特殊な見た目の種類。固有を先に、衣装を後に並べた表の順。
        Kinds: Kind list
    }

/// スロットの表を置く節の題名。
[<Literal>]
let private genericSection = "汎用テンプレート"

/// 特殊な見た目の種類の表を置く節の題名。
[<Literal>]
let private specialSection = "特殊な見た目"

/// スロットの表の見出しの行の、先頭のセル。
[<Literal>]
let private slotHeader = "スロット"

/// 特殊な見た目の表の見出しの行の、先頭のセル。
[<Literal>]
let private kindHeader = "種類"

/// 文書の1行の種類。
type private Line =
    /// 2階層目の見出し。
    | Section of string
    /// 3階層目の見出し。汎用テンプレートの節の中では部位になる。
    | Subsection of string
    /// 表の1行。前後の空白を落としたセルを持つ。
    | Row of string list
    | Other

/// 表の1行。行頭と行末とセルの区切りに`|`を置く。
///
///     | 光輪     | 固有 | 必須(ブルアカの生徒) | `halo`, `blue_halo` |
let private row: Parse.TextParser<string list> =
    pchar '|' >>. many1 (manyChars (satisfy (fun c -> c <> '|')) .>> pchar '|')
    |>> fun cells -> cells |> Seq.map _.Trim() |> List.ofSeq

let private line: Parse.TextParser<Line> =
    (Parse.heading 2 |>> Section)
    <|> (Parse.heading 3 |>> Subsection)
    <|> (row |>> Row)

let private classify (text: string) : Line =
    Parse.whole line (text.TrimEnd()) |> Option.defaultValue Other

/// 見出しと本文を分ける、`---`の並びの行かどうか。
let private isDelimiter (cells: string list) : bool =
    cells
    |> List.forall (fun cell -> cell.Length > 0 && cell |> Seq.forall (fun c -> c = '-' || c = ':'))

/// セルに書かれたインラインコードのタグ。
let private tags (cell: string) : string list = Parse.searchAll Parse.inlineCode cell

/// 区分の、文書での名前。
let divisionName (division: Division) : string =
    match division with
    | Innate -> "固有"
    | Worn -> "衣装"

let private division (cell: string) : Division =
    match cell with
    | "固有" -> Innate
    | "衣装" -> Worn
    | other -> raise (TemplateError $"区分「%s{other}」は固有か衣装のどちらかで書きます")

/// 記入の条件。`該当時`か、但し書きを括弧で添えることもある`必須`。
let private requirementParser: Parse.TextParser<Requirement> =
    (pstring "該当時" >>% WhenApplicable)
    <|> (pstring "必須" >>. opt Parse.inParens |>> (ValueOption.toOption >> Required))

let private requirement (cell: string) : Requirement =
    match Parse.whole requirementParser cell with
    | Some requirement -> requirement
    | None -> raise (TemplateError $"記入「%s{cell}」は該当時か必須で書きます")

let private location (cell: string) : Location =
    match cell with
    | "部位ごと" -> EachPart
    | parts -> Among(Str.splitTrimmed [| ',' |] parts)

/// 文書を上から読んでいる途中の状態。部位とスロットと種類は逆順に積む。
type private Reading =
    {
        Section: string option
        /// 今いる部位。汎用テンプレートの節の外ではNone。
        Part: string option
        Parts: string list
        Slots: Slot list
        Kinds: Kind list
    }

let private read (reading: Reading) (text: string) : Reading =
    match classify text with
    | Section title ->
        { reading with
            Section = Some title
            Part = None }
    | Subsection title when reading.Section = Some genericSection ->
        { reading with
            Part = Some title
            Parts = title :: reading.Parts }
    | Subsection _ -> { reading with Part = None }
    | Row cells when isDelimiter cells -> reading
    | Row [ name; divisionCell; requirementCell; examplesCell ] when
        reading.Section = Some genericSection && name <> slotHeader
        ->
        match reading.Part with
        | Some part ->
            let slot: Slot =
                { Part = part
                  Name = name
                  Division = division divisionCell
                  Requirement = requirement requirementCell
                  Examples = tags examplesCell }

            { reading with
                Slots = slot :: reading.Slots }
        | None -> raise (TemplateError $"スロット「%s{name}」の表が部位の見出しの下にありません")
    | Row [ name; locationCell; divisionCell; examplesCell; _ ] when
        reading.Section = Some specialSection && name <> kindHeader
        ->
        let kind: Kind =
            { Name = name
              Location = location locationCell
              Division = division divisionCell
              Examples = tags examplesCell }

        { reading with
            Kinds = kind :: reading.Kinds }
    | Row _
    | Other -> reading

/// 名前の重なりを探して、重なった名前を返す。
let private duplicates (names: string list) : string list =
    names
    |> List.countBy id
    |> List.filter (fun (_, count) -> count > 1)
    |> List.map fst

/// 読んだ枠が、記入に使える形になっているかを確かめる。
let private check (template: Template) : Template =
    let fail (reason: string) : unit = raise (TemplateError reason)

    if List.isEmpty template.Slots then
        fail $"「## %s{genericSection}」の節からスロットの表を読めませんでした"

    if List.isEmpty template.Kinds then
        fail $"「## %s{specialSection}」の節から種類の表を読めませんでした"

    match duplicates (template.Slots |> List.map _.Name) with
    | [] -> ()
    | names -> fail $"""スロットの名前が重なっています: %s{String.concat ", " names}"""

    match duplicates (template.Kinds |> List.map _.Name) with
    | [] -> ()
    | names -> fail $"""特殊な見た目の種類の名前が重なっています: %s{String.concat ", " names}"""

    let examples =
        (template.Slots |> List.collect _.Examples)
        @ (template.Kinds |> List.collect _.Examples)

    match duplicates examples with
    | [] -> ()
    | tags -> fail $"""複数の場所に代表的な値として載っているタグがあります: %s{String.concat ", " tags}"""

    for kind in template.Kinds do
        match kind.Location with
        | EachPart -> ()
        | Among [] -> fail $"特殊な見た目の「%s{kind.Name}」の部位が空です"
        | Among parts ->
            for part in parts do
                if not (List.contains part template.Parts) then
                    fail $"特殊な見た目の「%s{kind.Name}」の部位「%s{part}」が汎用テンプレートにありません"

    template

/// 文書のテキストから枠を読む。
let parse (text: string) : Template =
    let reading =
        text.Split '\n'
        |> Array.fold
            read
            { Section = None
              Part = None
              Parts = []
              Slots = []
              Kinds = [] }

    check
        { Parts = List.rev reading.Parts
          Slots = List.rev reading.Slots
          Kinds = List.rev reading.Kinds }

/// 名前でスロットを引く。
let tryFindSlot (template: Template) (name: string) : Slot option =
    template.Slots |> List.tryFind (fun slot -> slot.Name = name)

/// 名前で特殊な見た目の種類を引く。
let tryFindKind (template: Template) (name: string) : Kind option =
    template.Kinds |> List.tryFind (fun kind -> kind.Name = name)
