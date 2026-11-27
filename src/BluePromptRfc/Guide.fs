/// 200キャラLoRAのガイド記事(Civitaiの記事4893)から、キャラクターごとのプロンプトを読む。
///
/// 記事の本文は次の並びになっている。
///
///     <h3><strong>学校</strong></h3>
///     <p><a><strong>部活</strong></a></p>
///     <p><a href="https://danbooru.donmai.us/wiki_pages/<tag>_(blue_archive)">
///         Romaji Name</a> / 日本語名 (注記)</p>
///     <pre><code>base_\(blue_archive\),1girl,...</code></pre>
///     <pre><code>1girl,...,base_\(version\)_\(blue_archive\),...</code></pre>
///
/// 実在のキャラクターの名前の行は、
/// 必ずdanbooruのwikiの`<tag>_(blue_archive)`へのリンクを持つ。
/// URLの中のタグがそのキャラクターの基底のトリガータグなので、これを目印にする。
/// 前書きや凡例や、wikiへのリンクを持たないトリガーワードの一覧は、これで自然に外れる。
///
/// 記事はキャラクターの一覧と学校別の節とで全員を2回載せているため、
/// 同じ基底のタグの行は1人にまとめる。
module BluePromptRfc.Guide

open System
open System.Text.Json
open AngleSharp.Dom
open AngleSharp.Html.Parser
open XParsec
open XParsec.CharParsers
open XParsec.Parsers

/// 衣装1つ分のプロンプト。
type Costume =
    {
        /// 衣装の名前。通常衣装は`normal`。
        Name: string
        /// 記事に書かれたプロンプト。
        Prompt: string
        /// プロンプトをカンマで分けたタグ。
        Tags: string list
    }

/// 記事に載っているキャラクター1人分。
type Character =
    {
        /// ローマ字の名前。
        Name: string option
        Japanese: string option
        /// 名前の後ろに付いた再現度の注記。`?`と`!`と`-`のどれか。
        Note: string option
        School: string option
        Section: string option
        /// 基底のトリガータグから`_(blue_archive)`を除いたもの。
        BaseTag: string
        Costumes: Costume list
    }

/// ページの埋め込みデータの中に記事の本文が見つからなかった時。
/// サイト側の構造が変わった可能性が高い。
exception ArticleNotFound with
    override _.Message = "ガイド記事のページの中に記事の本文が見つかりません"

[<Literal>]
let private triggerSuffix = "_(blue_archive)"

[<Literal>]
let private wikiPrefix = "https://danbooru.donmai.us/wiki_pages/"

/// 記事のページから、記事の本文のHTMLを取り出す。
///
/// 本文はページへ描画されておらず、`__NEXT_DATA__`の`trpcState`の中にだけある。
/// `trpcState`は値を配列へ平らに並べて、オブジェクトのプロパティを配列の添字で表した文字列で、
/// 記事は`title`と`content`を持つオブジェクトとして入っている。
let articleHtml (page: string) : string =
    let document = HtmlParser().ParseDocument page

    let values =
        match document.QuerySelector "script#__NEXT_DATA__" with
        | null -> raise ArticleNotFound
        | script ->
            (JsonCodec.deserialize<JsonElement> script.TextContent)
                .GetProperty("props")
                .GetProperty("pageProps")
                .GetProperty("trpcState")
                .GetString()
            |> JsonCodec.deserialize<JsonElement>
            |> _.EnumerateArray()
            |> Array.ofSeq

    /// 添字が指す先の文字列。
    let referencedString (index: JsonElement) : string option =
        match index.TryGetInt32() with
        | true, index when
            0 <= index
            && index < values.Length
            && values[index].ValueKind = JsonValueKind.String
            ->
            Some(values[index].GetString())
        | _ -> None

    values
    |> Array.tryPick (fun value ->
        if value.ValueKind = JsonValueKind.Object then
            match JsonCodec.tryProperty "title" value, JsonCodec.tryProperty "content" value with
            | Some _, Some content -> referencedString content
            | _ -> None
        else
            None)
    |> Option.defaultWith (fun () -> raise ArticleNotFound)

/// 名前の行から読めた内容。
type private NameLine =
    { BaseTag: string
      Name: string option
      Japanese: string option
      Note: string option }

/// 本文の中の、解析に使う要素。
type private Token =
    | School of string
    | Club of string
    | Name of NameLine
    | Prompt of string

/// 日本語の名前を選ぶ。
/// かなを含む並びを日本語の名前とし、無ければ最初の並びにする。
/// 漢字だけの並びは中国語訳なので、かなを含む並びがあればそちらを採る。
let japaneseName (text: string) : string option =
    let runs = Str.cjkRuns text

    runs |> List.tryFind Str.hasKana |> Option.orElse (List.tryHead runs)

/// 再現度の注記。括弧で囲んだ`?`か`!`か`-`の1文字。
let private note: Parse.TextParser<string> =
    Parse.openParen >>. Parse.matched (anyOf "?!-") .>> Parse.closeParen

/// 名前の行の、リンクの後ろに続く部分。名前の書かれた部分と、末尾の注記に分けて読む。
///
///     / 空崎 ヒナ (-)
///     / 空崎 ヒナ
///     アロナ 阿罗娜
let private nameTail: Parse.TextParser<string * string option> =
    let noted =
        Parse.textUntil (Parse.blanks >>. note .>> Parse.blanks .>> eof)
        |>> fun (names, note) -> names, Some note

    let plain = Parse.rest |>> fun names -> names, None

    optional (pchar '/') >>. Parse.blanks >>. (noted <|> plain)

/// 要素の中で、anchorより後ろにあるテキストを空白で繋ぐ。
let private textAfter (anchor: IElement) (container: IElement) : string =
    container.GetDescendants()
    |> Seq.skipWhile (fun node -> not (obj.ReferenceEquals(node, anchor)))
    |> Seq.choose (fun node ->
        match node with
        | :? IText when not (anchor.Contains node) -> Some node.TextContent
        | _ -> None)
    |> String.concat " "

/// wikiへのリンクのURLから基底のタグを読む。
/// キャラクター以外のwikiページへのリンクはNone。
let private baseTagOfLink (anchor: IElement) : string option =
    let wikiTag =
        Uri.UnescapeDataString(anchor.GetAttribute("href").Substring(wikiPrefix.Length).Trim())

    if wikiTag.EndsWith(triggerSuffix, StringComparison.OrdinalIgnoreCase) then
        wikiTag.Substring(0, wikiTag.Length - triggerSuffix.Length).Trim()
        |> Str.nonEmpty
        |> Option.map (fun tag -> tag.ToLowerInvariant().Replace(' ', '_'))
    else
        None

/// 段落がキャラクターの名前の行なら、その内容を読む。
let private nameLine (paragraph: IElement) : NameLine option =
    // 太字を含む段落は部活の見出しや強調した前書きで、名前の行ではない。
    if isNull (paragraph.QuerySelector "strong") then
        paragraph.QuerySelector $"a[href^='%s{wikiPrefix}']"
        |> Option.ofObj
        |> Option.bind (fun anchor ->
            baseTagOfLink anchor
            |> Option.map (fun baseTag ->
                // 後ろに何が続いていても名前と注記へ分けられるので、読めない行は無い。
                let names, note =
                    Str.squash (textAfter anchor paragraph)
                    |> Parse.whole nameTail
                    |> Option.defaultValue ("", None)

                { BaseTag = baseTag
                  Name = Str.nonEmpty (Str.squash anchor.TextContent)
                  Japanese = japaneseName names
                  Note = note }))
    else
        None

/// 子要素が指定した名前の要素1つだけなら、その要素を返す。
let private onlyChild (localName: string) (element: IElement) : IElement option =
    match List.ofSeq element.Children with
    | [ child ] when child.LocalName = localName -> Some child
    | _ -> None

/// 要素を解析に使うトークンとして読む。関係の無い要素はNone。
let private tokenOf (element: IElement) : Token option =
    match element.LocalName with
    | "h3" -> Some(School(Str.squash element.TextContent))
    | "pre" -> onlyChild "code" element |> Option.map (fun code -> Prompt code.TextContent)
    | _ ->
        // リンクの中の太字だけでできた段落は部活の見出し。
        let club =
            onlyChild "a" element
            |> Option.bind (onlyChild "strong")
            |> Option.filter (fun strong ->
                strong.Children.Length = 0
                && element.TextContent.Trim() = strong.TextContent.Trim())

        match club with
        | Some strong -> Some(Club(strong.TextContent.Trim()))
        | None -> nameLine element |> Option.map Name

/// プロンプトの中のバージョン付きのトリガータグから衣装を決める。
/// `base_(blue_archive)`しか無ければ通常衣装で、
/// `base_(version)_(blue_archive)`があればそのバージョンの衣装。
let detectCostume (baseTag: string) (prompt: string) : string =
    let version: Parse.TextParser<string> =
        pstring (baseTag + "_(") >>. many1Chars (satisfy (fun c -> c <> ')'))
        .>> pstring ")_(blue_archive)"

    Parse.search version prompt |> Option.defaultValue "normal"

/// 本文を上から読んでいる途中の状態。
type private Reading =
    {
        School: string option
        Section: string option
        /// 直前の名前の行のキャラクター。続くプロンプトの持ち主になる。
        Current: string option
        /// 現れた順の基底のタグ。逆順に積む。
        Order: string list
        Characters: Map<string, Character>
    }

/// 2回目以降に現れた名前の行で、最初の行に足りなかった項目を補う。
/// 学校と部活は最初に現れた場所のものを残す。
let private supplement (reading: Reading) (line: NameLine) (known: Character) : Character =
    { known with
        Name =
            match line.Name, known.Name with
            | Some name, Some knownName when
                String.Equals(name, knownName, StringComparison.OrdinalIgnoreCase)
                ->
                known.Name
            | Some name, _ -> Some name
            | None, _ -> known.Name
        Japanese = known.Japanese |> Option.orElse line.Japanese
        Note = known.Note |> Option.orElse line.Note
        School = known.School |> Option.orElse reading.School
        Section =
            if Option.isSome known.School then
                known.Section
            else
                reading.Section }

let private read (reading: Reading) (token: Token) : Reading =
    match token with
    | School name ->
        { reading with
            School = Str.nonEmpty name
            Section = None
            Current = None }
    | Club name ->
        { reading with
            Section = Some name
            Current = None }
    | Name line ->
        let character, order =
            match Map.tryFind line.BaseTag reading.Characters with
            | Some known -> supplement reading line known, reading.Order
            | None ->
                { Name = line.Name
                  Japanese = line.Japanese
                  Note = line.Note
                  School = reading.School
                  Section = reading.Section
                  BaseTag = line.BaseTag
                  Costumes = [] },
                line.BaseTag :: reading.Order

        { reading with
            Current = Some line.BaseTag
            Order = order
            Characters = Map.add line.BaseTag character reading.Characters }
    | Prompt text ->
        // プロンプトの括弧はバックスラッシュでエスケープして書かれている。
        let prompt = (Str.squash (text.Replace("\\", ""))).TrimEnd ','

        match
            reading.Current
            |> Option.bind (fun current -> Map.tryFind current reading.Characters)
        with
        | Some character when not (String.IsNullOrEmpty prompt) ->
            let costume =
                { Name = detectCostume character.BaseTag prompt
                  Prompt = prompt
                  Tags = Str.splitTrimmed [| ',' |] prompt }

            { reading with
                Characters =
                    reading.Characters
                    |> Map.add
                        character.BaseTag
                        { character with
                            Costumes = character.Costumes @ [ costume ] } }
        | _ -> reading

/// 記事の本文のHTMLから、キャラクターを現れた順に読む。
let parseArticle (html: string) : Character list =
    let reading =
        HtmlParser().ParseDocument(html).QuerySelectorAll "h3, p, pre"
        |> Seq.choose tokenOf
        |> Seq.fold
            read
            { School = None
              Section = None
              Current = None
              Order = []
              Characters = Map.empty }

    reading.Order
    |> List.rev
    |> List.map (fun baseTag -> reading.Characters[baseTag])

/// リンクだけで名前の書かれていないキャラクターの名前を、danbooruのキャラクター一覧から補う。
let backfillNames
    (characterList: CharacterList.Entry list)
    (characters: Character list)
    : Character list =
    let lookup (field: CharacterList.Entry -> string option) : Map<string, string> =
        characterList
        |> List.choose (fun entry ->
            field entry |> Option.map (fun value -> Str.baseTag entry.Tag, value))
        |> Map.ofList

    let japanese = lookup _.Japanese
    let display = lookup _.Display

    characters
    |> List.map (fun character ->
        let fill (known: string option) (names: Map<string, string>) : string option =
            known |> Option.orElse (Map.tryFind character.BaseTag names)

        { character with
            Name = fill character.Name display
            Japanese = fill character.Japanese japanese })
