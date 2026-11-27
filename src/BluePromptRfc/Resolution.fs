/// 出所のタグ1つを、`00-attributes.md`の分類へ解決する。
///
/// 全てのタグを次の順に試して、最初に当てはまったものに決める。
///
/// - トリガータグ: 外見から除き、衣装のトリガーとして記録する
/// - 見た目ではないメタタグ: 除く。人数、品質、公式の衣装違いの印など
/// - 記事の解析で壊れたトークン: 正しいタグへ直し、壊れ方を注記に残す
/// - `00-attributes.md`の値: セグメントとカテゴリと属性まで決まる
/// - 手で対応付けた表: セグメントとカテゴリと属性まで決まる
/// - WD14のカテゴリ: セグメントとカテゴリまで決まる
/// - それ以外: 推測したセグメントのカテゴリへ置く
module BluePromptRfc.Resolution

open System
open BluePromptRfc.Attributes

/// タグ1つを解決した結果。
type Resolution =
    /// 衣装のトリガーとして記録するタグ。
    | Trigger of tag: string
    /// 外見から除くタグ。壊れたトークンを捨てた時は、その壊れ方を注記に持つ。
    | Meta of note: string option
    /// 外見として残すタグと、その置き場所。壊れたトークンを直した時は、その壊れ方を注記に持つ。
    | Look of tag: string * target: Target * note: string option

/// タグの解決に使う辞書。
type Resolver =
    {
        Schema: Schema
        /// WD14のタグから、`Wd14Category`のカテゴリへの対応。
        Wd14Category: Map<string, string>
    }

/// WD14のカテゴリから、セグメントとカテゴリへの対応。
/// カテゴリの名前は`00-attributes.md`の3階層目の見出しと一致させる。
/// ここに無い背景や構図やポーズや人数のカテゴリは、見た目ではないものとして扱う。
let private wd14Placement: Map<string, Target> =
    Map
        [ "hair_style", category Identity "髪"
          "hair_color", category Identity "髪"
          "hair_detail", category Identity "髪"
          "eye_color", category Identity "目"
          "eye_face_detail", category Identity "目"
          "skin", category Identity "体"
          "body", category Identity "体"
          "accessory_head", category Identity "髪"
          "face_accessory", category Identity "顔"
          "clothing_top", category Outfit "上衣"
          "clothing_bottom", category Outfit "下衣"
          "jewelry", category Outfit "小物 (Outfit)"
          "creature", category Identity "種族部位"
          "clothing_detail", category Outfit "上衣" ]

/// 見た目の一部ではないタグ。人数、品質、印、場所、ポーズ。
let private meta: Set<string> =
    set
        [ "1girl"
          "2girls"
          "solo"
          "highres"
          "absurdres"
          "irl"
          "low_quality"
          "worst_quality"
          "negative_prompt:_nsfw"
          "official_alternate_costume"
          "official_alternate_hairstyle"
          // 衣装違いであることの印で、見た目ではない。
          "alternate_costume"
          // 否定で、見た目ではない。
          "no_eyewear"
          // 場所で、見た目ではない。
          "onsen"
          // ポーズで、見た目ではない。
          "between_legs"
          // 1回しか現れず意味も決められないので除く。
          "on_side"
          // WD14ではその他やポーズや背景へ入る、見た目ではないタグ。
          "outdoors"
          "water"
          "white_background"
          "simple_background"
          "feet_out_of_frame"
          "sitting"
          "standing" ]

/// 出所の記事の解析で壊れたトークンの扱い。
type Dirt =
    /// 元のタグを復元できないので捨てる。
    | Dropped of reason: string
    /// cleanへ直す。shownは注記で直した先として見せる文字列。
    | Recovered of clean: string * shown: string * reason: string

/// 直した先をそのまま注記に見せる、普通の直し方。
let private recovered (clean: string) (reason: string) : Dirt = Recovered(clean, clean, reason)

/// 壊れ方を説明する注記。
let dirtNote (dirty: string) (dirt: Dirt) : string =
    match dirt with
    | Dropped reason -> $"%s{dirty} (%s{reason})"
    | Recovered(_, shown, reason) -> $"%s{dirty} -> %s{shown} (%s{reason})"

/// 壊れたトークンと、その扱い。
let dirt: Map<string, Dirt> =
    Map
        [ "+_+", Dropped "closed-eye emoticon substitute"
          "j", Dropped "1-char fragment, dropped"
          "hao", Dropped "fragment, dropped"
          "hab", recovered "habit" "truncated"
          "s_large_breasts", recovered "large_breasts" "leading char dropped"
          "l_feathered_wings", recovered "feathered_wings" "leading char dropped"
          "coat_on_shouldersd", recovered "coat_on_shoulders" "stray d"
          "absurdresrown_pantyhose",
          Recovered("brown_pantyhose", "absurdres + brown_pantyhose", "run-on")
          "bare_ar", recovered "bare_arms" "truncated"
          "side-tie_bikini_bottomni", recovered "side-tie_bikini_bottom" "stray ni" ]

/// `00-attributes.md`の値リストには無い実在の見た目のタグを、手で対応付けた表。
/// 置き場所は`00-attributes.md`のセグメントとカテゴリと属性の名前に正確に合わせる。
let residualGroups: (Target * string list) list =
    [ attribute Identity "種族部位" "翼",
      [ "low_wings"; "single_head_wing"; "feathered_wings"; "head_wings" ]
      attribute Identity "種族部位" "角", [ "brown_horns" ]
      attribute Identity "種族部位" "尾", [ "two_tails" ]
      attribute Identity "種族部位" "光輪", [ "purple_halo"; "winged_halo"; "mechanical_halo" ]
      attribute Identity "種族部位" "種族 (メタ)",
      [ "nun"
        "miko"
        "ninja"
        "policewoman"
        "raccoon_girl"
        "tiger_girl"
        "weasel_girl"
        "mouse_girl"
        "dog_girl"
        "rabbit_girl"
        "playboy_bunny" ]
      attribute Identity "種族部位" "耳",
      [ "tiger_ears"; "animal_ear_headwear"; "animal_hood"; "ear_tag" ]
      attribute Identity "種族部位" "牙 / 爪", [ "skin_fang" ]
      attribute Identity "体" "胸のサイズ", [ "oppai_loli" ]
      attribute Identity "体" "露出",
      [ "breast_curtain"
        "sideboob"
        "midriff"
        "covered_navel"
        "stomach"
        "ass"
        "thighs" ]
      attribute Identity "体" "谷間", [ "see-through_cleavage" ]
      attribute Identity "体" "肌の付加", [ "mole_on_breast"; "bandaged_neck"; "sweat" ]
      attribute Identity "顔" "目元装具",
      [ "black-framed_eyewear"
        "red-framed_eyewear"
        "blue-framed_eyewear"
        "ski_goggles"
        "eyewear_on_head"
        "fox_mask" ]
      attribute Identity "顔" "顔の刻印", [ "forehead_jewel" ]
      attribute Identity "顔" "頬", [ "blush_stickers" ]
      attribute Identity "顔" "化粧", [ "fake_mustache" ]
      attribute Identity "顔" "表情", [ "parted_lips" ]
      attribute Identity "目" "瞳色", [ "pink_pupils" ]
      attribute Identity "髪" "髪飾り",
      [ "kanzashi"
        "striped_hairband"
        "black_scrunchie"
        "hairclip"
        "hair_scrunchie"
        "white_flower"
        "blue_flower"
        "pink_flower"
        "purple_flower"
        "purple_hairband"
        "white_hairband"
        "leaf"
        "headphones"
        "headphones_around_neck"
        "star_hat_ornament"
        "blue_hairband" ]
      attribute Identity "髪" "帽子・頭飾り",
      [ "maid_headdress"
        "black_hat"
        "white_hat"
        "cabbie_hat"
        "shako_cap"
        "police_hat"
        "hard_hat"
        "bucket_hat"
        "hat_on_back"
        "beanie"
        "beret"
        "helmet"
        "headgear" ]
      attribute Identity "髪" "目にかかる髪", [ "long_hair_between_eyes" ]
      attribute Identity "髪" "髪柄", [ "hair_intakes"; "sidelocks" ]
      attribute Identity "髪" "編み", [ "braid" ]
      attribute Identity "髪" "束ね", [ "two_side_up" ]
      attribute Outfit "上衣" "上衣",
      [ "frilled_bikini"
        "white_one-piece_swimsuit"
        "black_one-piece_swimsuit"
        "blue_one-piece_swimsuit"
        "frilled_one-piece_swimsuit"
        "casual_one-piece_swimsuit"
        "off-shoulder_one-piece_swimsuit"
        "competition_swimsuit"
        "multicolored_swimsuit"
        "white_sports_bra"
        "rash_guard"
        "zipper_biki"
        "off-shoulder_bikini"
        "red_bikini"
        "blue_bikini"
        "yellow_bikini"
        "print_bikini"
        "striped_bikini"
        "string_bikini"
        "old_school_swimsuit"
        "red_bra"
        "frilled_apron"
        "blue_apron"
        "coat_on_shoulders"
        "shirt_tucked_in"
        "double-breasted"
        "sideless_outfit"
        "fur-trimmed_kimono"
        "fur-trimmed_coat"
        "frilled_kimono"
        "sideless_kimono"
        "grey_serafuku"
        "lab_coat"
        "sukajan"
        "bath_yukata"
        "yukata"
        "habit"
        "dress"
        "shirt"
        "jacket"
        "coat"
        "blazer"
        "gym_shirt"
        "crop_top"
        "black_vest"
        "blue_vest"
        "pink_jacket"
        "grey_jacket"
        "blue_hoodie"
        "red_sweater"
        "white_cardigan"
        "grey_cardigan"
        "purple_cardigan"
        "white_leotard"
        "blue_leotard"
        "strapless_leotard"
        "highleg_leotard"
        "latex_leotard"
        "backless_dress"
        "hooded_coat"
        "white_kimono"
        "pink_kimono"
        "purple_kimono"
        "obi"
        "school_uniform"
        "military_uniform"
        "chinese_clothes"
        "cycling_uniform"
        "tour_guide"
        "button_gap"
        "center_opening"
        "cleavage_cutout"
        "revealing_clothes"
        "valentine"
        "pink_pajamas"
        "blue_serafuku"
        "brown_cardigan"
        "yellow_cardigan" ]
      attribute Outfit "下衣" "下衣",
      [ "multi-strapped_bikini_bottom"
        "side-tie_bikini_bottom"
        "bikini_bottom_only"
        "yoga_pants"
        "high-waist_pants"
        "red_hakama"
        "denim_shorts"
        "miniskirt"
        "skirt"
        "pants"
        "shorts" ]
      attribute Outfit "上衣" "生地柄",
      [ "striped_clothes"
        "vertical-striped_clothes"
        "vertical-striped_coat"
        "vertical-striped_dress"
        "two-tone_shirt"
        "frills"
        "fur_trim"
        "star_(symbol)"
        "polka_dot_pajamas"
        "paw_print"
        "dragon_print" ]
      attribute Outfit "上衣" "袖", [ "puffy_short_sleeves"; "white_sleeves" ]
      attribute Outfit "上衣" "襟", [ "detached_collar"; "criss-cross_halter"; "blue_sailor_collar" ]
      attribute Outfit "レッグウェア / 靴" "レッグウェア",
      [ "pantyhose"; "brown_pantyhose"; "red_pantyhose"; "knee_up" ]
      attribute Outfit "レッグウェア / 靴" "靴", [ "boots" ]
      attribute Outfit "小物 (Outfit)" "首",
      [ "necktie"
        "necklace"
        "choker"
        "green_choker"
        "black_neckerchief"
        "blue_neckerchief"
        "pink_neckerchief"
        "yellow_neckerchief"
        "bead_necklace"
        "black_bowtie"
        "red_bowtie"
        "pink_bowtie"
        "necktie_between_breasts"
        "white_scarf"
        "black_scarf"
        "purple_scarf"
        "green_neckerchief"
        "pendant" ]
      attribute Outfit "小物 (Outfit)" "胸 / 腰",
      [ "rope_belt"
        "lanyard"
        "id_card"
        "white_bow"
        "red_bow"
        "black_bow"
        "green_bow"
        "ribbon"
        "pink_ribbon"
        "red_ribbon"
        "white_ribbon"
        "tassel"
        "black_ribbon"
        "blue_ribbon" ]
      attribute Outfit "小物 (Outfit)" "腕 / 手",
      [ "gloves"
        "red_gloves"
        "purple_gloves"
        "green_gloves"
        "black_nails"
        "nail_polish"
        "armband"
        "red_armband"
        "wrist_scrunchie"
        "bridal_gauntlets"
        "handcuffs"
        "thigh_strap" ]
      attribute Outfit "小物 (Outfit)" "耳 (イヤリング等)",
      [ "dangle_earrings"; "cross_earrings"; "earclip" ]
      attribute Outfit "小物 (Outfit)" "持物",
      [ "randoseru"
        "holding_megaphone"
        "holding_food"
        "holding_book"
        "holding_pom_poms"
        "holding_stylus"
        "holding_hose"
        "doughnut"
        "popsicle"
        "potato_chips"
        "bag_of_chips" ] ]

/// 手で対応付けたタグから置き場所への辞書。
let residual: Map<string, Target> =
    residualGroups
    |> List.collect (fun (target, tags) -> tags |> List.map (fun tag -> tag, target))
    |> Map.ofList

/// 分類していないタグを、人物に固有の見た目らしく見せるキーワード。
let private identityKeywords: string list =
    [ "hair"
      "eye"
      "ear"
      "halo"
      "horn"
      "wing"
      "tail"
      "skin"
      "breast"
      "chest"
      "cleavage"
      "body"
      "mole"
      "scar"
      "fang"
      "mark"
      "glasses"
      "goggle"
      "mask"
      "eyewear"
      "blush"
      "hairclip"
      "headband" ]

/// 分類していない見た目のタグの置き場所を、名前から推測する。カテゴリまでしか決めない。
let guessTarget (tag: string) : Target =
    let contains (keyword: string) : bool =
        tag.Contains(keyword, StringComparison.Ordinal)

    if List.exists contains identityKeywords then
        if contains "hair" then
            category Identity "髪"
        else
            category Identity "体"
    else
        category Outfit "上衣"

/// 見た目のタグとしての置き場所を辞書から引く。
/// WD14が見た目ではないカテゴリへ入れているタグはNone。
/// どの辞書にも無いタグは名前から推測する。
let private tryPlace (resolver: Resolver) (tag: string) : Target option =
    Map.tryFind tag resolver.Schema.Values
    |> Option.orElse (Map.tryFind tag residual)
    |> Option.orElseWith (fun () ->
        match Map.tryFind tag resolver.Wd14Category with
        | Some wd14Category -> Map.tryFind wd14Category wd14Placement
        | None -> Some(guessTarget tag))

/// タグ1つを解決する。
let resolve (resolver: Resolver) (tag: string) : Resolution =
    if tag.Contains("_(blue_archive)", StringComparison.Ordinal) then
        Trigger tag
    elif meta.Contains(tag.ToLowerInvariant()) then
        Meta None
    else
        match Map.tryFind tag dirt with
        | Some(Dropped _ as dropped) -> Meta(Some(dirtNote tag dropped))
        | Some(Recovered(clean, _, _) as recovered) ->
            // 直したタグは見た目のタグと分かっているので、辞書に無くても推測して残す。
            let target =
                tryPlace resolver clean |> Option.defaultWith (fun () -> guessTarget clean)

            Look(clean, target, Some(dirtNote tag recovered))
        | None ->
            match tryPlace resolver tag with
            | Some target -> Look(tag, target, None)
            | None -> Meta None
