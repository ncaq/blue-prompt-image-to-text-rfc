namespace BluePromptRfc

open System.IO

/// 中身の型が付いたJSONファイル。
/// パスと中身の型の対応を1箇所で決めて、書く処理と読む処理の型の食い違いを防ぐ。
type JsonFile<'T> = JsonFile of path: string

module JsonFile =
    let read (JsonFile path: JsonFile<'T>) : 'T =
        JsonCodec.deserialize<'T> (File.ReadAllText path)

    let write (JsonFile path: JsonFile<'T>) (value: 'T) : unit =
        TextFile.write path (JsonCodec.serialize value)
