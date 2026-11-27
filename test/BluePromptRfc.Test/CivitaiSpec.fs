module BluePromptRfc.Test.CivitaiSpec

open System.Text.Json
open System.Threading.Tasks
open Xunit
open BluePromptRfc
open BluePromptRfc.Test.LocalServer

/// APIが返すモデルの1件。
let private rawModel (id: int) : string =
    $"""{{"id": %d{id}, "name": "model %d{id}", "description": "<p>d</p>"}}"""

/// モデル一覧の1ページ。cursorがあれば次のページがある。
let private page (ids: int list) (cursor: string option) : Response =
    let items = ids |> List.map rawModel |> String.concat ", "

    let metadata =
        match cursor with
        | Some cursor -> $"""{{"nextCursor": "%s{cursor}"}}"""
        | None -> "{}"

    ok $"""{{"items": [%s{items}], "metadata": %s{metadata}}}"""

[<Fact>]
let ``modelOfは解析に使う項目だけを残す`` () =
    let model =
        Civitai.modelOf (
            JsonCodec.deserialize<JsonElement>
                """
                {
                  "id": 1,
                  "name": "model 1",
                  "type": "LORA",
                  "description": "<p>d</p>",
                  "tags": ["anime", {"name": "character"}, ""],
                  "baseModel": "SDXL",
                  "baseModels": ["Illustrious", "Pony"],
                  "stats": {"downloadCount": 3},
                  "ignored": "x"
                }
                """
        )

    Assert.Equal(1, model.Id)
    Assert.Equal("model 1", model.Name)
    Assert.Equal(Some "LORA", model.Type)
    Assert.Equal("<p>d</p>", model.Description)
    // タグは文字列でもnameを持つオブジェクトでも読み、空の名前は捨てる。
    Assert.Equal<string list>([ "anime"; "character" ], model.Tags)
    // 複数のベースモデルがあれば、そちらを繋いだものを優先する。
    Assert.Equal("Illustrious, Pony", model.BaseModel)
    Assert.Equal(Some 3, model.Stats |> Option.map _.GetProperty("downloadCount").GetInt32())

[<Fact>]
let ``modelOfは省略された項目を空として読む`` () =
    let model = Civitai.modelOf (JsonCodec.deserialize<JsonElement> (rawModel 1))

    Assert.Equal(None, model.Type)
    Assert.Equal<string list>([], model.Tags)
    Assert.Equal("", model.BaseModel)
    Assert.True(Option.isNone model.Stats)

[<Fact>]
let ``モデルは読み書きしても同じ値に戻る`` () =
    // 統計は中身を解釈せずJSONのまま持つので、ファイルへ書いた後も読み戻せることを固定する。
    let model =
        Civitai.modelOf (
            JsonCodec.deserialize<JsonElement>
                """{"id": 1, "name": "n", "tags": ["a"], "stats": {"downloadCount": 3}}"""
        )

    let restored = JsonCodec.deserialize<Civitai.Model> (JsonCodec.serialize model)

    Assert.Equal({ model with Stats = None }, { restored with Stats = None })

    Assert.Equal(Some 3, restored.Stats |> Option.map _.GetProperty("downloadCount").GetInt32())

[<Theory>]
[<InlineData("query", "blue archive")>]
[<InlineData("sort", "Highest Rated")>]
let ``fetchModelsはカーソルを辿る`` (name: string, value: string) : Task =
    task {
        let! models, requests =
            withServer (sequence [ page [ 1 ] (Some "c1"); page [ 2 ] None ]) (fun endpoint ->
                Civitai.fetchModels endpoint 200 [ name, value ])

        Assert.Equal<int list>([ 1; 2 ], models |> List.map _.Id)

        match requests with
        | [ first; second ] ->
            Assert.Equal("/models", first.Path)
            // 種類は`types`を繰り返して指定する。単数形の`type`はAPIに無視される。
            Assert.StartsWith("types=LORA&types=LoCon&types=DoRA&", first.RawQuery)
            Assert.False(first.Query.ContainsKey "type")
            Assert.Equal(value, first.Query[name])
            Assert.False(first.Query.ContainsKey "cursor")
            Assert.Equal("c1", second.Query["cursor"])
            // APIはページ番号を無視するので、ページ番号には頼らない。
            Assert.False(first.Query.ContainsKey "page" || second.Query.ContainsKey "page")
        | unexpected -> failwith $"想定外のリクエストの数です: %d{List.length unexpected}"
    }

[<Fact>]
let ``fetchModelsは重複を除いて上限で打ち切る`` () : Task =
    task {
        let! models, requests =
            withServer
                (sequence
                    [ page [ 1; 2 ] (Some "c1"); page [ 2; 3 ] (Some "c2"); page [ 4; 5 ] None ])
                (fun endpoint -> Civitai.fetchModels endpoint 3 [ "sort", "Most Downloaded" ])

        Assert.Equal<int list>([ 1; 2; 3 ], models |> List.map _.Id)
        // 上限に届いたら次のページは取りに行かない。
        Assert.Equal(2, List.length requests)
    }

[<Fact>]
let ``fetchModelsは空のページで止まる`` () : Task =
    task {
        let! models, requests =
            withServer (sequence [ page [ 1 ] (Some "c1"); page [] (Some "c2") ]) (fun endpoint ->
                Civitai.fetchModels endpoint 200 [ "sort", "Newest" ])

        Assert.Equal<int list>([ 1 ], models |> List.map _.Id)
        Assert.Equal(2, List.length requests)
    }

[<Fact>]
let ``APIキーは与えられた時だけ送る`` () =
    let authorization (apiKey: string option) : string option =
        (Civitai.endpoint apiKey).Headers
        |> List.tryFind (fun (name, _) -> name = "Authorization")
        |> Option.map snd

    Assert.Equal(None, authorization None)
    Assert.Equal(Some "Bearer secret", authorization (Some "secret"))

[<Fact>]
let ``fetchDetailは説明文を取得する`` () : Task =
    task {
        let! detail, requests =
            withServer (fun _ -> ok (rawModel 5)) (fun endpoint -> Civitai.fetchDetail endpoint 5)

        let expected: Civitai.Detail =
            { Id = 5
              Name = "model 5"
              Description = "<p>d</p>" }

        Assert.Equal(expected, detail)

        Assert.Equal("/models/5", (List.exactlyOne requests).Path)
    }
