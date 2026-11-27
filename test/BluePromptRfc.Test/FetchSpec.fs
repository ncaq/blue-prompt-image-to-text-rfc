module BluePromptRfc.Test.FetchSpec

open System.IO
open System.Threading.Tasks
open Xunit
open BluePromptRfc
open BluePromptRfc.Test.LocalServer
open BluePromptRfc.Test.RepositorySpec

/// 全ての取得先を同じローカルサーバへ向ける。
let private endpoints (endpoint: Http.Endpoint) : Fetch.Endpoints =
    { Danbooru = endpoint
      CivitaiApi = endpoint
      CivitaiSite = endpoint }

[<Fact>]
let ``一次資料は取得したまま保存する`` () : Task =
    task {
        let repository = createRepository ""

        let respond (request: Request) : Response =
            match request.Path with
            | "/wiki_pages/list_of_blue_archive_characters.json" -> ok """{"body":   "h3#a. A"}"""
            | "/articles/4893" -> ok "<p>記事</p>"
            | _ -> status 404

        let! _ =
            withServer respond (fun endpoint ->
                task {
                    do! Fetch.characterList (endpoints endpoint) repository
                    do! Fetch.guideArticle (endpoints endpoint) repository
                })

        // 整形し直さないので、空白の入り方も取得した時のまま。
        Assert.Equal(
            """{"body":   "h3#a. A"}""",
            File.ReadAllText(Repository.rawCharacterList repository)
        )

        Assert.Equal("<p>記事</p>", File.ReadAllText(Repository.rawGuideArticle repository))
    }

[<Fact>]
let ``civitaiDetailsは決まったモデルの説明文を保存する`` () : Task =
    task {
        let repository = createRepository ""

        let respond (request: Request) : Response =
            let id = Path.GetFileName request.Path
            ok $"""{{"id": %s{id}, "name": "model %s{id}", "description": "<p>d</p>"}}"""

        let! _ =
            withServer respond (fun endpoint ->
                Fetch.civitaiDetails (endpoints endpoint) repository)

        let details = JsonFile.read (Repository.civitaiDetails repository)

        // 全キャラLoRAの説明文は再生成の入力なので、必ず含まれる。
        Assert.Contains(Civitai.allCharactersModelId, details |> List.map _.Id)
        Assert.All(details, (fun detail -> Assert.Equal("<p>d</p>", detail.Description)))
    }

[<Fact>]
let ``civitaiModelsは検索クエリごとの結果を保存する`` () : Task =
    task {
        let repository = createRepository ""

        // クエリごとに違うモデルを1件だけ返す。
        let respond (request: Request) : Response =
            let id =
                match Map.tryFind "query" request.Query, request.Query["sort"] with
                | Some "blue archive", _ -> 3
                | Some "blue_archive", _ -> 4
                | Some _, _ -> 5
                | None, "Highest Rated" -> 1
                | None, _ -> 2

            ok $"""{{"items": [{{"id": %d{id}, "name": "model %d{id}"}}], "metadata": {{}}}}"""

        let! _, requests =
            withServer respond (fun endpoint -> Fetch.civitaiModels (endpoints endpoint) repository)

        let models = JsonFile.read (Repository.civitaiModels repository)

        Assert.Equal<int list list>(
            [ [ 1 ]; [ 2 ]; [ 3 ]; [ 4 ]; [ 5 ] ],
            Civitai.queries models |> List.map (List.map _.Id)
        )

        Assert.Equal(5, List.length requests)
    }
