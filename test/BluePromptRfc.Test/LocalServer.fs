/// テスト用のローカルHTTPサーバ。
/// 外部サイトの状態やネットワークに依存せずに取得の処理を検証するための足場。
/// 接続を切る失敗や応答しない失敗も再現できるように、ソケットを直接扱う。
module BluePromptRfc.Test.LocalServer

open System
open System.Net
open System.Net.Sockets
open System.Text
open System.Threading.Tasks
open BluePromptRfc

/// サーバが受けたリクエスト。
type Request =
    {
        /// クエリを除いたパス。例: "/api/models"
        Path: string
        /// デコード済みのクエリ。
        Query: Map<string, string>
        /// デコードする前のクエリ。同じ名前を繰り返したクエリの検査に使う。
        RawQuery: string
        Headers: Map<string, string>
    }

/// サーバの応答の仕方。
type Response =
    /// ステータスと本文を返す。
    | Reply of status: int * body: string
    /// 応答を返さずに接続を切る。クライアントからは接続の失敗に見える。
    | Abort
    /// 応答を返さないまま接続を保つ。クライアントは打ち切り時間まで待たされる。
    | Stall

/// 本文を持つ成功の応答。
let ok (body: string) : Response = Reply(200, body)

/// 本文を持たない、指定したステータスの応答。
let status (code: int) : Response = Reply(code, "")

/// リクエストのたびに、responsesを前から1つずつ返す。
/// 用意した数を超えてリクエストが来たら、想定外としてサーバ側で失敗させる。
let sequence (responses: Response list) : Request -> Response =
    let rest = Collections.Generic.Queue responses

    fun _ ->
        match rest.TryDequeue() with
        | true, next -> next
        | false, _ -> failwith "用意した応答の数を超えてリクエストが来ました"

/// ヘッダの終端(空行)が現れるまで読み足して、読めた分を返す。
/// TCPはメッセージ境界を保証しないため1回の読み取りで揃うとは限らない。
/// 再帰関数をtaskの中へ置くとステートマシンを静的にコンパイルできなくなるため、モジュールの直下に置く。
let rec private readHead (stream: NetworkStream) (received: string) : Task<string> =
    task {
        if received.Contains "\r\n\r\n" then
            return received
        else
            let chunk: byte array = Array.zeroCreate 8192
            let! read = stream.ReadAsync(chunk.AsMemory())

            if read = 0 then
                failwith "リクエストのヘッダが完結する前に接続が閉じられました"

            return! readHead stream (received + Encoding.ASCII.GetString(chunk, 0, read))
    }

/// `名前=値`を`&`で繋いだクエリをデコードして読む。
let private parseQuery (query: string) : Map<string, string> =
    query.Split('&', StringSplitOptions.RemoveEmptyEntries)
    |> Array.map (fun pair ->
        match pair.Split('=', 2) with
        | [| name; value |] -> Uri.UnescapeDataString name, Uri.UnescapeDataString value
        | _ -> Uri.UnescapeDataString pair, "")
    |> Map.ofArray

/// リクエスト行とヘッダを読む。
let private parseRequest (head: string) : Request =
    let lines =
        head.Split("\r\n", StringSplitOptions.RemoveEmptyEntries) |> List.ofArray

    // リクエスト行「GET /path?query HTTP/1.1」から、パスとクエリを取り出す。
    let target =
        match lines |> List.head |> _.Split(' ') with
        | parts when 2 <= parts.Length -> parts[1]
        | _ -> "/"

    let path, query =
        match target.Split('?', 2) with
        | [| path; query |] -> path, query
        | _ -> target, ""

    { Path = path
      Query = parseQuery query
      RawQuery = query
      Headers =
        lines
        |> List.tail
        |> List.choose (fun line ->
            match line.Split(':', 2) with
            | [| name; value |] -> Some(name.Trim(), value.Trim())
            | _ -> None)
        |> Map.ofList }

/// ステータスと本文を応答として書く。
let private writeReply (stream: NetworkStream) (status: int) (body: string) : Task =
    task {
        let bytes = Encoding.UTF8.GetBytes body

        let header =
            $"HTTP/1.1 %d{status} Status\r\n"
            + "Content-Type: text/plain; charset=utf-8\r\n"
            + $"Content-Length: %d{bytes.Length}\r\n"
            + "Connection: close\r\n\r\n"

        do! stream.WriteAsync((Encoding.ASCII.GetBytes header).AsMemory())
        do! stream.WriteAsync(bytes.AsMemory())
    }

/// respondの返す応答で答えるサーバを立てて、その取得先をactionへ渡す。
/// ポート0でOSに空きポートを割り当てさせて他のテストとの衝突を避ける。
/// 取得先は待ち時間を全て0にして、テストが待たずに走るようにする。
/// actionの結果と、サーバが受けたリクエストを受けた順に返す。
let withServer
    (respond: Request -> Response)
    (action: Http.Endpoint -> Task<'T>)
    : Task<'T * Request list> =
    task {
        use listener = new TcpListener(IPAddress.Loopback, 0)
        listener.Start()
        let port = (listener.LocalEndpoint :?> IPEndPoint).Port
        let requests = ResizeArray<Request>()
        // 応答しないまま保っている接続。サーバを止める時に閉じる。
        let stalled = ResizeArray<TcpClient>()

        // listener.Stop()でAcceptが例外になり、ループごと終了する。
        let serving =
            task {
                while true do
                    let! client = listener.AcceptTcpClientAsync()

                    // サーバ側の処理が失敗した時にテストが原因不明のハングにならないように、
                    // 接続単位で包んで、失敗した接続は閉じてクライアント側のエラーとして観測させる。
                    try
                        let stream = client.GetStream()
                        let! head = readHead stream ""
                        let request = parseRequest head
                        requests.Add request

                        // respondが失敗した時は500を返して、失敗の内容を本文で見せる。
                        let response =
                            try
                                respond request
                            with error ->
                                Reply(500, $"%O{error}")

                        match response with
                        | Reply(status, body) ->
                            do! writeReply stream status body
                            client.Dispose()
                        | Abort -> client.Dispose()
                        | Stall -> stalled.Add client
                    with error ->
                        eprintfn $"LocalServer: 接続の処理に失敗しました: %O{error}"
                        client.Dispose()
            }

        try
            let! result =
                action
                    { Http.endpoint $"http://127.0.0.1:%d{port}/" with
                        RetryDelays = []
                        Interval = TimeSpan.Zero }

            return result, List.ofSeq requests
        finally
            listener.Stop()

            for client in stalled do
                client.Dispose()

            ignore serving
    }
