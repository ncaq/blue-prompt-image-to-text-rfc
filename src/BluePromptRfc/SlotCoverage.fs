/// 体の特徴のスロットごとに、その特徴を持つキャラクターの人数を数える。
///
/// `03-appearance-template.md`で、汎用のテンプレートへ入れるスロットと、
/// 特殊として分けて書くスロットの境目を決める根拠にする。
/// キャラクターの投稿の多くに付いているタグを、そのキャラクターの典型的な特徴と見なす。
///
/// 衣服と装身具は数えない。
/// 衣装違いの投稿で頻度が薄まる上に、足元が画面から切れるなど構図の影響も受けるため、
/// 頻度では判断できない。
module BluePromptRfc.SlotCoverage

open System
open System.Text.RegularExpressions

/// スロットに当てはまるタグと、それを典型的な特徴として持つキャラクターの人数。
type TagCount = { Tag: string; Characters: int }

/// スロット1つ分の集計。
type Coverage =
    {
        Slot: string
        /// スロットに当てはまる典型的な特徴を1つでも持つキャラクターの人数。
        Characters: int
        /// 対象のキャラクターに占める割合。
        Share: float
        /// 当てはまったタグ。人数の多い順。
        Tags: TagCount list
        /// 当てはまったキャラクターの基底のタグ。
        BaseTags: string list
    }

/// `data/slot_coverage.json`の中身。
type Report =
    {
        /// 対象にしたキャラクターの人数。
        Characters: int
        /// 対象にするのに必要な投稿の件数。
        MinPosts: int
        /// 典型的な特徴と見なす頻度の下限。
        Threshold: float
        /// 人数の多い順に並べたスロット。
        Slots: Coverage list
    }

/// 投稿がこの件数に満たないキャラクターは、頻度が安定しないので対象にしない。
[<Literal>]
let private minPosts = 100

/// キャラクターの投稿のうち、この割合以上に付いているタグを典型的な特徴と見なす。
[<Literal>]
let private threshold = 0.3

/// スロットと、そのスロットに当てはまるタグ名の全体に一致する正規表現。
/// 構文を読むのではなく、タグ名のキーワードを照合する表なので正規表現で書く。
let private slots: (string * Regex) list =
    [ "髪の長さ", "short_hair|medium_hair|long_hair|very_long_hair|absurdly_long_hair"
      "光輪", "halo|.+_halo"
      "髪色",
      "(black|brown|light_brown|blonde|pink|blue|light_blue|purple|white|grey|red|orange|green"
      + "|aqua|silver)_hair"
      "瞳の色",
      "(black|brown|red|pink|blue|light_blue|purple|green|yellow|orange|grey|aqua|white)_eyes"
      + "|heterochromia"
      "髪型",
      ".*ponytail|.*twintails|.*hair_bun|double_bun|.*braids?|one_side_up|two_side_up"
      + "|half_updo|bob_cut|hime_cut|hair_up|updo|drill_hair|.*_drill"
      "胸の大きさ", "flat_chest|small_breasts|medium_breasts|large_breasts|huge_breasts"
      "前髪",
      ".*bangs|hair_between_eyes|long_hair_between_eyes|hair_over_one_eye|hair_over_eyes"
      + "|hair_intakes"
      // 付け耳と付け角は体の部位ではないので除く。
      "耳", "(?!fake_)(animal_ears|.+_ears|animal_ear_fluff)"
      "アホ毛", "ahoge|huge_ahoge|antenna_hair"
      "尾", "tail|.+_tail"
      "角", "(?!fake_)(horns|.+_horns|multiple_horns)"
      "髪の配色",
      "multicolored_hair|two-tone_hair|colored_inner_hair|streaked_hair|gradient_hair"
      + "|colored_tips|split-color_hair"
      "翼", "wings|.+_wings"
      "牙", "fang|skin_fang|sharp_teeth|fang_out"
      "ほくろ", "mole|mole_under_eye|mole_under_mouth|mole_on_.+"
      "特殊な瞳", ".+_pupils|ringed_eyes|glowing_eyes|.*-shaped_pupils|no_pupils|empty_eyes"
      // 肌の濃淡は人の肌の範囲なので、人外の肌には数えない。
      "人外の肌", "colored_skin|(?!dark_|pale_).+_skin"
      "化粧とネイル", "makeup|lipstick|eyeliner|eyeshadow|.*_lips|nail_polish|.*_nails"
      "その他の人外の部位", "head_fins|head_wings|extra_eyes|extra_arms|third_eye|snake_hair|tentacles|fins"
      "肌の色", "dark_skin|dark-skinned_female|pale_skin|tan|tanned|tanlines"
      "横髪", "sidelocks|long_sidelocks|hair_flaps"
      "機械の部位", "robot|android|mechanical_(arms|hands|legs|parts|wings|ears)|robot_joints|cyborg"
      "傷と包帯と絆創膏", "scar|scar_.+|bandages|bandaid.*|bandaged_.+"
      "目と眉の形", "tsurime|tareme|thick_eyebrows|short_eyebrows"
      "そばかす、模様、日焼け跡", "freckles|whisker_markings|facial_mark|.*_mark|.*_markings|forehead_jewel"
      "体格",
      "petite|tall|mature_female|curvy|plump|muscular_female|toned|slender|wide_hips"
      + "|thick_thighs"
      "刺青", ".*tattoo.*"
      "髪質", "wavy_hair|curly_hair|messy_hair|straight_hair|spiked_hair" ]
    |> List.map (fun (slot, pattern) -> slot, Regex(@"\A(?:" + pattern + @")\z"))

/// 集計の対象にするキャラクターかどうか。
/// 投稿が少ないキャラクターと、男性のキャラクターは対象にしない。
/// 男性かどうかは、人数のタグの`1boy`が`1girl`より多く付いているかで見分ける。
let private isEligible (profile: Danbooru.Profile) : bool =
    let frequency (tag: string) : float =
        Map.tryFind tag profile.Frequencies |> Option.defaultValue 0.

    minPosts <= profile.PostCount && frequency "1boy" <= frequency "1girl"

/// キャラクターの典型的な特徴のタグ。
let private typicalTags (profile: Danbooru.Profile) : string list =
    profile.Frequencies
    |> Map.filter (fun _ frequency -> threshold <= frequency)
    |> Map.keys
    |> List.ofSeq

/// キャラクターごとの関連タグの頻度から、スロットごとの人数を数える。
let report (profiles: Danbooru.Profile list) : Report =
    /// 対象のキャラクターの基底のタグと、典型的な特徴のタグ。
    let characters =
        [ for profile in profiles do
              if isEligible profile then
                  yield Str.baseTag profile.Tag, typicalTags profile ]

    let coverage (slot: string, pattern: Regex) : Coverage =
        /// スロットに当てはまるタグを持つキャラクターと、その当てはまったタグ。
        let matched =
            characters
            |> List.choose (fun (baseTag, tags) ->
                match tags |> List.filter (fun (tag: string) -> pattern.IsMatch tag) with
                | [] -> None
                | found -> Some(baseTag, found))

        { Slot = slot
          Characters = List.length matched
          Share = Math.Round(float (List.length matched) / float (List.length characters), 3)
          Tags =
            matched
            |> List.collect snd
            |> Frequency.countByName
            |> List.map (fun (tag, count) -> { Tag = tag; Characters = count })
          BaseTags = List.map fst matched }

    { Characters = List.length characters
      MinPosts = minPosts
      Threshold = threshold
      // 同じ人数のスロットは表に書いた順のまま並べる。
      Slots = slots |> List.map coverage |> List.sortByDescending _.Characters }
