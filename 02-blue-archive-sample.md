# ブルアカ生徒の実測タグ例

00-attributes.md の分類体系に、実測タグを適用した例です。
値はすべてソースの原文をそのまま使います
(非正規化ルール)。

出所は `data/appearance_dataset.json` です。
これは Anima系LoRA 20と200charガイド144のunionから、
danbooru wikiの正規キャラリスト(301)に載る126キャラを
joinしたものです(anima 19 / lora200 126 / 両方 19、
normal衣装113、衣装バージョン68)。

---

## 両ソース(ヒナ / 空崎ヒナ)

200char normal costume のsnake_caseタグを優先し、
AnimaのIdentity/outfitは人物固有タグの補足になります。

- 200char normal:
  `hina_(blue_archive), 1girl, demon_wings, long_sleeves,
  small_breasts, hairclip, black_skirt, demon_girl,
  black_gloves, white_shirt`
- Anima identity:
  `long hair, horns, purple eyes, white hair, demon horns,
  demon girl, very long hair`
- Anima outfit:
  `long sleeves, dress, black gloves, black skirt, coat,
  white shirt, black thighhighs, jacket`

分類体系に沿って並べ替えた場合(00-attributes.md 例セクション):

- Identity: `white_hair, long_hair, very_long_hair,
  purple_eyes, horns, demon_horns, demon_girl, demon_wings`
- Outfit: `white_shirt, long_sleeves, black_skirt,
  black_thighhighs, black_gloves, jacket, coat, dress`

- `horns` と `demon_horns` の併記は保持
- `long_hair` と `very_long_hair` の併記も保持
- Animaは `purple eyes`、200char集計の別ソースは
  `blue_eyes`。矛盾は照合先ソースの値に従う

---

## 200charのみ(ホシノ / 小鳥遊ホシノ)

- normal:
  `hoshino_(blue_archive), 1girl, heterochromia, white_shirt,
  long_sleeves, collared_shirt, black_skirt, blue_necktie,
  pleated_skirt, black_gloves`

200charのpromptは服装タグが中心で、髪色・瞳色などの
Identityタグが薄いです。
`heterochromia` のように種族部位に寄与する値があれば
特定寄与を持ちます。

---

## Animaのみ(セイア / 百合園セイア)

- Anima identity:
  `animal ears, fox ears, fox girl, blonde hair,
  animal ear fluff, long hair, extra ears, visor cap`
- Anima outfit:
  `detached sleeves, white dress, long sleeves,
  sleeves past wrists, sleeves past fingers, yellow jacket,
  pantyhose`

`fox_ears` / `animal_ear_fluff` / `blonde hair` が
特定寄与を持つ値です。
`visor cap` は頭飾りとして Identity 側に置きます。

---

## 種族部位が強い例

### シロコ (砂狼シロコ)

- 200char normal:
  `shiroko_(blue_archive), 1girl, animal_ear_fluff,
  wolf_ears, extra_ears, long_sleeves, medium_breasts,
  white_shirt`

耳(`wolf_ears`)と `animal_ear_fluff` が特定寄与の中心です。

### プラナ

- 200char normal:
  `1girl, plana_(blue_archive), hair_over_one_eye,
  black_hairband, black_choker, black_serafuku,
  white_neckerchief, long_sleeves, black_sailor_collar,
  black_pantyhose, black_coat, black_skirt`

髪色はLoRAタグに無く、
髪の特徴部(`hair_over_one_eye`)と服装で識別します。

---

## 衣装バージョン

costumeはprompt中の `base_(version)_(blue_archive)`
トリガータグから判定します。
無い場合は `normal` です。

### アリス (天童アリス) のnormal / maid

- normal:
  `aris_(blue_archive), 1girl, white_shirt, collared_shirt,
  blue_necktie, long_sleeves, black_skirt, pleated_skirt,
  black_hairband, white_jacket, open_jacket`
- maid:
  `1girl, aris_(blue_archive), aris_(maid)_(blue_archive),
  maid_headdress, white_apron, official_alternate_costume,
  black_dress, maid_apron, frilled_apron,
  puffy_short_sleeves, white_pantyhose`

### ヒナ (空崎ヒナ) のdress / pajamas

- dress:
  `1girl, hina_(blue_archive), hina_(dress)_(blue_archive),
  official_alternate_costume, elbow_gloves, purple_dress,
  purple_gloves, strapless_dress, official_alternate_hairstyle,
  necklace, dangle_earrings, demon_wings, pendant,
  bare_shoulders`
- pajamas:
  `hina_(blue_archive), hina_(pajamas)_(blue_archive), 1girl,
  pink_pajamas, long_sleeves, polka_dot_pajamas,
  official_alternate_costume, demon_girl, sidelocks,
  yellow_cardigan, demon_wings`

---

## normal衣装が無い13キャラ

normal costumeを持たず、衣装バージョンのみのキャラです。

- akane (室笠アカネ) - bunny
- fuuka (愛清フウカ) - new_year (2件)
- hare (小鈎ハレ) - camp
- izuna (久田イズナ) - swimsuit
- kotama (音瀬コタマ) - camp
- kotori (豊見コトリ) - cheer_squad
- maki (小塗マキ) - camp
- makoto (羽沼マコト) - dress
- mimori (水羽ミモリ) - swimsuit
- moe (風倉モエ) - swimsuit
- pina (朝比奈フィーナ) - guide
- saya (薬子サヤ) - casual
- shizuko (河和シズコ) - swimsuit

---

## ソース間のタイポと表記ゆれ

非正規化ルールにより、以下は原文のまま保持します。

- 200char記事内のタイポ:
  - `mari` normal 末尾の `hab`
  - `junko` normal の `j`
  - `koyuki` normal の `+_+` (閉じ目表情の絵文字代替)
  - `shun` normal の `s large_breasts` (行頭の文字1文字脱落)
  - `azusa` normal の `l feathered_wings` (同上)
  - `wakamo` swimsuit の `Negative prompt: nsfw` (プロンプト本文に混入)
- charlist側のトリガー表記は
  `Kisaki (blue_archive)` のようにアンダースコアが混在します
  (join時の正規化で `blue[_ ]archive` に対応済み)
- Animaはスペース区切り(`white hair`)、200charは
  アンダースコア区切り(`white_hair`)です

---

## 分類体系への全量適用

上の例は代表的3キャラですが、
126キャラ・181衣装ペア全体を `00-attributes.md` の
分類体系に適用した結果が
`scripts/build_appearance_descriptions.py`
の実行出力としてあります。

- `data/appearance.json`: 機械可読
  ((base, costume) キーの Identity/Outfit タグ列+trigger+notes)
- `data/appearance_descriptions.md`: 人間可読の生成記録
  (キャラ×衣装の列挙+未分類ロングテールタグ+パース由来の汚れ)

解決パイプラインは trigger 除外 → メタ除外 →
パース汚れ復元 → 00-attributes 値リスト厳密一致 →
RESIDUAL 手動対応表 → wd14 カテゴリフォールバックの順です。
実行結果は保持タグ 2021 / 除外 286 / 未分類残置 0 です。
