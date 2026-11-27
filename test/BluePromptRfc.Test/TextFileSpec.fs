module BluePromptRfc.Test.TextFileSpec

open System.IO
open Xunit
open BluePromptRfc

[<Fact>]
let ``replaceDirectoryは組に無い古いファイルと空になったディレクトリを消す`` () =
    let directory = Path.Combine(RepositorySpec.createDirectory (), "sheets")

    TextFile.write (Path.Combine(directory, "hina", "normal.md")) "old"
    TextFile.write (Path.Combine(directory, "hina", "dress.md")) "old"
    TextFile.write (Path.Combine(directory, "gone", "normal.md")) "old"

    TextFile.replaceDirectory
        directory
        [ "index.md", "index"; Path.Combine("hina", "normal.md"), "new" ]

    Assert.Equal("index", File.ReadAllText(Path.Combine(directory, "index.md")))
    Assert.Equal("new", File.ReadAllText(Path.Combine(directory, "hina", "normal.md")))
    Assert.False(File.Exists(Path.Combine(directory, "hina", "dress.md")))
    // 中身が全て無くなったディレクトリも残さない。
    Assert.False(Directory.Exists(Path.Combine(directory, "gone")))
