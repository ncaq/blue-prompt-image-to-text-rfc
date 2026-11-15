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

Pythonのフォーマットとリントはruffで`nix fmt`に含まれています。
型検査(pyrightのstrictモード)とテスト(pytest)は統合チェックに含まれています。

## Pythonパッケージ

取得と解析の処理は`src/blue_prompt_rfc/`のパッケージにまとまっていて、
`blue-prompt-rfc`コマンドのサブコマンドとして実行します。

```console
blue-prompt-rfc --help
blue-prompt-rfc rebuild
```

データの変換処理を変更した場合は`blue-prompt-rfc rebuild`でデータを再生成してコミットしてください。
`tests/test_regression.py`がコミット済みのデータと再生成の結果の一致を検査しています。

依存パッケージはuvで管理し、uv2nixでNixに取り込んでいます。
依存を変更したら`uv lock`を実行してください。
開発シェルの仮想環境はNixが用意するので`uv sync`は不要です。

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
