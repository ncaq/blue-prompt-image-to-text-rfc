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

/// 生成物だけを置くディレクトリの中身を、相対パスと中身の組の通りに置き換える。
/// 組に無い既存のファイルは消し、それで空になったディレクトリも消す。
/// 衣装が無くなった時などに、古い生成物が残らないようにするため。
let replaceDirectory (directory: string) (files: (string * string) list) : unit =
    let root = Path.GetFullPath directory

    let kept =
        files
        |> List.map (fun (relative, _) -> Path.GetFullPath(Path.Combine(root, relative)))
        |> set

    if Directory.Exists root then
        for existing in
            List.ofSeq (Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)) do
            if not (kept.Contains existing) then
                File.Delete existing

        // 深いディレクトリから消すと、子が消えて空になった親も消せる。
        let directories =
            Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories)
            |> List.ofSeq
            |> List.sortByDescending String.length

        for child in directories do
            if Seq.isEmpty (Directory.EnumerateFileSystemEntries child) then
                Directory.Delete child

    for relative, text in files do
        write (Path.Combine(root, relative)) text
