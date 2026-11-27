/// タグを`03-appearance-template.md`の枠のどこへ書くかを決めて、書く順に並べる。
///
/// タグ1つの置き場所は、次の順に試して最初に当てはまったものに決める。
///
/// - テンプレートの文書に代表的な値として載っているタグ: 載っているスロットか特殊な見た目の種類
/// - 手で対応付けた表に載っているタグ
/// - `00-attributes.md`の属性ごとの既定の置き場所。属性によってはタグの名前で分ける
///
/// その上で、同じ衣装の他のタグを見て置き場所を直す。
///
/// - 付け耳がある衣装の獣耳のタグは、付け耳の形を表すので頭の装着物にする
/// - 頭に上げた眼鏡や背中に下ろした帽子のように、身に着ける位置を表すタグがあれば、その衣服を位置に合わせて移す
/// - 色だけを表すリボンや花は、同じ衣装のリボンや花のタグと同じスロットへ寄せる
///
/// スロットの中は出所の記述の順を保ったまま、衣服のタグだけを並べ直す。
///
/// - 上衣は内側に着るものから外側に着るものへ並べる
/// - 同じ衣服のタグをまとめ、色と名前だけのタグ、形を修飾するタグ、着方を表すタグの順にする
/// - 腕の装身具は上腕から手首へ並べる
module BluePromptRfc.Placement

open System
open BluePromptRfc.Attributes
open BluePromptRfc.Template

/// タグを書く場所。
type Destination =
    /// 汎用テンプレートのスロット。スロットの名前は文書の中で重ならないので、名前だけで指す。
    | Generic of slot: string
    /// 特殊な見た目の種類と、それを書く部位。
    | Special of kind: string * part: string
    /// 持ち物。
    | Belonging
    /// 表情や姿勢のように、キャラクターの見た目ではないのでテンプレートに書かないもの。
    | Excluded
    /// 置き場所を決められなかったもの。
    | Unplaced

/// 置き場所を決めたタグ1つ。
type Placed =
    {
        Tag: string
        /// 衣装の記述の中での位置。スロットの中で並べる手掛かりにする。
        Index: int
        Destination: Destination
    }

/// 表に書く置き場所。
type private Place =
    /// 汎用テンプレートのスロット。
    | ToSlot of string
    /// 特殊な見た目の種類と、決まっていればそれを書く部位。
    /// 部位が決まっていなければタグの名前から推測する。
    | ToKind of string * string option
    | ToBelongings
    | Ignored

// 置き場所を決める規則の中で名前を指す部位とスロットと種類。
// 文書の名前と一致しているかはvalidateで確かめる。

/// どの部位とも決められない特殊な見た目を書く部位。
let private wholePart = "全体"
let private earSlot = "耳"
let private headwearSlot = "かぶり物"
let private headGearSlot = "頭の装着物"
let private faceGearSlot = "顔の装着物"
let private neckSlot = "首元"
let private topSlot = "上衣"
let private patternSlot = "上衣の柄"
let private chestItemSlot = "胸の小物"
let private backItemSlot = "背中の小物"
let private sleeveSlot = "袖"
let private armItemSlot = "腕の装身具"
let private gloveSlot = "手袋"
let private bottomSlot = "下衣"
let private waistItemSlot = "腰の小物"
let private legwearSlot = "レッグウェア"
let private shoeSlot = "靴"
let private moleKind = "ほくろ"
let private markingKind = "そばかす、模様、日焼け跡"
let private woundKind = "傷と包帯と絆創膏"
let private tattooKind = "刺青"

/// タグを語に分ける。`x-shaped_pupils`は`x`と`shaped`と`pupils`になる。
let private words (tag: string) : string list = Str.splitTrimmed [| '_'; '-' |] tag

/// 衣服の名前の前に付いても、形を修飾しない色の語。
let private colors: Set<string> =
    set
        [ "white"
          "black"
          "red"
          "blue"
          "green"
          "pink"
          "purple"
          "yellow"
          "orange"
          "grey"
          "gray"
          "brown"
          "aqua"
          "light"
          "dark"
          "gold"
          "silver"
          "navy"
          "beige" ]

/// 色の語だけでできているかどうか。空も色だけとみなす。
let private onlyColors (prefix: string) : bool =
    Str.splitTrimmed [| '_' |] prefix |> List.forall colors.Contains

/// 上衣の衣服の名前と、内側から数えた重ね着の層。
let private topLayers: Map<string, int> =
    Map
        [ "sports_bra", 0
          "bra", 0
          "shirt", 1
          "blouse", 1
          "top", 1
          "serafuku", 1
          "uniform", 1
          // `blue_one-piece_swimsuit`を色と名前だけのタグとして読むために、`swimsuit`とは別の名前にする。
          "one-piece_swimsuit", 1
          "swimsuit", 1
          "bikini", 1
          "leotard", 1
          "bodysuit", 1
          "plugsuit", 1
          "dress", 2
          "gown", 2
          "kimono", 2
          "yukata", 2
          "pajamas", 2
          "habit", 2
          "robe", 2
          "sweater", 3
          "cardigan", 3
          "vest", 3
          "rash_guard", 3
          "jacket", 4
          "blazer", 4
          "hoodie", 4
          "sukajan", 4
          "haori", 4
          "parka", 4
          "coat", 5
          "cape", 6
          "capelet", 6
          "cloak", 6
          "mantle", 6
          "shawl", 6
          "apron", 7 ]

/// 衣服の名前が分からない上衣のタグの層。どの衣服よりも外側に置く。
let private unknownLayer = 8

/// 上下が一続きになった上衣の衣服の名前。これを着ていれば下衣が無くてもよい。
let private onePieceNouns: Set<string> =
    set
        [ "dress"
          "gown"
          "kimono"
          "yukata"
          "one-piece_swimsuit"
          "swimsuit"
          "bikini"
          "leotard"
          "bodysuit"
          "plugsuit"
          "habit"
          "pajamas"
          "robe" ]

/// 衣服を書くスロットと、そのスロットの衣服の名前。長い名前から先に照合する。
let private garmentNouns: Map<string, string list> =
    Map
        [ topSlot, topLayers |> Map.keys |> List.ofSeq
          sleeveSlot, [ "sleeves" ]
          gloveSlot, [ "gloves"; "glove"; "gauntlets"; "mittens" ]
          bottomSlot,
          [ "skirt"
            "miniskirt"
            "shorts"
            "pants"
            "buruma"
            "hakama"
            "bikini_bottom"
            "bloomers"
            "panties" ]
          legwearSlot,
          [ "thighhighs"
            "thighhigh"
            "pantyhose"
            "kneehighs"
            "kneehigh"
            "socks"
            "legwear"
            "stockings"
            "leggings"
            "legwrap"
            "fishnets" ]
          shoeSlot,
          [ "footwear"
            "shoes"
            "boots"
            "sneakers"
            "loafers"
            "high_heels"
            "heels"
            "sandals"
            "mary_janes"
            "slippers" ] ]
    |> Map.map (fun _ nouns -> List.sortByDescending String.length nouns)

/// 衣服のタグの、衣服の名前と修飾の段階。
type private Garment =
    {
        Noun: string
        /// 0は色と名前だけ、1は名前の前に形の修飾を付けたもの、2は名前の後ろに着方を続けたもの。
        Stage: int
    }

/// スロットに書く衣服として、タグを衣服の名前と修飾に分ける。
/// `white_shirt`は色と名前だけ、`collared_shirt`は形の修飾、`coat_on_shoulders`は着方になる。
/// 衣服を書くスロットではないか、衣服の名前を含まないタグはNone。
let private garment (slot: string) (tag: string) : Garment option =
    Map.tryFind slot garmentNouns
    |> Option.bind (fun nouns ->
        let suffixed =
            nouns
            |> List.tryFind (fun noun ->
                tag = noun || tag.EndsWith("_" + noun, StringComparison.Ordinal))

        match suffixed with
        | Some noun ->
            let prefix = tag.Substring(0, max 0 (tag.Length - noun.Length - 1))

            Some
                { Noun = noun
                  Stage = if onlyColors prefix then 0 else 1 }
        | None ->
            nouns
            |> List.tryFind (fun noun -> tag.StartsWith(noun + "_", StringComparison.Ordinal))
            |> Option.map (fun noun -> { Noun = noun; Stage = 2 }))

/// スロットの衣服の名前を含むタグかどうか。
let private isGarmentOf (slot: string) (tag: string) : bool = Option.isSome (garment slot tag)

/// 腰に巻くベルト。胸に掛けるベルトは含めない。
let private isBelt (tag: string) : bool =
    (tag = "belt" || tag.EndsWith("_belt", StringComparison.Ordinal))
    && not (List.contains "chest" (words tag))

/// ほくろや傷のように体に付いた印の、特殊な見た目の種類。
let private markOf (tag: string) : Place =
    let tagWords = words tag

    let kind =
        if List.contains "mole" tagWords then
            moleKind
        elif
            tagWords
            |> List.exists (fun word ->
                word = "scar"
                || word.StartsWith("bandage", StringComparison.Ordinal)
                || word.StartsWith("bandaid", StringComparison.Ordinal))
        then
            woundKind
        elif tagWords |> List.exists _.Contains("tattoo", StringComparison.Ordinal) then
            tattooKind
        else
            markingKind

    ToKind(kind, None)

/// `00-attributes.md`の属性の、既定の置き場所。キーはカテゴリと属性の名前。
let private byAttribute: Map<string * string, Place> =
    Map
        [ ("髪", "髪色"), ToSlot "髪色"
          ("髪", "髪柄"), ToSlot "髪の配色"
          ("髪", "髪長"), ToSlot "髪の長さ"
          ("髪", "束ね"), ToSlot "髪型"
          ("髪", "編み"), ToSlot "髪型"
          ("髪", "前髪"), ToSlot "前髪"
          ("髪", "目にかかる髪"), ToSlot "前髪"
          ("髪", "アホ毛"), ToSlot "アホ毛"
          ("髪", "髪艶 / 質感"), ToSlot "髪質"
          ("髪", "髪飾り"), ToSlot "髪飾り"
          ("髪", "帽子・頭飾り"), ToSlot headwearSlot
          ("目", "瞳色"), ToSlot "瞳の色"
          ("目", "目の形 / 状態"), ToKind("特殊な瞳", None)
          ("顔", "眉 / まぶた"), ToSlot "目と眉の形"
          ("顔", "化粧"), ToKind("化粧とネイル", None)
          ("顔", "目元装具"), ToSlot faceGearSlot
          ("顔", "表情"), Ignored
          ("顔", "視線"), Ignored
          ("顔", "頬"), Ignored
          ("体", "体型"), ToSlot "体格"
          ("体", "胸のサイズ"), ToSlot "胸の大きさ"
          ("体", "谷間"), ToSlot "胸の露出"
          ("体", "露出"), ToSlot "胸の露出"
          ("体", "肌色"), ToSlot "肌の色"
          ("体", "有色肌"), ToKind("人外の肌", None)
          ("種族部位", "耳"), ToSlot earSlot
          ("種族部位", "偽りの耳 (衣装)"), ToSlot headGearSlot
          ("種族部位", "角"), ToSlot "角"
          ("種族部位", "翼"), ToSlot "翼"
          ("種族部位", "尾"), ToSlot "尾"
          ("種族部位", "光輪"), ToSlot "光輪"
          ("種族部位", "種族 (メタ)"), ToSlot "種族"
          ("種族部位", "牙 / 爪"), ToKind("牙", None)
          ("上衣", "襟"), ToSlot "襟"
          ("上衣", "袖"), ToSlot sleeveSlot
          ("上衣", "肩"), ToSlot "肩の小物"
          ("下衣", "下衣"), ToSlot bottomSlot
          ("レッグウェア / 靴", "レッグウェア"), ToSlot legwearSlot
          ("レッグウェア / 靴", "靴"), ToSlot shoeSlot
          ("小物 (Outfit)", "首"), ToSlot neckSlot
          ("小物 (Outfit)", "耳 (イヤリング等)"), ToSlot "耳飾り"
          ("小物 (Outfit)", "持物"), ToBelongings
          ("小物 (Outfit)", "バッグ / 腰"), ToBelongings ]

/// タグの名前で置き場所を分ける属性。キーはカテゴリと属性の名前。
let private byName: Map<string * string, string -> Place> =
    Map
        [ ("顔", "顔の刻印"), markOf
          ("体", "肌の付加"), markOf
          // `00-attributes.md`は体操服のブルマを上衣に載せているので、下衣の衣服は下衣へ移す。
          ("上衣", "上衣"),
          (fun tag -> ToSlot(if isGarmentOf bottomSlot tag then bottomSlot else topSlot))
          // `vertical-striped_coat`のように衣服の名前を含む柄は、その衣服として上衣に書く。
          ("上衣", "生地柄"),
          (fun tag -> ToSlot(if isGarmentOf topSlot tag then topSlot else patternSlot))
          ("小物 (Outfit)", "胸 / 腰"),
          (fun tag -> ToSlot(if isBelt tag then waistItemSlot else chestItemSlot))
          ("小物 (Outfit)", "腕 / 手"),
          (fun tag -> ToSlot(if isGarmentOf gloveSlot tag then gloveSlot else armItemSlot)) ]

/// 規則の中から指す置き場所。byAttributeやoverridesのように表になっていないので、validateのためにここへ並べる。
let private ruleTargets: Place list =
    [ ToSlot topSlot
      ToSlot patternSlot
      ToSlot chestItemSlot
      ToSlot backItemSlot
      ToSlot armItemSlot
      ToSlot gloveSlot
      ToSlot bottomSlot
      ToSlot waistItemSlot
      ToSlot earSlot
      ToSlot headGearSlot
      ToSlot faceGearSlot
      ToSlot headwearSlot
      ToSlot neckSlot
      ToKind(moleKind, None)
      ToKind(markingKind, None)
      ToKind(woundKind, None)
      ToKind(tattooKind, None) ]

/// 属性の既定とは別の場所へ置くタグを、手で対応付けた表。
/// テンプレートの文書に代表的な値として載っているタグは、文書の置き場所が優先されるのでここには書かない。
let private overrides: Map<string, Place> =
    Map
        [ "headphones_around_neck", ToSlot neckSlot
          "star_hat_ornament", ToSlot headwearSlot
          "hat_on_back", ToSlot backItemSlot
          "headgear", ToSlot headGearSlot
          "eyebrows_hidden_by_hair", ToSlot "前髪"
          // ミユの`leaf_on_head`と一緒に付く、頭に乗せた葉。
          "leaf", ToKind("固有の小道具", Some "頭")
          "pink_pupils", ToKind("特殊な瞳", None)
          // 目を閉じているのは表情。
          "one_eye_closed", Ignored
          "closed_eyes", Ignored
          "blush_stickers", ToKind(markingKind, Some "顔")
          // 小柄な体に大きな胸という体全体の釣り合い。
          "oppai_loli", ToSlot "体格"
          "abs", ToSlot "腹の露出"
          "ass", ToSlot "腰の露出"
          // 汗は画像ごとに変わる体の状態。
          "sweat", Ignored
          "animal_ear_headwear", ToSlot headwearSlot
          "animal_hood", ToSlot headwearSlot
          "ear_tag", ToSlot headGearSlot
          "ear_covers", ToSlot headGearSlot
          "single_head_wing", ToKind("その他の人外の部位", None)
          "winged_arms", ToKind("その他の人外の部位", None)
          "tail_ornament", ToSlot waistItemSlot
          "tail_ribbon", ToSlot waistItemSlot
          "tail_bell", ToSlot waistItemSlot
          // 尾を振っているのは動作。
          "tail_wagging", Ignored
          "ninja", ToSlot "衣装の系統"
          "policewoman", ToSlot "衣装の系統"
          "military_uniform", ToSlot "衣装の系統"
          "cycling_uniform", ToSlot "衣装の系統"
          "tour_guide", ToSlot "衣装の系統"
          "valentine", ToSlot "衣装の系統"
          "revealing_clothes", ToSlot "衣装の系統"
          "jacket_around_waist", ToSlot waistItemSlot
          "center_opening", ToSlot "胸の露出"
          "cleavage_cutout", ToSlot "胸の露出"
          "sailor_shirt", ToSlot topSlot
          "white_neckerchief", ToSlot neckSlot
          "red_neckerchief", ToSlot neckSlot
          "white_ascot", ToSlot neckSlot
          "strapless", ToSlot "胸の露出"
          "plunging_neckline", ToSlot "胸の露出"
          "side_cutout", ToSlot "胸の露出"
          "armpit_cutout", ToSlot "腕の露出"
          "single_garter_strap", ToSlot "脚の小物"
          "single_anklet", ToSlot "脚の小物"
          // 片膝を立てているのは姿勢。
          "knee_up", Ignored
          "head_scarf", ToSlot headwearSlot
          "name_tag", ToSlot chestItemSlot
          "arm_ribbon", ToSlot armItemSlot
          "handcuffs", ToBelongings ]

/// 特殊な見た目の部位を推測するための、部位とその部位を表す語。体の上から順に照合する。
let private partWords: (string * string list) list =
    [ "頭", [ "head"; "hair" ]
      "顔",
      [ "face"
        "facial"
        "eye"
        "eyes"
        "eyelashes"
        "eyebrows"
        "mouth"
        "lip"
        "lips"
        "lipstick"
        "forehead"
        "cheek"
        "nose"
        "mustache"
        "whisker"
        "freckles"
        "makeup"
        "eyeliner"
        "eyeshadow"
        "fang"
        "teeth"
        "pupils" ]
      "首", [ "neck" ]
      "肩", [ "shoulder"; "shoulders" ]
      "胸", [ "breast"; "breasts"; "chest" ]
      "背中", [ "back" ]
      "腕",
      [ "arm"
        "arms"
        "hand"
        "hands"
        "wrist"
        "finger"
        "fingers"
        "nail"
        "nails" ]
      "腹", [ "stomach"; "navel"; "belly" ]
      "腰", [ "hip"; "hips"; "waist" ]
      "脚", [ "thigh"; "leg"; "legs"; "knee" ]
      "足", [ "foot"; "feet"; "toe"; "toes"; "ankle" ] ]

/// タグの名前から、そのタグが付いている部位を推測する。
let private inferPart (tag: string) : string option =
    let tagWords = words tag

    partWords
    |> List.tryFind (fun (_, keys) -> keys |> List.exists (fun key -> List.contains key tagWords))
    |> Option.map fst

/// 特殊な見た目のタグを書く部位。
/// 種類の部位が1つに決まっていればその部位、
/// そうでなければ表に書いた部位か、タグの名前から推測した部位にする。
let private partOf (kind: Kind) (given: string option) (tag: string) : string =
    let guessed = given |> Option.orElseWith (fun () -> inferPart tag)

    match kind.Location with
    | Among [ only ] -> only
    | Among parts ->
        match guessed |> Option.filter (fun part -> List.contains part parts), parts with
        | Some part, _ -> part
        | None, first :: _ -> first
        | None, [] -> wholePart
    | EachPart -> guessed |> Option.defaultValue wholePart

/// 置き場所の名前が文書に無ければ、その説明。
let private unknownName (template: Template) (place: Place) : string option =
    match place with
    | ToSlot slot when Option.isNone (tryFindSlot template slot) -> Some $"スロット「%s{slot}」"
    | ToKind(kind, _) when Option.isNone (tryFindKind template kind) -> Some $"特殊な見た目の種類「%s{kind}」"
    | ToSlot _
    | ToKind _
    | ToBelongings
    | Ignored -> None

let private destinationOf (template: Template) (tag: string) (place: Place) : Destination =
    let missing (name: string) : Destination =
        raise (TemplateError $"「%s{tag}」を置く%s{name}がありません")

    match place with
    | ToSlot slot ->
        match tryFindSlot template slot with
        | Some _ -> Generic slot
        | None -> missing $"スロット「%s{slot}」"
    | ToKind(name, given) ->
        match tryFindKind template name with
        | Some kind -> Special(name, partOf kind given tag)
        | None -> missing $"特殊な見た目の種類「%s{name}」"
    | ToBelongings -> Belonging
    | Ignored -> Excluded

/// テンプレートの文書に代表的な値として載っているタグの置き場所。
let private examplesOf (template: Template) : Map<string, Place> =
    [ for slot in template.Slots do
          for tag in slot.Examples -> tag, ToSlot slot.Name
      for kind in template.Kinds do
          for tag in kind.Examples -> tag, ToKind(kind.Name, None) ]
    |> Map.ofList

/// `00-attributes.md`の属性から決まる置き場所。カテゴリまでしか決まっていなければNone。
let private attributePlace (target: Target) (tag: string) : Place option =
    target.Attribute
    |> Option.bind (fun name ->
        let key = target.Category, name

        match Map.tryFind key byName with
        | Some rule -> Some(rule tag)
        | None -> Map.tryFind key byAttribute)

/// コードに書いた置き場所の表が、テンプレートの文書と`00-attributes.md`に食い違わないかを確かめる。
/// 食い違っていれば、全ての食い違いを並べたTemplateErrorを送出する。
let validate (template: Template) (schema: Schema) : unit =
    let examples = examplesOf template

    let problems =
        [ for target in schema.Order do
              match target.Attribute with
              | Some name when
                  not (
                      Map.containsKey (target.Category, name) byAttribute
                      || Map.containsKey (target.Category, name) byName
                  )
                  ->
                  yield $"00-attributes.mdの属性「%s{target.Category} / %s{name}」の置き場所が決まっていません"
              | Some _
              | None -> ()

          for place in List.ofSeq byAttribute.Values @ List.ofSeq overrides.Values @ ruleTargets do
              match unknownName template place with
              | Some name -> yield $"コードの表が指す%s{name}が文書にありません"
              | None -> ()

          for tag in overrides.Keys do
              if examples.ContainsKey tag then
                  yield $"「%s{tag}」は文書の代表的な値に載っているので、コードの表から外してください"

          for part in wholePart :: List.map fst partWords do
              if not (List.contains part template.Parts) then
                  yield $"部位「%s{part}」が汎用テンプレートにありません" ]

    match problems with
    | [] -> ()
    | problems -> raise (TemplateError(String.concat "; " problems))

/// 付け耳の印になるタグ。これがある衣装の獣耳のタグは、付け耳の形を表す。
let private fakeEarMarks: Set<string> =
    set
        [ "fake_animal_ears"
          "fake_bunny_ears"
          "animal_ear_headphones"
          "cat_ear_headphones" ]

/// 付け耳があっても、体の耳として残す耳のタグ。
let private bodyEars: Set<string> = set [ "pointy_ears" ]

/// 付け耳がある衣装の獣耳のタグを、頭の装着物へ移す。
let private moveFakeEars (placed: Placed list) : Placed list =
    if placed |> List.exists (fun item -> fakeEarMarks.Contains item.Tag) then
        placed
        |> List.map (fun item ->
            match item.Destination with
            | Generic slot when slot = earSlot && not (bodyEars.Contains item.Tag) ->
                { item with
                    Destination = Generic headGearSlot }
            | _ -> item)
    else
        placed

/// 身に着ける位置を表すタグと、そのタグがある時に移す衣服。
type private Position =
    {
        /// 位置を表すタグ。
        Mark: string
        /// 移す衣服が既定で置かれるスロット。
        From: string
        /// 移す衣服のタグが含む語。
        Words: string list
        /// 移し先のスロット。
        To: string
    }

let private positions: Position list =
    [ { Mark = "eyewear_on_head"
        From = faceGearSlot
        Words = [ "glasses"; "sunglasses"; "eyewear"; "goggles" ]
        To = headGearSlot }
      { Mark = "goggles_on_head"
        From = faceGearSlot
        Words = [ "goggles" ]
        To = headGearSlot }
      { Mark = "hat_on_back"
        From = headwearSlot
        Words = [ "hat"; "cap"; "beret"; "beanie"; "headwear" ]
        To = backItemSlot }
      { Mark = "hood_down"
        From = headwearSlot
        Words = [ "hood" ]
        To = backItemSlot }
      { Mark = "headphones_around_neck"
        From = headGearSlot
        Words = [ "headphones" ]
        To = neckSlot } ]

/// 位置を表すタグがある衣装の衣服を、その位置のスロットへ移す。
let private moveByPosition (placed: Placed list) : Placed list =
    let tags = placed |> List.map _.Tag |> set
    let active = positions |> List.filter (fun position -> tags.Contains position.Mark)

    placed
    |> List.map (fun item ->
        let tagWords = words item.Tag

        let moved =
            active
            |> List.tryFind (fun position ->
                item.Destination = Generic position.From
                && position.Words |> List.exists (fun word -> List.contains word tagWords))

        match moved with
        | Some position ->
            { item with
                Destination = Generic position.To }
        | None -> item)

/// 色だけを添えるタグの語。`red_ribbon`は、同じ衣装に`hair_ribbon`があればその髪のリボンの色を表す。
let private attachableNouns: string list = [ "ribbon"; "bow"; "flower" ]

/// 色だけを添えるタグなら、その語。`ribbon`や`red_ribbon`。
let private attachableNoun (tag: string) : string option =
    attachableNouns
    |> List.tryFind (fun noun ->
        tag = noun
        || (tag.EndsWith("_" + noun, StringComparison.Ordinal)
            && onlyColors (tag.Substring(0, tag.Length - noun.Length - 1))))

/// 色だけを添えるタグを、同じ語で終わる同じ衣装のタグと同じスロットへ寄せる。
/// 寄せ先の候補が複数あれば、テンプレートで上にあるスロットにする。
let private attach (template: Template) (placed: Placed list) : Placed list =
    let order (slot: string) : int =
        template.Slots
        |> List.tryFindIndex (fun known -> known.Name = slot)
        |> Option.defaultValue Int32.MaxValue

    placed
    |> List.map (fun item ->
        match item.Destination, attachableNoun item.Tag with
        | Generic _, Some noun ->
            let anchors =
                placed
                |> List.choose (fun other ->
                    match other.Destination with
                    | Generic slot when
                        other.Tag.EndsWith("_" + noun, StringComparison.Ordinal)
                        && Option.isNone (attachableNoun other.Tag)
                        ->
                        Some slot
                    | _ -> None)

            match List.sortBy order anchors with
            | slot :: _ -> { item with Destination = Generic slot }
            | [] -> item
        | _ -> item)

/// 腕の装身具の、上腕から数えた位置。
let private armPosition (tag: string) : int =
    let has (word: string) : bool =
        tag.Contains(word, StringComparison.Ordinal)

    if has "wrist" || has "bracelet" || has "watch" || has "cuff" then
        3
    elif has "warmer" || has "guard" || has "bracer" then
        2
    elif has "elbow" then
        1
    elif has "arm" then
        0
    else
        4

/// 書く順に並べる。
/// スロットと特殊な見た目と持ち物はテンプレートの順にし、その中は記述の順を基本にする。
let private arrange (template: Template) (placed: Placed list) : Placed list =
    let position (items: string list) (item: string) : int =
        items
        |> List.tryFindIndex (fun known -> known = item)
        |> Option.defaultValue (List.length items)

    let slotNames = template.Slots |> List.map _.Name
    let kindNames = template.Kinds |> List.map _.Name

    /// 同じスロットの同じ衣服のタグが、最初に現れた位置。
    let firstOfNoun: Map<string * string, int> =
        placed
        |> List.choose (fun item ->
            match item.Destination with
            | Generic slot ->
                garment slot item.Tag
                |> Option.map (fun found -> (slot, found.Noun), item.Index)
            | _ -> None)
        |> List.groupBy fst
        |> List.map (fun (key, found) -> key, found |> List.map snd |> List.min)
        |> Map.ofList

    let key (item: Placed) : int list =
        match item.Destination with
        | Generic slot ->
            let within =
                match garment slot item.Tag with
                | Some found ->
                    let layer =
                        if slot = topSlot then
                            Map.tryFind found.Noun topLayers |> Option.defaultValue unknownLayer
                        else
                            0

                    [ layer; firstOfNoun[(slot, found.Noun)]; found.Stage ]
                | None when slot = topSlot -> [ unknownLayer; item.Index; 0 ]
                | None when slot = armItemSlot -> [ armPosition item.Tag; item.Index; 0 ]
                | None -> [ 0; item.Index; 0 ]

            [ 0; position slotNames slot ] @ within @ [ item.Index ]
        | Special(kind, part) ->
            [ 1; position template.Parts part; position kindNames kind; item.Index ]
        | Belonging -> [ 2; item.Index ]
        | Excluded -> [ 3; item.Index ]
        | Unplaced -> [ 4; item.Index ]

    List.sortBy key placed

/// 衣装1つ分のタグの置き場所を決めて、書く順に並べる。
/// タグは出所の記述の順に渡し、`00-attributes.md`の属性はresolverで引き直す。
let place (template: Template) (resolver: Resolution.Resolver) (tags: string list) : Placed list =
    let examples = examplesOf template

    tags
    |> List.mapi (fun index tag ->
        let target =
            match Resolution.resolve resolver tag with
            | Resolution.Look(_, target, _) -> Some target
            | Resolution.Trigger _
            | Resolution.Meta _ -> None

        let found =
            Map.tryFind tag examples
            |> Option.orElse (Map.tryFind tag overrides)
            |> Option.orElseWith (fun () ->
                target |> Option.bind (fun target -> attributePlace target tag))

        { Tag = tag
          Index = index
          Destination =
            found |> Option.map (destinationOf template tag) |> Option.defaultValue Unplaced })
    |> moveFakeEars
    |> moveByPosition
    |> attach template
    |> arrange template

/// 上衣に、上下が一続きになった衣服があるかどうか。
let coversLowerBody (placed: Placed list) : bool =
    placed
    |> List.exists (fun item ->
        item.Destination = Generic topSlot
        && garment topSlot item.Tag
           |> Option.exists (fun found -> onePieceNouns.Contains found.Noun))
