# 情報源と取得方法

外見記述の属性値を実測値に据えるため、
以下の情報源からタグを集めました。
日時は 2026-11-13 / 14 の取得です。

スクリプトは `scripts/` にあります。
再実行できるものには `data/` に出力ファイルを置いています。

---

## danbooru

成熟したアニメタグ体系です。
カテゴリは髪 / 髪色 / 目 / 体 / 服装 / 種族 / 衣装 /
装飾 / 背景 / 作画 / フレームリングなどに自然に枝分かれします。

- タグAPI: `https://danbooru.donmai.us` (匿名アクセス)
- UA: `blue-prompt-research/1.0 (contact: ncaq@ncaq.net)`
- レート制限: 1リクエストにつき0.55秒のインターバル

2026-11以降のAPIはタグ検索を `search[...]` 名前空間に
統合しており、旧 `name_is` / `parent_id` パラメータは廃止されています。
またdanbooruにはタグの親子階層(tag tree)が存在しないため、
「親タグの子タグ語彙」の代わりにカテゴリ接尾辞ワイルドカード
(`*_hair`, `*_eyes` など)の `search[name_matches]` で
語彙を収集しています。

- タグ語彙収集: `scripts/fetch_danbooru.py`
  → `data/danbooru_tags.json` (28カテゴリ / 9541タグ名)
- 属性値実在検証: 同上
  → `data/danbooru_tags.json` の `attribute_values`
  (00-attributes.md の属性値637件を1件ずつ照会。
  612件が実在し、25件はdanbooru未登録です)

danbooru未登録の25件は、すべてLoRAコーパス実測[BA]由来の
キャラ固有の複合タグです(`red_hair_ribbons` など)。
未登録のまま保留し、00-attributes.md側で注記する方針です。

`light_brown_hair` は実在しますが deprecated で
post_count が0です。

### キャラクター正規リスト

- ウィキページ: `list_of_blue_archive_characters`
  (`?json=true` で取得)
- 解析: `scripts/parse_danbooru_charlist.py`
  → `data/ba_char_list.json`
- 内容: 301キャラ (表示名182、日本語名264)。
  学校 / セクション付きの正規フルネームです。

日本語名は danbooru の正規リストを一次ソースとしています。
200char記事側の日本語名は文末の CJK run で得るため、
姓と名が割り切れて片割れになるケースがあるからです。

---

## Civitai LoRA記述

実在キャラクターの再現に実際に効くタグ列です。
「Identity tags (人物固有) / Canon outfit (衣装)」の
二段区分が標準化されています。

- API: `https://civitai.red/api/v1` (CIVITAI_API_KEY 必須)
- 取得: `scripts/fetch_civitai.py` (5クエリ、373件union)
  → `data/civitai_models.json`
- 特定モデルの詳細取得: `scripts/fetch_civitai_details.py`
  → `data/civitai_details.json`

### 200char集合LoRA

- モデル: 396156 "All characters Blue Archive (200 characters)"
  (v3, 2024-05-16, 衣装込みで225キャラ)
- 公式prompt一覧: 同梱ガイド記事 4893
  "Comprehensive Guide for All Characters in Blue Archive 2024.4"
- 解析: `scripts/parse_200char_guide.py`
  → `data/ba_200char_prompts.json`
  (144キャラ / 182衣装prompt)

記事HTMLは二重エスケープ(2回JSON文字列エスケープ)で
埋め込まれているため、2回unescapeしてから文書順に解析します。
キャラ名前行のdanbooru wikiリンク
(`wiki_pages/<tag>_(blue_archive)`)をアンカーにし、
URL中のタグをbaseトリガーとします。
ヘッダーのトリガー語リスト5ブロックは wiki リンクが無いため
自然に除外されます。
キャラは記事内に2回登場するため(キャラ一覧と学校セクション)、
baseタグでマージします。

prompt未割当の18件は記事の注記と一致します。

- 16件が `(!)` 未訓練
- 9件 `(?)` のうち1件
- Suou 1件 (未訓練)

### Anima系LoRA

- 対象: 記述が Identity / outfit 二段の標準形式の
  Anima系キャラLoRA 20件
- 解析: `scripts/parse_anima_lora.py`
  → `data/ba_anima_structured.json`
  (trigger, identity, outfit, weight, 日本語名)
- 生のIdentity/outfit行: `data/ba_anima_lora_identity.txt`

---

## WD14 Tagger

AI画像キャプタのタグ辞書です。
使用頻度が実践語彙の優先度を示します。

- ソース: WD14 Tagger の `selected_tags.csv`
  (general カテゴリ 6947件)
  → `data/wd14_tags.csv` (9084行)
- 頻度トップ集計: `scripts/top_by_count.py`
  → `data/wd14_top_by_count.txt`
- 外見カテゴリ別分類: `scripts/categorize_wd14.py`
  → `data/wd14_categorized.json`

使用頻度は top500 で general の使用の 74.7% をカバーします
(CSVから計算)。
トップは `1girl` / `solo` / `long_hair` / `breasts` などの
誰でも持ちうる値です。

---

## pixiv

日本語タグです。
分類が細かく、アニメ描き分けに即した語彙
(ぱっつん前髪、アホ毛、谷間、絶対領域 など)があります。

- 分類の粒度: 髪型121・髪色80・目114・ファッション435
  (pixiv百科事典の分類数)

pixiv百科事典は 403 と robots.txt で AI クローラを
禁止しているため、クローラーは書かず、
分類数は人間のブラウザ確認にしています。
`data/` に pixiv のクロールデータは含めていません。

---

## キャラデザ実践ガイド

「描き分けで効く」上位数の知見です。

- シルエット
- 配色の比率 (60-30-10)
- 髪ハイライト

web検索による通常の参照です。

---

## ブルアカwikiru / 公式サイト

公式属性 (身長 / 誕生日 / 性別 / 学年 / 趣味 /
各バージョン一覧) のソースです。

- 本RFCでは直接クロールしていません
- 体型の補完や矛盾検知で使う身長は、
  blue-prompt 側に既存のナレッジスキル
  (例: `character-hina` の `身長: 142cm`) から
  照合します
