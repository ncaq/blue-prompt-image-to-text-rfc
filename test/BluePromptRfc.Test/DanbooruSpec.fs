module BluePromptRfc.Test.DanbooruSpec

open System.Threading.Tasks
open Xunit
open BluePromptRfc
open BluePromptRfc.Test.LocalServer

/// タグ検索が返すタグの1件。
let private rawTag (id: int) (name: string) (postCount: int) : string =
    $"""{{"id": %d{id}, "name": "%s{name}", "post_count": %d{postCount}, """
    + """"category": 0, "is_deprecated": false}"""

/// パターンごとに決まったタグを返す、タグ検索の代わり。
let private respond (request: Request) : Response =
    let tags =
        match request.Query["search[name_matches]"] with
        | "*_hair" -> [ rawTag 1 "long_hair" 10; rawTag 2 "short_hair" 5 ]
        | "hair_*" -> [ rawTag 3 "hair_ornament" 7; rawTag 1 "long_hair" 10 ]
        | "black_hair" -> [ rawTag 42 "black_hair" 3 ]
        | _ -> []

    ok $"""[%s{String.concat ", " tags}]"""

let private hairColor = Attributes.attribute Attributes.Identity "髪" "髪色"

[<Fact>]
let ``fetchCategoryは重複を除いて投稿の件数の多い順に並べる`` () : Task =
    task {
        let! names, requests =
            withServer respond (fun endpoint ->
                Danbooru.fetchCategory endpoint [ "*_hair"; "hair_*" ])

        Assert.Equal<string list>([ "long_hair"; "hair_ornament"; "short_hair" ], names)

        let request = List.head requests
        Assert.Equal("/tags.json", request.Path)
        Assert.Equal("count", request.Query["search[order]"])
        // 語彙の収集では投稿の無いタグを隠す。
        Assert.Equal("true", request.Query["search[hide_empty]"])
    }

[<Fact>]
let ``validateは見つかったタグを返し無い値はNoneにする`` () : Task =
    task {
        let! validations, requests =
            withServer respond (fun endpoint ->
                task {
                    let! found = Danbooru.validate endpoint ("black_hair", hairColor)
                    let! missing = Danbooru.validate endpoint ("no_such_tag", hairColor)
                    return [ found; missing ]
                })

        let found: Danbooru.Validation =
            { Attribute = "髪色"
              Tag =
                Some
                    { Id = 42
                      Name = "black_hair"
                      PostCount = 3
                      Category = 0
                      IsDeprecated = false } }

        let missing: Danbooru.Validation = { Attribute = "髪色"; Tag = None }

        Assert.Equal<(string * Danbooru.Validation) list>(
            [ "black_hair", found; "no_such_tag", missing ],
            validations
        )

        // 投稿が1件も無いタグも実在するものとして数えるため、空のタグを隠さない。
        Assert.False((List.head requests).Query.ContainsKey "search[hide_empty]")
    }

[<Fact>]
let ``fetchVocabularyは語彙と実在の確認をまとめる`` () : Task =
    task {
        let schema: Attributes.Schema =
            { Order = [ hairColor ]
              Values = Map [ "black_hair", hairColor; "no_such_tag", hairColor ] }

        let! vocabulary, _ =
            withServer respond (fun endpoint ->
                Danbooru.fetchVocabulary endpoint [ "hair", [ "*_hair"; "hair_*" ] ] schema)

        Assert.Equal<Map<string, string list>>(
            Map [ "hair", [ "long_hair"; "hair_ornament"; "short_hair" ] ],
            vocabulary.Categories
        )

        Assert.Equal<string list>(
            [ "black_hair" ],
            vocabulary.AttributeValues
            |> Map.filter (fun _ validation -> Option.isSome validation.Tag)
            |> Map.keys
            |> List.ofSeq
        )

        Assert.Equal(2, Map.count vocabulary.AttributeValues)
    }

[<Fact>]
let ``fetchProfileは一緒に付いている一般タグの頻度を取得する`` () : Task =
    task {
        // 関連タグのAPIの応答から、解析に使う項目だけを残した形。
        let response =
            """
            {
              "query": "hina_(blue_archive)",
              "post_count": 5000,
              "related_tags": [
                {"tag": {"id": 1, "name": "long_hair"}, "frequency": 0.8},
                {"tag": {"id": 2, "name": "horns"}, "frequency": 0.75}
              ]
            }
            """

        let! profile, requests =
            withServer (fun _ -> ok response) (fun endpoint ->
                Danbooru.fetchProfile endpoint "hina_(blue_archive)")

        let expected: Danbooru.Profile =
            { Tag = "hina_(blue_archive)"
              PostCount = 5000
              Frequencies = Map [ "long_hair", 0.8; "horns", 0.75 ] }

        Assert.Equal(expected, profile)

        let request = List.exactlyOne requests
        Assert.Equal("/related_tag.json", request.Path)
        Assert.Equal("hina_(blue_archive)", request.Query["search[query]"])
        // キャラクターや作品のタグではなく、見た目を表す一般タグだけを取得する。
        Assert.Equal("general", request.Query["search[category]"])
    }

[<Fact>]
let ``配列ではない応答は失敗として止まる`` () : Task =
    task {
        // 壊れた応答を「タグが無い」と読むと、実在する値を無いものとして記録してしまう。
        let! _ =
            withServer (fun _ -> ok """{"success": false}""") (fun endpoint ->
                Assert.ThrowsAnyAsync<exn>(fun () -> Danbooru.fetchCategory endpoint [ "broken*" ]))

        ()
    }

[<Fact>]
let ``カテゴリのパターンは空白で分けられている`` () =
    let patterns = Map.ofList Danbooru.categoryPatterns
    Assert.Equal<string list>([ "*_hair"; "hair_*" ], patterns["hair"])
    // 複数行に分けて書いたパターンも、行をまたいで1つの並びになる。
    Assert.Equal(15, List.length patterns["expression"])
