/// WD14 Taggerのタグ辞書(selected_tags.csv)の読み取りと、使用回数の集計。
module BluePromptRfc.Wd14

open System.IO
open Microsoft.VisualBasic.FileIO

/// 辞書の1行。
type Tag =
    {
        Name: string
        /// danbooruのタグのカテゴリ番号。0がgeneral、4がcharacter、9がレーティング。
        Category: int
        /// 学習データでの使用回数。
        Count: int
    }

[<Literal>]
let private generalCategory = 0

/// レーティングの擬似タグ。CSVにはgeneralとしても載っているが、見た目のタグではない。
let private ratingTags = set [ "general"; "sensitive"; "questionable"; "explicit" ]

/// CSVのテキストを読む。列は見出しの名前で引く。
/// `don't_say_"lazy"`のように引用符を含むタグ名があるため、引用符の規則を解釈して読む。
let parse (csv: string) : Tag list =
    use reader = new StringReader(csv)

    use parser =
        new TextFieldParser(
            reader,
            Delimiters = [| "," |],
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = false
        )

    let rows =
        [ while not parser.EndOfData do
              yield parser.ReadFields() ]

    match rows with
    | [] -> []
    | header :: rows ->
        let column (name: string) : int = Array.findIndex ((=) name) header
        let name, category, count = column "name", column "category", column "count"

        [ for row in rows ->
              { Name = row[name]
                Category = int row[category]
                // 使用回数が空欄の行は0回として読む。
                Count = Str.nonEmpty row[count] |> Option.map int |> Option.defaultValue 0 } ]

/// レーティングの擬似タグを除いたgeneralのタグ。
let generalTags (tags: Tag list) : Tag list =
    tags
    |> List.filter (fun tag -> tag.Category = generalCategory && not (ratingTags.Contains tag.Name))

/// 使用回数の多い順に並べる。同じ回数のタグは辞書の順のまま。
let rankByCount (tags: Tag list) : Tag list = List.sortByDescending _.Count tags

/// 使用回数の多い順に並べたタグの、先頭n件が全体の使用回数に占める割合。
/// タグの件数を超えるnは除く。
let coverage (points: int list) (ranked: Tag list) : (int * float) list =
    // cumulative[n]が先頭n件の合計になる。
    let cumulative =
        ranked |> List.toArray |> Array.scan (fun sum tag -> sum + int64 tag.Count) 0L

    let total = float (Array.last cumulative)

    [ for point in points do
          if point < cumulative.Length then
              yield point, float cumulative[point] / total ]

/// 使用回数の順位表の1行。
let rankingLine (tag: Tag) : string = $"%10d{tag.Count}  %s{tag.Name}"
