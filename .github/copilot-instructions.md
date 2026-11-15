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

Pythonスクリプトのフォーマットとリントはruffで`nix fmt`に含まれています。
型検査はpyrightで統合チェックに含まれています。

## Pythonスクリプト

`scripts/`のPythonスクリプトは標準ライブラリだけで動きます。
`nix develop`の環境で以下のように実行します。

```console
uv run scripts/build_appearance_descriptions.py
```

入出力のパスはリポジトリのルートからの相対で解決されるため、
カレントディレクトリに依存しません。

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
