/// WD14のgeneralのタグを、キーワードの規則で見た目の属性のグループへ振り分ける。
///
/// 規則は上から順に試して、最初に一致したカテゴリになる。
/// 背景や構図やポーズも含めて、全てのgeneralのタグがどこかのカテゴリへ入る。
///
/// パターンは、小文字にしてアンダースコアを空白へ置き換えたタグ名の先頭から照合する。
/// 表を詰めて書けるように、1つの文字列へ空白区切りで複数のパターンを並べ、
/// パターンの中のアンダースコアは空白を表すものとする。
module BluePromptRfc.Wd14Category

open System.Text.RegularExpressions

/// どの規則にも一致しなかったタグが入るカテゴリ。
[<Literal>]
let fallbackCategory = "misc"

/// 色の付いた衣類。色の語と衣類の語が空白を挟んで並ぶタグ。
let private coloredItemPattern =
    @"^(black|white|blue|red|pink|orange|yellow|green|purple|gray|grey|brown"
    + @"|light_brown|dark_brown|navy|beige|khaki|golden|gold|silver|platinum|transparent"
    + @"|clear)\s+(shirt|blouse|dress|skirt|pants|jeans|jacket|coat|sweater|cardigan"
    + @"|vest|hoodie|gloves|glove|gloves\w*|socks|sock|stockings|thighhighs|thighhigh"
    + @"|pantyhose|boots|boots?|heels|shoes|sandals|hat|cap|mask|ribbon|bow|scarf"
    + @"|scarves|tie|necktie|neckribbon|neckerchief|collar|choker|necklace|earrings"
    + @"|earring|headband|hairband|hairpin|headphones|goggles|glasses|apron|sailor"
    + @"|serafuku|kimono|yukata|bikini|swimsuit|bodysuit|leotard|jumpsuit|uniform|blazer"
    + @"|corset|bra|panties|tutu|trench|cloak|cape|robe|haori|obi|apron|dress)\b.*"

/// 柄や素材の付いた衣類。
let private patternedItemPattern =
    @"^(striped|plaid|checkered|floral|polka|dotted|leopard|tiger|camouflage|mesh|lacy"
    + @"|lacy|see.through|sheer|transparent|shiny|leather|denim|lace)\s+(shirt|blouse"
    + @"|dress|skirt|pants|jacket|gloves|socks|stocking|thighhighs?|pantyhose|hat|mask"
    + @"|ribbon|bow|skirt)\b.*"

/// カテゴリと、そのカテゴリへ振り分けるパターンを並べた文字列。
let private rules: (string * string list) list =
    [ "hair_style",
      [ """
        ^short_hair$ ^medium_hair$ ^long_hair$ ^very_long_hair$ ^absurdly_long_hair$ ^big_hair$
        ^bald$ ponytail twintails ^twin_tails$ ^braid single_braid twin_braids ^hair_bun
        ^hair_buns$ ^half_updo$ ^updo$ ^ahoge ^antenna_hair$ ^bob_cut$ ^long_bob$ ^ohira_bangs$
        ^bangs$ ^swept_bangs$ ^blunt_bangs$ ^parted_bangs$ ^sidelocks ^hair_between_eyes
        ^hair_over ^hair_pulled_back$ ^curly_hair$ ^messy_hair$ ^wavy_hair$ ^straight_hair$
        ^spiked_hair$ ^floating_hair$ ^tied_hair$ ^hair_tied ^two_bun ^twin_buns$ ^hair_tube
        ^hair_clips$ ^hairband$ ^hair_ribbon ^hair_bow ^hair_ornament ^hair_flower ^hair_star
        ^leaf_on_head ^hair_scrunchie ^hair_beads ^braided_bangs ^folded_ponytail
        ^braided_ponytail ^side_ponytail ^short_ponytail ^low_ponytail ^high_ponytail
        ^short_twintails ^low_twintails ^uneven_twintails ^low_ahoge$
        ^short_hair_with_longer_strands
        """ ]
      "hair_color",
      [ """
        ^black_hair$ ^blonde_hair$ ^platinum.blonde ^brown_hair$ ^light_brown_hair$
        ^dark_brown_hair$ ^white_hair$ ^silver_hair$ ^grey_hair$ ^gray_hair$ ^pink_hair$
        ^purple_hair$ ^blue_hair$ ^aqua_hair$ ^cyan_hair$ ^red_hair$ ^orange_hair$ ^green_hair$
        ^yellow_hair$ ^multicolored_hair$ ^dye.hair.1$ ^two.tone.hair$ ^streaked.hair$
        ^gradient.hair$ ^colored.hair$ ^colored_tips$ ^colored_inner_hair$ ^rainbow_hair$
        ^hime_cut$
        """ ]
      "hair_detail",
      [ """
        ^hair_shadow$ ^hair_strand ^hair_highlight ^wet_hair$ ^shiny_hair$
        """ ]
      "eye_color",
      [ """
        ^black_eyes$ ^blue_eyes$ ^aqua_eyes$ ^cyan_eyes$ ^green_eyes$ ^red_eyes$ ^pink_eyes$
        ^purple_eyes$ ^violet_eyes$ ^orange_eyes$ ^yellow_eyes$ ^brown_eyes$ ^grey_eyes$
        ^gray_eyes$ ^multi.colored.eyes$ ^heterochromia$ ^slit_pupils$ ^mismatched_eyes$
        ^white_eyes$
        """ ]
      "eye_face_detail",
      [ """
        ^eye ^eyebrow ^eyelash ^looking ^teeth$ ^tongue ^fang.* ^blush$ ^mole.* ^beauty.mark
        ^freckles$ ^scar.* ^facepaint ^lipstick ^makeup ^lashes ^pupils? ^open.mouth
        ^closed.mouth ^wink ^smile ^glasses ^mask$ ^eyepatch
        """ ]
      "skin",
      [ """
        ^pale.skin$ ^tan$ ^dark_skin$ ^very_dark_skin$ ^fair.* ^black_skin$ ^blue_skin$
        ^green_skin$ ^grey_skin$ ^gray_skin$ ^pink_skin$ ^purple_skin$ ^red_skin$ ^white_skin$
        ^yellow_skin$ ^colored_skin$ ^skin.*
        """ ]
      "body",
      [ """
        ^tall$ ^petite$ ^skinny$ ^thin$ ^slim.* ^wide_hips$ ^flat_chest$ ^small_breasts$
        ^medium_breasts$ ^large_breasts$ ^huge_breasts$ ^breasts? ^cleavage ^thighs?$ ^stubble$
        ^abs$ ^navel$ ^collarbone ^armpit ^nipples ^belly ^ribs? ^waist ^hips?$ ^shoulders?
        ^backless ^bare.* ^muscular ^fat.* ^obes ^curvy ^plump ^saggy
        """ ]
      "accessory_head",
      [ """
        ^hat.* ^hairband ^headband ^tiara ^circlet ^crown ^halo.* ^hair_clips ^hairpin ^diadem
        ^maid.*headdress ^nurse_cap ^hood.* ^beanie ^beret ^baseball_cap ^cap.* ^headwear
        ^cowboy_hat ^wizard_hat ^witch_hat ^flower_on_head ^flower_in_hair ^flower_crown
        ^hairflower ^leaves_on_head ^ribbon.*hair ^hairband_with
        """ ]
      "face_accessory",
      [ """
        ^glasses$ ^sunglasses ^mask.* ^domino_mask ^face_mask ^n95_mask ^headphone ^earrings?$
        ^ear.*
        """ ]
      "clothing_top",
      [ """
        ^shirt$ ^long_sleeves$ ^short_sleeves$ ^sleeveless ^bare_shoulders$ ^off.shoulder.*
        ^bare_chest$ ^open_shirt ^open_clothes ^button.up ^collared.* ^necktie ^neck_ribbon
        ^bow_tie ^tie.* ^sweater ^cardigan ^vest$ ^tank_top ^crop_top ^top.* ^jacket ^blazer
        ^coat$ ^overcoat ^hoodie ^sweatshirt ^sweatshirt_with ^jumper ^trench_coat ^poncho
        ^bikini.* ^bra.* ^lacy_bra ^sports_bra ^corset ^bodysuit ^leotard ^strapless ^halter.*
        ^one_piece ^kimono ^yukata ^robe.* ^haori ^obi ^china_dress ^qipao ^school_uniform
        ^serafuku ^sailor.* ^blouse ^turtleneck ^polo_shirt ^denim ^jumpsuit ^work_clothes
        ^apron ^maid.*apron ^maid_outfit ^maid_headdress ^chef ^nurse_outfit ^nurse_uniform
        ^sailor_uniform ^sailor_collar ^sailor_dress ^schoolgirl ^blazer_with ^letterman_jacket
        ^track_jacket ^gym_uniform ^swimsuit ^one_piece_swimsuit ^bikini_top ^bikini_bottom
        ^swim_trunks ^bathing_suit ^towel ^drape ^scarf ^shawl ^cape ^mantle ^stole ^mittens
        ^fingerless_gloves ^elbow_gloves ^gloves ^long_gloves ^wristband ^wristbands ^bracelet
        ^guitar ^instrument ^microphone ^earpiece
        """ ]
      "clothing_bottom",
      [ """
        ^skirt$ ^miniskirt$ ^short_skirt$ ^long_skirt$ ^pleated_skirt ^skirt_and.* ^tutu$
        ^shorts$ ^jeans$ ^pants$ ^leggings$ ^thighhighs?$ ^pantyhose ^stockings ^tights? ^socks?
        ^loose_socks ^socks_with ^high_socks ^knee_socks ^socks_and_shoes ^boots ^high_heels
        ^heeled_boots ^knee_boots ^footwear ^shoes ^sandals ^loafers ^trainers ^sneakers
        ^platform_shoes ^mary.jane ^ballet_flats ^bare_feet ^no_shoes ^leg_wear ^legwear
        ^legwear.* ^garter.* ^stocking.* ^bare_shoulders.*
        """ ]
      "jewelry",
      [ """
        ^necklace ^choker ^earring ^ring.* ^anklet ^brooch ^pin.* ^jewelry ^collar.* ^pendant
        ^pearl.* ^gold.* ^silver.*
        """ ]
      "creature",
      [ """
        ^animal_ears$ ^cat_ears$ ^kemonomimi$ ^fox_ears$ ^rabbit_ears$ ^bear_ears$ ^wolf_ears$
        ^dog_ears$ ^cat_girl$ ^fox_girl$ ^kemonomimi_girl$ ^tail.* ^animal_tail$ ^demon_tail$
        ^horns$ ^demon_horns$ ^devil_horns$ ^dragon_horns$ ^bunny.* ^bunny_girl$ ^playboy_bunny
        ^bunny_suit ^bunny_mask ^bunny_tail ^wings ^angel_wings ^demon_wings ^bat_wings
        ^bird_wings ^dragon_wings ^insect_wings ^wing.* ^dragon.* ^demon.* ^angel.* ^vampire.*
        ^elf.* ^pointed_ears ^pointy_ears ^fairy.* ^mermaid.* ^tentacles ^scary.* ^ghost.*
        ^zombie.* ^slime.* ^monster.* ^insect.* ^dragon_girl ^demon_girl ^angel_girl ^fairy_girl
        ^elf_girl ^vampire_girl ^mermaid_girl ^fox_girl ^cat_girl ^rabbit_girl ^dog_girl
        ^bear_girl ^koala.* ^panda ^penguin ^bun.* ^bun_girl ^bun_mask ^bun_hair ^ponytail
        ^twin_tails ^twin_braids
        """ ]
      "background",
      [ """
        ^indoors$ ^outdoors$ ^indoors.* ^outdoors.* ^background.* ^sky.* ^night_sky ^day.*
        ^night.* ^sunset ^sunrise ^cloud.* ^mountain.* ^beach ^ocean ^river ^lake ^water.*
        ^forest ^tree.* ^leaves ^flower.* ^grass ^field.* ^snow ^rain ^desert ^city.*
        ^building.* ^cityscape ^city_lights ^city_street ^street.* ^road.* ^highway ^bridge
        ^station ^train.* ^bus.* ^car.* ^school.* ^classroom ^library ^cafe.* ^restaurant
        ^kitchen ^bathroom ^bedroom ^hospital ^church ^temple ^castle ^palace ^ruins ^cave
        ^canyon ^volcano ^island ^moon.* ^sun.* ^stars ^clouds ^fog ^smoke ^fire...
        """ ]
      "camera",
      [ """
        ^close-up.* ^closeup ^portrait$ ^upper_body ^lower_body ^cowboy_shot ^full_body
        ^wide_shot ^very_wide_shot ^feet_out_of_frame ^from_above ^from_below ^from_behind
        ^from_side ^profile.* ^side_view ^back_view ^front_view ^top_view ^bird_view
        ^dutch_angle ^upside.down ^selfie ^multiple_views ^reflections ^zoom.* ^cropped.*
        ^censored.* ^blurry ^blur.* ^bokeh ^vignette ^dof ^depth_of_field ^monochrome ^b&w
        ^black_and_white ^sepia ^lineart ^no_lineart ^sketch ^watercolor ^oil_painting
        ^digital_painting ^pencil.* ^colored_pencil ^marker.* ^ink.* ^paint.* ^brush_strokes
        ^flat_color ^cel_shading ^anime_style ^western_style ^3d.* ^chibi.* ^deformed ^ugly.*
        ^old.* ^aged.* ^younger.*
        """ ]
      "pose",
      [ """
        ^arms.* ^leg.* ^hand.* ^fingers ^fingertips ^touching.* ^holding.* ^waving.* ^sitting.*
        ^standing.* ^lying.* ^kneeling ^crouching ^jumping ^running ^dancing ^walking ^swimming
        ^sleeping ^sneezing ^crying ^yawning ^laughing ^pouting ^frowning ^worried ^embarrassed
        ^shy ^blushing ^smiling ^serious ^angry ^suspicious ^surprised ^shocked ^sad ^unhappy
        ^annoyed ^irritated ^confused ^smug ^sly ^cheeky ^innocent ^elegant ^cute ^sexy ^cool
        ^mysterious ^happy ^excited ^proud ^confident ^calm ^neutral ^deadpan ^unimpressed
        ^bored ^sleepy ^dizzy ^drowsy ^fear ^afraid ^panic ^furious ^jealous
        """ ]
      "person_count",
      [ """
        ^1_?girl$ ^2_?girls?$ ^3_?girls?$ ^1_?boy$ ^multiple_girls? ^multiple_boys?$ ^solo$
        ^couple$ ^duo$ ^trio$ ^group$ ^male_focus$ ^female_focus$ ^solo_focus$ ^male$ ^female$
        ^boy$ ^girl$
        """ ]
      "clothing_detail",
      [ """
        ^button.* ^buttons$ ^zipper ^pocket ^strap ^straps ^lacing ^laces ^ribbon ^frills
        ^ruffles ^pleats ^slits ^slit.* ^tear.* ^wear.* ^dirty ^stain ^blood ^torn ^rip.*
        ^hole.* ^patch ^patch_pocket ^patchwork ^stripes ^striped ^plaid ^checkered ^dots
        ^polka.dots ^floral ^floral_pattern ^leaf_pattern ^print.* ^pattern.* ^embroidery
        ^embroidered ^stitching ^seam ^seams ^zip. ^open_zipper ^half_up ^half_down ^up_top
        ^topless ^bottomless ^underwear ^panties ^thong ^garter ^garter_belt ^busted ^bare_legs
        ^bare_shoulders ^bare_chest ^bare_midriff
        """
        coloredItemPattern
        patternedItemPattern ]
      fallbackCategory, [] ]

/// カテゴリごとの個々のパターン。書いた通りの文字列で、アンダースコアはまだ空白にしていない。
let patterns: (string * string list) list =
    rules
    |> List.map (fun (category, chunks) -> category, List.collect Str.words chunks)

/// 規則の順に並べた全てのカテゴリ。
let categories: string list = List.map fst patterns

/// カテゴリごとの、どれか1つのパターンが先頭から一致するかを見る正規表現。
let private matchers: (string * Regex) list =
    [ for category, patterns in patterns do
          // パターンを持たないカテゴリは、どの規則にも一致しなかったタグの受け皿。
          if not (List.isEmpty patterns) then
              let alternatives =
                  patterns
                  |> List.map (fun pattern -> "(?:" + pattern.Replace('_', ' ') + ")")
                  |> String.concat "|"

              yield category, Regex(@"\A(?:" + alternatives + ")") ]

/// タグ名をカテゴリへ振り分ける。
let classify (name: string) : string =
    let normalized = name.ToLowerInvariant().Replace('_', ' ')

    matchers
    |> List.tryFind (fun (_, matcher) -> matcher.IsMatch normalized)
    |> Option.map fst
    |> Option.defaultValue fallbackCategory

/// タグをカテゴリごとにまとめる。
/// 規則の順に全てのカテゴリを並べ、1件も無いカテゴリも空のまま残す。
/// カテゴリの中は渡された順のまま。
let categorize (names: string list) : (string * string list) list =
    let grouped = names |> List.groupBy classify |> Map.ofList

    categories
    |> List.map (fun category -> category, Map.tryFind category grouped |> Option.defaultValue [])
