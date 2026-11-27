/// `00-attributes.md`が定める属性の分類。
///
/// 文書は次の構造になっている。
///
///     ## Identity セグメント      (セグメント)
///     ### 髪                     (カテゴリ)
///     #### 髪色                  (属性)
///     - 選択: 単一
///     - 優先度: high
///     - 値:
///         - `black_hair`          (値。グループの項目の下へ入れ子にしてもよい)
module BluePromptRfc.Attributes

open System
open XParsec
open XParsec.CharParsers
open XParsec.Parsers

/// 記述を分ける2つのセグメント。
/// 人物に固有の見た目と、衣装で変わる見た目。
type Segment =
    | Identity
    | Outfit

/// セグメントの文書での名前。
let segmentName (segment: Segment) : string =
    match segment with
    | Identity -> "Identity"
    | Outfit -> "Outfit"

/// タグを置く場所。
/// Attributeが無いのは、カテゴリまでしか決められなかった配置。
type Target =
    { Segment: Segment
      Category: string
      Attribute: string option }

/// 属性まで決まった配置。
let attribute (segment: Segment) (category: string) (name: string) : Target =
    { Segment = segment
      Category = category
      Attribute = Some name }

/// カテゴリまでしか決まらない配置。
let category (segment: Segment) (name: string) : Target =
    { Segment = segment
      Category = name
      Attribute = None }

/// 文書の順に並べた属性と、各値が属する属性。
type Schema =
    { Order: Target list
      Values: Map<string, Target> }

/// 文書の1行の種類。
type private Line =
    /// 2階層目の見出し。
    /// セグメントではないものは、共通ルールや記述の順序のような分類の外の節。
    | SectionHeading of Segment option
    | CategoryHeading of string
    | AttributeHeading of string
    | Value of string
    | Other

/// 見出しの行の題名。`#`を階層の数だけ並べ、空白を1つ挟んで題名が続く。
let private heading (level: int) : Parse.TextParser<string> =
    pstring (String('#', level) + " ") >>. many1Chars anyChar |>> _.Trim()

/// セグメントの見出しの題名。`Identity セグメント`か`Outfit セグメント`。
let private segmentTitle: Parse.TextParser<Segment> =
    anyStringReturn [ "Identity", Identity; "Outfit", Outfit ] .>> pstring " セグメント"

/// 値の行のタグ。インデントしたリスト項目で、タグをバッククォートで囲む。
///
///         - `black_hair`
let private valueItem: Parse.TextParser<string> =
    Parse.blanks1 >>. pstring "- `" >>. many1Chars (satisfy (fun c -> c <> '`'))
    .>> pchar '`'

/// 文書の1行。
let private line: Parse.TextParser<Line> =
    let section =
        pstring "## " >>. ((segmentTitle .>> eof |>> Some) <|> (Parse.rest >>% None))

    (section |>> SectionHeading)
    <|> (heading 3 |>> CategoryHeading)
    <|> (heading 4 |>> AttributeHeading)
    <|> (valueItem |>> Value)

/// 行の種類を読む。見出しでも値でもない行は読み飛ばすものとして扱う。
let private classify (text: string) : Line =
    Parse.whole line text |> Option.defaultValue Other

/// 文書を上から読んでいる途中の、今いる場所。
type private Cursor =
    /// セグメントの外。
    | Outside
    /// セグメントの見出しの下で、まだカテゴリの見出しに届いていない。
    | InSegment of Segment
    /// カテゴリか属性の見出しの下。カテゴリの見出しの直下では属性がまだ無い。
    | At of Target

/// 文書を上から読んでいる途中の状態。Orderは逆順に積む。
type private Reading =
    { Cursor: Cursor
      Order: Target list
      Values: Map<string, Target> }

let private read (reading: Reading) (line: string) : Reading =
    match classify line, reading.Cursor with
    | SectionHeading(Some segment), _ ->
        { reading with
            Cursor = InSegment segment }
    | SectionHeading None, _ -> { reading with Cursor = Outside }
    | CategoryHeading name, InSegment segment
    | CategoryHeading name, At { Segment = segment } ->
        { reading with
            Cursor = At(category segment name) }
    | AttributeHeading name, At place ->
        let target = attribute place.Segment place.Category name

        { reading with
            Cursor = At target
            Order = target :: reading.Order }
    | Value tag, At({ Attribute = Some _ } as target) ->
        // 複数の属性に載っている値は、最初に載っていた属性のものとする。
        if Map.containsKey tag reading.Values then
            reading
        else
            { reading with
                Values = Map.add tag target reading.Values }
    | _ -> reading

/// 文書のテキストから属性の値リストを読む。
let parse (text: string) : Schema =
    let reading =
        text.Split '\n'
        |> Array.fold
            read
            { Cursor = Outside
              Order = []
              Values = Map.empty }

    { Order = List.rev reading.Order
      Values = reading.Values }

/// 記述の並び順を決めるキー。
/// 文書に載っている属性を文書の順に並べ、
/// その後ろへ、載っているカテゴリの中の載っていない属性、カテゴリまでしか決まらない配置を続ける。
let rank (schema: Schema) (target: Target) : int * int =
    let firstInCategory () =
        schema.Order
        |> List.tryFindIndex (fun known ->
            known.Segment = target.Segment && known.Category = target.Category)
        |> Option.defaultValue (List.length schema.Order)

    match target.Attribute with
    | Some _ ->
        match List.tryFindIndex ((=) target) schema.Order with
        | Some index -> 0, index
        | None -> 1, firstInCategory ()
    | None -> 2, firstInCategory ()
