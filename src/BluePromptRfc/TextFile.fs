/// テキストファイルの書き出し。
module BluePromptRfc.TextFile

open System.IO

/// 親ディレクトリが無ければ作ってから、UTF-8でテキストを書き出す。
let write (path: string) (text: string) : unit =
    match Path.GetDirectoryName path with
    | Str.NullOrEmpty -> ()
    | Str.NonEmpty directory -> Directory.CreateDirectory directory |> ignore

    File.WriteAllText(path, text)

/// 各行の末尾へ改行を付けて書き出す。
let writeLines (path: string) (lines: string seq) : unit =
    lines |> Seq.map (fun line -> line + "\n") |> String.concat "" |> write path
