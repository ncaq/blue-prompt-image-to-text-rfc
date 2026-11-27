/// `data/`に置くJSONファイルの共通の直列化。
/// キーの書き方とoptionの扱いをblue-promptのJsonCodecと同じ設定にして、
/// このリポジトリのデータをblue-promptからも同じレコードの書き方で読めるようにする。
module BluePromptRfc.JsonCodec

// エンコーダの基底クラスがポインタを受け取るメソッドの実装を求めるため、
// ネイティブポインタの使用についての警告を抑える。
#nowarn "9"

open System.Text.Encodings.Web
open System.Text.Json
open System.Text.Json.Serialization
open Microsoft.FSharp.NativeInterop

/// JSONの文字列の中へそのまま書けない文字の、エスケープした書き方。
/// そのまま書ける文字はNone。
/// エスケープが必要なのは、二重引用符とバックスラッシュと制御文字だけ。
let private escapeOf (unicodeScalar: int) : string option =
    match unicodeScalar with
    | 0x22 -> Some "\\\""
    | 0x5C -> Some "\\\\"
    | 0x08 -> Some "\\b"
    | 0x0C -> Some "\\f"
    | 0x0A -> Some "\\n"
    | 0x0D -> Some "\\r"
    | 0x09 -> Some "\\t"
    | control when control < 0x20 -> Some("\\u" + control.ToString "x4")
    | _ -> None

/// JSONとして必要な文字だけをエスケープするエンコーダ。
///
/// 標準のエンコーダは最も緩いものでも、
/// 絵文字のような基本多言語面の外の文字と、ノーブレークスペースのような空白をエスケープする。
/// 取得した説明文にはこれらが多く含まれていて、
/// エスケープされると差分が読めなくなるため、そのまま書く。
type private MinimalEncoder() =
    inherit JavaScriptEncoder()

    override _.MaxOutputCharactersPerInputCharacter = 6

    override _.WillEncode(unicodeScalar: int) : bool = Option.isSome (escapeOf unicodeScalar)

    override _.FindFirstCharacterToEncode(text: nativeptr<char>, textLength: int) : int =
        let mutable index = 0

        while index < textLength && Option.isNone (escapeOf (int (NativePtr.get text index))) do
            index <- index + 1

        if index = textLength then -1 else index

    override _.TryEncodeUnicodeScalar
        (
            unicodeScalar: int,
            buffer: nativeptr<char>,
            bufferLength: int,
            numberOfCharactersWritten: byref<int>
        ) : bool =
        // 呼び出されるのはエスケープが必要な文字だけだが、
        // 必要の無い文字が来てもそのまま書けるように、文字自身へ戻す。
        let escaped =
            escapeOf unicodeScalar
            |> Option.defaultWith (fun () -> System.Char.ConvertFromUtf32 unicodeScalar)

        if bufferLength < escaped.Length then
            numberOfCharactersWritten <- 0
            false
        else
            escaped
            |> String.iteri (fun index character -> NativePtr.set buffer index character)

            numberOfCharactersWritten <- escaped.Length
            true

/// JSON直列化の設定。
/// F#のoption型をnullと値の対応で書けるようにJsonFSharpOptionsを使い、
/// 日本語や絵文字をエスケープせずそのまま書いてdiffを読めるようにする。
/// FSharp.SystemTextJson v1.1以降の公式推奨であるフルーエントビルダーで組み込む。
let private serializerOptions =
    let options =
        JsonSerializerOptions(
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = MinimalEncoder()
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
