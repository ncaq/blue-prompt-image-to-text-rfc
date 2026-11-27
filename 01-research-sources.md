# 情報源と取得方法

外見記述の属性値を実測に基づかせるため、
以下の情報源からタグを集めました。
最初の取得は2026-11-13から2026-11-14に行い、
2026-11-15に全ての情報源を`blue-prompt-rfc fetch all`で取得し直しました。
2026-11-27には、
CivitaiのLoRA一覧の種類の絞り込みを直し、
キャラクターごとの関連タグの取得を加えた上で、
CivitaiのAPIキーを付けて全ての情報源を取得し直しました。

取得と解析は`blue-prompt-rfc`コマンドのサブコマンドで行い、
出力ファイルは`data/`に置いています。

APIのJSONではなくページそのものを解析する情報源は、
ダウンロードしたままの一次資料を`data/raw/`に保存しています。
danbooruのキャラクター一覧のwikiと200キャラLoRAのガイド記事は、
取得し直しても解析結果が最初の取得時のものと完全に一致しました。

取得し直しによる変化は、
CivitaiのLoRA一覧(後述のバグ修正による増加)と、
それを集計した`data/ba_tokens.txt`のわずかな件数の変化だけです。
`00-attributes.md`に載せている実測頻度は最初の取得時の集計です。

---

## danbooru

成熟したアニメ画像のタグ体系です。
カテゴリは髪、髪色、目、体、服装、種族、衣装、装飾、背景、作画、構図などに自然に分かれています。

- タグAPI: `https://danbooru.donmai.us` (匿名アクセス)
- User-Agent: `blue-prompt-rfc/1.0 (+https://github.com/ncaq/blue-prompt)`
- レート制限への配慮: リクエストごとに0.55秒の間隔を空ける

タグの検索には`search[name_matches]`などの`search[...]`パラメータを使います。
danbooruにはタグの親子階層(tag tree)が存在しないため、
親タグから子タグを辿る代わりに、
`*_hair`や`*_eyes`のようなワイルドカードで語彙を収集しています。

- タグ語彙の収集: `blue-prompt-rfc fetch danbooru-tags` → `data/danbooru_tags.json` (28カテゴリ, 9564タグ名)
- 属性値の実在確認: 同上 → `data/danbooru_tags.json`の`attributeValues`

属性値の実在確認では`00-attributes.md`の属性値を1件ずつ照会しています。
最初の取得時は、抽出時にハイフンより前が欠けていたタグ名(`tone_skin`など)を修正する前で、
抽出処理がハイフンを含む値やグループ見出しの直後の値を取りこぼしていました。
修正後に取得し直した結果では、
ハイフンの欠けを直した`two-tone_skin`や`fur-trimmed_jacket`なども実在が確認できています。

danbooruに登録されていない値は、
`red_hair_ribbons`や`white_turtleneck_sweater`のように色や柄を組み合わせた複合タグが中心です。
LoRAの実測に現れた名前なので、
未登録のまま保留しています。

実在していても投稿数が0のタグもあります。
`light_brown_hair`のように非推奨(deprecated)になっているものや、
エイリアスとして別のタグに統合されているものです。
WD14やLoRAの学習データでは古い名前のまま使われていることがあるので、
ソースに現れた名前をそのまま採用しています。

### キャラクターの正規リスト

- wikiページ: `list_of_blue_archive_characters`
- 取得: `blue-prompt-rfc fetch danbooru-character-list` → `data/raw/danbooru_list_of_blue_archive_characters.json` (wikiページのJSON)
- 解析: `blue-prompt-rfc build` → `data/ba_char_list.json`
- 内容: 303キャラ(表示名183件、日本語名266件)。学校とセクションの付いた正規のフルネーム

日本語名はdanbooruの正規リストを一次ソースとしています。
200キャラLoRAのガイド記事側の日本語名は名前行の末尾にあるCJK文字の連続から得ているため、
姓と名が分かれて片方だけになることがあるからです。

wikiのタグ名はdanbooru側で改名されることがあります。
2026-11-27の取得では`karen_(blue_archive)`が`caren_(blue_archive)`に、
`blonde_student_council_president`が`false_student_council_president`に変わっていました。

### キャラクターごとの関連タグ

キャラクターのタグが付いた投稿に、
どの一般タグがどれくらいの割合で一緒に付いているかです。
体の特徴がブルアカのキャラクターのうち何人に現れるかを数えて、
`03-appearance-template.md`で汎用と特殊を分ける根拠にしています。

- API: `/related_tag.json` (一般タグに絞り、頻度の高い順に200件)
- 取得: `blue-prompt-rfc fetch danbooru-related-tags` → `data/danbooru_related_tags.json` (正規リストの303キャラ)
- 集計: `blue-prompt-rfc build` → `data/slot_coverage.json` (体の特徴のスロットごとの人数)

---

## Civitai LoRAの説明文

実在キャラクターの再現に実際に効くタグ列です。
Identity tags(人物固有)とCanon outfit(衣装)の二段区分が事実上の標準になっています。

- API: `https://civitai.red/api/v1` (環境変数`CIVITAI_API_KEY`があれば付けて送る。2026-11-27の時点では無くても取得できたが、レート制限が厳しいため`.envrc`がsopsの`secrets/civitai.yaml`から読み込む)
- 取得: `blue-prompt-rfc fetch civitai-models` (5クエリの結果を合わせて556件) → `data/civitai_models.json`
- 特定モデルの詳細の取得: `blue-prompt-rfc fetch civitai-details` → `data/civitai_details.json`
- モデルに付けられたタグの集計: `blue-prompt-rfc build` → `data/ba_tags.txt`

モデル一覧のAPIは`page`パラメータを無視して常に先頭を返すため、
`metadata.nextCursor`によるカーソルでページを送る必要があります。
最初の取得ではキーワード検索以外のクエリをページ番号で取得していたため、
評価順とダウンロード数順のクエリは同じ50件を繰り返し取っていて、
重複を除くと全体で373件しかありませんでした。

また最初の取得ではモデルのタグを誤ったフィールドから読んでいたため、
タグが全て空になっていました。
修正後の取得でタグの集計`data/ba_tags.txt`を作れるようになりましたが、
`character`や`anime`のような汎用的なタグが大半で、
外見の属性値としては使えません。

2026-11-15までの取得では、
モデルの種類を`type=LoRA`と指定していましたが、
APIはこのパラメータを無視していました。
そのため評価順とダウンロード数順のクエリの結果は、
大半がCheckpointなどLoRAではないモデルでした。
2026-11-27の取得からは`types`パラメータで、
LoRAとその派生のLoConとDoRAに絞っています。
ブルアカ関連の検索の結果はもともとほとんどがLoRAだったので、
この修正で変わったのは3件の増加だけです。

タグの集計は、
複数のクエリに現れたモデルのタグを重ねて数えていたのを、
1回だけ数えるように直しました。

### 200キャラLoRA

- モデル: 396156 "All characters Blue Archive (200 characters)" (v3, 2024-05-16, 衣装違いを含めて225キャラ)
- 公式のプロンプト一覧: 付属のガイド記事4893 "Comprehensive Guide for All Characters in Blue Archive 2024.4"
- 取得: `blue-prompt-rfc fetch guide-article` → `data/raw/civitai_article_4893.html` (記事のページ)
- 解析: `blue-prompt-rfc build` → `data/ba_200char_prompts.json` (144キャラ, 182衣装のプロンプト)

記事のHTMLはJSON文字列として2重にエスケープされて埋め込まれているため、
2回アンエスケープしてから文書順に解析します。
キャラ名の行にあるdanbooru wikiへのリンク(`wiki_pages/<tag>_(blue_archive)`)を目印にして、
URL中のタグをベースのトリガータグとします。
冒頭にあるトリガー語リストの5ブロックにはwikiリンクが無いので、
自然に除外されます。
キャラは記事内に2回(キャラ一覧と学校別セクション)登場するため、
ベースのタグでマージします。

プロンプトが割り当てられなかった18件は記事の注記と一致します。

- `(!)`の付いた未学習のキャラ16件
- `(?)`の付いた9件のうち1件
- 未学習のスオウ1件

### Anima系LoRA

- 対象: 説明文がIdentity/Outfitの二段の標準形式になっている、Anima系のキャラLoRA 20件
- 解析: `blue-prompt-rfc build` → `data/ba_anima_structured.json` (トリガー, Identity, Outfit, 推奨ウェイト, 日本語名)
- 説明文から抜き出したIdentity/Outfitの行: `data/ba_anima_lora_identity.txt`

---

## WD14 Tagger

画像にタグを付けるモデルのタグ辞書です。
使用頻度から、実際によく使われる語彙の優先度が分かります。

- ソース: WD14 Taggerの`selected_tags.csv` (generalカテゴリ6947件) → `data/wd14_tags.csv` (9084行)
- 頻度上位の集計: `blue-prompt-rfc build` → `data/wd14_top_by_count.txt`
- 外見カテゴリ別の分類: `blue-prompt-rfc build` → `data/wd14_categorized.json`

CSVから計算すると、使用頻度の上位500タグでgeneralタグの使用回数の74.7%を占めます。
上位は`1girl`, `solo`, `long_hair`, `breasts`などの、
誰でも持ちうる値です。

---

## pixiv

日本語のタグです。
分類が細かく、アニメ絵の描き分けに即した語彙(ぱっつん前髪、アホ毛、谷間、絶対領域など)があります。

- 分類の粒度: 髪型121、髪色80、目114、ファッション435 (pixiv百科事典の分類数)

pixiv百科事典はクローラーに403を返し、
robots.txtでもAIクローラーを禁止しています。
そのためクローラーは書かず、
分類数は人間がブラウザで確認しました。
`data/`にpixivのクロールデータは含めていません。

---

## キャラクターデザインの実践ガイド

キャラクターの描き分けに効く代表的な知見です。

- シルエット
- 配色の比率(60-30-10)
- 髪のハイライト

通常のweb検索で参照しました。

---

## ブルアカwikiru / 公式サイト

公式の属性(身長、誕生日、性別、学年、趣味、各バージョンの一覧)のソースです。

- このRFCでは直接クロールしていません
- 体型の補完や矛盾の検出に使う身長は、
  blue-prompt側に既にあるナレッジスキル(例: `character-hina`の`身長: 142cm`)から照合します
