"""Keyword rules that sort WD14 general tags into appearance attribute groups.

Rules are ordered and the first matching category wins.
Every general tag is categorized, including background / camera / pose.

Patterns are matched with `re.match` against the tag name, lowercased and with
underscores replaced by spaces. To keep the table compact, each string below
holds whitespace-separated patterns, and an underscore in a pattern stands for
a space.
"""

import re

RULES: tuple[tuple[str, tuple[str, ...]], ...] = (
    (
        "hair_style",
        (
            r"""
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
        """,
        ),
    ),
    (
        "hair_color",
        (
            r"""
        ^black_hair$ ^blonde_hair$ ^platinum.blonde ^brown_hair$ ^light_brown_hair$
        ^dark_brown_hair$ ^white_hair$ ^silver_hair$ ^grey_hair$ ^gray_hair$ ^pink_hair$
        ^purple_hair$ ^blue_hair$ ^aqua_hair$ ^cyan_hair$ ^red_hair$ ^orange_hair$ ^green_hair$
        ^yellow_hair$ ^multicolored_hair$ ^dye.hair.1$ ^two.tone.hair$ ^streaked.hair$
        ^gradient.hair$ ^colored.hair$ ^colored_tips$ ^colored_inner_hair$ ^rainbow_hair$
        ^hime_cut$
        """,
        ),
    ),
    (
        "hair_detail",
        (
            r"""
        ^hair_shadow$ ^hair_strand ^hair_highlight ^wet_hair$ ^shiny_hair$
        """,
        ),
    ),
    (
        "eye_color",
        (
            r"""
        ^black_eyes$ ^blue_eyes$ ^aqua_eyes$ ^cyan_eyes$ ^green_eyes$ ^red_eyes$ ^pink_eyes$
        ^purple_eyes$ ^violet_eyes$ ^orange_eyes$ ^yellow_eyes$ ^brown_eyes$ ^grey_eyes$
        ^gray_eyes$ ^multi.colored.eyes$ ^heterochromia$ ^slit_pupils$ ^mismatched_eyes$
        ^white_eyes$
        """,
        ),
    ),
    (
        "eye_face_detail",
        (
            r"""
        ^eye ^eyebrow ^eyelash ^looking ^teeth$ ^tongue ^fang.* ^blush$ ^mole.* ^beauty.mark
        ^freckles$ ^scar.* ^facepaint ^lipstick ^makeup ^lashes ^pupils? ^open.mouth
        ^closed.mouth ^wink ^smile ^glasses ^mask$ ^eyepatch
        """,
        ),
    ),
    (
        "skin",
        (
            r"""
        ^pale.skin$ ^tan$ ^dark_skin$ ^very_dark_skin$ ^fair.* ^black_skin$ ^blue_skin$
        ^green_skin$ ^grey_skin$ ^gray_skin$ ^pink_skin$ ^purple_skin$ ^red_skin$ ^white_skin$
        ^yellow_skin$ ^colored_skin$ ^skin.*
        """,
        ),
    ),
    (
        "body",
        (
            r"""
        ^tall$ ^petite$ ^skinny$ ^thin$ ^slim.* ^wide_hips$ ^flat_chest$ ^small_breasts$
        ^medium_breasts$ ^large_breasts$ ^huge_breasts$ ^breasts? ^cleavage ^thighs?$ ^stubble$
        ^abs$ ^navel$ ^collarbone ^armpit ^nipples ^belly ^ribs? ^waist ^hips?$ ^shoulders?
        ^backless ^bare.* ^muscular ^fat.* ^obes ^curvy ^plump ^saggy
        """,
        ),
    ),
    (
        "accessory_head",
        (
            r"""
        ^hat.* ^hairband ^headband ^tiara ^circlet ^crown ^halo.* ^hair_clips ^hairpin ^diadem
        ^maid.*headdress ^nurse_cap ^hood.* ^beanie ^beret ^baseball_cap ^cap.* ^headwear
        ^cowboy_hat ^wizard_hat ^witch_hat ^flower_on_head ^flower_in_hair ^flower_crown
        ^hairflower ^leaves_on_head ^ribbon.*hair ^hairband_with
        """,
        ),
    ),
    (
        "face_accessory",
        (
            r"""
        ^glasses$ ^sunglasses ^mask.* ^domino_mask ^face_mask ^n95_mask ^headphone ^earrings?$
        ^ear.*
        """,
        ),
    ),
    (
        "clothing_top",
        (
            r"""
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
        """,
        ),
    ),
    (
        "clothing_bottom",
        (
            r"""
        ^skirt$ ^miniskirt$ ^short_skirt$ ^long_skirt$ ^pleated_skirt ^skirt_and.* ^tutu$
        ^shorts$ ^jeans$ ^pants$ ^leggings$ ^thighhighs?$ ^pantyhose ^stockings ^tights? ^socks?
        ^loose_socks ^socks_with ^high_socks ^knee_socks ^socks_and_shoes ^boots ^high_heels
        ^heeled_boots ^knee_boots ^footwear ^shoes ^sandals ^loafers ^trainers ^sneakers
        ^platform_shoes ^mary.jane ^ballet_flats ^bare_feet ^no_shoes ^leg_wear ^legwear
        ^legwear.* ^garter.* ^stocking.* ^bare_shoulders.*
        """,
        ),
    ),
    (
        "jewelry",
        (
            r"""
        ^necklace ^choker ^earring ^ring.* ^anklet ^brooch ^pin.* ^jewelry ^collar.* ^pendant
        ^pearl.* ^gold.* ^silver.*
        """,
        ),
    ),
    (
        "creature",
        (
            r"""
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
        """,
        ),
    ),
    (
        "background",
        (
            r"""
        ^indoors$ ^outdoors$ ^indoors.* ^outdoors.* ^background.* ^sky.* ^night_sky ^day.*
        ^night.* ^sunset ^sunrise ^cloud.* ^mountain.* ^beach ^ocean ^river ^lake ^water.*
        ^forest ^tree.* ^leaves ^flower.* ^grass ^field.* ^snow ^rain ^desert ^city.*
        ^building.* ^cityscape ^city_lights ^city_street ^street.* ^road.* ^highway ^bridge
        ^station ^train.* ^bus.* ^car.* ^school.* ^classroom ^library ^cafe.* ^restaurant
        ^kitchen ^bathroom ^bedroom ^hospital ^church ^temple ^castle ^palace ^ruins ^cave
        ^canyon ^volcano ^island ^moon.* ^sun.* ^stars ^clouds ^fog ^smoke ^fire...
        """,
        ),
    ),
    (
        "camera",
        (
            r"""
        ^close-up.* ^closeup ^portrait$ ^upper_body ^lower_body ^cowboy_shot ^full_body
        ^wide_shot ^very_wide_shot ^feet_out_of_frame ^from_above ^from_below ^from_behind
        ^from_side ^profile.* ^side_view ^back_view ^front_view ^top_view ^bird_view
        ^dutch_angle ^upside.down ^selfie ^multiple_views ^reflections ^zoom.* ^cropped.*
        ^censored.* ^blurry ^blur.* ^bokeh ^vignette ^dof ^depth_of_field ^monochrome ^b&w
        ^black_and_white ^sepia ^lineart ^no_lineart ^sketch ^watercolor ^oil_painting
        ^digital_painting ^pencil.* ^colored_pencil ^marker.* ^ink.* ^paint.* ^brush_strokes
        ^flat_color ^cel_shading ^anime_style ^western_style ^3d.* ^chibi.* ^deformed ^ugly.*
        ^old.* ^aged.* ^younger.*
        """,
        ),
    ),
    (
        "pose",
        (
            r"""
        ^arms.* ^leg.* ^hand.* ^fingers ^fingertips ^touching.* ^holding.* ^waving.* ^sitting.*
        ^standing.* ^lying.* ^kneeling ^crouching ^jumping ^running ^dancing ^walking ^swimming
        ^sleeping ^sneezing ^crying ^yawning ^laughing ^pouting ^frowning ^worried ^embarrassed
        ^shy ^blushing ^smiling ^serious ^angry ^suspicious ^surprised ^shocked ^sad ^unhappy
        ^annoyed ^irritated ^confused ^smug ^sly ^cheeky ^innocent ^elegant ^cute ^sexy ^cool
        ^mysterious ^happy ^excited ^proud ^confident ^calm ^neutral ^deadpan ^unimpressed
        ^bored ^sleepy ^dizzy ^drowsy ^fear ^afraid ^panic ^furious ^jealous
        """,
        ),
    ),
    (
        "person_count",
        (
            r"""
        ^1_?girl$ ^2_?girls?$ ^3_?girls?$ ^1_?boy$ ^multiple_girls? ^multiple_boys?$ ^solo$
        ^couple$ ^duo$ ^trio$ ^group$ ^male_focus$ ^female_focus$ ^solo_focus$ ^male$ ^female$
        ^boy$ ^girl$
        """,
        ),
    ),
    (
        "clothing_detail",
        (
            r"""
        ^button.* ^buttons$ ^zipper ^pocket ^strap ^straps ^lacing ^laces ^ribbon ^frills
        ^ruffles ^pleats ^slits ^slit.* ^tear.* ^wear.* ^dirty ^stain ^blood ^torn ^rip.*
        ^hole.* ^patch ^patch_pocket ^patchwork ^stripes ^striped ^plaid ^checkered ^dots
        ^polka.dots ^floral ^floral_pattern ^leaf_pattern ^print.* ^pattern.* ^embroidery
        ^embroidered ^stitching ^seam ^seams ^zip. ^open_zipper ^half_up ^half_down ^up_top
        ^topless ^bottomless ^underwear ^panties ^thong ^garter ^garter_belt ^busted ^bare_legs
        ^bare_shoulders ^bare_chest ^bare_midriff
        """,
            (
                r"^(black|white|blue|red|pink|orange|yellow|green|purple|gray|grey|brown"
                r"|light_brown|dark_brown|navy|beige|khaki|golden|gold|silver|platinum|transparent"
                r"|clear)\s+(shirt|blouse|dress|skirt|pants|jeans|jacket|coat|sweater|cardigan"
                r"|vest|hoodie|gloves|glove|gloves\w*|socks|sock|stockings|thighhighs|thighhigh"
                r"|pantyhose|boots|boots?|heels|shoes|sandals|hat|cap|mask|ribbon|bow|scarf"
                r"|scarves|tie|necktie|neckribbon|neckerchief|collar|choker|necklace|earrings"
                r"|earring|headband|hairband|hairpin|headphones|goggles|glasses|apron|sailor"
                r"|serafuku|kimono|yukata|bikini|swimsuit|bodysuit|leotard|jumpsuit|uniform|blazer"
                r"|corset|bra|panties|tutu|trench|cloak|cape|robe|haori|obi|apron|dress)\b.*"
            ),
            (
                r"^(striped|plaid|checkered|floral|polka|dotted|leopard|tiger|camouflage|mesh|lacy"
                r"|lacy|see.through|sheer|transparent|shiny|leather|denim|lace)\s+(shirt|blouse"
                r"|dress|skirt|pants|jacket|gloves|socks|stocking|thighhighs?|pantyhose|hat|mask"
                r"|ribbon|bow|skirt)\b.*"
            ),
        ),
    ),
    ("misc", ()),
)


def compile_rules(
    rules: tuple[tuple[str, tuple[str, ...]], ...] = RULES,
) -> list[tuple[str, list[re.Pattern[str]]]]:
    return [
        (cat, [re.compile(p.replace("_", " ")) for chunk in chunks for p in chunk.split()])
        for cat, chunks in rules
    ]


COMPILED_RULES = compile_rules()
FALLBACK_CATEGORY = "misc"
CATEGORIES = [cat for cat, _ in RULES]


def classify(name: str) -> str:
    low = name.lower().replace("_", " ")
    for cat, patterns in COMPILED_RULES:
        if any(p.match(low) for p in patterns):
            return cat
    return FALLBACK_CATEGORY
