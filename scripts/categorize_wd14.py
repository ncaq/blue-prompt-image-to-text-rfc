"""Categorize WD14 general tags into appearance attribute groups."""

import csv
import re
from collections import OrderedDict

tags = []
counts_by_cat = {}
with open("/tmp/opencode/wd14_tags.csv") as f:
    for row in csv.DictReader(f):
        counts_by_cat[row["category"]] = counts_by_cat.get(row["category"], 0) + 1
        if row["category"] == "0" and row["name"] not in ("general", "sensitive", "questionable", "explicit"):
            tags.append(row["name"])
print("category distribution:", counts_by_cat)

# Keep to a broad appearance-relevant subset: include most, drop pure background/camera? No - include all but categorize.
# Define category keyword rules (ordered, first match wins)
rules = [
    ("hair_style", [
        r"^short hair$", r"^medium hair$", r"^long hair$", r"^very long hair$", r"^absurdly long hair$", r"^big hair$", r"^bald$",
        r"ponytail", r"twintails", r"^twin tails$", r"^braid", r"single braid", r"twin braids", r"^hair bun", r"^hair buns$",
        r"^half updo$", r"^updo$", r"^ahoge", r"^antenna hair$", r"^bob cut$", r"^long bob$", r"^ohira bangs$", r"^bangs$",
        r"^swept bangs$", r"^blunt bangs$", r"^parted bangs$", r"^sidelocks", r"^hair between eyes", r"^hair over", r"^hair pulled back$",
        r"^curly hair$", r"^messy hair$", r"^wavy hair$", r"^straight hair$", r"^spiked hair$", r"^floating hair$",
        r"^tied hair$", r"^hair tied", r"^two bun", r"^twin buns$", r"^hair tube", r"^hair clips$", r"^hairband$", r"^hair ribbon",
        r"^hair bow", r"^hair ornament", r"^hair flower", r"^hair star", r"^leaf on head", r"^hair scrunchie", r"^hair beads",
        r"^braided bangs", r"^folded ponytail", r"^braided ponytail", r"^side ponytail", r"^short ponytail", r"^low ponytail", r"^high ponytail",
        r"^short twintails", r"^low twintails", r"^uneven twintails", r"^low ahoge$", r"^short hair with longer strands",
    ]),
    ("hair_color", [
        r"^black hair$", r"^blonde hair$", r"^platinum.blonde", r"^brown hair$", r"^light brown hair$", r"^dark brown hair$",
        r"^white hair$", r"^silver hair$", r"^grey hair$", r"^gray hair$", r"^pink hair$", r"^purple hair$", r"^blue hair$",
        r"^aqua hair$", r"^cyan hair$", r"^red hair$", r"^orange hair$", r"^green hair$", r"^yellow hair$", r"^multicolored hair$",
        r"^dye.hair.1$", r"^two.tone.hair$", r"^streaked.hair$", r"^gradient.hair$", r"^colored.hair$", r"^colored tips$",
        r"^colored inner hair$", r"^rainbow hair$", r"^hime cut$",
    ]),
    ("hair_detail", [
        r"^hair shadow$", r"^hair strand", r"^hair highlight", r"^wet hair$", r"^messy hair$", r"^shiny hair$",
    ]),
    ("eye_color", [
        r"^black eyes$", r"^blue eyes$", r"^aqua eyes$", r"^cyan eyes$", r"^green eyes$", r"^red eyes$", r"^pink eyes$",
        r"^purple eyes$", r"^violet eyes$", r"^orange eyes$", r"^yellow eyes$", r"^brown eyes$", r"^grey eyes$", r"^gray eyes$",
        r"^multi.colored.eyes$", r"^heterochromia$", r"^slit pupils$", r"^mismatched eyes$", r"^white eyes$",
    ]),
    ("eye_face_detail", [
        r"^eye", r"^eyebrow", r"^eyelash", r"^looking", r"^teeth$", r"^tongue", r"^fang.*", r"^blush$", r"^mole.*",
        r"^beauty.mark", r"^freckles$", r"^scar.*", r"^facepaint", r"^lipstick", r"^makeup", r"^lashes", r"^pupils?",
        r"^open.mouth", r"^closed.mouth", r"^wink", r"^smile", r"^glasses", r"^mask$", r"^eyepatch",
    ]),
    ("skin", [
        r"^pale.skin$", r"^tan$", r"^dark skin$", r"^very dark skin$", r"^fair.*", r"^black skin$", r"^blue skin$", r"^green skin$",
        r"^grey skin$", r"^gray skin$", r"^pink skin$", r"^purple skin$", r"^red skin$", r"^white skin$", r"^yellow skin$",
        r"^colored skin$", r"^skin.*",
    ]),
    ("body", [
        r"^tall$", r"^petite$", r"^skinny$", r"^thin$", r"^slim.*", r"^wide hips$", r"^flat chest$", r"^small breasts$",
        r"^medium breasts$", r"^large breasts$", r"^huge breasts$", r"^breasts?", r"^cleavage", r"^thighs?$", r"^stubble$",
        r"^abs$", r"^navel$", r"^collarbone", r"^armpit", r"^nipples", r"^belly", r"^ribs?", r"^waist", r"^hips?$",
        r"^shoulders?", r"^backless", r"^bare.*", r"^muscular", r"^fat.*", r"^obes", r"^curvy", r"^plump", r"^saggy",
    ]),
    ("accessory_head", [
        r"^hat.*", r"^hairband", r"^hair ribbon", r"^hair bow", r"^headband", r"^tiara", r"^circlet", r"^crown", r"^halo.*",
        r"^hair clips", r"^hairpin", r"^diadem", r"^maid.*headdress", r"^nurse cap", r"^hood.*", r"^beanie", r"^beret",
        r"^baseball cap", r"^cap.*", r"^headwear", r"^cowboy hat", r"^wizard hat", r"^witch hat", r"^flower on head",
        r"^flower in hair", r"^flower crown", r"^hairflower", r"^leaves on head", r"^ribbon.*hair", r"^hairband with",
    ]),
    ("face_accessory", [
        r"^glasses$", r"^sunglasses", r"^eyepatch", r"^mask.*", r"^domino mask", r"^face mask", r"^n95 mask",
        r"^headphone", r"^earrings?$", r"^ear.*",
    ]),
    ("clothing_top", [
        r"^shirt$", r"^long sleeves$", r"^short sleeves$", r"^sleeveless", r"^bare shoulders$", r"^off.shoulder.*", r"^bare chest$",
        r"^open shirt", r"^open clothes", r"^button.up", r"^collared.*", r"^necktie", r"^neck ribbon", r"^bow tie",
        r"^tie.*", r"^sweater", r"^cardigan", r"^vest$", r"^tank top", r"^crop top", r"^top.*", r"^jacket", r"^blazer",
        r"^coat$", r"^overcoat", r"^hoodie", r"^sweatshirt", r"^sweatshirt with", r"^jumper", r"^trench coat", r"^poncho",
        r"^bikini.*", r"^bra.*", r"^lacy bra", r"^sports bra", r"^corset", r"^bodysuit", r"^leotard", r"^strapless",
        r"^halter.*", r"^one piece", r"^kimono", r"^yukata", r"^robe.*", r"^haori", r"^obi", r"^china dress", r"^qipao",
        r"^school uniform", r"^serafuku", r"^sailor.*", r"^blouse", r"^turtleneck", r"^polo shirt", r"^denim", r"^jumpsuit",
        r"^work clothes", r"^apron", r"^maid.*apron", r"^maid outfit", r"^maid headdress", r"^chef", r"^nurse outfit",
        r"^nurse uniform", r"^sailor uniform", r"^sailor collar", r"^sailor dress", r"^schoolgirl", r"^blazer with",
        r"^letterman jacket", r"^track jacket", r"^gym uniform", r"^swimsuit", r"^one piece swimsuit", r"^bikini top",
        r"^bikini bottom", r"^swim trunks", r"^bathing suit", r"^towel", r"^drape", r"^scarf", r"^shawl", r"^cape",
        r"^mantle", r"^stole", r"^mittens", r"^fingerless gloves", r"^elbow gloves", r"^gloves", r"^long gloves",
        r"^wristband", r"^wristbands", r"^bracelet", r"^guitar", r"^instrument", r"^microphone", r"^earpiece",
    ]),
    ("clothing_bottom", [
        r"^skirt$", r"^miniskirt$", r"^short skirt$", r"^long skirt$", r"^pleated skirt", r"^skirt and.*", r"^tutu$",
        r"^shorts$", r"^jeans$", r"^pants$", r"^leggings$", r"^thighhighs?$", r"^pantyhose", r"^stockings",
        r"^tights?", r"^socks?", r"^loose socks", r"^socks with", r"^high socks", r"^knee socks", r"^socks and shoes",
        r"^boots", r"^high heels", r"^heeled boots", r"^knee boots", r"^footwear", r"^shoes", r"^sandals", r"^loafers",
        r"^trainers", r"^sneakers", r"^platform shoes", r"^mary.jane", r"^ballet flats", r"^bare feet", r"^no shoes",
        r"^leg wear", r"^legwear", r"^legwear.*", r"^garter.*", r"^stocking.*", r"^bare shoulders.*",
    ]),
    ("jewelry", [
        r"^necklace", r"^choker", r"^earring", r"^ring.*", r"^bracelet", r"^anklet", r"^brooch", r"^pin.*",
        r"^jewelry", r"^collar.*", r"^collarbone", r"^pendant", r"^pearl.*", r"^gold.*", r"^silver.*",
    ]),
    ("creature", [
        r"^animal ears$", r"^cat ears$", r"^kemonomimi$", r"^fox ears$", r"^rabbit ears$", r"^bear ears$", r"^wolf ears$",
        r"^dog ears$", r"^cat girl$", r"^fox girl$", r"^kemonomimi girl$", r"^tail.*", r"^animal tail$", r"^demon tail$",
        r"^horns$", r"^demon horns$", r"^devil horns$", r"^dragon horns$", r"^bunny.*", r"^bunny girl$", r"^playboy bunny",
        r"^bunny suit", r"^bunny mask", r"^bunny tail", r"^wings", r"^angel wings", r"^demon wings", r"^bat wings",
        r"^bird wings", r"^dragon wings", r"^insect wings", r"^wing.*", r"^dragon.*", r"^demon.*", r"^angel.*",
        r"^vampire.*", r"^elf.*", r"^pointed ears", r"^pointy ears", r"^fairy.*", r"^mermaid.*", r"^tentacles",
        r"^scary.*", r"^ghost.*", r"^zombie.*", r"^slime.*", r"^monster.*", r"^insect.*", r"^dragon girl",
        r"^demon girl", r"^angel girl", r"^fairy girl", r"^elf girl", r"^vampire girl", r"^mermaid girl", r"^fox girl",
        r"^cat girl", r"^rabbit girl", r"^dog girl", r"^bear girl", r"^koala.*", r"^panda", r"^penguin", r"^bun.*",
        r"^bun girl", r"^bun mask", r"^bun hair", r"^ponytail", r"^twin tails", r"^twin braids",
    ]),
    ("background", [
        r"^indoors$", r"^outdoors$", r"^indoors.*", r"^outdoors.*", r"^background.*", r"^sky.*", r"^night sky", r"^day.*",
        r"^night.*", r"^sunset", r"^sunrise", r"^cloud.*", r"^mountain.*", r"^beach", r"^ocean", r"^river", r"^lake", r"^water.*",
        r"^forest", r"^tree.*", r"^leaves", r"^flower.*", r"^grass", r"^field.*", r"^snow", r"^rain", r"^desert", r"^city.*",
        r"^building.*", r"^cityscape", r"^city lights", r"^city street", r"^street.*", r"^road.*", r"^highway", r"^bridge",
        r"^station", r"^train.*", r"^bus.*", r"^car.*", r"^school.*", r"^classroom", r"^library", r"^cafe.*", r"^restaurant",
        r"^kitchen", r"^bathroom", r"^bedroom", r"^hospital", r"^church", r"^temple", r"^castle", r"^palace", r"^ruins",
        r"^cave", r"^canyon", r"^volcano", r"^island", r"^moon.*", r"^sun.*", r"^stars", r"^clouds", r"^fog", r"^smoke",
        r"^fire...",
    ]),
    ("camera", [
        r"^close-up.*", r"^closeup", r"^portrait$", r"^upper body", r"^lower body", r"^cowboy shot", r"^full body", r"^wide shot",
        r"^very wide shot", r"^feet out of frame", r"^from above", r"^from below", r"^from behind", r"^from side", r"^profile.*",
        r"^side view", r"^back view", r"^front view", r"^top view", r"^bird view", r"^dutch angle", r"^upside.down", r"^selfie",
        r"^multiple views", r"^reflections", r"^zoom.*", r"^cropped.*", r"^censored.*", r"^blurry", r"^blur.*", r"^bokeh",
        r"^vignette", r"^dof", r"^depth of field", r"^monochrome", r"^b&w", r"^black and white", r"^sepia", r"^lineart",
        r"^no lineart", r"^sketch", r"^watercolor", r"^oil painting", r"^digital painting", r"^pencil.*", r"^colored pencil",
        r"^marker.*", r"^ink.*", r"^paint.*", r"^brush strokes", r"^flat color", r"^cel shading", r"^anime style",
        r"^western style", r"^3d.*", r"^chibi.*", r"^deformed", r"^ugly.*", r"^old.*", r"^aged.*", r"^younger.*",
    ]),
    ("pose", [
        r"^arms.*", r"^leg.*", r"^hand.*", r"^fingers", r"^fingertips", r"^touching.*", r"^holding.*", r"^waving.*",
        r"^sitting.*", r"^standing.*", r"^lying.*", r"^kneeling", r"^crouching", r"^jumping", r"^running", r"^dancing",
        r"^walking", r"^swimming", r"^sleeping", r"^sneezing", r"^crying", r"^yawning", r"^laughing", r"^pouting",
        r"^frowning", r"^worried", r"^embarrassed", r"^shy", r"^blushing", r"^smiling", r"^serious", r"^angry", r"^suspicious",
        r"^surprised", r"^shocked", r"^sad", r"^unhappy", r"^annoyed", r"^irritated", r"^confused", r"^smug", r"^sly", r"^sly",
        r"^cheeky", r"^innocent", r"^elegant", r"^cute", r"^sexy", r"^elegant", r"^cool", r"^mysterious", r"^shy", r"^happy",
        r"^excited", r"^proud", r"^confident", r"^calm", r"^neutral", r"^deadpan", r"^unimpressed", r"^bored", r"^sleepy",
        r"^dizzy", r"^drowsy", r"^worried", r"^fear", r"^afraid", r"^panic", r"^angry", r"^furious", r"^jealous", r"^embarrassed",
    ]),
    ("person_count", [
        r"^1 ?girl$", r"^2 ?girls?$", r"^3 ?girls?$", r"^1 ?boy$", r"^multiple girls?", r"^multiple boys?$",
        r"^solo$", r"^couple$", r"^duo$", r"^trio$", r"^group$", r"^male focus$", r"^female focus$",
        r"^solo focus$", r"^male$", r"^female$", r"^boy$", r"^girl$",
    ]),
    ("clothing_detail", [
        # colored clothing/accessory items like white_shirt, black_gloves, red_skirt
        r"^(black|white|blue|red|pink|orange|yellow|green|purple|gray|grey|brown|light brown|dark brown|navy|beige|khaki|golden|gold|silver|platinum|transparent|clear)\s+(shirt|blouse|dress|skirt|pants|jeans|jacket|coat|sweater|cardigan|vest|hoodie|gloves|glove|gloves\w*|socks|sock|stockings|thighhighs|thighhigh|pantyhose|boots|boots?|heels|shoes|sandals|hat|cap|mask|ribbon|bow|scarf|scarves|tie|necktie|neckribbon|neckerchief|collar|choker|necklace|earrings|earring|headband|hairband|hairpin|headphones|goggles|glasses|apron|sailor|serafuku|kimono|yukata|bikini|swimsuit|bodysuit|leotard|jumpsuit|uniform|blazer|corset|bra|panties|tutu|trench|cloak|cape|robe|haori|obi|apron|dress)\b.*",
        # patterned / material variants
        r"^(striped|plaid|checkered|floral|polka|dotted|leopard|tiger|camouflage|mesh|lacy|lacy|see.through|sheer|transparent|shiny|leather|denim|lace)\s+(shirt|blouse|dress|skirt|pants|jacket|gloves|socks|stocking|thighhighs?|pantyhose|hat|mask|ribbon|bow|skirt)\b.*",
        r"^button.*", r"^buttons$", r"^zipper", r"^pocket", r"^strap", r"^straps", r"^lacing", r"^laces", r"^ribbon",
        r"^frills", r"^ruffles", r"^pleats", r"^slits", r"^slit.*", r"^tear.*", r"^wear.*", r"^dirty", r"^stain", r"^blood",
        r"^torn", r"^rip.*", r"^hole.*", r"^patch", r"^patch pocket", r"^patchwork", r"^stripes", r"^striped",
        r"^plaid", r"^checkered", r"^dots", r"^polka.dots", r"^floral", r"^floral pattern", r"^leaf pattern",
        r"^print.*", r"^pattern.*", r"^embroidery", r"^embroidered", r"^stitching", r"^seam", r"^seams", r"^zip.",
        r"^open zipper", r"^half up", r"^half down", r"^up top", r"^topless", r"^bottomless",
        r"^underwear", r"^bra.*", r"^panties", r"^thong", r"^garter", r"^garter belt", r"^bikini bottom",
        r"^bikini top", r"^busted", r"^bare legs", r"^bare shoulders", r"^bare chest", r"^bare midriff",
    ]),
    ("misc", []),
]

counts = OrderedDict((k, 0) for k, _ in rules)
samples = OrderedDict((k, []) for k, _ in rules)


def classify(name):
    low = name.lower().replace("_", " ")
    for cat, pats in rules:
        for p in pats:
            if re.match(p, low):
                return cat
    return "misc"


for t in tags:
    cat = classify(t)
    counts[cat] += 1
    if len(samples[cat]) < 400:
        samples[cat].append(t)

total = len(tags)
print(f"total general tags: {total}")
for k, c in counts.items():
    print(f"  {k:18} {c:5d}  ({c/total*100:.1f}%)")

with open("/tmp/opencode/wd14_categorized.json", "w") as f:
    import json
    json.dump({k: v for k, v in samples.items()}, f, ensure_ascii=False, indent=0)
print("\nsaved /tmp/opencode/wd14_categorized.json")
