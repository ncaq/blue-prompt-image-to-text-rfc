# 人物記述属性分類 (ブルアカ版)

立ち絵1枚(または生成画像)から二次元美少女キャラクターを特定できる
テキスト記述用のカテゴリと属性の分類体系。

この文書の値はすべて実タグ名(snake_case)そのものを使い、
翻訳や新造語はしない。値の出所は以下の3種から採る。

- [BA] 全225キャラLoRAのタグ頻度集計 (data/ba_tokens.txt) で実測
- [Anima] Anima系LoRAの Identity / outfit 行 (data/ba_anima_lora_identity.txt) で実測
- [WD14] WD14 カテゴリ辞書 (data/wd14_categorized.json) に存在する値

---

## 記述の全体構造

記述対象は立ち絵に写る1人と仮定する。
記述は2セグメントに分け、この順に書く。

- Identity (人物固有): 立ち絵からタグを外すことが許されないもの。
  髪、目、顔、体、種族部位
- Outfit (衣装): 服装、履き物、レッグウェア、小物

これは Anima系LoRAの "Identity tags" / "Canon outfit" 二段区分と
対応するもので、コミュニティが「立ち絵から外すことが許されない
タグ」として実際に実装している区分を主軸にする。

属性はカテゴリごとにまとめ、カテゴリの順序とカテゴリ内の属性の
順序が記述の順序になる。属性ごとに選択制と優先度を定める。

---

## 共通ルール

- 単一選択 / 複数選択を属性ごとに指定する。複数選択はソースの
  書順を保持する
- ソースに併記・重複がある場合は正規化せずそのまま保持する。
  例: `long_hair` と `very_long_hair`、`horns` と `demon_horns`、
  `medium_breasts` と `large_breasts`
- 存在属性: 「ある/ない」の2状態の属性(谷間、へそ、光輪など)。
  無い場合は書かない。立ち絵では服装が固定なので、露出の有無は
  生徒ごとに安定した属性値になる
- 体のサイズ属性(胸のサイズ): 「普通」はデフォルトとして書かない。
  ソースが明示した場合だけ書きます
- 優先度:
  - `high`: その値を持っていれば必ず書く
  - `medium`: その値を持っていれば書く
  - `low (一般)`: `long_hair` のような全キャラ高频の値。特定には
    寄与しないので省略してよい。生成proンプトとしての再現安定性
    を重視する場合だけ書く
- 色は実タグ名に含まれる(`white_shirt`, `black_dress`)。
  独立した服装色の属性は作らない
- ソースが特定のタグと一般タグを同時に持っている場合は、
  特定のタグを優先して書く(`white_dress` > `dress`)。ただし
  ソースにあるタグを捨ててはならない

---

## Identity セグメント

### 髪

| 属性 | 選択 | 優先度 | 値 |
| --- | --- | --- | --- |
| 髪色 | 単一 | high | black_hair, brown_hair, light_brown_hair, blonde_hair, pink_hair, blue_hair, purple_hair, white_hair, grey_hair, red_hair, orange_hair, green_hair, aqua_hair |
| 髪柄 | 複数 | high | multicolored_hair, two_tone_hair, streaked_hair, gradient_hair, colored_inner_hair, colored_tips, rainbow_hair |
| 髪長 | 複数 | low (一般) | long_hair, short_hair, medium_hair, very_long_hair, absurdly_long_hair |
| 束ね | 複数 | medium | ponytail, high_ponytail, low_ponytail, short_ponytail, side_ponytail, twintails, low_twintails, short_twintails, uneven_twintails, hair_bun, single_hair_bun, double_bun, double_buns, half_updo, one_side_up, tied_long_hair, updo, tied_hair |
| 編み | 複数 | medium | single_braid, twin_braids, french_braid, side_braids, crown_braid, braided_ponytail, folded_ponytail |
| 前髪 | 単一 | high | bangs, blunt_bangs, parted_bangs, swept_bangs, braided_bangs, hime_cut |
| 目にかかる髪 | 複数 | high | hair_between_eyes, hair_over_one_eye, hair_over_eyes |
| アホ毛 | 存在 | medium | ahoge |
| 髪艶 / 質感 | 複数 | low | shiny_hair, wet_hair, straight_hair, wavy_hair, curly_hair, messy_hair, spiked_hair, bob_cut |
| 髪飾り | 複数 | high | hair_ornament, hair_ribbon, hair_bow, white_hair_bow, yellow_hair_bow, red_hair_ribbons, white_hair_ribbons, multiple_hair_ribbons, hair_flower, hair_beads, hairpin, headband, black_hairband, white_headband, hair_tie, white_hair_tie, yellow_scrunchie, red_scrunchie, hair_bobbles, hair_stick, hair_bells, star_hair_ornament, butterfly_hair_ornament, heart_hair_ornament, cube_hair_ornament, leaf_on_head, hair_wreath, hair_tubes, bow_hairband, hair_strand |
| 帽子・頭飾り | 複数 | medium | hat, baseball_cap, peaked_cap, white_peaked_cap, nurse_cap, santa_hat, cowboy_hat, sun_hat, top_hat, cat_hat, witch_hat, garrison_cap, visor_cap, straw_hat, white_headwear, black_headwear, red_headwear, blue_headwear, hat_ribbon, hat_bow, hat_flower, hat_ornament, hood, hood_up, hood_down, white_wimple, tiara, crown, mini_crown, circlet, diadem, laurel_crown |

実測頻度(225キャラLoRA): long hair 89%, short hair 40%,
hair ornament 22%, hair ribbon 19%, hair bun 12%,
side ponytail 10%, very long hair 7.6%, single braid 5.8%。
`hair_ornament` 以下の具体値はソースに現れたときだけ書く
(具体的タグと一般タグの併記は保持)。

帽子は服装ではなく身なり(人物に固定されることが多い)なので
Identity 側に置く。ただしその帽子が特定の衣装バージョンに
紐づく場合は Outfit 側に移してよい(ソースの区分に従う)。

[Anima] 実測: one_side_up (アロナ, アリス), leaf_on_head (ミユ),
baseball_cap (サオリ), peaked_cap (ムツキ, マユ), goggles /
goggles_on_head (エイミ) は Identity の頭飾り・装具に入る。

### 目

| 属性 | 選択 | 優先度 | 値 |
| --- | --- | --- | --- |
| 瞳色 | 単一 | high | blue_eyes, brown_eyes, red_eyes, purple_eyes, green_eyes, yellow_eyes, pink_eyes, black_eyes, white_eyes, grey_eyes, aqua_eyes, orange_eyes, heterochromia, multicolored_eyes |
| 目の形 / 状態 | 複数 | medium | one_eye_closed, slit_pupils, closed_eyes |

実測頻度: blue eyes 38%, red eyes 24%, purple eyes 21%,
green eyes 11%, yellow eyes 9%。[Anima] one_eye_closed
(イブキ行) が実測。

### 顔

| 属性 | 選択 | 優先度 | 値 |
| --- | --- | --- | --- |
| 顔の刻印 | 複数 | high | mole, mole_under_eye, mole_under_mouth, mole_on_body, forehead_mark, forehead_tattoo, whisker_markings, freckles, scar, scar_on_forehead, scar_across_eye, facepaint, eye_of_horus |
| 眉 / まぶた | 存在 | medium | thick_eyebrows, colored_eyelashes, eyebrows_hidden_by_hair |
| 化粧 | 複数 | medium | makeup, eyeliner, eyeshadow, lipstick, red_lips, black_lips, pink_lipstick, lipstick_mark |
| 目元装具 | 複数 | high | glasses, framed_eyewear, rimless_eyewear, round_eyewear, sunglasses, goggles, goggles_on_head, eye_mask, domino_mask, black_mask, mouth_mask, mask_pull, eyepatch, headset |
| 表情 | 複数 | low | smile, open_mouth, closed_mouth, grin, scared |
| 視線 | 単一 | low | looking_at_viewer, looking_away, looking_back, looking_to_the_side, looking_up, looking_down |
| 頬 | 存在 | low | blush |

[Anima] 実測: whisker_markings (ホシノ系), grin (ムツキ),
goggles_on_head (エイミ), headset (アロナの似顔絵行)。
表情・視線は立ち絵が固定なら安定値なので low とする。

実測頻度(225キャラLoRA): whisker markings 2.7%, forehead mark
1.3%, forehead tattoo 1.3%, red lips 1.8%, framed eyewear 2.2%,
domino mask 5.3%。

### 体

| 属性 | 選択 | 優先度 | 値 |
| --- | --- | --- | --- |
| 体型 | 単一 | medium | petite, mature_female, tall, curvy, plump, muscular_female, slim_legs |
| 胸のサイズ | 複数 | medium | large_breasts, medium_breasts, small_breasts, huge_breasts, flat_chest |
| 谷間 | 存在 | medium | cleavage |
| 露出 | 複数 | medium | navel, collarbone, bare_shoulders, bare_arms, bare_legs, bare_back, bare_hips, armpits, abs |
| 肌色 | 単一 | medium | dark_skin, black_skin, pale_skin, tanned, grey_skin |
| 有色肌 | 単一 | high | blue_skin, green_skin, red_skin, purple_skin, yellow_skin, orange_skin, maroon_skin, multicolored_skin, tone_skin, colored_extremities, blue_hands |
| 肌の付加 | 複数 | high | hand_tattoo, arm_tattoo, thigh_tattoo, foot_tattoo, glowing_tattoo, piece_tan, black_veins, bandaged_arm, bandaged_leg |

胸のサイズのルール:

- 胸は誰にでもあるので、存在自体は属性にしない
- 「普通」はデフォルトとして書かない
- ソースが `medium_breasts, large_breasts` と併記していた場合、
  非正規化のルールに従いそのまま両方書く

実測頻度(225キャラLoRA): large breasts 16.4%, medium breasts
16.4%, small breasts 1.8%, flat chest 1.3%, huge breasts
0.4%(1件)。比較: long hair 89%, blue eyes 38%。サイズタグは
特定寄与を持つカテゴリ属性値に分類してよい。

谷間(cleavage)は立絵の服装が固定なので、服装への依存は
その生徒に対しては定数になる。服装カテゴリではなく
体カテゴリの値として書く。裸体や水着などの Outfit 側は
別に扱う。

実測頻度(225キャラLoRA, blocks含む): bare shoulders 21.3%,
mature female 8.0%, cleavage 4件。

### 種族部位

| 属性 | 選択 | 優先度 | 値 |
| --- | --- | --- | --- |
| 耳 | 複数 | high | pointy_ears, animal_ears, animal_ear_fluff, extra_ears, fox_ears, cat_ears, wolf_ears, dog_ears, rabbit_ears, bear_ears, panda_ears, horse_ears, head_fins, ears_down, ear_covers |
| 偽りの耳 (衣装) | 複数 | medium | fake_animal_ears, animal_ear_headphones, cat_ear_headphones, fake_bunny_ears |
| 角 | 複数 | high | horns, demon_horns, dragon_horns, single_horn |
| 翼 | 複数 | high | wings, black_wings, blue_wings, white_wings, angel_wings, fairy_wings, bat_wings, demon_wings, dragon_wings, insect_wings, feather_wings, single_wing, winged_arms |
| 尾 | 複数 | high | tail, multiple_tails, fox_tail, cat_tail, demon_tail, dog_tail, dragon_tail, mermaid_tail, shark_tail, tail_ornament, tail_ribbon, tail_bell, tail_feathers, tail_through_clothes, tail_wagging |
| 光輪 | 複数 | high | halo, blue_halo, green_halo, yellow_halo, red_halo, pink_halo, gold_halo, spiked_halo, heart_halo |
| 種族 (メタ) | 複数 | medium | demon_girl, cat_girl, fox_girl, monster_girl, angel, elf, vampire, dragon_girl, demon, mermaid |
| 牙 / 爪 | 存在 | medium | fang, fang_out, sharp_teeth |

実測頻度(225キャラLoRA): multiple tails 16.4%, fox tail 15.6%,
animal ears 14.7%, pointy ears 4.0%, cat ears 4.0%,
demon horns 2.7%, demon tail 0.9%, cat tail 1.3%,
demon wings 1.3%, blue halo 1.8%, sharp teeth 0.4%。

[Anima] 実測: horns + demon_horns (ヒナ, アル, イブキ行),
fox_ears (セイア行), cat_ears (カズサ, マリー, ミドリ行),
fake_animal_ears (ミドリ, マリー, カズサ, ミヤコ行),
animal_ear_headphones / cat_ear_headphones (モモイ, ミドリ行)。

---

## Outfit セグメント

### 上衣

| 属性 | 選択 | 優先度 | 値 |
| --- | --- | --- | --- |
| 上衣 | 複数 (重ね着可) | 具体的/色付き: high, 制服系: medium, white_shirt のような一般的なもの: low | shirt系: white_shirt, black_shirt, blue_shirt, green_shirt, red_shirt, pink_shirt, purple_shirt, print_shirt, collared_shirt, white_collared_shirt, sleeveless_shirt, cropped_shirt, striped_shirt, bear_print_shirt, untucked_shirt / dress系: white_dress, black_dress, blue_dress, red_dress, pink_dress, yellow_dress, green_dress, purple_dress, grey_dress, long_dress, short_dress, strapless_dress, shoulder_dress, collared_dress, pleated_dress, frilled_dress, black_striped_dress, plaid_dress, layered_dress, pinafore_dress, sleeveless_dress, corset_dress, cocktail_dress, evening_gown, tone_dress / serafuku: serafuku, black_serafuku, white_school_uniform, white_gym_shirt, white_gym_uniform / jacket系: white_jacket, black_jacket, blue_jacket, red_jacket, yellow_jacket, green_jacket, grey_blazer, white_blazer, open_jacket, cropped_jacket, trimmed_jacket, hooded_jacket, track_jacket, letterman_jacket, open_cardigan, black_cardigan, blue_cardigan, sweater_vest / coat系: black_coat, white_coat, red_coat, trench_coat, open_coat, jacket_around_waist / hoodie系: black_hoodie, white_hoodie, pink_hoodie / sweater系: white_sweater, black_sweater, grey_sweater, pink_sweater, yellow_sweater, white_turtleneck_sweater, black_turtleneck_shirt, sleeveless_turtleneck, ribbed_sweater, sweater_dress, shoulder_sweater, cropped_sweater / bodysuit: white_bodysuit, black_bodysuit, sleeved_bodysuit / leotard: black_leotard, frilled_leotard, red_leotard, black_bodysuit / kimono系: black_kimono, red_kimono, grey_kimono, orange_kimono, blue_kimono, haori, china_dress / swimsuit系: white_bikini, black_bikini, pink_bikini, school_swimsuit, sports_bikini, piece_swimsuit, shell_bikini, frilled_swimsuit, leaf_bikini, abydos_high_school_swimsuit, competition_school_swimsuit / maid系: maid_apron, white_apron / cape系: cape, black_cape, red_cape, capelet, white_capelet, red_capelet, hooded_cape, trimmed_cloak, white_cloak / 体操服: gym_uniform, white_gym_shirt, blue_buruma / その他: pilot_suit, jacket_over_plugsuit, standard_plugsuit, white_plugsuit |
| 襟 | 複数 | medium | sailor_collar, white_sailor_collar, black_sailor_collar, red_sailor_collar, white_neckerchief, red_neckerchief, detacher_collar, white_ascot, frilled_collar, frilled_shirt_collar, v_neck, strapless, cross_halter, plunging_neckline, open_collar, sailor_shirt |
| 袖 | 複数 | long_sleeves: low, 他 medium | long_sleeves, short_sleeves, wide_sleeves, puffed_sleeves, detached_sleeves, sleeves_past_fingers, sleeves_past_wrists, frilled_sleeves, striped_sleeves, layered_sleeves, quarter_sleeves, juliet_sleeves, raglan_sleeves, off_shoulder, shoulder_cutout, armpit_cutout, side_cutout |
| 肩 | 複数 | medium | bare_shoulders, shoulder_armor, shoulder_pads, epaulettes, shoulder_strap |
| 生地柄 | 複数 | medium | plaid, striped, floral_print, polka_dot, leaf_print, bear_print, leopard_print, gradient, navy_trim, blue_trim, brown_lace, lace_trim, gold_trim |

実測頻度(225キャラLoRA): long sleeves 59%, white shirt 42%,
school uniform 21%, bare shoulders 21%, short sleeves 15.6%,
collared shirt 17.8%, pleated skirt は下衣側。
ブルアカ生徒は制服が多く、服装タグ自体の差別化力は弱い。
差別化されるのは髪(色・長さ・特徴部)と種族部位(角・耳・尾)と、
髪飾り・目の色。

### 下衣

| 属性 | 選択 | 優先度 | 値 |
| --- | --- | --- | --- |
| 下衣 | 複数 (重ね可) | 特異: high, 一般: medium | skirt系: pleated_skirt, white_skirt, black_skirt, red_skirt, blue_skirt, green_skirt, pink_skirt, grey_skirt, yellow_skirt, long_skirt, pencil_skirt, black_pencil_skirt, black_miniskirt, pleated_miniskirt, layered_skirt, striped_skirt, gradient_skirt, denim_skirt, hakama_skirt, waist_skirt, suspender_skirt, blue_plaid_skirt, grey_plaid_skirt, plaid_skirt, frilled_skirt, kimono_skirt / pants系: black_pants, white_pants, blue_pants, green_pants, red_pants, orange_pants, long_pants, capri_pants, red_harem_pants, black_shorts, white_shorts, blue_shorts, grey_shorts, orange_shorts, bike_shorts, micro_shorts, red_buruma, blue_buruma |

実測頻度(225キャラLoRA): pleated skirt 16%, black skirt 10.2%,
blue skirt 8.4%, white skirt 4.9%, black pants 2.7%,
long skirt 5.3%, black shorts 3.6%, plaid skirt 3.1%。

### レッグウェア / 靴

| 属性 | 選択 | 優先度 | 値 |
| --- | --- | --- | --- |
| レッグウェア | 複数 | 非対称時: high, 一般: medium | white_pantyhose, black_pantyhose, white_thighhighs, black_thighhighs, red_thighhighs, blue_thighhighs, black_kneehighs, single_thighhigh, mismatched_legwear, uneven_legwear, single_leg_pantyhose, fishnet_thighhighs, fishnet_pantyhose, fishnets, torn_thighhighs, torn_pantyhose, pantyhose_under_shorts, legwrap, white_socks, black_socks, frilled_socks, loose_socks, single_anklet, garter_straps, single_garter_strap, red_legwear, white_legwear, blue_legwear |
| 靴 | 複数 | medium | loafers, black_loafers, brown_loafers, white_sneakers, black_sneakers, blue_sneakers, grey_sneakers, high_heels, purple_high_heels, red_high_heels, strappy_heels, block_heels, white_sandals, black_sandals, strappy_sandals, high_heels_sandals, platform_sandals, white_boots, black_boots, red_boots, armored_boots, knee_boots, thigh_boots, trimmed_boots, mary_janes, black_mary_janes, cowboy_boots, white_shoes, toeless_footwear, brown_footwear, red_footwear, brown_loafers |

実測頻度(225キャラLoRA): black pantyhose 9.8%, white thighhighs
6.2%, black thighhighs 6.2%, black gloves 11.6%, white gloves
10.2%, high heels 4.4%, black sneakers 2.2%。

実測: 非対称レッグウェア `mismatched_legwear`, `uneven_legwear`
は 1件ずつ [Anima]。非対称は強い特定タグなので high。

### 小物 (Outfit)

| 属性 | 選択 | 優先度 | 値 |
| --- | --- | --- | --- |
| 首 | 複数 | high | black_choker, blue_choker, white_choker, lace_choker, silver_choker, black_necktie, blue_necktie, red_necktie, neck_ribbon, neck_bell, scarf, red_scarf, blue_scarf, head_scarf, pearl_necklace, silver_necklace, heart_necklace, name_tag |
| 胸 / 腰 | 複数 | medium | waist_bow, blue_belt, red_belt, brown_belt, black_belt, white_belt, gold_chest_belt, heart_brooch, chest_harness, chest_jewel, chest_belt, belt, belt_pouch, waist_apron, center_frills, garter_straps, arm_ribbon |
| 腕 / 手 | 複数 | medium | black_gloves, white_gloves, elbow_gloves, fingerless_gloves, single_glove, single_fingerless_glove, mismatched_gloves, trimmed_gloves, arm_warmers, single_arm_warmer, wrist_cuffs, wrist_wrap, wristwatch, arm_ribbons, arm_straps, arm_guards, gold_bracers, elbow_pads, bandaged_arm, bandaged_leg |
| 耳 (イヤリング等) | 複数 | medium | earrings, teardrop_earrings, stud_earrings, crescent_earrings, floating_earrings, feather_earrings, white_earrings, blue_earrings, multiple_earrings, ear_piercing |
| 持物 | 複数 | medium | electric_guitar, fender_stratocaster, umbrella, book, weapon, holding_handgun, sword, staff, holding |
| バック / 腰 | 複数 | medium | shoulder_bag, belt_pouch, backpack |

実測頻度(225キャラLoRA): black gloves 11.6%, white gloves 10.2%,
black choker 8.0%, fingerless gloves 6.7%, blue necktie 4.4%,
red necktie 3.6%, white thighhighs 6.2%, wrist cuffs 3.1%,
arm warmers 2.2%。

---

## 記述の順序

記述はこの順序で1文に並べる。

- Identity セグメント
  - 髪 (色 → 柄 → 長 → 束ね → 編み → 前髪 → 目にかかる → 髪艶 → 髪飾り → 帽子)
  - 目 (瞳色 → 形)
  - 顔 (刻印 → 眉 → 化粧 → 目元装具 → 表情 → 視線 → 頬)
  - 体 (体型 → 胸のサイズ → 谷間 → 露出 → 肌色 → 有色肌 → 肌の付加)
  - 種族部位 (耳 → 偽りの耳 → 角 → 翼 → 尾 → 光輪 → 種族 → 牙)
- Outfit セグメント
  - 上衣 (形 → 襟 → 袖 → 肩 → 生地柄)
  - 下衣
  - レッグウェア → 靴
  - 小物 (首 → 胸/腰 → 腕/手 → 耳 → 持物 → バック)

各属性内はソースの書順を保持し、属性間の順序がこの通り。

---

## 例

Anima系LoRAのヒナ行 (data/ba_anima_lora_identity.txt) の実測タグを
この分類体系に並べ替えたもの。

ソース(原文):

- identity: long hair, horns, purple eyes, white hair, demon
  horns, demon girl, very long hair
- outfit: long sleeves, dress, black gloves, black skirt, coat,
  white shirt, black thighhighs, jacket

分類体系に沿って書いた場合:

- Identity:
  `white_hair, long_hair, very_long_hair, purple_eyes, horns,
  demon_horns, demon_girl`
- Outfit:
  `white_shirt, long_sleeves, black_skirt, black_thighhighs,
  black_gloves, jacket, coat, dress`

補足:

- `horns` と `demon_horns` の併記は正規化せず保持する
- `long hair` と `very long hair` の併記も保持する(髪長属性)
- `dress` はこの行にのみ現れるが、源の明示に従い保持する
- 別のソース(例: 225キャラLoRA集計の `ba_char_blocks.json` の
  ヒナ行)では `blue_eyes` になっている。ソース間で矛盾する場合は
  正規化せず、照合先のソースの値に従う

胸のサイズと谷間の属性の動作:

- 胸のサイズがソースで `medium_breasts, large_breasts` と併記
  されている場合、非正規化ルールに従いそのまま両方書く
- 胸のサイズがソースで `large_breasts` のみの場合、
  `large_breasts` のみを書く
- 胸のサイズがソースに無い場合、書かない(普通はデフォルト)
- 谷間が立ち絵に有る場合、`cleavage` を書く。無い場合は書かない

---

## 実測データの要点

- 225キャラLoRA集計 (data/ba_tokens.txt): トークン 2924 種、
  出現合計 7381、1キャラあたり平均 33 トークン
- high 頻度の一般タグ (特定寄与が低い):
  `long hair` 89%, `short hair` 40%, `blue eyes` 38%,
  `bare shoulders` 21%, `mature female` 8%
- 特定寄与のある中頻度タグ:
  `large breasts` 16.4%, `multiple tails` 16.4%, `fox tail` 15.6%,
  `red eyes` 24%, `purple eyes` 21%, `hair_ornament` 22%,
  `hair_ribbon` 19%, `black choker` 8%
- 胸のサイズ: `large_breasts` 16.4%, `medium_breasts` 16.4%,
  `small_breasts` 1.8%, `flat_chest` 1.3%, `huge_breasts` 0.4%
  (1件)。`long hair` (89%) と比較するとサイズタグは特定寄与を
  持つカテゴリ属性値に分類してよい
- `cleavage` は WD14 一般に 69万件でトップ20に存在するが、
  立ち絵文脈では服装に依存する安定値として扱う
