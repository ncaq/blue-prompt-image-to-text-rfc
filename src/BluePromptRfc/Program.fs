module BluePromptRfc.Program

open System.IO
open System.Threading.Tasks
open Argu

// サブコマンドはネットワークとの接点で分ける。
// ネットワークから情報源を取得するものはfetchにぶら下げ、
// コミット済みのデータだけから再生成するものはbuildにまとめる。
// 取得は時間が掛かりAPIキーも要るので情報源ごとに実行できるようにするが、
// 再生成は全体でも一瞬で終わるので分けない。
// 判別共用体のケースの並びがそのままヘルプの並びになるため、順序の定義はここだけにある。

/// リポジトリのルートを取るコマンドの引数。
module Root =
    type Args =
        | [<Unique>] Root of directory: string

        interface IArgParserTemplate with
            member this.Usage =
                match this with
                | Root _ -> "リポジトリのルート。省略するとカレントディレクトリから親へ辿って探す。"

// CliPrefixを型へ適用するとArguが用意するヘルプのフラグからも接頭辞が落ちるため、
// サブコマンドの階層でも`--help`が通るように明示する。
module FetchCommand =
    [<CliPrefix(CliPrefix.None); HelpFlags("--help", "-h", "help")>]
    type Args =
        | All of ParseResults<Root.Args>
        | Civitai_Details of ParseResults<Root.Args>
        | Civitai_Models of ParseResults<Root.Args>
        | Danbooru_Character_List of ParseResults<Root.Args>
        | Danbooru_Related_Tags of ParseResults<Root.Args>
        | Danbooru_Tags of ParseResults<Root.Args>
        | Guide_Article of ParseResults<Root.Args>

        interface IArgParserTemplate with
            member this.Usage =
                match this with
                | All _ -> "全ての情報源を順に取得する。"
                | Civitai_Details _ -> "全キャラLoRAなど特定のモデルの、省略されていない説明文を取得する。"
                | Civitai_Models _ -> "LoRAのモデルを検索クエリごとに集める。環境変数CIVITAI_API_KEYがあれば付けて送る。"
                | Danbooru_Character_List _ -> "danbooruのwikiのキャラクター一覧のページをそのまま保存する。"
                | Danbooru_Related_Tags _ -> "キャラクターごとに、danbooruの投稿に一緒に付いている一般タグの頻度を取得する。"
                | Danbooru_Tags _ -> "danbooruのタグの語彙を集め、00-attributes.mdの属性値の実在を確かめる。"
                | Guide_Article _ -> "200キャラLoRAのガイド記事のページをそのまま保存する。"

module RootCommand =
    [<CliPrefix(CliPrefix.None); HelpFlags("--help", "-h", "help")>]
    type Args =
        | Fetch of ParseResults<FetchCommand.Args>
        | Build of ParseResults<Root.Args>

        interface IArgParserTemplate with
            member this.Usage =
                match this with
                | Fetch _ -> "ネットワークから情報源を取得して保存する。"
                | Build _ -> "コミット済みのデータだけを読んで、加工したデータを全て再生成する。"

/// サブコマンドの階層を全て展開した使い方。
/// この規模なら階層を辿らせるより、どんなコマンドがあるのか一度に見せるほうが分かりやすい。
let rec expandedUsage (parser: ArgumentParser) : string seq =
    seq {
        yield parser.PrintUsage()
        yield! parser.GetSubCommandParsers() |> Seq.collect expandedUsage
    }

/// 引数で指定されたリポジトリ。省略された時はカレントディレクトリから探す。
let private repositoryOf (args: ParseResults<Root.Args>) : Repository =
    match args.TryGetResult Root.Root with
    | Some root -> { Root = Path.GetFullPath root }
    | None -> Repository.find (Directory.GetCurrentDirectory())

/// 書き出しを待って終了コードにする。
let private run (work: Task<unit>) : int =
    work.GetAwaiter().GetResult()
    0

/// データを書き出した後で、データのディレクトリをまとめてnix fmtで整形する。
/// コミットするデータはnix fmtを通った形なので、
/// 書き出した直後に同じ整形を済ませて、コマンドだけで内容が確定するようにする。
/// 書き出したファイルを1つずつ数えなくて済むように、ディレクトリごと渡す。
let private thenFormat (repository: Repository) (work: Task<unit>) : Task<unit> =
    task {
        do! work
        do! Fmt.formatFile (Repository.dataDirectory repository)
    }

let private runFetch (args: ParseResults<FetchCommand.Args>) : int =
    let fetch
        (step: Fetch.Endpoints -> Repository -> Task<unit>)
        (sub: ParseResults<Root.Args>)
        : int =
        let repository = repositoryOf sub
        run (thenFormat repository (step (Fetch.production ()) repository))

    match args.GetSubCommand() with
    | FetchCommand.All sub -> fetch Fetch.all sub
    | FetchCommand.Civitai_Details sub -> fetch Fetch.civitaiDetails sub
    | FetchCommand.Civitai_Models sub -> fetch Fetch.civitaiModels sub
    | FetchCommand.Danbooru_Character_List sub -> fetch Fetch.characterList sub
    | FetchCommand.Danbooru_Related_Tags sub -> fetch Fetch.danbooruRelatedTags sub
    | FetchCommand.Danbooru_Tags sub -> fetch Fetch.danbooruTags sub
    | FetchCommand.Guide_Article sub -> fetch Fetch.guideArticle sub

[<EntryPoint>]
let main argv =
    // 既定のExceptionExiterのまま例外で受けて、終了コードを自分で決める。
    // ProcessExiterはその場でプロセスを終わらせるため、テストからmainを呼べなくなる。
    let parser =
        ArgumentParser.Create<RootCommand.Args>(programName = "blue-prompt-rfc")

    // 使い方の確認はエラーではないので標準出力へ出す。
    // ヘルプのフラグはArguが持つものをそのまま使い、ここでは並べ直さない。
    let printExpandedUsage () =
        printfn $"""%s{expandedUsage parser |> String.concat "\n"}"""
        0

    try
        match argv with
        | [||] -> printExpandedUsage ()
        | [| flag |] when List.contains flag parser.HelpFlags -> printExpandedUsage ()
        | _ ->
            match (parser.ParseCommandLine argv).GetSubCommand() with
            | RootCommand.Fetch args -> runFetch args
            | RootCommand.Build args ->
                let repository = repositoryOf args
                run (thenFormat repository (task { Build.all repository }))
    with
    | :? ArguParseException as e ->
        // ヘルプの要求は求めた通りの結果なので、標準出力へ出して正常終了にする。
        if e.ErrorCode = ErrorCode.HelpText then
            printfn $"%s{e.Message}"
            0
        else
            eprintfn $"%s{e.Message}"
            1
    // 想定している失敗はスタックトレースではなく理由だけを表示する。
    | Repository.NotFound _
    | Http.StatusError _
    | Guide.ArticleNotFound
    | Template.TemplateError _ as e ->
        eprintfn $"%s{e.Message}"
        1
    // 整形の失敗は、書き出しは済んでいることと、nix fmtが何を言ったのかを表示する。
    | Fmt.FmtError(exitCode, stderr) ->
        eprintfn $"データは書き出しましたが、nix fmtが終了コード%d{exitCode}で失敗しました"
        eprintfn $"%s{stderr}"
        1
