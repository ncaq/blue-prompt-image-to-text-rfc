# 出力設定

## 言語

AIは人間に話すときは日本語を使ってください。

しかし既存のコードのコメントなどが日本語ではない場合は、
コメント等は既存の言語に合わせてください。

## 記号

ASCIIに対応する全角形(Fullwidth Forms)は使用禁止。

具体的には以下のような文字:

- 全角括弧 `（）` → 半角 `()`
- 全角コロン `：` → 半角 `:`
- 全角カンマ `，` → 半角 `,`
- 全角数字 `０-９` → 半角 `0-9`

# 重要コマンド

## フォーマット

nix fmtでフォーマットとリントを実行できます。

```console
nix fmt
```

[nix-tasuke](https://github.com/ncaq/konoka/tree/master/plugins/nix-tasuke)プラグインにより、
Claudeの応答完了時にStopフックで`nix fmt`が自動実行されます。
ファイルの差分が出ることがあります。

## 統合チェック

nix-fast-buildコマンドで統合チェックを実行できます。

```console
nix-fast-build --option eval-cache false --no-link --skip-cached --no-nom
```

F#のフォーマットはfantomasで`nix fmt`に含まれています。
テスト(xUnit)とリント(fsharp-analyzers)と、
コミット済みのデータが生成し直した結果と一致することの検査(`data-generated`)と、
見た目の記入結果のJSONがJSON Schemaに合うことの検査(`appearance-sheets-schema`)は、
統合チェックに含まれています。

# F#

取得と解析の処理は`src/BluePromptRfc/`のF#プロジェクトにまとまっています。
設定とコードの書き方は[blue-prompt](https://github.com/ncaq/blue-prompt)に揃えています。

## ビルドとテスト

devShell内(direnvをロードした通常の環境)で、
通常のdotnetコマンドが使えます。

slnファイルは使っていないため、
プロジェクトのディレクトリを指定して実行します。

```console
dotnet build src/BluePromptRfc
dotnet test test/BluePromptRfc.Test
```

テストはネットワークを使いません。
取得の処理は、取得先をローカルのHTTPサーバへ向けて検証しています。

コマンドを手元のソースから実行する時は、
devShellが置く`blue-prompt-rfc`コマンドを使います。
中身は`dotnet run --configuration Release --project src/BluePromptRfc --`で、
引数はそのまま渡ります。

## コマンドラインの構成

サブコマンドと引数は[Argu](https://fsprojects.github.io/Argu/)の判別共用体で宣言しています。
ヘルプは`Usage`から自動生成されるため、手書きの使い方の文字列はありません。
サブコマンドを足す時は`src/BluePromptRfc/Program.fs`の判別共用体へケースを足すだけで、
ヘルプにも反映されます。

サブコマンドはネットワークとの接点で分かれています。

- `fetch`: ネットワークから情報源を取得して、`data/`と`data/raw/`へ保存するもの
- `build`: コミット済みのデータだけを読んで、加工したデータを全て再生成するもの

取得は時間が掛かりAPIキーも要るので、`fetch civitai-models`のように情報源ごとに実行できます。
`fetch all`は全ての情報源を順に取得します。
再生成は全体でも一瞬で終わるので分けていません。

引数は位置引数を使わず全て名前付きオプションです。
どのコマンドも`--root`でリポジトリのルートを受け取り、
省略するとカレントディレクトリから親へ辿って`00-attributes.md`のあるディレクトリを探します。

## データの生成

データの変換処理を変更した場合は、
以下でデータを再生成してからコミットしてください。
`build`は`00-attributes.md`の値リストと`03-appearance-template.md`の表も読むので、
これらの文書を変更した場合も再生成が必要です。

```console
blue-prompt-rfc build
```

`fetch`と`build`は、書き出した直後に`data/`へ`nix fmt`まで実行します。
コミットするデータは`nix fmt`を通った形なので、コマンドだけで内容が確定します。
整形は`src/BluePromptRfc/Fmt.fs`が`nix fmt`を起動して行うため、
`--root`にはflakeのあるリポジトリを指定する必要があります。

統合チェックの`data-generated`が、
コミット済みの入力から生成し直した結果とコミット済みの出力の一致を検査しています。

どのファイルがどの型の中身を持つかは`src/BluePromptRfc/Repository.fs`が1箇所で決めています。
JSONの直列化の設定は`src/BluePromptRfc/JsonCodec.fs`にあります。
blue-promptから同じレコードの書き方で読めるように、
キーはcamelCaseで、値の無い項目はnullで書きます。
文字は日本語も絵文字もエスケープせず、JSONとして必要なものだけをエスケープします。

## テキストの解析

書式のあるテキストは、
正規表現ではなくパーサコンビネータの[XParsec](https://github.com/roboz0r/XParsec)で読みます。
wiki記法の行やLoRAの説明文の項目のように、部品に名前を付けて組み立てたほうが読めるためです。

文字列へ当てるための部品は`src/BluePromptRfc/Parse.fs`にあります。

- `Parse.whole`: 文字列の全体を読む
- `Parse.search`と`Parse.searchAll`: 文字列の中から探して読む。正規表現の検索に当たる
- `Parse.before`と`Parse.remove`: 終端より手前を取り出す、一致する部分を取り除く

XParsecの連接は途中で失敗しても読み進めた位置を戻しません。
位置を戻すのは`<|>`や`opt`や`manyTill`のような分岐と繰り返しの側です。
`Parse.fs`の部品は失敗した時に位置を戻すので、これらを通して使ってください。

正規表現は次の用途にだけ残しています。

- `Wd14Category.fs`と`SlotCoverage.fs`の規則表: 構文を読むのではなく、キーワードを照合する表なので正規表現が適している
- `LoraDescription.fs`: 自由な文章の中から、タグらしい語の並びを拾う
- `Str.fs`: 空白の圧縮や文字種の判定のような、1つの文字クラスで済むもの

## リンター

F#のリンターとして[fsharp-analyzers](https://github.com/ionide/FSharp.Analyzers.SDK)を使っています。
ルール集はG-Research.FSharp.AnalyzersとIonide.Analyzersで、
Directory.Build.propsで全F#プロジェクトへ導入しています。

FSACが持つ診断(FSAC0001未使用open・FSAC0002冗長な修飾子・FSAC0003未使用宣言)も、
`src/BluePromptRfc.Analyzers`の自作アナライザーで同じ検出をリントとして再現しています。
FSharp.Analyzers.SDKとfsharp-analyzers CLIのバージョンは一致させる必要があるため、
flake.nixはCLIの版をdeps.jsonに記録されたSDKの版から導きます。

FSAC0002は、モジュールを`open`した上でそのモジュールの名前で修飾すると冗長として報告します。
`Str`や`Repository`のように修飾して読ませたいモジュールは`open`しないでください。
FSAC0003は、非公開の判別共用体のケースのフィールドへ付けた名前も未使用として報告します。

リンターはnix-fast-buildの統合チェックの一部として自動実行されます。
警告もエラー扱いで、
違反があるとチェックが失敗します。

対象のプロジェクトはリポジトリ直下の`lint.proj`が、
`src`と`test`配下の再帰globで集約しているため、
その配下にプロジェクトを追加する限り一覧の更新は不要です。

devShellで単体実行したい時は以下を使います。

```console
dotnet msbuild lint.proj /t:AnalyzeFSharpProject -warnaserror -m
```

## NuGet依存の更新

fsprojのPackageReferenceを変更したら以下を一回実行するだけで、
deps.jsonとfsharp-analyzers.jsonの再生成と整形が完了します。
コミットは他の変更とまとめて手動で行います。

```console
nix run .#update-deps
```

Directory.Build.propsの`FSharpCoreVersion`も、
FSharp.Analyzers.SDKが完全一致で要求する版へ揃える必要があります。
`update-deps`はfetch-depsの前にSDKのnuspecから要求する版を読み取って書き換えます。

RenovateはfsprojとDirectory.Build.propsのPackageReferenceしか書き換えないため、
そのままではこれらが古いまま残りnix-fast-buildが落ちます。
Mendのホスト版RenovateはpostUpgradeTasksを実行できないので、
代わりに`.github/workflows/update-deps.yml`が、
Renovateのブランチへ再生成をコミットして追従させます。

コミットはGitのpushではなくGraphQLの`createCommitOnBranch`で作ります。
GitHubがサーバ側で署名するためVerifiedになり、
同じくサーバ側で作られるRenovate自身のコミットと揃うからです。

トークンはGITHUB_TOKENではなく専用のGitHub Appのものを使います。
GITHUB_TOKENが作ったコミットはワークフローを起動しない仕様のため、
必須チェックのnix-fast-buildが最新のコミットで走らないまま止まってしまうからです。
Client IDはActionsのvariableの`UPDATE_DEPS_APP_CLIENT_ID`に、
秘密鍵はsecretの`UPDATE_DEPS_APP_PRIVATE_KEY`に置きます。

Renovateは自分以外の作者のコミットがあるブランチを、
人手で編集されたとみなして以後の更新を止めます。
このワークフローのコミットで止まらないように、
renovate.jsonの`gitIgnoredAuthors`が作者を無視の対象にしています。

このワークフローはGitHubのAPIとGitHub Appを前提にしていて、
blue-promptのものをそのまま移したものです。
このリポジトリをGitHubへ置いて、
上のvariableとsecretを設定し、Appをインストールするまでは動きません。

# テスト方針

このリポジトリのプログラムは外部に配布したりする性質のものではないので、
動いていることが確認できれば問題なく、
テストカバレッジはあまり気にしません。

テストの入力にするHTMLは、
文字列のリテラルではなく[Falco.Markup](https://github.com/FalcoFramework/Falco.Markup)で組み立てます。

# リポジトリ構成

様々なコーディングエージェント向けの`AGENTS.md`と、
Claude Code向けの`CLAUDE.md`は、
以下のように`.github/copilot-instructions.md`のシンボリックリンクになっています。

```console
AGENTS.md -> .github/copilot-instructions.md
CLAUDE.md -> .github/copilot-instructions.md
```

これにより各種LLM向けのドキュメントを一元管理しています。

# 作業ディレクトリ特有の指示

このリポジトリは最終成果物を作ることが目的ではありません。
データを収集していくのが目的です。

そのためコミットなどの作業は非対話的に行ってよく、
あまり人間の確認をいちいち必要とはしません。
