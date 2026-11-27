/// 見た目のテンプレートに、キャラクターの衣装1つ分のタグを書き込んだ記入結果。
///
/// `data/appearance.json`の衣装ごとに1つ作り、1つのファイルとして書き出す。
/// 書き方は`03-appearance-template.md`の記入用の空テンプレートに従う。
/// 値の無いスロットと、スロットが全て空の部位は書かない。
module BluePromptRfc.Sheet

open System.IO
open BluePromptRfc.Template

/// 記入した1行。スロットか特殊な見た目の部位の名前と、そこに書くタグ。
type Entry = { Label: string; Tags: string list }

/// 汎用テンプレートの部位1つ分の記入。
type Section = { Part: string; Entries: Entry list }

/// 衣装1つ分の記入結果。
type Sheet =
    {
        BaseTag: string
        /// 見出しに使うキャラクターの名前。
        Title: string
        Costume: string
        /// 同じキャラクターに同じ名前の衣装が複数ある時の、何番目か。1から数える。
        Variant: int option
        Triggers: string list
        /// タグの出所の、人が読む名前。
        Sources: string list
        /// 出所の記事の解析で壊れていたトークンを直した記録。
        Notes: string list
        /// 汎用テンプレートの部位。値のある部位だけを上から順に並べる。
        Sections: Section list
        /// 特殊な見た目。部位ごとに1行にする。
        Special: Entry list
        Belongings: string list
        /// テンプレートの対象外として書かなかったタグ。
        Excluded: string list
        /// 置き場所を決められなかったタグ。
        Unplaced: string list
        /// 必須なのに元のデータに値が無いスロット。
        Missing: string list
    }

/// 出所の名前と、人が読む名前。
let private sourceNames: Map<string, string> =
    Map [ "anima", "Anima系LoRA"; "lora200", "200キャラLoRA" ]

/// 必須のスロットの但し書きのうち、このデータでは常に満たすもの。
/// データはブルアカのキャラクターの正規の一覧に載っている生徒だけを集めている。
[<Literal>]
let private studentProviso = "ブルアカの生徒"

/// 上下が一続きの衣服を着ていれば書かなくてよい、という但し書き。
[<Literal>]
let private onePieceProviso = "一続きの衣服の時は不要"

/// 必須なのに元のデータに値が無いスロット。
/// 写っているかどうかのように、データからは判断できない但し書きのスロットは数えない。
let private missingSlots (template: Template) (placed: Placement.Placed list) : string list =
    let filled =
        placed
        |> List.choose (fun item ->
            match item.Destination with
            | Placement.Generic slot -> Some slot
            | _ -> None)
        |> set

    let required (slot: Slot) : bool =
        match slot.Requirement with
        | WhenApplicable -> false
        | Required None -> true
        | Required(Some proviso) when proviso = studentProviso -> true
        | Required(Some proviso) when proviso = onePieceProviso ->
            not (Placement.coversLowerBody placed)
        | Required(Some _) -> false

    template.Slots
    |> List.filter (fun slot -> required slot && not (filled.Contains slot.Name))
    |> List.map _.Name

let private sheetOf
    (template: Template)
    (resolver: Resolution.Resolver)
    (character: Appearance.Character)
    (variant: int option)
    (costume: Appearance.Costume)
    : Sheet =
    let placed = Placement.place template resolver (costume.Identity @ costume.Outfit)

    /// 置き場所が当てはまるタグを、書く順のまま取り出す。
    let tagsWhere (predicate: Placement.Destination -> bool) : string list =
        placed |> List.filter (fun item -> predicate item.Destination) |> List.map _.Tag

    let entry (label: string) (tags: string list) : Entry option =
        match tags with
        | [] -> None
        | tags -> Some { Label = label; Tags = tags }

    let sections =
        template.Parts
        |> List.choose (fun part ->
            let entries =
                template.Slots
                |> List.filter (fun slot -> slot.Part = part)
                |> List.choose (fun slot ->
                    entry
                        slot.Name
                        (tagsWhere (fun destination -> destination = Placement.Generic slot.Name)))

            match entries with
            | [] -> None
            | entries -> Some { Part = part; Entries = entries })

    let special =
        template.Parts
        |> List.choose (fun part ->
            entry
                part
                (tagsWhere (fun destination ->
                    match destination with
                    | Placement.Special(_, at) -> at = part
                    | _ -> false)))

    { BaseTag = character.BaseTag
      Title = Appearance.title character
      Costume = costume.Name
      Variant = variant
      Triggers = costume.Triggers
      Sources =
        character.Sources
        |> List.map (fun source -> Map.tryFind source sourceNames |> Option.defaultValue source)
      Notes = costume.Notes
      Sections = sections
      Special = special
      Belongings = tagsWhere (fun destination -> destination = Placement.Belonging)
      Excluded = tagsWhere (fun destination -> destination = Placement.Excluded)
      Unplaced = tagsWhere (fun destination -> destination = Placement.Unplaced)
      Missing = missingSlots template placed }

/// 全てのキャラクターの全ての衣装を、テンプレートに当てはめる。
/// テンプレートと置き場所の表の食い違いは、先にPlacement.validateで確かめておく。
let build
    (template: Template)
    (resolver: Resolution.Resolver)
    (characters: Appearance.Character list)
    : Sheet list =
    [ for character in characters do
          let counts = character.Costumes |> List.countBy _.Name |> Map.ofList

          yield!
              character.Costumes
              |> List.mapi (fun index costume ->
                  // 同じ名前の衣装が複数あれば、その名前の中で何番目かを数える。
                  let variant =
                      if counts[costume.Name] > 1 then
                          character.Costumes
                          |> List.take (index + 1)
                          |> List.filter (fun earlier -> earlier.Name = costume.Name)
                          |> List.length
                          |> Some
                      else
                          None

                  sheetOf template resolver character variant costume) ]

/// 拡張子を除いたファイルの名前。同じ名前の衣装が複数あれば、何番目かを添える。
let private stem (sheet: Sheet) : string =
    match sheet.Variant with
    | Some variant -> $"%s{sheet.Costume}_%d{variant}"
    | None -> sheet.Costume

/// 書き出す先の、記入結果のディレクトリからの相対パス。
/// キャラクターごとのディレクトリに、衣装ごとのファイルを置く。
let path (sheet: Sheet) : string =
    Path.Combine(sheet.BaseTag, stem sheet + ".md")

/// タグの並びを、カンマ区切りの1つのインラインコードにする。
let private tagCode (tags: string list) : string = $"""`%s{String.concat ", " tags}`"""

/// 衣装のタグを、テンプレートの上から順に全て繋げたもの。そのまま生成プロンプトの外見部分になる。
let prompt (sheet: Sheet) : string list =
    (sheet.Sections |> List.collect _.Entries |> List.collect _.Tags)
    @ (sheet.Special |> List.collect _.Tags)
    @ sheet.Belongings

/// 行の並びを、各行の末尾に改行を付けた1つの文字列にする。
let private joinLines (lines: string list) : string =
    lines |> List.map (fun line -> line + "\n") |> String.concat ""

/// 記入結果のMarkdown。
let render (sheet: Sheet) : string =
    let costume =
        match sheet.Variant with
        | Some variant -> $"`%s{sheet.Costume}` (同じ名前の衣装の%d{variant}つ目)"
        | None -> $"`%s{sheet.Costume}`"

    /// 値がある時だけ書く、名前と値のリストの項目。
    let item (label: string) (value: string) (values: string list) : string list =
        match values with
        | [] -> []
        | _ -> [ $"- %s{label}: %s{value}" ]

    let properties =
        [ $"- キャラクター: `%s{sheet.BaseTag}`"; $"- 衣装: %s{costume}" ]
        @ item "トリガー" (tagCode sheet.Triggers) sheet.Triggers
        @ [ $"""- 出所: %s{String.concat ", " sheet.Sources}""" ]
        @ item "元のデータに無い必須のスロット" (String.concat ", " sheet.Missing) sheet.Missing
        @ item "テンプレートの対象外" (tagCode sheet.Excluded) sheet.Excluded
        @ item "置き場所を決められなかったタグ" (tagCode sheet.Unplaced) sheet.Unplaced
        @ item
            "注記"
            (sheet.Notes |> List.map (fun note -> $"`%s{note}`") |> String.concat ", ")
            sheet.Notes

    let entryLine (entry: Entry) : string =
        $"  - %s{entry.Label}: %s{tagCode entry.Tags}"

    let look =
        (sheet.Sections
         |> List.collect (fun section ->
             $"- %s{section.Part}" :: List.map entryLine section.Entries))
        @ (match sheet.Special with
           | [] -> []
           | special -> "- 特殊" :: List.map entryLine special)
        @ item "持ち物" (tagCode sheet.Belongings) sheet.Belongings

    let body =
        match look with
        | [] -> [ "## 見た目"; ""; "値のあるスロットがありません。" ]
        | look -> [ "## 見た目"; "" ] @ look @ [ ""; "## プロンプトの外見部分"; ""; tagCode (prompt sheet) ]

    [ $"# %s{sheet.Title} (%s{sheet.Costume})"; "" ] @ properties @ [ "" ] @ body
    |> joinLines

/// 記入結果のディレクトリの目次。
/// 全体の件数と、必須なのに値が無いスロットの数と、キャラクターごとのファイルへのリンクを並べる。
let renderIndex (template: Template) (sheets: Sheet list) : string =
    let total (pick: Sheet -> string list) : int =
        sheets |> List.sumBy (pick >> List.length)

    let characters = sheets |> List.map _.BaseTag |> List.distinct

    let missing =
        template.Slots
        |> List.choose (fun slot ->
            match sheets |> List.filter (fun sheet -> List.contains slot.Name sheet.Missing) with
            | [] -> None
            | lacking -> Some $"- %s{slot.Name}: %d{List.length lacking}衣装")

    let characterLine (baseTag: string) : string =
        let costumes = sheets |> List.filter (fun sheet -> sheet.BaseTag = baseTag)

        // リンク先はMarkdownのパスなので、OSの区切り文字ではなく`/`で繋ぐ。
        let links =
            costumes
            |> List.map (fun sheet -> $"[%s{stem sheet}](%s{sheet.BaseTag}/%s{stem sheet}.md)")
            |> String.concat ", "

        match costumes with
        | first :: _ -> $"- %s{first.Title} (`%s{baseTag}`): %s{links}"
        | [] -> $"- `%s{baseTag}`"

    [ "# 見た目のテンプレートの記入結果"
      ""
      "`03-appearance-template.md`のテンプレートに`data/appearance.json`のタグを当てはめて、"
      "キャラクターの衣装ごとに1つのファイルへ書き出したものです。"
      "`blue-prompt-rfc build`がこのディレクトリの中身を全て生成し直します。"
      ""
      $"- キャラ: %d{List.length characters}"
      $"- 衣装: %d{List.length sheets}"
      $"- テンプレートの対象外として書かなかったタグ: %d{total _.Excluded}件"
      $"- 置き場所を決められなかったタグ: %d{total _.Unplaced}件"
      ""
      "## 元のデータに無い必須のスロット"
      ""
      "元のLoRAのプロンプトは、トリガーで表される髪色などを省いていることがあります。"
      "そのため必須のスロットでも、値の無い衣装があります。"
      "" ]
    @ (match missing with
       | [] -> [ "該当するスロットはありません。" ]
       | missing -> missing)
    @ [ ""; "## キャラクター"; "" ]
    @ List.map characterLine characters
    |> joinLines
