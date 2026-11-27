module BluePromptRfc.Test.ProgramSpec

open System
open Argu
open Xunit
open BluePromptRfc

let private createParser () : ArgumentParser<Program.RootCommand.Args> =
    ArgumentParser.Create<Program.RootCommand.Args>(programName = "blue-prompt-rfc")

/// 末端のサブコマンドの名前。判別共用体で宣言した順に並べる。
/// ヘルプの並びもケースの並びから決まるため、並び順の期待もこの表が持つ。
let private commands =
    [ "fetch all"
      "fetch civitai-details"
      "fetch civitai-models"
      "fetch danbooru-character-list"
      "fetch danbooru-related-tags"
      "fetch danbooru-tags"
      "fetch guide-article"
      "build" ]

/// パースの結果を、表のコマンド名と突き合わせられる文字列にする。
/// 同じ型の引数を取るケースが横に並ぶため、
/// 取り違えても型では気付けないのをここで名前へ落として固定する。
let private parsedName (argv: string array) : string =
    match (createParser().ParseCommandLine argv).GetSubCommand() with
    | Program.RootCommand.Fetch sub ->
        match sub.GetSubCommand() with
        | Program.FetchCommand.All _ -> "fetch all"
        | Program.FetchCommand.Civitai_Details _ -> "fetch civitai-details"
        | Program.FetchCommand.Civitai_Models _ -> "fetch civitai-models"
        | Program.FetchCommand.Danbooru_Character_List _ -> "fetch danbooru-character-list"
        | Program.FetchCommand.Danbooru_Related_Tags _ -> "fetch danbooru-related-tags"
        | Program.FetchCommand.Danbooru_Tags _ -> "fetch danbooru-tags"
        | Program.FetchCommand.Guide_Article _ -> "fetch guide-article"
    | Program.RootCommand.Build _ -> "build"

[<Fact>]
let ``引数なしでは使い方を表示して0を返す`` () = Assert.Equal(0, Program.main [||])

[<Fact>]
let ``ヘルプの要求は求めた通りの結果なので0を返す`` () =
    Assert.Equal(0, Program.main [| "--help" |])
    Assert.Equal(0, Program.main [| "fetch"; "--help" |])

[<Fact>]
let ``知らないコマンドは1を返す`` () =
    Assert.Equal(1, Program.main [| "no-such-command" |])

[<Fact>]
let ``全ての末端のサブコマンドをその名前で呼べる`` () =
    for command in commands do
        Assert.Equal(command, parsedName (command.Split ' '))

[<Fact>]
let ``展開した使い方には全ての末端のサブコマンドが宣言順で並ぶ`` () =
    let usage = Program.expandedUsage (createParser ()) |> String.concat "\n"

    // ケースを足してもヘルプへ出ていなければ、使い方の見出しを引けない。
    let positions =
        commands
        |> List.map (fun command ->
            let index = usage.IndexOf($"blue-prompt-rfc %s{command} ", StringComparison.Ordinal)

            Assert.True(0 <= index, $"%s{command}が使い方に出ていません")
            index)

    // 宣言順に並んでいることを、出現位置が単調増加することで確かめる。
    Assert.Equal<int list>(List.sort positions, positions)

[<Fact>]
let ``リポジトリのルートは末端のサブコマンドへ渡す`` () =
    match (createParser().ParseCommandLine [| "build"; "--root"; "x" |]).GetSubCommand() with
    | Program.RootCommand.Build sub -> Assert.Equal(Some "x", sub.TryGetResult Program.Root.Root)
    | unexpected -> failwith $"想定外のサブコマンドです: %A{unexpected}"

[<Fact>]
let ``既知のサブコマンドへの未知のオプションでは1を返す`` () =
    // オプション名の書き間違いが黙って無視されて、処理へ進んでしまわない。
    Assert.Equal(1, Program.main [| "build"; "--unknown" |])
