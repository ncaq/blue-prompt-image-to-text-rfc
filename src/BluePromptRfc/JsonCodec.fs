/// `data/`に置くJSONファイルの共通の直列化。
/// blue-promptのJsonCodecと同じ設定にして、
/// このリポジトリのデータをblue-promptからも同じレコードの書き方で読めるようにする。
module BluePromptRfc.JsonCodec

open System.Text.Encodings.Web
open System.Text.Json
open System.Text.Json.Serialization

/// JSON直列化の設定。
/// F#のoption型をnullと値の対応で書けるようにJsonFSharpOptionsを使い、
/// 日本語をエスケープせずそのまま書いてdiffを読めるようにする。
/// FSharp.SystemTextJson v1.1以降の公式推奨であるフルーエントビルダーで組み込む。
let private serializerOptions =
    let options =
        JsonSerializerOptions(
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        )

    JsonFSharpOptions.Default().AddToJsonSerializerOptions options
    options

/// 値をJSON文字列へ直列化する。ファイルとして書き出すため末尾に改行を付ける。
let serialize<'T> (value: 'T) : string =
    JsonSerializer.Serialize(value, serializerOptions) + "\n"

/// JSON文字列を値へ読み戻す。serializeの逆変換。
let deserialize<'T> (json: string) : 'T =
    JsonSerializer.Deserialize<'T>(json, serializerOptions)

/// 外部のAPIの応答から、省略されることのあるプロパティを取り出す。
/// 外部の応答は形が保証されないため、レコードへ直接読まず必要な項目だけを拾う。
/// 省略とnullは区別せず、どちらも値が無いものとして読む。
let tryProperty (name: string) (element: JsonElement) : JsonElement option =
    match element.TryGetProperty name with
    | true, value when value.ValueKind <> JsonValueKind.Null -> Some value
    | _ -> None
