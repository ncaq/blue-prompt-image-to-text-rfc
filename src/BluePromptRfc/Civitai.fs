/// CivitaiのAPIから取得するLoRAのモデル。
module BluePromptRfc.Civitai

open System
open System.Text.Json
open System.Threading.Tasks

/// モデル一覧の1件から、解析に使う項目だけを残したもの。
type Model =
    {
        Id: int
        Name: string
        Type: string option
        /// HTMLのままの説明文。
        Description: string
        Tags: string list
        /// 対応するベースモデル。複数あればカンマ区切りで繋ぐ。
        BaseModel: string
        /// ダウンロード数などの統計。解析には使わず、取得した時点の人気の目安として残す。
        Stats: JsonElement option
    }

/// 検索クエリごとの取得結果。
type Models =
    {
        /// 分野を問わない評価の高い順。
        TopRated: Model list
        /// 分野を問わないダウンロードの多い順。
        TopDownloads: Model list
        /// 「blue archive」での検索。
        BlueArchiveSearch: Model list
        /// 「blue_archive」での検索。
        BlueArchiveTag: Model list
        /// 「ブルアカ」での検索。
        BuruakaSearch: Model list
    }

/// 特定のモデルの、省略されていない説明文。
type Detail =
    { Id: int
      Name: string
      Description: string }

/// 全てのクエリの結果を宣言した順に並べる。
let queries (models: Models) : Model list list =
    [ models.TopRated
      models.TopDownloads
      models.BlueArchiveSearch
      models.BlueArchiveTag
      models.BuruakaSearch ]

/// ブルーアーカイブに関する検索で見つかったモデル。
/// 複数の検索に現れたモデルは最初の1件だけを残す。
let blueArchiveModels (models: Models) : Model list =
    [ models.BlueArchiveSearch; models.BlueArchiveTag; models.BuruakaSearch ]
    |> List.concat
    |> List.distinctBy _.Id

/// 200キャラ分をまとめた全キャラLoRAのモデルのid。
/// 説明文にキャラクターごとのタグの並びが載っている。
[<Literal>]
let allCharactersModelId = 396156

/// APIキーを読む環境変数の名前。
[<Literal>]
let apiKeyVariable = "CIVITAI_API_KEY"

/// 1ページで取得する件数。
[<Literal>]
let private pageLimit = 50

/// 集める対象にするモデルの種類。LoRAと、その派生のLoConとDoRA。
/// 種類は`types`を種類の数だけ繰り返して指定する。
/// 単数形の`type`や、綴りの違う値は黙って無視されるか拒否されて、絞り込みが効かない。
let private loraTypes: string list = [ "LORA"; "LoCon"; "DoRA" ]

/// APIの取得先。APIキーがあれば全てのリクエストへ付ける。
let endpoint (apiKey: string option) : Http.Endpoint =
    let endpoint = Http.endpoint "https://civitai.red/api/v1/"

    { endpoint with
        Headers =
            match apiKey with
            | Some key -> ("Authorization", $"Bearer %s{key}") :: endpoint.Headers
            | None -> endpoint.Headers
        // 説明文の長いモデルの詳細は応答が遅い。
        Timeout = TimeSpan.FromSeconds 90.
        Interval = TimeSpan.FromSeconds 1.1 }

/// 省略されることのある文字列のプロパティ。
let private text (name: string) (raw: JsonElement) : string option =
    JsonCodec.tryProperty name raw |> Option.map _.GetString()

/// タグの名前。
/// モデル一覧は文字列の配列で返すが、`name`を持つオブジェクトで返すエンドポイントもある。
let private tagName (tag: JsonElement) : string option =
    match tag.ValueKind with
    | JsonValueKind.String -> Str.nonEmpty (tag.GetString())
    | JsonValueKind.Object -> text "name" tag |> Option.bind Str.nonEmpty
    | _ -> None

/// APIの応答の1件から、解析に使う項目だけを残す。
let modelOf (raw: JsonElement) : Model =
    let elements (name: string) : JsonElement list =
        JsonCodec.tryProperty name raw
        |> Option.map (_.EnumerateArray() >> List.ofSeq)
        |> Option.defaultValue []

    { Id = raw.GetProperty("id").GetInt32()
      Name = raw.GetProperty("name").GetString()
      Type = text "type" raw
      Description = text "description" raw |> Option.defaultValue ""
      Tags = elements "tags" |> List.choose tagName
      BaseModel =
        match elements "baseModels" with
        | [] -> text "baseModel" raw |> Option.defaultValue ""
        | baseModels -> baseModels |> List.map _.GetString() |> String.concat ", "
      Stats = JsonCodec.tryProperty "stats" raw }

/// モデル一覧を`metadata.nextCursor`で辿って、maxItems件まで集める。
/// 再帰関数をtaskの中へ置くとステートマシンを静的にコンパイルできなくなるため、モジュールの直下に置く。
let rec private fetchPages
    (endpoint: Http.Endpoint)
    (query: (string * string) list)
    (maxItems: int)
    (page: int)
    (fetched: Model list)
    (cursor: string option)
    : Task<Model list> =
    task {
        let! response =
            Http.get
                JsonCodec.deserialize<JsonElement>
                endpoint
                "models"
                (query @ (cursor |> Option.map (fun cursor -> "cursor", cursor) |> Option.toList))

        let batch =
            JsonCodec.tryProperty "items" response
            |> Option.map (_.EnumerateArray() >> Seq.map modelOf >> List.ofSeq)
            |> Option.defaultValue []

        // ページをまたいで重複したモデルは最初の1件だけを残す。
        let fetched = fetched @ batch |> List.distinctBy _.Id

        printfn $"  page %d{page}: %d{List.length batch} items (fetched %d{List.length fetched})"

        let nextCursor =
            JsonCodec.tryProperty "metadata" response |> Option.bind (text "nextCursor")

        match nextCursor with
        | Some _ when not (List.isEmpty batch) && List.length fetched < maxItems ->
            do! Http.pause endpoint
            return! fetchPages endpoint query maxItems (page + 1) fetched nextCursor
        | _ -> return List.truncate maxItems fetched
    }

/// 条件に合うLoRAのモデルをmaxItems件まで取得する。
/// モデル一覧のAPIは`page`を無視して常に先頭を返すため、先へ進む手段はカーソルしか無い。
let fetchModels
    (endpoint: Http.Endpoint)
    (maxItems: int)
    (query: (string * string) list)
    : Task<Model list> =
    fetchPages
        endpoint
        ((loraTypes |> List.map (fun modelType -> "types", modelType))
         @ query
         @ [ "limit", $"%d{pageLimit}" ])
        maxItems
        1
        []
        None

/// モデルの省略されていない説明文を取得する。
let fetchDetail (endpoint: Http.Endpoint) (modelId: int) : Task<Detail> =
    task {
        let! raw = Http.get JsonCodec.deserialize<JsonElement> endpoint $"models/%d{modelId}" []

        return
            { Id = raw.GetProperty("id").GetInt32()
              Name = raw.GetProperty("name").GetString()
              Description = text "description" raw |> Option.defaultValue "" }
    }
