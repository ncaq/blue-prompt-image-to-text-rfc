# ブルーアーカイブ生徒の外見記述属性分類(RFC 下書き)

## 目的

<https://github.com/ncaq/blue-prompt/issues/191>
のためのデータや実際の構造を整理する。

---

## 成果物の構成

- 00-attributes.md: 属性カテゴリと属性値(最終的な分類体系)
- 01-research-sources.md: 情報源と取得方法
- 02-blue-archive-sample.md: ブルアカ生徒の実測タグ例
- 200-char-lora-attribute-corpus.txt: 全225キャラLoRAから抽出した実タグ列
- data/: 元データ(取得済みJSON/CSV)
- scripts/: 取得・解析スクリプト

---

## 収集した情報源の概要

- booru系(danbooru/Gelbooru/Suikei): 成熟したタグ体系。髪/髪色/目/体/服装/
  種族/衣装/装飾/背景/作画/フレーミングに自然に枝分かれする
- pixiv: 日本語タグ。髪型121・髪色80・目114・ファッション435と分類が細かく、
  アニメ描き分けに即した(ぱっつん前髪, アホ毛, 谷間, 絶対領域 など)
- WD14 Tagger (selected_tags.csv, general 6947件): AI画像キャプタのタグ辞書。
  使用頻度は top500 で 74.7% をカバーし、実践語彙の優先度を示す
- Civitai LoRA記述 (blue archive 検索 308件 + Anima系全キャラLoRA 225キャラ):
  実在キャラクターの再現に実際に効くタグ列。Identity tags(人物固有)と
  Canon outfit(衣装)の二段区分が標準化されている
- キャラデザ実践ガイド: 「描き分けで効く」上位数の知見
- ブルアカwikiru/公式サイト: 記録されている公式属性(身長/誕生日/性別/学年/趣味/各バージョン一覧)
