# ブルーアーカイブ生徒の外見記述属性分類 (RFC下書き)

## 目的

<https://github.com/ncaq/blue-prompt/issues/191>
のためのデータを収集して、
外見記述の属性の構造を整理します。

---

## 構成

- `00-attributes.md`: 属性のカテゴリと値(最終的な分類体系)
- `01-research-sources.md`: 情報源と取得方法
- `02-blue-archive-sample.md`: ブルアカ生徒の実測タグの例
- `03-appearance-template.md`: 見た目タグを頭から足へ書くための記入テンプレート
- `data/`: 取得したデータと、それを加工したデータ
- `data/raw/`: ダウンロードしたままの一次資料
- `data/appearance_sheets/`: 外見記述を`03-appearance-template.md`のテンプレートに当てはめた、衣装ごとの記入結果。
  MarkdownとJSONの2つの形式で、JSONの形は`schema.json`のJSON Schemaで定める
- `src/BluePromptRfc/`: 取得と解析を行う`blue-prompt-rfc`コマンドのF#プロジェクト
- `src/BluePromptRfc.Analyzers/`: リントに使う自作のF#アナライザー
- `test/BluePromptRfc.Test/`: そのテスト

---

## 収集した情報源の概要

- booru系(danbooru, Gelbooru): 成熟したタグ体系。
  髪、髪色、目、体、服装、種族、衣装、装飾、背景、作画、構図などに自然に分かれている
- pixiv: 日本語のタグ。
  髪型121、髪色80、目114、ファッション435と分類が細かく、
  アニメ絵の描き分けに即している(ぱっつん前髪、アホ毛、谷間、絶対領域など)
- WD14 Tagger(`selected_tags.csv`のgeneralタグ6947件): 画像にタグを付けるモデルのタグ辞書。
  上位500タグで使用回数の74.7%を占め、実際によく使われる語彙の優先度が分かる
- Civitai LoRAの説明文(ブルアカ関連の検索結果314件と、全キャラLoRAの225キャラ):
  実在キャラクターの再現に実際に効くタグ列。
  Identity tags(人物固有)とCanon outfit(衣装)の二段区分が事実上の標準になっている
- キャラクターデザインの実践ガイド: 描き分けに効く代表的な知見
- ブルアカwikiruと公式サイト: 公式の属性(身長、誕生日、性別、学年、趣味、各バージョンの一覧)

---

## 開発環境

[Nix](https://nixos.org/)のflakeで開発環境を提供しています。

```console
nix develop
```

フォーマットとリントは以下で実行します。

```console
nix fmt
```

統合チェックは以下で実行します。

```console
nix-fast-build --option eval-cache false --no-link --skip-cached --no-nom
```

## データの生成

取得と解析は`blue-prompt-rfc`コマンドのサブコマンドとして実行します。
開発シェルの`blue-prompt-rfc`は手元のソースをビルドして起動するので、
ソースの変更がすぐ反映されます。
リポジトリのルートはカレントディレクトリから上に辿って自動で見つけます。
`--root`で指定することもできます。

```console
blue-prompt-rfc --help
```

処理はネットワークから取得する段階と、
コミット済みのデータだけから再生成する段階に分かれています。

ネットワークからの取得は以下でまとめて実行できます。
`fetch civitai-models`のように情報源ごとに実行することもできます。
環境変数`CIVITAI_API_KEY`を設定していれば、CivitaiのAPIへ付けて送ります。
キーが無いとレート制限が厳しいため、
`.envrc`がsopsで暗号化した`secrets/civitai.yaml`から読み込みます。
復号できるのは`.sops.yaml`に載っている鍵の持ち主だけです。

```console
blue-prompt-rfc fetch all
```

取得したデータからの再生成は以下で依存順に全て実行します。

```console
blue-prompt-rfc build
```

どちらのコマンドも、書き出した直後に`data/`へ`nix fmt`を掛けます。
コミットするデータは`nix fmt`を通った形なので、コマンドだけで内容が確定します。

開発シェルの外では以下のように実行できます。

```console
nix run . -- build
```

## テスト

テストはxUnitで書いています。
ネットワークからの取得処理は、取得先をローカルのHTTPサーバへ向けてネットワークを使わずにテストしています。

```console
dotnet test test/BluePromptRfc.Test
```

コミット済みのデータから再生成した結果がコミット済みの出力と一致することは、
統合チェックの`data-generated`が確かめています。

NuGetの依存パッケージを変更したら、以下で`deps.json`を再生成してください。

```console
nix run .#update-deps
```
