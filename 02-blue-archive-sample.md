# ブルアカ生徒の実測タグ例

`00-attributes.md`の分類体系に実測タグを適用した例です。
値は全てソースの原文をそのまま使います(正規化しないルール)。

出所は`data/appearance_dataset.json`です。
これはAnima系LoRA(20キャラ)と200キャラLoRAのガイド(144キャラ)を合わせたものから、
danbooru wikiの正規キャラリスト(303キャラ)に載っている126キャラを抜き出したものです。

- Anima系LoRAにあるキャラ: 19
- 200キャラLoRAにあるキャラ: 126
- 両方にあるキャラ: 19
- normal衣装: 113
- 衣装バージョン: 68

---

## 両方のソースにある例(ヒナ / 空崎ヒナ)

200キャラLoRAのnormal衣装のsnake_caseタグを優先し、
AnimaのIdentity/Outfitは人物固有タグの補足として使います。

- 200キャラLoRAのnormal: `hina_(blue_archive), 1girl, demon_wings, long_sleeves, small_breasts, hairclip, black_skirt, demon_girl, black_gloves, white_shirt`
- AnimaのIdentity: `long hair, horns, purple eyes, white hair, demon horns, demon girl, very long hair`
- AnimaのOutfit: `long sleeves, dress, black gloves, black skirt, coat, white shirt, black thighhighs, jacket`

分類体系に沿って並べ替えた場合(`00-attributes.md`の例のセクションを参照):

- Identity: `white_hair, long_hair, very_long_hair, purple_eyes, horns, demon_horns, demon_girl, demon_wings`
- Outfit: `white_shirt, long_sleeves, black_skirt, black_thighhighs, black_gloves, jacket, coat, dress`

補足:

- `horns`と`demon_horns`の併記は保持する
- `long_hair`と`very_long_hair`の併記も保持する
- Animaは`purple eyes`、200キャラLoRAの別の集計では`blue_eyes`になっている。
  矛盾した場合は照合先のソースの値に従う

---

## 200キャラLoRAのみにある例(ホシノ / 小鳥遊ホシノ)

- normal: `hoshino_(blue_archive), 1girl, heterochromia, white_shirt, long_sleeves, collared_shirt, black_skirt, blue_necktie, pleated_skirt, black_gloves`

200キャラLoRAのプロンプトは服装タグが中心で、
髪色や瞳色などのIdentityタグが少ないです。
それでも`heterochromia`のような珍しい値があれば、
キャラクターの特定に大きく寄与します。

---

## Animaのみにある例(セイア / 百合園セイア)

- AnimaのIdentity: `animal ears, fox ears, fox girl, blonde hair, animal ear fluff, long hair, extra ears, visor cap`
- AnimaのOutfit: `detached sleeves, white dress, long sleeves, sleeves past wrists, sleeves past fingers, yellow jacket, pantyhose`

`fox ears`, `animal ear fluff`, `blonde hair`が特定に寄与する値です。
`visor cap`は頭飾りとしてIdentity側に置きます。

---

## 種族部位が特徴的な例

### シロコ (砂狼シロコ)

- 200キャラLoRAのnormal: `shiroko_(blue_archive), 1girl, animal_ear_fluff, wolf_ears, extra_ears, long_sleeves, medium_breasts, white_shirt`

耳(`wolf_ears`)と`animal_ear_fluff`が特定の中心です。

### プラナ

- 200キャラLoRAのnormal: `1girl, plana_(blue_archive), hair_over_one_eye, black_hairband, black_choker, black_serafuku, white_neckerchief, long_sleeves, black_sailor_collar, black_pantyhose, black_coat, black_skirt`

LoRAのタグに髪色が無いので、
髪の特徴(`hair_over_one_eye`)と服装で識別します。

---

## 衣装バージョン

衣装の種類はプロンプト中の`base_(version)_(blue_archive)`というトリガータグから判定します。
このタグが無い場合は`normal`です。

### アリス (天童アリス) のnormalとmaid

- normal: `aris_(blue_archive), 1girl, white_shirt, collared_shirt, blue_necktie, long_sleeves, black_skirt, pleated_skirt, black_hairband, white_jacket, open_jacket`
- maid: `1girl, aris_(blue_archive), aris_(maid)_(blue_archive), maid_headdress, white_apron, official_alternate_costume, black_dress, maid_apron, frilled_apron, puffy_short_sleeves, white_pantyhose`

### ヒナ (空崎ヒナ) のdressとpajamas

- dress: `1girl, hina_(blue_archive), hina_(dress)_(blue_archive), official_alternate_costume, elbow_gloves, purple_dress, purple_gloves, strapless_dress, official_alternate_hairstyle, necklace, dangle_earrings, demon_wings, pendant, bare_shoulders`
- pajamas: `hina_(blue_archive), hina_(pajamas)_(blue_archive), 1girl, pink_pajamas, long_sleeves, polka_dot_pajamas, official_alternate_costume, demon_girl, sidelocks, yellow_cardigan, demon_wings`

---

## normal衣装が無い13キャラ

normal衣装を持たず、衣装バージョンのみがあるキャラです。

- akane (室笠アカネ): bunny
- fuuka (愛清フウカ): new_year (2件)
- hare (小鈎ハレ): camp
- izuna (久田イズナ): swimsuit
- kotama (音瀬コタマ): camp
- kotori (豊見コトリ): cheer_squad
- maki (小塗マキ): camp
- makoto (羽沼マコト): dress
- mimori (水羽ミモリ): swimsuit
- moe (風倉モエ): swimsuit
- pina (朝比奈フィーナ): guide
- saya (薬子サヤ): casual
- shizuko (河和シズコ): swimsuit

---

## ソースのタイポと表記ゆれ

200キャラLoRAのガイド記事には以下のようなタイポがあります。

- `mari`のnormalの末尾にある`hab`
- `junko`のnormalにある`j`
- `koyuki`のnormalにある`+_+` (閉じ目の顔文字の代用)
- `shun`のnormalにある`s large_breasts` (先頭に余分な1文字が付いている)
- `azusa`のnormalにある`l feathered_wings` (同上)
- `wakamo`のswimsuitにある`Negative prompt: nsfw` (プロンプト本文に混入している)

`data/appearance_dataset.json`ではこれらを原文のまま保持します。
`blue-prompt-rfc build`で分類する段階で、
元のタグに復元するか除外します。

その他の表記ゆれ:

- 正規キャラリスト側のトリガー表記は`Kisaki (blue_archive)`のようにアンダースコアが混在している。
  結合時に`blue[_ ]archive`の両方を受け付けるようにして対応している
- Animaはスペース区切り(`white hair`)、200キャラLoRAはアンダースコア区切り(`white_hair`)

---

## 分類体系の全件への適用

上の例は代表的なキャラだけですが、
126キャラ181衣装の全体に`00-attributes.md`の分類体系を適用した結果を、
`blue-prompt-rfc build`で出力しています。

- `data/appearance.json`: 機械可読な形式。キャラと衣装の組ごとのIdentity/Outfitのタグ列、トリガー、注記
- `data/appearance_descriptions.md`: 人間が読むための記録。キャラと衣装ごとの一覧、未分類のロングテールタグ、パース由来の汚れ
- `data/appearance_sheets/`: `data/appearance.json`のタグを`03-appearance-template.md`のテンプレートに当てはめた、衣装ごとのファイル。人間が読むMarkdownと、JSON Schemaの付いた機械可読なJSON

各タグは以下の順に解決します。

- トリガータグを除外する
- メタタグを除外する
- パース由来の汚れを復元する
- `00-attributes.md`の値リストと完全一致するか調べる
- 手動の対応表(`RESIDUAL`)を引く
- WD14のカテゴリにフォールバックする

実行結果は保持タグ2021件、除外286件、未分類0件です。
