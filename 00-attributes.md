# 人物記述属性分類 (ブルアカ版)

立ち絵1枚(または生成画像)から二次元美少女キャラクターを特定するための、
テキスト記述のカテゴリと属性の分類体系。

この文書の値は全て実在のタグ名(snake_case)をそのまま使い、
翻訳や造語はしない。
値の出所は以下の3種類。

- [BA]: 全225キャラLoRAのタグ頻度集計(`data/ba_tokens.txt`)で実測したもの
- [Anima]: Anima系LoRAのIdentity/Outfit行(`data/ba_anima_lora_identity.txt`)で実測したもの
- [WD14]: WD14のカテゴリ辞書(`data/wd14_categorized.json`)に存在するもの

各属性の値リストは`blue-prompt-rfc`コマンドが機械的に読み込む。
値は1行に1つずつ、バッククォートで囲んだリスト項目として書く。

---

## 記述の全体構造

記述対象は立ち絵に写る1人と仮定する。
記述は2つのセグメントに分け、以下の順に書く。

- Identity (人物固有): 衣装が変わっても外せないもの。髪、目、顔、体、種族部位
- Outfit (衣装): 服装、靴、レッグウェア、小物

これはAnima系LoRAの"Identity tags"と"Canon outfit"の二段区分に対応する。
コミュニティが実際にLoRAの説明で使っている区分を主軸にしている。

属性はカテゴリごとにまとめる。
カテゴリの順序とカテゴリ内の属性の順序が、
そのまま記述の順序になる。
属性ごとに選択方式と優先度を定める。

---

## 共通ルール

- 単一選択か複数選択かは属性ごとに指定する。
  複数選択ではソースの記述順を保持する
- ソースに併記や重複がある場合は正規化せずそのまま保持する。
  例: `long_hair`と`very_long_hair`、`horns`と`demon_horns`、`medium_breasts`と`large_breasts`
- 存在属性は「ある/ない」の2状態の属性(谷間、へそ、光輪など)。
  無い場合は書かない。
  立ち絵では服装が固定なので、露出の有無は生徒ごとに安定した属性値になる
- 体のサイズ属性(胸のサイズ)は「普通」をデフォルトとして書かない。
  ソースが明示した場合だけ書く
- 優先度:
  - `high`: その値を持っていれば必ず書く
  - `medium`: その値を持っていれば書く
  - `low (一般)`: `long_hair`のように全キャラで高頻度の値。
    特定には寄与しないので省略してよい。
    生成プロンプトとしての再現安定性を重視する場合だけ書く
- 色は実タグ名に含まれている(`white_shirt`, `black_dress`)。
  服装の色だけを独立した属性にはしない
- ソースが具体的なタグと一般的なタグを両方持っている場合は、
  具体的なタグを優先して書く(`white_dress` > `dress`)。
  ただしソースにあるタグを捨ててはならない

---

## Identity セグメント

### 髪

#### 髪色

- 選択: 単一
- 優先度: high
- 値:
  - `black_hair`
  - `brown_hair`
  - `light_brown_hair`
  - `blonde_hair`
  - `pink_hair`
  - `blue_hair`
  - `purple_hair`
  - `white_hair`
  - `grey_hair`
  - `red_hair`
  - `orange_hair`
  - `green_hair`
  - `aqua_hair`

#### 髪柄

- 選択: 複数
- 優先度: high
- 値:
  - `multicolored_hair`
  - `two_tone_hair`
  - `streaked_hair`
  - `gradient_hair`
  - `colored_inner_hair`
  - `colored_tips`
  - `rainbow_hair`

#### 髪長

- 選択: 複数
- 優先度: low (一般)
- 値:
  - `long_hair`
  - `short_hair`
  - `medium_hair`
  - `very_long_hair`
  - `absurdly_long_hair`

#### 束ね

- 選択: 複数
- 優先度: medium
- 値:
  - `ponytail`
  - `high_ponytail`
  - `low_ponytail`
  - `short_ponytail`
  - `side_ponytail`
  - `twintails`
  - `low_twintails`
  - `short_twintails`
  - `uneven_twintails`
  - `hair_bun`
  - `single_hair_bun`
  - `double_bun`
  - `double_buns`
  - `half_updo`
  - `one_side_up`
  - `tied_long_hair`
  - `updo`
  - `tied_hair`

#### 編み

- 選択: 複数
- 優先度: medium
- 値:
  - `single_braid`
  - `twin_braids`
  - `french_braid`
  - `side_braids`
  - `crown_braid`
  - `braided_ponytail`
  - `folded_ponytail`

#### 前髪

- 選択: 単一
- 優先度: high
- 値:
  - `bangs`
  - `blunt_bangs`
  - `parted_bangs`
  - `swept_bangs`
  - `braided_bangs`
  - `hime_cut`

#### 目にかかる髪

- 選択: 複数
- 優先度: high
- 値:
  - `hair_between_eyes`
  - `hair_over_one_eye`
  - `hair_over_eyes`

#### アホ毛

- 選択: 存在
- 優先度: medium
- 値:
  - `ahoge`

#### 髪艶 / 質感

- 選択: 複数
- 優先度: low
- 値:
  - `shiny_hair`
  - `wet_hair`
  - `straight_hair`
  - `wavy_hair`
  - `curly_hair`
  - `messy_hair`
  - `spiked_hair`
  - `bob_cut`

#### 髪飾り

- 選択: 複数
- 優先度: high
- 値:
  - `hair_ornament`
  - `hair_ribbon`
  - `hair_bow`
  - `white_hair_bow`
  - `yellow_hair_bow`
  - `red_hair_ribbons`
  - `white_hair_ribbons`
  - `multiple_hair_ribbons`
  - `hair_flower`
  - `hair_beads`
  - `hairpin`
  - `headband`
  - `black_hairband`
  - `white_headband`
  - `hair_tie`
  - `white_hair_tie`
  - `yellow_scrunchie`
  - `red_scrunchie`
  - `hair_bobbles`
  - `hair_stick`
  - `hair_bells`
  - `star_hair_ornament`
  - `butterfly_hair_ornament`
  - `heart_hair_ornament`
  - `cube_hair_ornament`
  - `leaf_on_head`
  - `hair_wreath`
  - `hair_tubes`
  - `bow_hairband`
  - `hair_strand`

#### 帽子・頭飾り

- 選択: 複数
- 優先度: medium
- 値:
  - `hat`
  - `baseball_cap`
  - `peaked_cap`
  - `white_peaked_cap`
  - `nurse_cap`
  - `santa_hat`
  - `cowboy_hat`
  - `sun_hat`
  - `top_hat`
  - `cat_hat`
  - `witch_hat`
  - `garrison_cap`
  - `visor_cap`
  - `straw_hat`
  - `white_headwear`
  - `black_headwear`
  - `red_headwear`
  - `blue_headwear`
  - `hat_ribbon`
  - `hat_bow`
  - `hat_flower`
  - `hat_ornament`
  - `hood`
  - `hood_up`
  - `hood_down`
  - `white_wimple`
  - `tiara`
  - `crown`
  - `mini_crown`
  - `circlet`
  - `diadem`
  - `laurel_crown`

実測頻度(225キャラLoRA):

- `long hair`: 89%
- `short hair`: 40%
- `hair ornament`: 22%
- `hair ribbon`: 19%
- `hair bun`: 12%
- `side ponytail`: 10%
- `very long hair`: 7.6%
- `single braid`: 5.8%

`hair_ornament`より具体的な値は、ソースに現れたときだけ書く。
具体的なタグと一般的なタグの併記は保持する。

帽子は服装ではなく身なり(人物に固定されることが多い)なのでIdentity側に置く。
ただしその帽子が特定の衣装バージョンに紐づく場合は、
ソースの区分に従ってOutfit側に移してよい。

[Anima]で実測された以下のタグは、Identityの頭飾りや装具に入る。

- `one_side_up`: アロナ, アリス
- `leaf_on_head`: ミユ
- `baseball_cap`: サオリ
- `peaked_cap`: ムツキ, マユ
- `goggles`, `goggles_on_head`: エイミ

### 目

#### 瞳色

- 選択: 単一
- 優先度: high
- 値:
  - `blue_eyes`
  - `brown_eyes`
  - `red_eyes`
  - `purple_eyes`
  - `green_eyes`
  - `yellow_eyes`
  - `pink_eyes`
  - `black_eyes`
  - `white_eyes`
  - `grey_eyes`
  - `aqua_eyes`
  - `orange_eyes`
  - `heterochromia`
  - `multicolored_eyes`

#### 目の形 / 状態

- 選択: 複数
- 優先度: medium
- 値:
  - `one_eye_closed`
  - `slit_pupils`
  - `closed_eyes`

実測頻度(225キャラLoRA):

- `blue eyes`: 38%
- `red eyes`: 24%
- `purple eyes`: 21%
- `green eyes`: 11%
- `yellow eyes`: 9%

[Anima]ではイブキの行で`one_eye_closed`が実測されている。

### 顔

#### 顔の刻印

- 選択: 複数
- 優先度: high
- 値:
  - `mole`
  - `mole_under_eye`
  - `mole_under_mouth`
  - `mole_on_body`
  - `forehead_mark`
  - `forehead_tattoo`
  - `whisker_markings`
  - `freckles`
  - `scar`
  - `scar_on_forehead`
  - `scar_across_eye`
  - `facepaint`
  - `eye_of_horus`

#### 眉 / まぶた

- 選択: 存在
- 優先度: medium
- 値:
  - `thick_eyebrows`
  - `colored_eyelashes`
  - `eyebrows_hidden_by_hair`

#### 化粧

- 選択: 複数
- 優先度: medium
- 値:
  - `makeup`
  - `eyeliner`
  - `eyeshadow`
  - `lipstick`
  - `red_lips`
  - `black_lips`
  - `pink_lipstick`
  - `lipstick_mark`

#### 目元装具

- 選択: 複数
- 優先度: high
- 値:
  - `glasses`
  - `framed_eyewear`
  - `rimless_eyewear`
  - `round_eyewear`
  - `sunglasses`
  - `goggles`
  - `goggles_on_head`
  - `eye_mask`
  - `domino_mask`
  - `black_mask`
  - `mouth_mask`
  - `mask_pull`
  - `eyepatch`
  - `headset`

#### 表情

- 選択: 複数
- 優先度: low
- 値:
  - `smile`
  - `open_mouth`
  - `closed_mouth`
  - `grin`
  - `scared`

#### 視線

- 選択: 単一
- 優先度: low
- 値:
  - `looking_at_viewer`
  - `looking_away`
  - `looking_back`
  - `looking_to_the_side`
  - `looking_up`
  - `looking_down`

#### 頬

- 選択: 存在
- 優先度: low
- 値:
  - `blush`

[Anima]での実測:

- `whisker_markings`: ホシノ系
- `grin`: ムツキ
- `goggles_on_head`: エイミ
- `headset`: アロナの似顔絵(doodle)の行

表情と視線は立ち絵が固定なら安定した値になるが、
キャラクターの特定には寄与しにくいのでlowとする。

実測頻度(225キャラLoRA):

- `whisker markings`: 2.7%
- `forehead mark`: 1.3%
- `forehead tattoo`: 1.3%
- `red lips`: 1.8%
- `framed eyewear`: 2.2%
- `domino mask`: 5.3%

### 体

#### 体型

- 選択: 単一
- 優先度: medium
- 値:
  - `petite`
  - `mature_female`
  - `tall`
  - `curvy`
  - `plump`
  - `muscular_female`
  - `slim_legs`

#### 胸のサイズ

- 選択: 複数
- 優先度: medium
- 値:
  - `large_breasts`
  - `medium_breasts`
  - `small_breasts`
  - `huge_breasts`
  - `flat_chest`

#### 谷間

- 選択: 存在
- 優先度: medium
- 値:
  - `cleavage`

#### 露出

- 選択: 複数
- 優先度: medium
- 値:
  - `navel`
  - `collarbone`
  - `bare_shoulders`
  - `bare_arms`
  - `bare_legs`
  - `bare_back`
  - `bare_hips`
  - `armpits`
  - `abs`

#### 肌色

- 選択: 単一
- 優先度: medium
- 値:
  - `dark_skin`
  - `black_skin`
  - `pale_skin`
  - `tanned`
  - `grey_skin`

#### 有色肌

- 選択: 単一
- 優先度: high
- 値:
  - `blue_skin`
  - `green_skin`
  - `red_skin`
  - `purple_skin`
  - `yellow_skin`
  - `orange_skin`
  - `maroon_skin`
  - `multicolored_skin`
  - `two-tone_skin`
  - `colored_extremities`
  - `blue_hands`

#### 肌の付加

- 選択: 複数
- 優先度: high
- 値:
  - `hand_tattoo`
  - `arm_tattoo`
  - `thigh_tattoo`
  - `foot_tattoo`
  - `glowing_tattoo`
  - `one-piece_tan`
  - `black_veins`
  - `bandaged_arm`
  - `bandaged_leg`

胸のサイズのルール:

- 胸は誰にでもあるので、存在自体は属性にしない
- 「普通」はデフォルトとして書かない
- ソースが`medium_breasts, large_breasts`と併記していた場合、
  正規化しないルールに従いそのまま両方書く

胸のサイズの実測頻度(225キャラLoRA):

- `large breasts`: 16.4%
- `medium breasts`: 16.4%
- `small breasts`: 1.8%
- `flat chest`: 1.3%
- `huge breasts`: 0.4%(1件)

`long hair`の89%や`blue eyes`の38%と比べると出現率が低いため、
サイズタグは特定に寄与する属性値として扱ってよい。

谷間(`cleavage`)は服装に依存するが、
立ち絵の服装は固定なのでその生徒にとっては定数になる。
そのため服装カテゴリではなく体カテゴリの値として書く。
裸や水着などの衣装違いはOutfit側で別に扱う。

その他の実測頻度(225キャラLoRA, `ba_char_blocks.json`を含む):

- `bare shoulders`: 21.3%
- `mature female`: 8.0%
- `cleavage`: 4件

### 種族部位

#### 耳

- 選択: 複数
- 優先度: high
- 値:
  - `pointy_ears`
  - `animal_ears`
  - `animal_ear_fluff`
  - `extra_ears`
  - `fox_ears`
  - `cat_ears`
  - `wolf_ears`
  - `dog_ears`
  - `rabbit_ears`
  - `bear_ears`
  - `panda_ears`
  - `horse_ears`
  - `head_fins`
  - `ears_down`
  - `ear_covers`

#### 偽りの耳 (衣装)

- 選択: 複数
- 優先度: medium
- 値:
  - `fake_animal_ears`
  - `animal_ear_headphones`
  - `cat_ear_headphones`
  - `fake_bunny_ears`

#### 角

- 選択: 複数
- 優先度: high
- 値:
  - `horns`
  - `demon_horns`
  - `dragon_horns`
  - `single_horn`

#### 翼

- 選択: 複数
- 優先度: high
- 値:
  - `wings`
  - `black_wings`
  - `blue_wings`
  - `white_wings`
  - `angel_wings`
  - `fairy_wings`
  - `bat_wings`
  - `demon_wings`
  - `dragon_wings`
  - `insect_wings`
  - `feather_wings`
  - `single_wing`
  - `winged_arms`

#### 尾

- 選択: 複数
- 優先度: high
- 値:
  - `tail`
  - `multiple_tails`
  - `fox_tail`
  - `cat_tail`
  - `demon_tail`
  - `dog_tail`
  - `dragon_tail`
  - `mermaid_tail`
  - `shark_tail`
  - `tail_ornament`
  - `tail_ribbon`
  - `tail_bell`
  - `tail_feathers`
  - `tail_through_clothes`
  - `tail_wagging`

#### 光輪

- 選択: 複数
- 優先度: high
- 値:
  - `halo`
  - `blue_halo`
  - `green_halo`
  - `yellow_halo`
  - `red_halo`
  - `pink_halo`
  - `gold_halo`
  - `spiked_halo`
  - `heart_halo`

#### 種族 (メタ)

- 選択: 複数
- 優先度: medium
- 値:
  - `demon_girl`
  - `cat_girl`
  - `fox_girl`
  - `monster_girl`
  - `angel`
  - `elf`
  - `vampire`
  - `dragon_girl`
  - `demon`
  - `mermaid`

#### 牙 / 爪

- 選択: 存在
- 優先度: medium
- 値:
  - `fang`
  - `fang_out`
  - `sharp_teeth`

実測頻度(225キャラLoRA):

- `multiple tails`: 16.4%
- `fox tail`: 15.6%
- `animal ears`: 14.7%
- `pointy ears`: 4.0%
- `cat ears`: 4.0%
- `demon horns`: 2.7%
- `blue halo`: 1.8%
- `cat tail`: 1.3%
- `demon wings`: 1.3%
- `demon tail`: 0.9%
- `sharp teeth`: 0.4%

[Anima]での実測:

- `horns` + `demon_horns`: ヒナ, アル, イブキ
- `fox_ears`: セイア
- `cat_ears`: カズサ, マリー, ミドリ
- `fake_animal_ears`: ミドリ, マリー, カズサ, ミヤコ
- `animal_ear_headphones`, `cat_ear_headphones`: モモイ, ミドリ

---

## Outfit セグメント

### 上衣

#### 上衣

- 選択: 複数 (重ね着可)
- 優先度: 具体的/色付き: high, 制服系: medium, white_shirt のような一般的なもの: low
- 値:
  - shirt系:
    - `white_shirt`
    - `black_shirt`
    - `blue_shirt`
    - `green_shirt`
    - `red_shirt`
    - `pink_shirt`
    - `purple_shirt`
    - `print_shirt`
    - `collared_shirt`
    - `white_collared_shirt`
    - `sleeveless_shirt`
    - `cropped_shirt`
    - `striped_shirt`
    - `bear_print_shirt`
    - `untucked_shirt`
  - dress系:
    - `white_dress`
    - `black_dress`
    - `blue_dress`
    - `red_dress`
    - `pink_dress`
    - `yellow_dress`
    - `green_dress`
    - `purple_dress`
    - `grey_dress`
    - `long_dress`
    - `short_dress`
    - `strapless_dress`
    - `off-shoulder_dress`
    - `collared_dress`
    - `pleated_dress`
    - `frilled_dress`
    - `black_striped_dress`
    - `plaid_dress`
    - `layered_dress`
    - `pinafore_dress`
    - `sleeveless_dress`
    - `corset_dress`
    - `cocktail_dress`
    - `evening_gown`
    - `two-tone_dress`
  - serafuku:
    - `serafuku`
    - `black_serafuku`
    - `white_school_uniform`
    - `white_gym_shirt`
    - `white_gym_uniform`
  - jacket系:
    - `white_jacket`
    - `black_jacket`
    - `blue_jacket`
    - `red_jacket`
    - `yellow_jacket`
    - `green_jacket`
    - `grey_blazer`
    - `white_blazer`
    - `open_jacket`
    - `cropped_jacket`
    - `fur-trimmed_jacket`
    - `hooded_jacket`
    - `track_jacket`
    - `letterman_jacket`
    - `open_cardigan`
    - `black_cardigan`
    - `blue_cardigan`
    - `sweater_vest`
  - coat系:
    - `black_coat`
    - `white_coat`
    - `red_coat`
    - `trench_coat`
    - `open_coat`
    - `jacket_around_waist`
  - hoodie系:
    - `black_hoodie`
    - `white_hoodie`
    - `pink_hoodie`
  - sweater系:
    - `white_sweater`
    - `black_sweater`
    - `grey_sweater`
    - `pink_sweater`
    - `yellow_sweater`
    - `white_turtleneck_sweater`
    - `black_turtleneck_shirt`
    - `sleeveless_turtleneck`
    - `ribbed_sweater`
    - `sweater_dress`
    - `off-shoulder_sweater`
    - `cropped_sweater`
  - bodysuit:
    - `white_bodysuit`
    - `black_bodysuit`
    - `sleeved_bodysuit`
  - leotard:
    - `black_leotard`
    - `frilled_leotard`
    - `red_leotard`
    - `black_bodysuit`
  - kimono系:
    - `black_kimono`
    - `red_kimono`
    - `grey_kimono`
    - `orange_kimono`
    - `blue_kimono`
    - `haori`
    - `china_dress`
  - swimsuit系:
    - `white_bikini`
    - `black_bikini`
    - `pink_bikini`
    - `school_swimsuit`
    - `sports_bikini`
    - `one-piece_swimsuit`
    - `shell_bikini`
    - `frilled_swimsuit`
    - `leaf_bikini`
    - `abydos_high_school_swimsuit`
    - `competition_school_swimsuit`
  - maid系:
    - `maid_apron`
    - `white_apron`
  - cape系:
    - `cape`
    - `black_cape`
    - `red_cape`
    - `capelet`
    - `white_capelet`
    - `red_capelet`
    - `hooded_cape`
    - `fur-trimmed_cloak`
    - `white_cloak`
  - 体操服:
    - `gym_uniform`
    - `white_gym_shirt`
    - `blue_buruma`
  - その他:
    - `pilot_suit`
    - `jacket_over_plugsuit`
    - `standard_plugsuit`
    - `white_plugsuit`

#### 襟

- 選択: 複数
- 優先度: medium
- 値:
  - `sailor_collar`
  - `white_sailor_collar`
  - `black_sailor_collar`
  - `red_sailor_collar`
  - `white_neckerchief`
  - `red_neckerchief`
  - `detached_collar`
  - `white_ascot`
  - `frilled_collar`
  - `frilled_shirt_collar`
  - `v-neck`
  - `strapless`
  - `criss-cross_halter`
  - `plunging_neckline`
  - `open_collar`
  - `sailor_shirt`

#### 袖

- 選択: 複数
- 優先度: long_sleeves: low, 他 medium
- 値:
  - `long_sleeves`
  - `short_sleeves`
  - `wide_sleeves`
  - `puffed_sleeves`
  - `detached_sleeves`
  - `sleeves_past_fingers`
  - `sleeves_past_wrists`
  - `frilled_sleeves`
  - `striped_sleeves`
  - `layered_sleeves`
  - `three-quarter_sleeves`
  - `juliet_sleeves`
  - `raglan_sleeves`
  - `off_shoulder`
  - `shoulder_cutout`
  - `armpit_cutout`
  - `side_cutout`

#### 肩

- 選択: 複数
- 優先度: medium
- 値:
  - `bare_shoulders`
  - `shoulder_armor`
  - `shoulder_pads`
  - `epaulettes`
  - `shoulder_strap`

#### 生地柄

- 選択: 複数
- 優先度: medium
- 値:
  - `plaid`
  - `striped`
  - `floral_print`
  - `polka_dot`
  - `leaf_print`
  - `bear_print`
  - `leopard_print`
  - `gradient`
  - `navy_trim`
  - `blue_trim`
  - `brown_lace`
  - `lace_trim`
  - `gold_trim`

実測頻度(225キャラLoRA):

- `long sleeves`: 59%
- `white shirt`: 42%
- `school uniform`: 21%
- `bare shoulders`: 21%
- `collared shirt`: 17.8%
- `short sleeves`: 15.6%

ブルアカの生徒は制服姿が多いので、服装タグでキャラクターを区別する力は弱い。
区別に効くのは髪(色・長さ・特徴的な部分)、種族部位(角・耳・尾)、髪飾り、目の色。

### 下衣

#### 下衣

- 選択: 複数 (重ね可)
- 優先度: 特異: high, 一般: medium
- 値:
  - skirt系:
    - `pleated_skirt`
    - `white_skirt`
    - `black_skirt`
    - `red_skirt`
    - `blue_skirt`
    - `green_skirt`
    - `pink_skirt`
    - `grey_skirt`
    - `yellow_skirt`
    - `long_skirt`
    - `pencil_skirt`
    - `black_pencil_skirt`
    - `black_miniskirt`
    - `pleated_miniskirt`
    - `layered_skirt`
    - `striped_skirt`
    - `gradient_skirt`
    - `denim_skirt`
    - `hakama_skirt`
    - `high-waist_skirt`
    - `suspender_skirt`
    - `blue_plaid_skirt`
    - `grey_plaid_skirt`
    - `plaid_skirt`
    - `frilled_skirt`
    - `kimono_skirt`
  - pants系:
    - `black_pants`
    - `white_pants`
    - `blue_pants`
    - `green_pants`
    - `red_pants`
    - `orange_pants`
    - `long_pants`
    - `capri_pants`
    - `red_harem_pants`
    - `black_shorts`
    - `white_shorts`
    - `blue_shorts`
    - `grey_shorts`
    - `orange_shorts`
    - `bike_shorts`
    - `micro_shorts`
    - `red_buruma`
    - `blue_buruma`

実測頻度(225キャラLoRA):

- `pleated skirt`: 16%
- `black skirt`: 10.2%
- `blue skirt`: 8.4%
- `long skirt`: 5.3%
- `white skirt`: 4.9%
- `black shorts`: 3.6%
- `plaid skirt`: 3.1%
- `black pants`: 2.7%

### レッグウェア / 靴

#### レッグウェア

- 選択: 複数
- 優先度: 非対称時: high, 一般: medium
- 値:
  - `white_pantyhose`
  - `black_pantyhose`
  - `white_thighhighs`
  - `black_thighhighs`
  - `red_thighhighs`
  - `blue_thighhighs`
  - `black_kneehighs`
  - `single_thighhigh`
  - `mismatched_legwear`
  - `uneven_legwear`
  - `single_leg_pantyhose`
  - `fishnet_thighhighs`
  - `fishnet_pantyhose`
  - `fishnets`
  - `torn_thighhighs`
  - `torn_pantyhose`
  - `pantyhose_under_shorts`
  - `legwrap`
  - `white_socks`
  - `black_socks`
  - `frilled_socks`
  - `loose_socks`
  - `single_anklet`
  - `garter_straps`
  - `single_garter_strap`
  - `red_legwear`
  - `white_legwear`
  - `blue_legwear`

#### 靴

- 選択: 複数
- 優先度: medium
- 値:
  - `loafers`
  - `black_loafers`
  - `brown_loafers`
  - `white_sneakers`
  - `black_sneakers`
  - `blue_sneakers`
  - `grey_sneakers`
  - `high_heels`
  - `purple_high_heels`
  - `red_high_heels`
  - `strappy_heels`
  - `block_heels`
  - `white_sandals`
  - `black_sandals`
  - `strappy_sandals`
  - `high_heels_sandals`
  - `platform_sandals`
  - `white_boots`
  - `black_boots`
  - `red_boots`
  - `armored_boots`
  - `knee_boots`
  - `thigh_boots`
  - `fur-trimmed_boots`
  - `mary_janes`
  - `black_mary_janes`
  - `cowboy_boots`
  - `white_shoes`
  - `toeless_footwear`
  - `brown_footwear`
  - `red_footwear`
  - `brown_loafers`

実測頻度(225キャラLoRA):

- `black pantyhose`: 9.8%
- `white thighhighs`: 6.2%
- `black thighhighs`: 6.2%
- `high heels`: 4.4%
- `black sneakers`: 2.2%

左右非対称のレッグウェアである`mismatched_legwear`と`uneven_legwear`は、
[Anima]でそれぞれ1件ずつ実測されている。
非対称はキャラクターの特定に強く効くのでhighとする。

### 小物 (Outfit)

#### 首

- 選択: 複数
- 優先度: high
- 値:
  - `black_choker`
  - `blue_choker`
  - `white_choker`
  - `lace_choker`
  - `silver_choker`
  - `black_necktie`
  - `blue_necktie`
  - `red_necktie`
  - `neck_ribbon`
  - `neck_bell`
  - `scarf`
  - `red_scarf`
  - `blue_scarf`
  - `head_scarf`
  - `pearl_necklace`
  - `silver_necklace`
  - `heart_necklace`
  - `name_tag`

#### 胸 / 腰

- 選択: 複数
- 優先度: medium
- 値:
  - `waist_bow`
  - `blue_belt`
  - `red_belt`
  - `brown_belt`
  - `black_belt`
  - `white_belt`
  - `gold_chest_belt`
  - `heart_brooch`
  - `chest_harness`
  - `chest_jewel`
  - `chest_belt`
  - `belt`
  - `belt_pouch`
  - `waist_apron`
  - `center_frills`
  - `garter_straps`
  - `arm_ribbon`

#### 腕 / 手

- 選択: 複数
- 優先度: medium
- 値:
  - `black_gloves`
  - `white_gloves`
  - `elbow_gloves`
  - `fingerless_gloves`
  - `single_glove`
  - `single_fingerless_glove`
  - `mismatched_gloves`
  - `fur-trimmed_gloves`
  - `arm_warmers`
  - `single_arm_warmer`
  - `wrist_cuffs`
  - `wrist_wrap`
  - `wristwatch`
  - `arm_ribbons`
  - `arm_straps`
  - `arm_guards`
  - `gold_bracers`
  - `elbow_pads`
  - `bandaged_arm`
  - `bandaged_leg`

#### 耳 (イヤリング等)

- 選択: 複数
- 優先度: medium
- 値:
  - `earrings`
  - `teardrop_earrings`
  - `stud_earrings`
  - `crescent_earrings`
  - `floating_earrings`
  - `feather_earrings`
  - `white_earrings`
  - `blue_earrings`
  - `multiple_earrings`
  - `ear_piercing`

#### 持物

- 選択: 複数
- 優先度: medium
- 値:
  - `electric_guitar`
  - `fender_stratocaster`
  - `umbrella`
  - `book`
  - `weapon`
  - `holding_handgun`
  - `sword`
  - `staff`
  - `holding`

#### バッグ / 腰

- 選択: 複数
- 優先度: medium
- 値:
  - `shoulder_bag`
  - `belt_pouch`
  - `backpack`

実測頻度(225キャラLoRA):

- `black gloves`: 11.6%
- `white gloves`: 10.2%
- `black choker`: 8.0%
- `fingerless gloves`: 6.7%
- `blue necktie`: 4.4%
- `red necktie`: 3.6%
- `wrist cuffs`: 3.1%
- `arm warmers`: 2.2%

---

## 記述の順序

記述は以下の順序で1文に並べる。
これは`blue-prompt-rfc build-appearance-descriptions`が出力する順序である。
人が立ち絵から書き起こす時の、体の上から下へ並べる配置は`03-appearance-template.md`で定める。

- Identityセグメント
  - 髪: 髪色 → 髪柄 → 髪長 → 束ね → 編み → 前髪 → 目にかかる髪 → アホ毛 → 髪艶 → 髪飾り → 帽子
  - 目: 瞳色 → 目の形
  - 顔: 顔の刻印 → 眉 → 化粧 → 目元装具 → 表情 → 視線 → 頬
  - 体: 体型 → 胸のサイズ → 谷間 → 露出 → 肌色 → 有色肌 → 肌の付加
  - 種族部位: 耳 → 偽りの耳 → 角 → 翼 → 尾 → 光輪 → 種族 → 牙
- Outfitセグメント
  - 上衣: 上衣 → 襟 → 袖 → 肩 → 生地柄
  - 下衣
  - レッグウェア → 靴
  - 小物: 首 → 胸/腰 → 腕/手 → 耳 → 持物 → バッグ

属性の間はこの順序に従い、
各属性の中ではソースの記述順を保持する。

---

## 例

Anima系LoRAのヒナの行(`data/ba_anima_lora_identity.txt`)の実測タグを、
この分類体系に従って並べ替える。

ソース(原文):

- identity: `long hair, horns, purple eyes, white hair, demon horns, demon girl, very long hair`
- outfit: `long sleeves, dress, black gloves, black skirt, coat, white shirt, black thighhighs, jacket`

分類体系に沿って書いた場合:

- Identity: `white_hair, long_hair, very_long_hair, purple_eyes, horns, demon_horns, demon_girl`
- Outfit: `white_shirt, long_sleeves, black_skirt, black_thighhighs, black_gloves, jacket, coat, dress`

補足:

- `horns`と`demon_horns`の併記は正規化せず保持する
- `long_hair`と`very_long_hair`の併記も髪長属性として保持する
- `dress`はこの行にしか現れないが、ソースが明示しているので保持する
- 別のソース(例: 225キャラLoRA集計の`ba_char_blocks.json`のヒナの行)では`blue_eyes`になっている。
  ソース間で矛盾する場合は正規化せず、照合先のソースの値に従う

胸のサイズと谷間の属性の扱い:

- ソースで`medium_breasts, large_breasts`と併記されている場合、
  正規化しないルールに従いそのまま両方書く
- ソースに`large_breasts`のみがある場合、`large_breasts`のみを書く
- ソースに胸のサイズが無い場合、書かない(普通はデフォルトなので)
- 立ち絵に谷間がある場合は`cleavage`を書く。無い場合は書かない

---

## 実測データの要点

- 225キャラLoRA集計(`data/ba_tokens.txt`): トークン2924種類、出現合計7381、1キャラあたり平均33トークン
- 高頻度の一般タグ(特定への寄与が低い):
  `long hair` 89%, `short hair` 40%, `blue eyes` 38%, `bare shoulders` 21%, `mature female` 8%
- 特定に寄与する中頻度のタグ:
  `large breasts` 16.4%, `multiple tails` 16.4%, `fox tail` 15.6%, `red eyes` 24%, `purple eyes` 21%,
  `hair_ornament` 22%, `hair_ribbon` 19%, `black choker` 8%
- 胸のサイズ:
  `large_breasts` 16.4%, `medium_breasts` 16.4%, `small_breasts` 1.8%, `flat_chest` 1.3%, `huge_breasts` 0.4%(1件)。
  `long hair`(89%)と比べるとサイズタグは特定に寄与する属性値として扱ってよい
- `cleavage`はWD14の一般タグで約69万件あり上位35位に入るが、
  立ち絵の文脈では服装に依存する安定した値として扱う
