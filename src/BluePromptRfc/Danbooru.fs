/// danbooruのタグ検索による語彙の収集と、属性値の実在の確認。
///
/// danbooruにはタグの親子階層が無いため、
/// 親のタグから子のタグを辿る代わりに、
/// `*_hair`や`*_eyes`のようなワイルドカードで語彙を集める。
module BluePromptRfc.Danbooru

open System
open System.Text.Json
open System.Threading.Tasks

/// タグ検索が返すタグ。
type Tag =
    {
        Id: int
        Name: string
        /// このタグが付いた投稿の件数。
        PostCount: int
        /// タグのカテゴリ番号。0がgeneral。
        Category: int
        IsDeprecated: bool
    }

/// 属性値がdanbooruのタグとして実在するかを確かめた結果。
type Validation =
    {
        /// 値が属する属性の名前。
        Attribute: string
        /// 見つかったタグ。danbooruに無い値はNone。
        Tag: Tag option
    }

/// `data/danbooru_tags.json`の中身。
type Vocabulary =
    {
        /// カテゴリごとの、投稿の件数の多い順に並べたタグ名。
        Categories: Map<string, string list>
        /// `00-attributes.md`の属性値ごとの実在の確認の結果。
        AttributeValues: Map<string, Validation>
    }

/// あるタグの投稿に、一緒に付いている一般タグの頻度。
type Profile =
    {
        /// 調べたタグ。
        Tag: string
        /// このタグが付いた投稿の件数。
        PostCount: int
        /// 一緒に付いている一般タグと、このタグの投稿のうちそのタグも付いている割合。
        Frequencies: Map<string, float>
    }

/// 1回の検索で取得する件数。
[<Literal>]
let private pageLimit = 200

/// 1つのパターンで辿るページ数の上限。
[<Literal>]
let private maxPages = 3

/// 語彙を集めるカテゴリと、空白で区切ったワイルドカードのパターン。
let categoryPatterns: (string * string list) list =
    [ "hair", "*_hair hair_*"
      "eye", "*_eye *_eyes"
      "face", "face_* *_face mole* scar* freckle* freckles"
      "facial_marking", "*_marking forehead_*"
      "expression",
      """
      *smile *grin *laugh *frown *scared *surprise *shy *angry *sad *sleep *panting *mouth
      *tongue *teeth *drool
      """
      "gaze", "looking_*"
      "body", "body_* tall* short* small_* large_* fat* thin*"
      "breast", "*_breast *_buttock"
      "skin", "skin_* pale_* tan*"
      "hair_style",
      """
      *ponytail* *twintail* *twin_tail* *bun* *braid* *bang* *ahoge* updo* half_* tied_*
      bob_* *updo ahoge
      """
      "hair_ornament",
      """
      hair_ornament* hair_ribbon* hair_bow* hair_flower* hair_bead* hairpin* headband*
      hair_tie* *scrunchie hair_bobble* hair_stick* hair_bell* *hair_ornament hair_wreath*
      hair_tube* leaf_on_head
      """
      "headwear", "hat* *cap headwear* hood* tiara crown* circlet diadem laurel_crown wimple*"
      "eyewear",
      "glasses* eyewear* sunglass* goggle* eye_mask* domino_mask* mask* eyepatch headset*"
      "ear", "*_ear *_ears"
      "tail", "*_tail *_tail* animal_tail"
      "horn", "*horn* demon_horn*"
      "wing", "*wing*"
      "species", "demon_* angel_* dragon_* fairy* vampire* ghost_* mermaid* elf_* nymph* chibi"
      "clothing_top",
      """
      shirt* blouse* jacket* coat* sweater* hoodie* dress* one_piece* bodice* vest*
      cardigan* camisole* off_shoulder turtleneck* crop_top*
      """
      "clothing_bottom", "skirt* pant* shorts* leggings stocking* thighhigh* sock* garter* diaper"
      "uniform", "uniform* serafuku* sailor_* military_* student_uniform* school_uniform*"
      "shoes", "shoe* *boots *heels slipper* sandals*"
      "accessory",
      """
      accessor* jewel* necklace* choker* necktie* ribbon* bangle* bracelet* earring* ring*
      brooch* pin_ badge
      """
      "glove", "glove* *mitten"
      "scarf", "scarf* cape* cloak*"
      "makeup", "makeup* lipstick* *lip* eyeliner* eyeshadow* eyelash*"
      "hair_color_extra", "multicolor* gradient* rainbow_* ombré* colored_*"
      "mark", "tattoo* whisker*" ]
    |> List.map (fun (category, patterns) -> category, Str.words patterns)

/// タグ検索の取得先。
let endpoint: Http.Endpoint =
    { Http.endpoint "https://danbooru.donmai.us/" with
        RetryDelays = [ 3.; 6.; 9. ] |> List.map TimeSpan.FromSeconds
        // 匿名アクセスのレート制限を超えないための間隔。
        Interval = TimeSpan.FromSeconds 0.55 }

let private tagOf (raw: JsonElement) : Tag =
    { Id = raw.GetProperty("id").GetInt32()
      Name = raw.GetProperty("name").GetString()
      PostCount = raw.GetProperty("post_count").GetInt32()
      Category = raw.GetProperty("category").GetInt32()
      IsDeprecated = raw.GetProperty("is_deprecated").GetBoolean() }

/// 名前がパターンに一致するタグを、投稿の件数の多い順に検索する。
/// タグ検索の`search[name_matches]`はSQLのLIKEに当たるワイルドカードの照合。
let private search
    (endpoint: Http.Endpoint)
    (limit: int)
    (offset: int)
    (hideEmpty: bool)
    (pattern: string)
    : Task<Tag list> =
    Http.get
        (JsonCodec.deserialize<JsonElement>
         >> _.EnumerateArray()
         >> Seq.map tagOf
         >> List.ofSeq)
        endpoint
        "tags.json"
        ([ "search[name_matches]", pattern
           "search[order]", "count"
           "limit", $"%d{limit}"
           "offset", $"%d{offset}" ]
         @ (if hideEmpty then [ "search[hide_empty]", "true" ] else []))

/// パターンに一致するタグを、ページが埋まっている限りmaxPagesページまで辿る。
/// 再帰関数をtaskの中へ置くとステートマシンを静的にコンパイルできなくなるため、モジュールの直下に置く。
let rec private searchPages
    (endpoint: Http.Endpoint)
    (pattern: string)
    (page: int)
    : Task<Tag list> =
    task {
        let! tags = search endpoint pageLimit (page * pageLimit) true pattern

        if List.length tags < pageLimit || page + 1 = maxPages then
            return tags
        else
            do! Http.pause endpoint
            let! rest = searchPages endpoint pattern (page + 1)
            return tags @ rest
    }

/// どれかのパターンに一致するタグ名を、重複を除いて投稿の件数の多い順に並べる。
let fetchCategory (endpoint: Http.Endpoint) (patterns: string list) : Task<string list> =
    task {
        let! pages =
            patterns
            |> Http.sequential endpoint (fun pattern -> searchPages endpoint pattern 0)

        return
            pages
            |> List.concat
            |> List.distinctBy _.Name
            |> List.sortByDescending _.PostCount
            |> List.map _.Name
    }

/// 属性値がタグとして実在するかを確かめる。
/// 投稿が1件も無いタグも実在するものとして数えるため、空のタグも隠さず検索する。
let validate
    (endpoint: Http.Endpoint)
    (value: string, target: Attributes.Target)
    : Task<string * Validation> =
    task {
        let! tags = search endpoint 1 0 false value

        return
            value,
            { Attribute = target.Attribute |> Option.defaultValue target.Category
              Tag = List.tryHead tags }
    }

/// 1つのタグについて取得する、一緒に付いているタグの件数。
[<Literal>]
let private relatedLimit = 200

/// タグの投稿に一緒に付いている一般タグを、頻度の高いものから取得する。
/// 関連タグのAPIは、投稿の標本の中での共起を数えて返す。
let fetchProfile (endpoint: Http.Endpoint) (tag: string) : Task<Profile> =
    task {
        let! response =
            Http.get
                JsonCodec.deserialize<JsonElement>
                endpoint
                "related_tag.json"
                [ "search[query]", tag
                  "search[category]", "general"
                  "limit", $"%d{relatedLimit}" ]

        return
            { Tag = tag
              PostCount = response.GetProperty("post_count").GetInt32()
              Frequencies =
                response.GetProperty("related_tags").EnumerateArray()
                |> Seq.map (fun related ->
                    related.GetProperty("tag").GetProperty("name").GetString(),
                    related.GetProperty("frequency").GetDouble())
                |> Map.ofSeq }
    }

/// カテゴリごとの語彙を集め、属性の値リストの全ての値の実在を確かめる。
let fetchVocabulary
    (endpoint: Http.Endpoint)
    (categoryPatterns: (string * string list) list)
    (schema: Attributes.Schema)
    : Task<Vocabulary> =
    task {
        let! categories =
            categoryPatterns
            |> Http.sequential endpoint (fun (category, patterns) ->
                task {
                    let! names = fetchCategory endpoint patterns
                    let top = names |> List.truncate 5 |> String.concat ", "
                    printfn $"  %-18s{category} %4d{List.length names} tags  top: %s{top}"
                    return category, names
                })

        printfn $"validating %d{Map.count schema.Values} attribute values from 00-attributes.md"

        let! validations =
            schema.Values |> Map.toList |> Http.sequential endpoint (validate endpoint)

        for value, validation in validations do
            if Option.isNone validation.Tag then
                printfn $"    MISSING [%s{validation.Attribute}] %s{value}"

        return
            { Categories = Map.ofList categories
              AttributeValues = Map.ofList validations }
    }
