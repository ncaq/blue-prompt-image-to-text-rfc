module BluePromptRfc.Test.RepositorySpec

open System
open System.IO
open Xunit
open BluePromptRfc

/// テストごとの一時ディレクトリを作る。
let createDirectory () : string =
    Directory.CreateTempSubdirectory("blue-prompt-rfc-test").FullName

/// 属性の文書だけを持つ、最小のリポジトリを一時ディレクトリへ作る。
let createRepository (attributes: string) : Repository =
    let repository: Repository = { Root = createDirectory () }
    File.WriteAllText(Repository.attributes repository, attributes)
    repository

[<Fact>]
let ``findは親へ辿って属性の文書のあるディレクトリを見つける`` () =
    let repository = createRepository ""
    let nested = Path.Combine(repository.Root, "a", "b")
    Directory.CreateDirectory nested |> ignore

    Assert.Equal(repository, Repository.find nested)

[<Fact>]
let ``findは属性の文書がどこにも無ければ止まる`` () =
    let directory = createDirectory ()

    let error =
        Assert.Throws<Repository.NotFound>(fun () -> Repository.find directory |> ignore)

    // 探し始めた場所が分かるように、メッセージへ含める。
    Assert.Contains(directory, error.Message, StringComparison.Ordinal)

[<Fact>]
let ``JSONファイルは書いた値をそのまま読み戻せる`` () =
    let repository = createRepository ""

    let entries: CharacterList.Entry list =
        [ { School = Some "Abydos"
            Section = None
            Tag = "Hoshino (Blue Archive)"
            Display = Some "Takanashi Hoshino"
            Japanese = Some "小鳥遊 ホシノ" } ]

    // dataディレクトリが無くても、書き出す時に作る。
    JsonFile.write (Repository.characterList repository) entries

    Assert.Equal<CharacterList.Entry list>(
        entries,
        JsonFile.read (Repository.characterList repository)
    )

    // blue-promptから同じ書き方で読めるように、キーはcamelCaseで、値の無い項目はnullで書く。
    let json =
        File.ReadAllText(Path.Combine(repository.Root, "data", "ba_char_list.json"))

    Assert.Contains("\"school\": \"Abydos\"", json)
    Assert.Contains("\"section\": null", json)
    Assert.Contains("\"japanese\": \"小鳥遊 ホシノ\"", json)
