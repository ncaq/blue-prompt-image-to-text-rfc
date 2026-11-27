# 見た目タグのテンプレート

キャラクターの立ち絵1枚の見た目をタグで書き起こすための記入枠です。
大体のキャラクターに当てはまる汎用テンプレートと、
ごく少数のキャラクターにしか当てはまらない特殊な見た目を分けて書きます。

`00-attributes.md`が「どんなタグがあるか」の辞書であるのに対して、
この文書は「どの枠に、どの順で書くか」の配置を決めます。
ここに挙げる値は代表例で、
値の全体は`00-attributes.md`の値リストにあります。

`blue-prompt-rfc build`はこの文書の表を読んで、
`data/appearance.json`のタグを衣装ごとにこのテンプレートへ当てはめ、
`data/appearance_sheets/`に書き出します。
書き出し方は末尾の「生成」の節にまとめています。

---

## 全体図

上の行から下の行へ、
各行の中は左の列から右の列へ読みます。

| 部位 | 固有 (体)                    | 衣装 (身に着けるもの)              |
| ---- | ---------------------------- | ---------------------------------- |
| 全体 | 種族, 体格, 肌の色           | 衣装の系統                         |
| 頭   | 光輪, 髪, 耳, 角             | かぶり物, 髪飾り, 頭の装着物       |
| 顔   | 目と眉の形, 瞳の色           | 顔の装着物, 耳飾り                 |
| 首   |                              | 襟, 首元                           |
| 肩   |                              | 肩の小物, 肩の露出                 |
| 胸   | 胸の大きさ                   | 上衣, 上衣の柄, 胸の小物, 胸の露出 |
| 背中 | 翼                           | 背中の小物, 背中の露出             |
| 腕   |                              | 袖, 腕の装身具, 手袋, 腕の露出     |
| 腹   |                              | 腹の露出                           |
| 腰   | 尾                           | 下衣, 腰の小物, 腰の露出           |
| 脚   |                              | レッグウェア, 脚の小物, 脚の露出   |
| 足   |                              | 靴                                 |
| 特殊 | ほくろ, 牙, 特殊な瞳, 傷など | 固有の小道具, 化粧など             |

- 全体: 体のどこか1箇所に結び付かないもの
- 固有: 衣装を替えても変わらない体の特徴。`00-attributes.md`のIdentityにあたる
- 衣装: 衣装ごとに変わるもの。`00-attributes.md`のOutfitにあたる
- 特殊: ごく少数のキャラクターにしか無い特徴。汎用の枠から離して、部位を添えて書く

---

## 設計の方針

### 上から下へ読む

部位は頭から足まで、体の上下の順に並べます。
髪が先頭に来て、靴が最後に来ます。

同じ高さに前と後ろがある場合は前を先に書きます。
立ち絵は前から描かれるので、胸を書いてから背中を書きます。

### 手足は付け根の部位を読み終えた後に書く

腕は肩から腰の高さまで伸びているので、
どこに置いても上下の順からは少しずれます。
そこで手足は、
付け根がある胴の部位を読み終えた直後に書きます。

- 腕: 付け根の肩、胸、背中の後で、腹より先
- 脚: 付け根の腰の後

袖は上衣の一部なので、
胸の上衣の近くに袖が来ることにもなります。

### 位置に依らないものを先に書く

体格、肌の色、衣装の系統のように体の1箇所に結び付かないものは、
部位より前の「全体」にまとめます。

同じ考え方を部位の中でも繰り返します。
髪なら髪全体にかかる色、配色、長さ、質感を先に書き、
アホ毛、前髪、横髪のような部分的なものを後に書きます。

### 部位の中は体を先に、身に着けるものを後に書く

各部位の中は以下の順に書きます。

- 体
- 衣服
- 小物
- 露出

体の値は固有で、それ以外は衣装です。
固有の値が部位ごとに前半にまとまるので、
衣装違いのバージョンでは各部位の後半だけが変わります。

`00-attributes.md`はIdentityとOutfitの2つのセグメントを主にして、
その中に部位を並べていました。
このテンプレートは部位の上下を主にして、
IdentityとOutfitの違いはスロットごとの区分として持ちます。
区分が固有のスロットだけを上から順に拾えば、
従来のIdentityセグメントと同じものが得られます。

区分は既定の値です。
髪型は衣装によって変わることがあります(`official_alternate_hairstyle`)。
逆に、どの衣装でも同じ髪飾りのように、
衣装のスロットでもそのキャラクターにとって固有のものがあります。
どちらの場合も各衣装の記述は単独で完結させて、
同じ値でも衣装ごとに毎回書きます。

### 衣服の部分は位置で分ける

上衣の一部であっても、
襟は首に、袖は腕に書きます。
見る時に目が向く位置と、書いてある位置を揃えるためです。

衣服の本体は、
上半身を覆うものを胸の上衣に、
下半身を覆うものを腰の下衣に書きます。
ワンピース、着物、レオタード、ワンピース水着のような一続きの衣服は、
上衣として胸に書きます。

### 重ね着は内側から外側へ

上衣は`white_shirt`, `white_jacket`, `coat_on_shoulders`のように内側から外側へ書きます。
着る順と同じなので順序が一意に決まり、
衣装の土台になる服が先に来ます。

`collared_shirt`や`open_jacket`のように衣服を修飾するタグは、
修飾する衣服の直後に置きます。

### 露出は露出している部位に書き、衣装として扱う

`bare_shoulders`は肩、`cleavage`は胸、`bare_back`は背中、`navel`は腹、`zettai_ryouiki`は脚のように、
露出のタグは露出している部位の最後に書きます。

露出は体の見え方ですが、
同じキャラクターでも水着やドレスの衣装では変わるので、
区分は衣装にします。
`00-attributes.md`は立ち絵1枚の中では一定であることから谷間や露出をIdentityに置いていますが、
衣装違いと比べる時に固有の値と混ざらないように扱いを変えています。

### 書かないことの意味

値の無いスロットは書きません。
書いていないことは「無い」か「普通」を意味します。
胸の大きさが無ければ普通で、角が無ければ角は無いということです。

立ち絵に写っていない部位も書きません。
足元が切れている立ち絵の靴などです。

### 対象外

以下はキャラクターの見た目ではないので、
テンプレートに含めません。

- 表情、視線、姿勢、背景: 画像ごとに変わる
- `1girl`, `solo`などの人数や画像のメタタグ: 生成プロンプトでは先頭に付けるが、見た目の記述ではない
- 持ち物、武器、鞄: 体の上下の位置に結び付かないので、必要なら特殊の後に「持ち物」として書く

---

## 汎用と特殊の分け方

汎用テンプレートには以下を入れます。

- 誰もが持つ部位の見え方: 色、長さ、形、大きさ、質感。普通の人の範囲の違いに限る
- ブルアカのキャラクターのおよそ1割以上が持つ追加の部位: 光輪、獣耳と尖った耳、角、翼、尾、アホ毛
- 衣服と装身具: 衣装を替えれば誰にでも現れうるので全て入れる

それ以外は特殊として汎用テンプレートの外に書きます。

- 1割に満たない追加の特徴: 牙、ほくろ、そばかす、模様、日焼け跡、傷、包帯、絆創膏、刺青
- 普通の人の範囲を超える見え方: 特殊な瞳、人外の肌の色、機械の部位、その他の人外の部位
- 化粧とネイル
- 特定のキャラクターのためだけの小道具: `fake_mustache`, `leaf_on_head`など

汎用か特殊かはスロットの単位で決めます。
汎用スロットに入る値は、
`heterochromia`や`single_thighhigh`のような珍しい値でも汎用スロットに書きます。

### 根拠にした集計

2026-11-27にdanbooruの関連タグAPI(`/related_tag.json`)で、
キャラクターの正規リストの303キャラについて一般タグの共起頻度を取得しました。
投稿が100件以上ある女性のキャラクター204人を対象に、
そのキャラクターの投稿の30%以上に付いているタグを、そのキャラクターの典型的な特徴とみなして、
スロットごとに該当する人数を数えました。

- 取得: `blue-prompt-rfc fetch danbooru-related-tags` → `data/danbooru_related_tags.json`
- 集計: `blue-prompt-rfc build` → `data/slot_coverage.json`

`data/slot_coverage.json`には、
スロットごとに当てはまった全てのタグと、当てはまったキャラクターも載っています。

| スロット                 | 人数 | 割合  | 扱い         | 主なタグ                                               |
| ------------------------ | ---- | ----- | ------------ | ------------------------------------------------------ |
| 髪の長さ                 | 203  | 99.5% | 汎用         | `long_hair`, `very_long_hair`, `short_hair`            |
| 光輪                     | 202  | 99.0% | 汎用         | `halo`, `blue_halo`, `red_halo`                        |
| 髪色                     | 202  | 99.0% | 汎用         | `black_hair`, `grey_hair`, `blonde_hair`               |
| 瞳の色                   | 187  | 91.7% | 汎用         | `blue_eyes`, `yellow_eyes`, `purple_eyes`              |
| 髪型                     | 101  | 49.5% | 汎用         | `twintails`, `braid`, `hair_bun`                       |
| 胸の大きさ               | 91   | 44.6% | 汎用         | `large_breasts`, `small_breasts`                       |
| 前髪                     | 81   | 39.7% | 汎用         | `hair_between_eyes`, `hair_over_one_eye`               |
| 耳                       | 80   | 39.2% | 汎用         | `animal_ears`, `pointy_ears`, `animal_ear_fluff`       |
| アホ毛                   | 38   | 18.6% | 汎用         | `ahoge`, `antenna_hair`                                |
| 尾                       | 30   | 14.7% | 汎用         | `tail`, `demon_tail`, `fox_tail`                       |
| 角                       | 25   | 12.3% | 汎用         | `horns`, `demon_horns`, `black_horns`                  |
| 髪の配色                 | 25   | 12.3% | 汎用         | `multicolored_hair`, `colored_inner_hair`              |
| 翼                       | 22   | 10.8% | 汎用         | `wings`, `feathered_wings`, `black_wings`              |
| 牙                       | 15   | 7.4%  | 特殊         | `fang`, `skin_fang`, `sharp_teeth`                     |
| ほくろ                   | 13   | 6.4%  | 特殊         | `mole_under_eye`, `mole_on_breast`, `mole_under_mouth` |
| 特殊な瞳                 | 13   | 6.4%  | 特殊         | `x-shaped_pupils`, `slit_pupils`, `white_pupils`       |
| 人外の肌                 | 6    | 2.9%  | 特殊         | `colored_skin`, `white_skin`, `red_skin`               |
| 化粧とネイル             | 5    | 2.5%  | 特殊         | `nail_polish`, `black_nails`, `makeup`                 |
| その他の人外の部位       | 5    | 2.5%  | 特殊         | `head_wings`, `snake_hair`, `fins`                     |
| 肌の色                   | 5    | 2.5%  | 汎用(見え方) | `dark_skin`                                            |
| 横髪                     | 4    | 2.0%  | 汎用(見え方) | `sidelocks`                                            |
| 機械の部位               | 3    | 1.5%  | 特殊         | `robot`, `mechanical_hands`                            |
| 傷と包帯と絆創膏         | 3    | 1.5%  | 特殊         | `bandaid_on_face`, `bandages`, `bandaged_arm`          |
| 目と眉の形               | 2    | 1.0%  | 汎用(見え方) | `thick_eyebrows`, `tsurime`                            |
| そばかす、模様、日焼け跡 | 1    | 0.5%  | 特殊         | `forehead_jewel`                                       |
| 体格                     | 1    | 0.5%  | 汎用(見え方) | `muscular_female`                                      |
| 刺青                     | 0    | 0.0%  | 特殊         |                                                        |
| 髪質                     | 0    | 0.0%  | 汎用(見え方) |                                                        |

追加の部位は、
翼の10.8%と牙の7.4%の間に切れ目があるので、
そこを汎用と特殊の境目にしました。

体格、肌の色、横髪、目と眉の形、髪質は、
該当する人数は少ないですが誰もが持つ部位の見え方なので汎用に置きます。
特徴的な場合にだけタグが付き、
普通の場合は書かないスロットです。
特に[上流のissue](https://github.com/ncaq/blue-prompt/issues/191)で求めている、
体型や体の釣り合いの客観的な記述は体格に書きます。

衣服と装身具はこの集計では判断していません。
衣装違いの投稿で割合が薄まり、
靴のように全身が写る絵でしか付かないタグは低く出るからです。
例えば靴は該当者0人でした。

人外の肌と機械の部位の全てと特殊な瞳の半数は、
マルクトやアインのような生徒ではないキャラクターです。
`mechanical_halo`(ノア、ユウカ)や`mechanical_tail`は、
光輪や尾の値として汎用のスロットに書きます。

---

## 汎用テンプレート

各部位の表の行の順が、記入する順です。

記入の列の意味は以下の通りです。

- 必須: 誰もが値を持つので、写っていれば必ず書く
- 該当時: 当てはまる時だけ書く

### 全体

| スロット   | 区分 | 記入   | 代表的な値                                                                                                                                        |
| ---------- | ---- | ------ | ------------------------------------------------------------------------------------------------------------------------------------------------- |
| 種族       | 固有 | 該当時 | `demon_girl`, `fox_girl`, `cat_girl`, `dog_girl`                                                                                                  |
| 体格       | 固有 | 該当時 | `petite`, `tall`, `mature_female`, `curvy`, `plump`, `muscular_female`, `wide_hips`, `thick_thighs`                                               |
| 肌の色     | 固有 | 該当時 | `dark_skin`, `pale_skin`                                                                                                                          |
| 衣装の系統 | 衣装 | 該当時 | `school_uniform`, `serafuku`, `gym_uniform`, `maid`, `nun`, `miko`, `playboy_bunny`, `chinese_clothes`, `japanese_clothes`, `swimsuit`, `pajamas` |

- 体格はwikiruの身長と矛盾しない値を選ぶ。
  `wide_hips`や`thick_thighs`のような部分の形のタグも、
  体全体の釣り合いの話としてここに書く
- 種族は角や獣耳などの部位から分かることが多いが、
  `demon_girl`のようにまとめたタグがあれば書く
- 衣装の系統は衣装全体の種類で、個々の衣服は部位に書く。
  例えばバニーガールは`playboy_bunny`を全体に、
  `white_leotard`を胸に、`fake_animal_ears`を頭に書く

### 頭

| スロット   | 区分 | 記入                 | 代表的な値                                                                                                                          |
| ---------- | ---- | -------------------- | ----------------------------------------------------------------------------------------------------------------------------------- |
| 光輪       | 固有 | 必須(ブルアカの生徒) | `halo`, `blue_halo`, `pink_halo`, `rectangular_halo`, `mechanical_halo`                                                             |
| 髪色       | 固有 | 必須                 | `black_hair`, `pink_hair`, `white_hair`, `grey_hair`, `blonde_hair`                                                                 |
| 髪の配色   | 固有 | 該当時               | `multicolored_hair`, `colored_inner_hair`, `two-tone_hair`, `streaked_hair`, `gradient_hair`                                        |
| 髪の長さ   | 固有 | 必須                 | `short_hair`, `medium_hair`, `long_hair`, `very_long_hair`                                                                          |
| 髪質       | 固有 | 該当時               | `wavy_hair`, `curly_hair`, `messy_hair`, `straight_hair`                                                                            |
| 髪型       | 固有 | 該当時               | `twintails`, `ponytail`, `side_ponytail`, `one_side_up`, `two_side_up`, `hair_bun`, `double_bun`, `braid`, `twin_braids`, `bob_cut` |
| アホ毛     | 固有 | 該当時               | `ahoge`, `huge_ahoge`, `antenna_hair`                                                                                               |
| 前髪       | 固有 | 該当時               | `blunt_bangs`, `parted_bangs`, `swept_bangs`, `hair_between_eyes`, `hair_over_one_eye`, `hair_intakes`                              |
| 横髪       | 固有 | 該当時               | `sidelocks`, `long_sidelocks`                                                                                                       |
| 耳         | 固有 | 該当時               | `animal_ears`, `fox_ears`, `cat_ears`, `wolf_ears`, `rabbit_ears`, `animal_ear_fluff`, `extra_ears`, `pointy_ears`                  |
| 角         | 固有 | 該当時               | `horns`, `demon_horns`, `black_horns`, `dragon_horns`, `single_horn`                                                                |
| かぶり物   | 衣装 | 該当時               | `hat`, `beret`, `peaked_cap`, `baseball_cap`, `nurse_cap`, `hood`, `helmet`, `maid_headdress`, `tiara`                              |
| 髪飾り     | 衣装 | 該当時               | `hair_ornament`, `hairclip`, `hair_ribbon`, `hair_bow`, `hairband`, `hair_flower`                                                   |
| 頭の装着物 | 衣装 | 該当時               | `headphones`, `headset`, `goggles_on_head`, `eyewear_on_head`, `fake_animal_ears`, `animal_ear_headphones`                          |

- 光輪は頭より上に浮かんでいるので、頭の先頭に書く。
  ブルアカ以外のキャラクターでは書かない
- 目にかかる髪(`hair_between_eyes`, `hair_over_one_eye`)は前髪の一部として前髪に書く
- 獣耳は耳に、付け耳(`fake_animal_ears`)や猫耳のヘッドホンは頭の装着物に書く
- 頭に上げた眼鏡やゴーグルは頭の装着物に書く

### 顔

| スロット   | 区分 | 記入   | 代表的な値                                                                                                                            |
| ---------- | ---- | ------ | ------------------------------------------------------------------------------------------------------------------------------------- |
| 目と眉の形 | 固有 | 該当時 | `tsurime`, `tareme`, `thick_eyebrows`, `short_eyebrows`                                                                               |
| 瞳の色     | 固有 | 必須   | `blue_eyes`, `yellow_eyes`, `purple_eyes`, `red_eyes`, `green_eyes`, `heterochromia`                                                  |
| 顔の装着物 | 衣装 | 該当時 | `glasses`, `semi-rimless_eyewear`, `black-framed_eyewear`, `round_eyewear`, `sunglasses`, `goggles`, `mask`, `mouth_mask`, `eyepatch` |
| 耳飾り     | 衣装 | 該当時 | `earrings`, `hoop_earrings`, `ear_piercing`, `earclip`                                                                                |

- まつ毛の色(`colored_eyelashes`)も目と眉の形に書く
- 瞳の色が左右で違う時は`heterochromia`と両目の色を書く
- 耳飾りは耳たぶが顔の横にあるので顔に書く

### 首

| スロット | 区分 | 記入   | 代表的な値                                                                                                                    |
| -------- | ---- | ------ | ----------------------------------------------------------------------------------------------------------------------------- |
| 襟       | 衣装 | 該当時 | `sailor_collar`, `white_sailor_collar`, `detached_collar`, `frilled_collar`, `high_collar`                                    |
| 首元     | 衣装 | 該当時 | `choker`, `black_choker`, `necktie`, `blue_necktie`, `neckerchief`, `bowtie`, `neck_ribbon`, `scarf`, `necklace`, `neck_bell` |

- `collared_shirt`は襟ではなくシャツのタグなので胸の上衣に書く

### 肩

| スロット | 区分 | 記入   | 代表的な値                                          |
| -------- | ---- | ------ | --------------------------------------------------- |
| 肩の小物 | 衣装 | 該当時 | `epaulettes`, `shoulder_armor`, `shoulder_pads`     |
| 肩の露出 | 衣装 | 該当時 | `bare_shoulders`, `off_shoulder`, `shoulder_cutout` |

- 肩に羽織った上着(`coat_on_shoulders`)は衣服の本体なので胸の上衣に書く

### 胸

体の前側の、肩より下で腹より上の部分です。

| スロット   | 区分 | 記入   | 代表的な値                                                                                                                                                                      |
| ---------- | ---- | ------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 胸の大きさ | 固有 | 該当時 | `flat_chest`, `small_breasts`, `medium_breasts`, `large_breasts`, `huge_breasts`                                                                                                |
| 上衣       | 衣装 | 必須   | `white_shirt`, `collared_shirt`, `sweater`, `cardigan`, `vest`, `jacket`, `open_jacket`, `hoodie`, `coat`, `coat_on_shoulders`, `dress`, `kimono`, `leotard`, `bikini`, `apron` |
| 上衣の柄   | 衣装 | 該当時 | `plaid`, `striped_clothes`, `floral_print`, `polka_dot`, `frills`, `fur_trim`, `lace_trim`                                                                                      |
| 胸の小物   | 衣装 | 該当時 | `brooch`, `id_card`, `lanyard`, `chest_harness`                                                                                                                                 |
| 胸の露出   | 衣装 | 該当時 | `collarbone`, `cleavage`, `sideboob`, `underboob`                                                                                                                               |

- 上衣は内側から外側へ書く。エプロンやケープは一番外側になる
- 柄が衣服のタグに含まれている場合(`plaid_skirt`, `striped_bikini`のような形)はその衣服のスロットに書き、
  上衣の柄には衣服から独立した柄のタグだけを書く

### 背中

| スロット   | 区分 | 記入   | 代表的な値                                                                                          |
| ---------- | ---- | ------ | --------------------------------------------------------------------------------------------------- |
| 翼         | 固有 | 該当時 | `wings`, `feathered_wings`, `black_wings`, `white_wings`, `demon_wings`, `angel_wings`, `low_wings` |
| 背中の小物 | 衣装 | 該当時 | `back_bow`, `hood_down`                                                                             |
| 背中の露出 | 衣装 | 該当時 | `bare_back`                                                                                         |

- 下ろしたフード(`hood_down`)は頭ではなく背中に書く
- ケープやマントは背中も覆うが、衣服の本体なので胸の上衣に書く
- 背負った鞄は持ち物に書く

### 腕

| スロット   | 区分 | 記入   | 代表的な値                                                                                                                      |
| ---------- | ---- | ------ | ------------------------------------------------------------------------------------------------------------------------------- |
| 袖         | 衣装 | 該当時 | `long_sleeves`, `short_sleeves`, `sleeveless`, `puffy_short_sleeves`, `wide_sleeves`, `detached_sleeves`, `sleeves_past_wrists` |
| 腕の装身具 | 衣装 | 該当時 | `armband`, `arm_warmers`, `wrist_cuffs`, `bracelet`, `wristwatch`, `wrist_scrunchie`                                            |
| 手袋       | 衣装 | 該当時 | `gloves`, `black_gloves`, `white_gloves`, `elbow_gloves`, `fingerless_gloves`, `half_gloves`, `single_glove`                    |
| 腕の露出   | 衣装 | 該当時 | `bare_arms`, `armpits`                                                                                                          |

- 袖は上衣の一部だが、腕の位置にあるので腕に書く
- 腕の装身具は上腕から手首の順で、手袋より先に書く
- 腕は付け根の肩、胸、背中を読み終えた後、腹より先に書く

### 腹

| スロット | 区分 | 記入   | 代表的な値                                     |
| -------- | ---- | ------ | ---------------------------------------------- |
| 腹の露出 | 衣装 | 該当時 | `navel`, `midriff`, `stomach`, `covered_navel` |

- 腹を覆う衣服の本体は胸の上衣や腰の下衣に書くので、腹には露出だけを書く

### 腰

| スロット | 区分 | 記入                         | 代表的な値                                                                                                       |
| -------- | ---- | ---------------------------- | ---------------------------------------------------------------------------------------------------------------- |
| 尾       | 固有 | 該当時                       | `tail`, `demon_tail`, `fox_tail`, `cat_tail`, `multiple_tails`, `mechanical_tail`                                |
| 下衣     | 衣装 | 必須(一続きの衣服の時は不要) | `pleated_skirt`, `black_skirt`, `miniskirt`, `long_skirt`, `shorts`, `pants`, `hakama`, `side-tie_bikini_bottom` |
| 腰の小物 | 衣装 | 該当時                       | `belt`, `obi`, `sash`, `waist_bow`, `belt_pouch`, `holster`, `waist_apron`                                       |
| 腰の露出 | 衣装 | 該当時                       | `bare_hips`, `hip_vent`                                                                                          |

- 尾は腰の後ろから生えているので腰に書く
- 着物の帯(`obi`)は腰の小物に書く

### 脚

| スロット     | 区分 | 記入   | 代表的な値                                                                                                                                                  |
| ------------ | ---- | ------ | ----------------------------------------------------------------------------------------------------------------------------------------------------------- |
| レッグウェア | 衣装 | 該当時 | `black_pantyhose`, `white_pantyhose`, `black_thighhighs`, `white_thighhighs`, `kneehighs`, `socks`, `loose_socks`, `single_thighhigh`, `mismatched_legwear` |
| 脚の小物     | 衣装 | 該当時 | `thigh_strap`, `garter_straps`, `leg_ribbon`, `thigh_holster`, `knee_pads`, `anklet`                                                                        |
| 脚の露出     | 衣装 | 該当時 | `thighs`, `zettai_ryouiki`, `bare_legs`                                                                                                                     |

- 左右非対称のレッグウェア(`single_thighhigh`, `mismatched_legwear`)はキャラクターの特定に強く効くので見落とさない

### 足

| スロット | 区分 | 記入               | 代表的な値                                                                                      |
| -------- | ---- | ------------------ | ----------------------------------------------------------------------------------------------- |
| 靴       | 衣装 | 必須(写っている時) | `loafers`, `sneakers`, `boots`, `knee_boots`, `high_heels`, `sandals`, `mary_janes`, `barefoot` |

- 素足の時は`barefoot`を書く

---

## 特殊な見た目

汎用テンプレートの後に「特殊」として別に書きます。
各行の先頭に汎用テンプレートの部位の名前を付けて、
部位の上下の順に並べます。
部位を添えておけば、
生成プロンプトに組み立てる時に汎用の部位の位置へ差し込むこともできます。

以下の表は種類の一覧で、
汎用テンプレートと同じく固有を先に、衣装を後に並べています。

| 種類                     | 部位     | 区分 | 値の例                                                                                 | 該当するキャラクターの例                                           |
| ------------------------ | -------- | ---- | -------------------------------------------------------------------------------------- | ------------------------------------------------------------------ |
| 人外の肌                 | 全体     | 固有 | `colored_skin`, `white_skin`, `red_skin`, `colored_extremities`                        | ベアトリーチェ、マルクト、アインなど生徒ではないキャラクター       |
| 特殊な瞳                 | 顔       | 固有 | `slit_pupils`, `ringed_eyes`, `horizontal_pupils`, `white_pupils`, `mismatched_pupils` | アザミ、ケイ、カヤ、リオ、ショウコ、シロコ                         |
| 牙                       | 顔       | 固有 | `fang`, `skin_fang`, `sharp_teeth`                                                     | ホシノ、イズナ、コユキ、キララ、カンナ                             |
| ほくろ                   | 部位ごと | 固有 | `mole_under_eye`, `mole_under_mouth`, `mole_on_breast`, `mole_on_thigh`                | アオイ、ハスミ、ヒマリ、ネル、カホ、サツキ                         |
| そばかす、模様、日焼け跡 | 部位ごと | 固有 | `freckles`, `whisker_markings`, `facial_mark`, `forehead_jewel`, `tanlines`            | アユム(`forehead_jewel`)                                           |
| 傷と包帯と絆創膏         | 部位ごと | 固有 | `scar`, `bandages`, `bandaged_arm`, `bandaged_leg`, `bandaid_on_face`                  | シュロ(`bandages`)、レイ(`bandaid_on_face`)                        |
| 刺青                     | 部位ごと | 固有 | `tattoo`, `arm_tattoo`, `thigh_tattoo`                                                 | 該当者なし                                                         |
| その他の人外の部位       | 部位ごと | 固有 | `head_wings`, `snake_hair`, `fins`, `head_fins`, `extra_eyes`                          | コハル、スズミ(`head_wings`)、アザミ(`snake_hair`)、コトネ(`fins`) |
| 機械の部位               | 部位ごと | 固有 | `mechanical_arms`, `mechanical_hands`, `robot_joints`                                  | アイン、ビナーなど生徒ではないキャラクター                         |
| 化粧とネイル             | 顔, 腕   | 衣装 | `makeup`, `lipstick`, `red_lips`, `nail_polish`, `black_nails`                         | ユカリ(`makeup`)、キララ、スミカ                                   |
| 固有の小道具             | 部位ごと | 衣装 | `fake_mustache`, `leaf_on_head`                                                        | チェリノ(`fake_mustache`)、ミユ(`leaf_on_head`)                    |

- 機械の光輪(`mechanical_halo`)や機械の尾(`mechanical_tail`)は、
  光輪や尾のスロットの値として汎用に書く
- 包帯は怪我として描かれていれば固有、衣装の一部なら衣装として扱う
- 該当するキャラクターの例は根拠にした集計で典型的な特徴として出たもの

---

## 記入用の空テンプレート

値の無いスロットは消して使います。
部位の中のスロットが全て空なら部位の行も消します。

```markdown
- 全体
  - 種族:
  - 体格:
  - 肌の色:
  - 衣装の系統:
- 頭
  - 光輪:
  - 髪色:
  - 髪の配色:
  - 髪の長さ:
  - 髪質:
  - 髪型:
  - アホ毛:
  - 前髪:
  - 横髪:
  - 耳:
  - 角:
  - かぶり物:
  - 髪飾り:
  - 頭の装着物:
- 顔
  - 目と眉の形:
  - 瞳の色:
  - 顔の装着物:
  - 耳飾り:
- 首
  - 襟:
  - 首元:
- 肩
  - 肩の小物:
  - 肩の露出:
- 胸
  - 胸の大きさ:
  - 上衣:
  - 上衣の柄:
  - 胸の小物:
  - 胸の露出:
- 背中
  - 翼:
  - 背中の小物:
  - 背中の露出:
- 腕
  - 袖:
  - 腕の装身具:
  - 手袋:
  - 腕の露出:
- 腹
  - 腹の露出:
- 腰
  - 尾:
  - 下衣:
  - 腰の小物:
  - 腰の露出:
- 脚
  - レッグウェア:
  - 脚の小物:
  - 脚の露出:
- 足
  - 靴:
- 特殊
  - <部位>:
- 持ち物:
```

各スロットの値は、
既存の記述と同じくバッククォートで囲んだカンマ区切りのタグ列で書きます。
上から順に全てのタグを繋げると、
そのまま生成プロンプトの外見部分になります。

---

## 記入例

`data/appearance_sheets/`に書き出した記入結果から、見た目の部分を抜き出した例です。
元のLoRAのプロンプトはトリガーで表される髪色などを省いていることがあるので、
立ち絵から書き起こした場合より空のスロットが多くなっています。
タグは元のデータにあるものだけを使い、足したり変えたりはしていません。

### 天童アリス (normal)

```markdown
- 頭
  - 髪色: `black_hair`
  - 髪の長さ: `long_hair, very_long_hair`
  - 髪型: `one_side_up`
  - 前髪: `hair_between_eyes, long_hair_between_eyes`
  - 髪飾り: `black_hairband`
- 顔
  - 瞳の色: `blue_eyes`
- 首
  - 首元: `blue_necktie, necktie`
- 胸
  - 上衣: `white_shirt, collared_shirt, white_jacket, open_jacket`
- 腕
  - 袖: `long_sleeves`
- 腰
  - 下衣: `black_skirt, pleated_skirt`
```

### 天童アリス (maid)

```markdown
- 頭
  - 髪色: `black_hair`
  - 髪の長さ: `long_hair, very_long_hair`
  - 髪型: `one_side_up`
  - 前髪: `hair_between_eyes, long_hair_between_eyes`
  - かぶり物: `maid_headdress`
- 顔
  - 瞳の色: `blue_eyes`
- 胸
  - 上衣: `black_dress, white_apron, maid_apron, frilled_apron`
- 腕
  - 袖: `puffy_short_sleeves`
- 脚
  - レッグウェア: `white_pantyhose`
```

normalと比べると、
固有のスロット(髪色から前髪までと瞳の色)は同じで、
衣装のスロットだけが変わっています。

### 丹花イブキ (normal)

```markdown
- 頭
  - 光輪: `yellow_halo`
  - 髪色: `blonde_hair`
  - 髪の長さ: `long_hair`
  - 角: `horns, demon_horns`
  - 髪飾り: `hair_ribbon, black_ribbon`
- 顔
  - 瞳の色: `yellow_eyes`
- 胸
  - 上衣: `white_shirt, collared_shirt, black_dress, pinafore_dress, black_coat`
- 背中
  - 翼: `demon_wings, black_wings`
- 腕
  - 袖: `long_sleeves, sleeves_past_fingers, sleeves_past_wrists`
- 腰
  - 尾: `tail, demon_tail`
```

角は頭、翼は背中、尾は腰と、
種族の部位が体の上下の位置に分かれて並びます。

`black_ribbon`は元のデータからは付いている位置が分からないので、
`hair_ribbon`の色と見て髪飾りに置いています。

上衣は元のデータでは`black_dress, white_shirt, black_coat, collared_shirt, pinafore_dress`の順でした。
重ね着の内側から外側へ並べ直し、
`collared_shirt`と`pinafore_dress`を修飾する衣服の直後に置いています。

### 桑上カホ (normal)

```markdown
- 頭
  - 光輪: `halo`
  - 前髪: `hair_over_one_eye`
- 顔
  - 目と眉の形: `thick_eyebrows`
- 肩
  - 肩の露出: `bare_shoulders`
- 胸
  - 胸の大きさ: `large_breasts`
  - 上衣: `white_kimono, sideless_kimono`
  - 胸の露出: `sideboob`
- 腕
  - 袖: `detached_sleeves, wide_sleeves`
- 特殊
  - 顔: `mole_under_mouth`
```

### 連河チェリノ (normal)

```markdown
- 頭
  - 光輪: `halo`
  - 髪型: `two_side_up`
  - かぶり物: `shako_cap, white_hat`
  - 髪飾り: `hair_ribbon`
- 腕
  - 袖: `long_sleeves`
  - 手袋: `white_gloves`
- 特殊
  - 顔: `fake_mustache`
- 持ち物: `randoseru`
```

---

## `00-attributes.md`の属性との対応

`00-attributes.md`の各属性の値が、
このテンプレートのどの部位のどのスロットに入るかの対応です。
例外の欄の値は、属性の主な行き先とは別のスロットに入ります。
例外には`src/BluePromptRfc/Resolution.fs`の対応表(`residualGroups`)でその属性に置いている値も含めています。
生成で使う対応表は`src/BluePromptRfc/Placement.fs`にあり、この表はその内容を人が読む形にしたものです。

| カテゴリ          | 属性              | 部位   | スロット         | 例外                                                                                                                                                                                                                                                                                                                      |
| ----------------- | ----------------- | ------ | ---------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 髪                | 髪色              | 頭     | 髪色             |                                                                                                                                                                                                                                                                                                                           |
| 髪                | 髪柄              | 頭     | 髪の配色         | `sidelocks`は頭の横髪、`hair_intakes`は頭の前髪                                                                                                                                                                                                                                                                           |
| 髪                | 髪長              | 頭     | 髪の長さ         |                                                                                                                                                                                                                                                                                                                           |
| 髪                | 束ね              | 頭     | 髪型             |                                                                                                                                                                                                                                                                                                                           |
| 髪                | 編み              | 頭     | 髪型             |                                                                                                                                                                                                                                                                                                                           |
| 髪                | 前髪              | 頭     | 前髪             |                                                                                                                                                                                                                                                                                                                           |
| 髪                | 目にかかる髪      | 頭     | 前髪             |                                                                                                                                                                                                                                                                                                                           |
| 髪                | アホ毛            | 頭     | アホ毛           |                                                                                                                                                                                                                                                                                                                           |
| 髪                | 髪艶 / 質感       | 頭     | 髪質             | `bob_cut`は頭の髪型                                                                                                                                                                                                                                                                                                       |
| 髪                | 髪飾り            | 頭     | 髪飾り           | `headphones`は頭の装着物、`headphones_around_neck`は首の首元、`star_hat_ornament`は頭のかぶり物、`leaf_on_head`, `leaf`は特殊の固有の小道具                                                                                                                                                                               |
| 髪                | 帽子・頭飾り      | 頭     | かぶり物         | `hood_down`, `hat_on_back`は背中の小物、`headgear`は頭の装着物                                                                                                                                                                                                                                                            |
| 目                | 瞳色              | 顔     | 瞳の色           | `pink_pupils`は特殊の特殊な瞳                                                                                                                                                                                                                                                                                             |
| 目                | 目の形 / 状態     | 特殊   | 特殊な瞳         | `one_eye_closed`, `closed_eyes`は表情なので対象外                                                                                                                                                                                                                                                                         |
| 顔                | 顔の刻印          | 特殊   | ほくろなど       | 語で分ける。`mole`を含むものはほくろ、`scar`か`bandage`や`bandaid`で始まる語を含むものは傷と包帯と絆創膏、`tattoo`を含むものは刺青、それ以外はそばかす、模様、日焼け跡                                                                                                                                                    |
| 顔                | 眉 / まぶた       | 顔     | 目と眉の形       | `eyebrows_hidden_by_hair`は頭の前髪                                                                                                                                                                                                                                                                                       |
| 顔                | 化粧              | 特殊   | 化粧とネイル     | `fake_mustache`は特殊の固有の小道具                                                                                                                                                                                                                                                                                       |
| 顔                | 目元装具          | 顔     | 顔の装着物       | `goggles_on_head`, `eyewear_on_head`, `headset`は頭の装着物                                                                                                                                                                                                                                                               |
| 顔                | 表情              | 対象外 |                  |                                                                                                                                                                                                                                                                                                                           |
| 顔                | 視線              | 対象外 |                  |                                                                                                                                                                                                                                                                                                                           |
| 顔                | 頬                | 対象外 |                  | `blush_stickers`は特殊のそばかす、模様、日焼け跡                                                                                                                                                                                                                                                                          |
| 体                | 体型              | 全体   | 体格             |                                                                                                                                                                                                                                                                                                                           |
| 体                | 胸のサイズ        | 胸     | 胸の大きさ       | `oppai_loli`は全体の体格                                                                                                                                                                                                                                                                                                  |
| 体                | 谷間              | 胸     | 胸の露出         |                                                                                                                                                                                                                                                                                                                           |
| 体                | 露出              | 胸     | 胸の露出         | `bare_shoulders`は肩の露出、`bare_back`は背中の露出、`navel`, `abs`, `midriff`, `stomach`は腹の露出、`bare_hips`, `ass`は腰の露出、`bare_arms`, `armpits`は腕の露出、`bare_legs`, `thighs`は脚の露出                                                                                                                      |
| 体                | 肌色              | 全体   | 肌の色           |                                                                                                                                                                                                                                                                                                                           |
| 体                | 有色肌            | 特殊   | 人外の肌         |                                                                                                                                                                                                                                                                                                                           |
| 体                | 肌の付加          | 特殊   | ほくろなど       | 顔の刻印と同じく語で分ける。`sweat`は対象外                                                                                                                                                                                                                                                                               |
| 種族部位          | 耳                | 頭     | 耳               | 付け耳のある衣装では頭の装着物(「生成」の節を参照)、`head_fins`は特殊のその他の人外の部位、`animal_ear_headwear`, `animal_hood`は頭のかぶり物、`ear_tag`, `ear_covers`は頭の装着物                                                                                                                                        |
| 種族部位          | 偽りの耳 (衣装)   | 頭     | 頭の装着物       |                                                                                                                                                                                                                                                                                                                           |
| 種族部位          | 角                | 頭     | 角               |                                                                                                                                                                                                                                                                                                                           |
| 種族部位          | 翼                | 背中   | 翼               | `head_wings`, `single_head_wing`, `winged_arms`は特殊のその他の人外の部位                                                                                                                                                                                                                                                 |
| 種族部位          | 尾                | 腰     | 尾               | `tail_ornament`, `tail_ribbon`, `tail_bell`は腰の小物、`tail_wagging`は動作なので対象外                                                                                                                                                                                                                                   |
| 種族部位          | 光輪              | 頭     | 光輪             |                                                                                                                                                                                                                                                                                                                           |
| 種族部位          | 種族 (メタ)       | 全体   | 種族             | `nun`, `miko`, `ninja`, `policewoman`, `playboy_bunny`のような役柄は全体の衣装の系統                                                                                                                                                                                                                                      |
| 種族部位          | 牙 / 爪           | 特殊   | 牙               |                                                                                                                                                                                                                                                                                                                           |
| 上衣              | 上衣              | 胸     | 上衣             | `serafuku`, `school_uniform`, `gym_uniform`, `military_uniform`, `cycling_uniform`, `chinese_clothes`, `tour_guide`, `valentine`, `revealing_clothes`は全体の衣装の系統、`obi`, `jacket_around_waist`は腰の小物、`center_opening`, `cleavage_cutout`は胸の露出、`blue_buruma`のように下衣の衣服の名前を含むものは腰の下衣 |
| 上衣              | 襟                | 首     | 襟               | `white_neckerchief`, `red_neckerchief`, `white_ascot`は首の首元、`sailor_shirt`は胸の上衣、`strapless`, `plunging_neckline`は胸の露出                                                                                                                                                                                     |
| 上衣              | 袖                | 腕     | 袖               | `off_shoulder`, `shoulder_cutout`は肩の露出、`side_cutout`は胸の露出、`armpit_cutout`は腕の露出                                                                                                                                                                                                                           |
| 上衣              | 肩                | 肩     | 肩の小物         | `bare_shoulders`は肩の露出                                                                                                                                                                                                                                                                                                |
| 上衣              | 生地柄            | 胸     | 上衣の柄         | `vertical-striped_coat`, `two-tone_shirt`のように上衣の衣服の名前を含むものは胸の上衣                                                                                                                                                                                                                                     |
| 下衣              | 下衣              | 腰     | 下衣             |                                                                                                                                                                                                                                                                                                                           |
| レッグウェア / 靴 | レッグウェア      | 脚     | レッグウェア     | `garter_straps`, `single_garter_strap`, `single_anklet`は脚の小物、`knee_up`は姿勢なので対象外                                                                                                                                                                                                                            |
| レッグウェア / 靴 | 靴                | 足     | 靴               |                                                                                                                                                                                                                                                                                                                           |
| 小物 (Outfit)     | 首                | 首     | 首元             | `head_scarf`は頭のかぶり物、`name_tag`は胸の小物                                                                                                                                                                                                                                                                          |
| 小物 (Outfit)     | 胸 / 腰           | 胸     | 胸の小物         | 胸に掛けるものを除くベルト類、`waist_bow`, `belt_pouch`, `waist_apron`は腰の小物、`garter_straps`は脚の小物、`arm_ribbon`は腕の装身具                                                                                                                                                                                     |
| 小物 (Outfit)     | 腕 / 手           | 腕     | 腕の装身具、手袋 | 手袋の名前(`gloves`, `gauntlets`など)を含むものは手袋、`black_nails`, `nail_polish`は特殊の化粧とネイル、`bandaged_arm`, `bandaged_leg`は特殊の傷と包帯と絆創膏、`thigh_strap`は脚の小物、`handcuffs`は持ち物                                                                                                             |
| 小物 (Outfit)     | 耳 (イヤリング等) | 顔     | 耳飾り           |                                                                                                                                                                                                                                                                                                                           |
| 小物 (Outfit)     | 持物              | 持ち物 |                  |                                                                                                                                                                                                                                                                                                                           |
| 小物 (Outfit)     | バッグ / 腰       | 持ち物 |                  | `belt_pouch`は腰の小物                                                                                                                                                                                                                                                                                                    |

---

## 生成

`blue-prompt-rfc build`は、
`data/appearance.json`のキャラクターの衣装ごとに、
このテンプレートへ記入した結果を書き出します。

- `data/appearance_sheets/<キャラクター>/<衣装>.md`: 衣装1つ分の記入結果。
  同じ名前の衣装が複数ある時は`new_year_1.md`のように何番目かを添える
- `data/appearance_sheets/<キャラクター>/<衣装>.json`: 同じ内容の機械可読な形式。
  スロットごとに部位と区分を、特殊な見た目ごとに部位と種類と区分を添える
- `data/appearance_sheets/schema.json`: JSONの形を定めるJSON Schema(draft 2020-12)
- `data/appearance_sheets/index.md`: 件数と、値の無い必須のスロットの数と、各ファイルへのリンク

JSON Schemaもこの文書の表から作ります。
部位、スロット、特殊な見た目の種類、区分の名前を列挙し、
スロットと部位と区分の組み合わせや、特殊な見た目の種類が書ける部位まで決めています。
統合チェックの`appearance-sheets-schema`が、
JSON Schemaとしての正しさと、全てのJSONがJSON Schemaに合うことを確かめています。

ディレクトリの中身は全て生成物です。
生成し直す時は、無くなった衣装の古いファイルも消して置き換えます。

### 文書から読むもの

生成はこの文書の次の表を読みます。

- 汎用テンプレートの部位ごとの表: 部位とスロットの順、区分、記入、代表的な値
- 特殊な見た目の表: 種類の順、部位、区分、値の例

表を書き換えると生成の結果も変わります。
スロットの名前と種類の名前は文書の中で重ならないようにし、
同じタグを2つの場所の代表的な値に載せないでください。
文書と`src/BluePromptRfc/Placement.fs`の対応表が食い違っていると、
生成は食い違いを表示して止まります。

### 置き場所の決め方

タグ1つの置き場所は、以下の順に試して最初に当てはまったものにします。

- 文書の代表的な値と値の例に載っているタグ: 載っているスロットか特殊な見た目
- 手で対応付けた表のタグ: 前節の対応表の例外の欄にあるもの
- `00-attributes.md`の属性の既定: 前節の対応表の部位とスロット

特殊な見た目のうち、部位が「部位ごと」や複数の部位の種類は、
`mole_under_eye`の`eye`のようにタグの語から部位を推測します。
推測できなければ、部位ごとの種類は全体に、複数の部位の種類は表の先頭の部位に書きます。

その上で、同じ衣装の他のタグを見て置き場所を直します。

- 付け耳: `fake_animal_ears`や`cat_ear_headphones`がある衣装では、
  `animal_ears`や`rabbit_ears`は付け耳の形を表すので、耳ではなく頭の装着物に置く。
  尖った耳(`pointy_ears`)は耳のまま
- 位置を表すタグ: `eyewear_on_head`や`goggles_on_head`があれば眼鏡やゴーグルを頭の装着物へ、
  `hat_on_back`や`hood_down`があれば帽子やフードを背中の小物へ、
  `headphones_around_neck`があればヘッドホンを首元へ移す
- 色だけのリボンや花: `red_ribbon`や`white_flower`のように色と`ribbon`, `bow`, `flower`だけのタグは、
  同じ衣装の`hair_ribbon`や`neck_ribbon`のように同じ語で終わるタグと同じスロットへ寄せる。
  候補が複数あればテンプレートで上にあるスロットにし、無ければ属性の既定のまま

### 並べ方

スロットの中は元のデータの記述の順を保ちます。
衣服のスロット(上衣、袖、手袋、下衣、レッグウェア、靴)だけは、以下のように並べ直します。

- 上衣は重ね着の内側から外側へ。
  下着、シャツや水着、ワンピースや着物、セーターやベスト、ジャケット、コート、ケープ、エプロンの順
- 同じ衣服のタグをまとめ、色と名前だけのタグ(`white_shirt`)、
  形を修飾するタグ(`collared_shirt`)、名前の後ろに着方を続けたタグ(`shirt_tucked_in`)の順にする
- 腕の装身具は上腕から手首への順

特殊な見た目は部位の上下の順に1行ずつ書き、
行の中は種類の表の順にします。

### 記入結果に添えるもの

各ファイルの冒頭には、見た目の他に以下を書きます。

- トリガーと出所と、元の記事の解析で壊れていたトークンを直した注記
- 元のデータに無い必須のスロット: 記入が必須なのに値の無いスロット。
  光輪の「ブルアカの生徒」は全員が満たし、下衣は上衣に一続きの衣服があれば数えない。
  靴の「写っている時」はデータから判断できないので数えない
- テンプレートの対象外: 表情や姿勢のように書かなかったタグ
- 置き場所を決められなかったタグ: `00-attributes.md`のカテゴリまでしか決まらなかったタグ

見た目の後には、
全てのタグを上から順に繋げたプロンプトの外見部分を書きます。
