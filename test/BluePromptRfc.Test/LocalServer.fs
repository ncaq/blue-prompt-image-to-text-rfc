/// テスト用のローカルHTTPサーバ。
/// 外部サイトの状態やネットワークに依存せずに取得の処理を検証するための足場。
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
        Headers: Map<string, string>
    }

/// サーバが返す応答。
type Response = { Status: int; Body: string }

/// 本文を持つ成功の応答。
let ok (body: string) : Response = { Status = 200; Body = body }

/// 本文を持たない、指定したステータスの応答。
let status (code: int) : Response = { Status = code; Body = "" }

/// リクエストのたびに、responsesを前から1つずつ返す。
/// 用意した数を超えてリクエストが来たら、想定外としてサーバ側で失敗させる。
let sequence (responses: Response list) : Request -> Response =
    let rest = Collections.Generic.Queue responses

    fun _ ->
        match rest.TryDequeue() with
        | true, next -> next
        | false, _ -> failwith "用意した応答の数を超えてリクエストが来ました"

/// loopbackの空きポートをOSに割り当てさせて確保する。
/// HttpListenerはポート0の自動割り当てに対応していないため。
let private freePort () : int =
    use listener = new TcpListener(IPAddress.Loopback, 0)
    listener.Start()
    let port = (listener.LocalEndpoint :?> IPEndPoint).Port
    listener.Stop()
    port

let private requestOf (request: HttpListenerRequest) : Request =
    let pairs (collection: Collections.Specialized.NameValueCollection) : Map<string, string> =
        collection.AllKeys |> Seq.map (fun key -> key, collection[key]) |> Map.ofSeq

    { Path = request.Url.AbsolutePath
      Query = pairs request.QueryString
      Headers = pairs request.Headers }

/// respondの返す応答で答えるサーバを立てて、その取得先をactionへ渡す。
/// 取得先は待ち時間を全て0にして、テストが待たずに走るようにする。
/// actionの結果と、サーバが受けたリクエストを受けた順に返す。
let withServer
    (respond: Request -> Response)
    (action: Http.Endpoint -> Task<'T>)
    : Task<'T * Request list> =
    task {
        let url = $"http://127.0.0.1:%d{freePort ()}/"
        use listener = new HttpListener()
        listener.Prefixes.Add url
        listener.Start()
        let requests = ResizeArray<Request>()

        // listener.Stop()でGetContextAsyncが例外になり、ループごと終了する。
        let serving =
            task {
                while listener.IsListening do
                    let! context = listener.GetContextAsync()
                    let request = requestOf context.Request
                    requests.Add request

                    // respondが失敗した時にテストが原因不明のハングにならないように、
                    // 500を返してクライアント側のエラーとして観測させる。
                    let response =
                        try
                            respond request
                        with error ->
                            { Status = 500; Body = $"%O{error}" }

                    let body = Encoding.UTF8.GetBytes response.Body
                    context.Response.StatusCode <- response.Status
                    context.Response.ContentType <- "text/plain; charset=utf-8"
                    context.Response.ContentLength64 <- int64 body.Length
                    do! context.Response.OutputStream.WriteAsync(body.AsMemory())
                    context.Response.Close()
            }

        try
            let! result =
                action
                    { Http.endpoint url with
                        RetryDelays = []
                        Interval = TimeSpan.Zero }

            return result, List.ofSeq requests
        finally
            listener.Stop()
            ignore serving
    }
