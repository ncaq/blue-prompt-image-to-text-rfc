module BluePromptRfc.Test.HttpSpec

open System
open System.Text.Json
open System.Threading.Tasks
open Xunit
open BluePromptRfc
open BluePromptRfc.Test.LocalServer

/// やり直しを2回まで待たずに行う取得先。
let private retrying (endpoint: Http.Endpoint) : Http.Endpoint =
    { endpoint with
        RetryDelays = [ TimeSpan.Zero; TimeSpan.Zero ] }

[<Fact>]
let ``クエリとUser-Agentを送る`` () : Task =
    task {
        let! _, requests =
            withServer (fun _ -> ok "body") (fun endpoint ->
                Http.get id endpoint "api" [ "q", "blue archive"; "search[order]", "count" ])

        let request = List.exactlyOne requests
        Assert.Equal("/api", request.Path)
        Assert.Equal("blue archive", request.Query["q"])
        Assert.Equal("count", request.Query["search[order]"])
        Assert.Equal(Http.userAgent, request.Headers["User-Agent"])
    }

[<Fact>]
let ``取得先のヘッダを全てのリクエストへ付ける`` () : Task =
    task {
        let! _, requests =
            withServer (fun _ -> ok "body") (fun endpoint ->
                Http.get
                    id
                    { endpoint with
                        Headers = ("Authorization", "Bearer k") :: endpoint.Headers }
                    "api"
                    [])

        Assert.Equal("Bearer k", (List.exactlyOne requests).Headers["Authorization"])
    }

[<Fact>]
let ``本文をUTF-8として読む`` () : Task =
    task {
        let! body, _ =
            withServer (fun _ -> ok "<p>ヒナ</p>") (fun endpoint -> Http.get id endpoint "page" [])

        Assert.Equal("<p>ヒナ</p>", body)
    }

[<Theory>]
[<InlineData(429)>]
[<InlineData(503)>]
let ``一時的なステータスはやり直す`` (code: int) : Task =
    task {
        let! body, requests =
            withServer (sequence [ status code; status code; ok "done" ]) (fun endpoint ->
                Http.get id (retrying endpoint) "api" [])

        Assert.Equal("done", body)
        Assert.Equal(3, List.length requests)
    }

[<Fact>]
let ``接続の失敗はやり直す`` () : Task =
    task {
        let! body, requests =
            withServer (sequence [ Abort; ok "done" ]) (fun endpoint ->
                Http.get id (retrying endpoint) "api" [])

        Assert.Equal("done", body)
        Assert.Equal(2, List.length requests)
    }

[<Fact>]
let ``打ち切り時間を超えた応答はやり直す`` () : Task =
    task {
        let! body, requests =
            withServer (sequence [ Stall; ok "done" ]) (fun endpoint ->
                Http.get
                    id
                    { retrying endpoint with
                        Timeout = TimeSpan.FromMilliseconds 200. }
                    "api"
                    [])

        Assert.Equal("done", body)
        Assert.Equal(2, List.length requests)
    }

[<Fact>]
let ``繋がらない取得先はやり直しが尽きると接続の失敗になる`` () : Task =
    task {
        // サーバを止めた後の取得先には誰も居ない。
        let! closed, _ = withServer (fun _ -> ok "") (fun endpoint -> Task.FromResult endpoint)

        let! _ =
            Assert.ThrowsAsync<Net.Http.HttpRequestException>(fun () ->
                Http.get id (retrying closed) "api" [])

        ()
    }

[<Fact>]
let ``読めない本文もやり直す`` () : Task =
    task {
        // 応答が途中で切れた時のように、成功のステータスでも本文が壊れていることがある。
        let! value, requests =
            withServer (sequence [ ok "not json"; ok "[1, 2]" ]) (fun endpoint ->
                Http.get JsonCodec.deserialize<int list> (retrying endpoint) "api" [])

        Assert.Equal<int list>([ 1; 2 ], value)
        Assert.Equal(2, List.length requests)
    }

[<Fact>]
let ``やり直しが尽きたら最後の失敗を送出する`` () : Task =
    task {
        let! error, requests =
            withServer (fun _ -> status 500) (fun endpoint ->
                Assert.ThrowsAsync<Http.StatusError>(fun () ->
                    Http.get id (retrying endpoint) "api" []))

        match error :> exn with
        | Http.StatusError(_, code) -> Assert.Equal(500, code)
        | unexpected -> failwith $"想定外の例外です: %O{unexpected}"

        // 最初の1回と、やり直しの2回。
        Assert.Equal(3, List.length requests)
    }

[<Fact>]
let ``リクエスト自体の問題はやり直さない`` () : Task =
    task {
        let! _, requests =
            withServer (fun _ -> status 404) (fun endpoint ->
                Assert.ThrowsAsync<Http.StatusError>(fun () ->
                    Http.get id (retrying endpoint) "api" []))

        Assert.Equal(1, List.length requests)
    }

[<Fact>]
let ``壊れた本文はやり直しが尽きると読み取りの失敗になる`` () : Task =
    task {
        let! _, requests =
            withServer (fun _ -> ok "not json") (fun endpoint ->
                Assert.ThrowsAnyAsync<JsonException>(fun () ->
                    Http.get JsonCodec.deserialize<int list> (retrying endpoint) "api" []))

        Assert.Equal(3, List.length requests)
    }

[<Fact>]
let ``sequentialは結果を渡した順に並べる`` () : Task =
    task {
        let! bodies, requests =
            withServer (fun request -> ok request.Path) (fun endpoint ->
                [ "a"; "b"; "c" ]
                |> Http.sequential endpoint (fun path -> Http.get id endpoint path []))

        Assert.Equal<string list>([ "/a"; "/b"; "/c" ], bodies)
        Assert.Equal<string list>([ "/a"; "/b"; "/c" ], requests |> List.map _.Path)
    }
