/// 一時的な失敗をやり直すHTTPのGET。
module BluePromptRfc.Http

open System
open System.Net.Http
open System.Text.Json
open System.Threading
open System.Threading.Tasks

/// 取得先ごとの接続設定。
/// 取得先のURLと待ち時間を値として受けることで、
/// テストではローカルサーバへ向けて待たずに走らせられる。
type Endpoint =
    {
        /// パスを繋ぐ基準のURL。相対パスを解決するため`/`で終える。
        Base: Uri
        /// 全てのリクエストへ付けるヘッダ。
        Headers: (string * string) list
        /// 1回のリクエストの完了を待つ上限。
        Timeout: TimeSpan
        /// 一時的な失敗をやり直すまでの待ち時間。前から順に使い、長さがやり直し回数の上限。
        RetryDelays: TimeSpan list
        /// レート制限を超えないように、連続するリクエストの間へ置く間隔。
        Interval: TimeSpan
    }

/// HTTPステータスが成功以外だった時のURLとステータスコード。
exception StatusError of url: Uri * status: int with
    override this.Message = $"%O{this.url}: HTTP %d{this.status}"

/// 取得先へ名乗るUser-Agent。
/// danbooruはHTTPクライアントの既定のUser-Agentを拒否するため、必ず名乗る。
/// 自動で取得するクライアントの慣習に従って、製品名と版の後ろの括弧へ、
/// 何のための取得なのかが分かるURLと、取得先の管理者が苦情を送れる連絡先を載せる。
[<Literal>]
let userAgent = "blue-prompt-rfc/1.0 (+https://github.com/ncaq/blue-prompt)"

/// 既定の設定の取得先。取得先ごとに違う項目だけを上書きして使う。
let endpoint (baseUrl: string) : Endpoint =
    { Base = Uri baseUrl
      Headers = [ "User-Agent", userAgent ]
      Timeout = TimeSpan.FromSeconds 60.
      RetryDelays = [ TimeSpan.FromSeconds 2.; TimeSpan.FromSeconds 4. ]
      Interval = TimeSpan.Zero }

/// 接続を使い回すために共有するクライアント。
/// 打ち切り時間は取得先ごとに違うので、クライアントではなくリクエストごとに掛ける。
let private client = new HttpClient(Timeout = Timeout.InfiniteTimeSpan)

/// 基準のURLへパスとクエリを繋ぐ。
let private requestUrl (endpoint: Endpoint) (path: string) (query: (string * string) list) : Uri =
    let queryString =
        query
        |> List.map (fun (name, value) ->
            $"%s{Uri.EscapeDataString name}=%s{Uri.EscapeDataString value}")
        |> String.concat "&"

    UriBuilder(Uri(endpoint.Base, path), Query = queryString).Uri

/// 1回だけGETして本文を返す。成功以外のステータスはStatusErrorにする。
let private send (endpoint: Endpoint) (url: Uri) : Task<string> =
    task {
        use request = new HttpRequestMessage(HttpMethod.Get, url)

        for name, value in endpoint.Headers do
            request.Headers.TryAddWithoutValidation(name, value) |> ignore

        use timeout = new CancellationTokenSource(endpoint.Timeout)
        use! response = client.SendAsync(request, timeout.Token)

        if not response.IsSuccessStatusCode then
            raise (StatusError(url = url, status = int response.StatusCode))

        return! response.Content.ReadAsStringAsync timeout.Token
    }

/// やり直せば成功しうる一時的な失敗かどうか。
/// 429と5xxはサーバ側の一時的な状態で、それ以外の4xxはリクエスト自体の問題なので結果が変わらない。
/// 接続の失敗と打ち切り時間の超過と、途中で切れて壊れた本文もやり直す。
let private isTransient (error: exn) : bool =
    match error with
    | StatusError(_, status) -> status = 429 || 500 <= status
    | :? HttpRequestException
    | :? OperationCanceledException
    | :? JsonException -> true
    | _ -> false

/// actionを実行し、一時的な失敗ならdelaysの先頭の時間だけ待ってやり直す。
/// delaysが尽きた後の失敗はそのまま呼び出し元へ届く。
/// 再帰関数をtaskの中へ置くとステートマシンを静的にコンパイルできなくなるため、モジュールの直下に置く。
let rec private retryTransient (delays: TimeSpan list) (action: unit -> Task<'T>) : Task<'T> =
    task {
        match delays with
        | [] -> return! action ()
        | delay :: rest ->
            try
                return! action ()
            with error when isTransient error ->
                do! Task.Delay delay
                return! retryTransient rest action
    }

/// GETした本文をdecodeで読む。
/// 本文を読めなかった時もやり直せるように、decodeの失敗までをやり直しの対象にする。
let get
    (decode: string -> 'T)
    (endpoint: Endpoint)
    (path: string)
    (query: (string * string) list)
    : Task<'T> =
    let url = requestUrl endpoint path query

    retryTransient endpoint.RetryDelays (fun () ->
        task {
            let! body = send endpoint url
            return decode body
        })

/// 次のリクエストまで取得先の間隔だけ待つ。
let pause (endpoint: Endpoint) : Task = Task.Delay endpoint.Interval

/// 取得先へ負荷を掛けないように、並列にせず1件ずつ取得して、その都度間隔を空ける。
let sequential (endpoint: Endpoint) (action: 'T -> Task<'U>) (items: 'T list) : Task<'U list> =
    task {
        let results = ResizeArray()

        for item in items do
            let! result = action item
            results.Add result
            do! pause endpoint

        return List.ofSeq results
    }
