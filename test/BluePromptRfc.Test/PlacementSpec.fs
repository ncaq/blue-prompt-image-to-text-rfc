module BluePromptRfc.Test.PlacementSpec

open System
open Xunit
open BluePromptRfc
open BluePromptRfc.Attributes
open BluePromptRfc.Placement
open BluePromptRfc.Template

let private slot (part: string) (name: string) (examples: string list) : Slot =
    { Part = part
      Name = name
      Division = Worn
      Requirement = WhenApplicable
      Examples = examples }

/// テストに使うスロットだけを持つ枠。
let private template: Template =
    { Parts = [ "全体"; "頭"; "顔"; "首"; "肩"; "胸"; "背中"; "腕"; "腹"; "腰"; "脚"; "足" ]
      Slots =
        [ slot "全体" "体格" []
          slot "全体" "衣装の系統" [ "serafuku" ]
          slot "頭" "髪色" []
          slot "頭" "耳" []
          slot "頭" "かぶり物" []
          slot "頭" "髪飾り" [ "hair_ribbon" ]
          slot "頭" "頭の装着物" [ "fake_animal_ears"; "eyewear_on_head" ]
          slot "顔" "顔の装着物" [ "sunglasses" ]
          slot "首" "首元" [ "neck_ribbon" ]
          slot "胸" "上衣" []
          slot "胸" "胸の小物" []
          slot "腕" "袖" []
          slot "腕" "腕の装身具" []
          slot "腕" "手袋" []
          slot "腰" "下衣" []
          slot "腰" "腰の小物" [] ]
      Kinds =
        [ { Name = "ほくろ"
            Location = EachPart
            Division = Innate
            Examples = [] }
          { Name = "化粧とネイル"
            Location = Among [ "顔"; "腕" ]
            Division = Worn
            Examples = [ "black_nails" ] } ] }

let private top = attribute Outfit "上衣" "上衣"

let private resolver: Resolution.Resolver =
    { Schema =
        { Order = []
          Values =
            Map
                [ "black_hair", attribute Identity "髪" "髪色"
                  "cat_ears", attribute Identity "種族部位" "耳"
                  "pointy_ears", attribute Identity "種族部位" "耳"
                  "grin", attribute Identity "顔" "表情"
                  "mole_under_eye", attribute Identity "顔" "顔の刻印"
                  "black_gloves", attribute Outfit "小物 (Outfit)" "腕 / 手"
                  "wrist_cuffs", attribute Outfit "小物 (Outfit)" "腕 / 手"
                  "armband", attribute Outfit "小物 (Outfit)" "腕 / 手"
                  "belt", attribute Outfit "小物 (Outfit)" "胸 / 腰"
                  "red_ribbon", attribute Outfit "小物 (Outfit)" "胸 / 腰"
                  "white_shirt", top
                  "collared_shirt", top
                  "black_dress", top
                  "black_coat", top
                  "coat_on_shoulders", top
                  "blue_buruma", top
                  "long_sleeves", attribute Outfit "上衣" "袖"
                  "sleeves_past_wrists", attribute Outfit "上衣" "袖" ] }
      Wd14Category = Map [ "red_choker", "jewelry" ] }

/// タグを並べた順に置いて、タグと置き場所の組を書く順に返す。
let private placeAll (tags: string list) : (string * Destination) list =
    place template resolver tags
    |> List.map (fun placed -> placed.Tag, placed.Destination)

/// タグを1つだけ置いた時の置き場所。
let private destination (tag: string) : Destination =
    match placeAll [ tag ] with
    | [ _, found ] -> found
    | other -> failwith $"%A{other}"

[<Fact>]
let ``文書の代表的な値に載っているタグは、そのスロットに置く`` () =
    Assert.Equal(Generic "衣装の系統", destination "serafuku")

[<Fact>]
let ``属性からスロットが決まる`` () =
    Assert.Equal(Generic "髪色", destination "black_hair")

[<Fact>]
let ``手で対応付けた表のタグは、属性とは別のスロットにも置く`` () =
    Assert.Equal(Generic "体格", destination "oppai_loli")

[<Theory>]
[<InlineData("black_gloves", "手袋")>]
[<InlineData("wrist_cuffs", "腕の装身具")>]
[<InlineData("belt", "腰の小物")>]
[<InlineData("red_ribbon", "胸の小物")>]
// `00-attributes.md`が上衣に載せている下衣の衣服は下衣に置く。
[<InlineData("blue_buruma", "下衣")>]
let ``属性の中でもタグの名前でスロットを分ける`` (tag: string) (expected: string) =
    Assert.Equal(Generic expected, destination tag)

[<Fact>]
let ``見た目ではない表情のタグは書かない`` () =
    Assert.Equal(Excluded, destination "grin")

[<Fact>]
let ``カテゴリまでしか決まらないタグは置き場所を決めない`` () =
    Assert.Equal(Unplaced, destination "red_choker")

[<Fact>]
let ``特殊な見た目の部位はタグの名前から推測する`` () =
    Assert.Equal(Special("ほくろ", "顔"), destination "mole_under_eye")
    // 文書の代表的な値に載っている特殊な見た目も、種類が書ける部位の中から推測する。
    Assert.Equal(Special("化粧とネイル", "腕"), destination "black_nails")

[<Fact>]
let ``上衣は内側から外側へ重ねる順に、同じ衣服は色と名前だけのタグを先に並べる`` () =
    let tags =
        [ "coat_on_shoulders"
          "collared_shirt"
          "black_coat"
          "black_dress"
          "white_shirt" ]

    Assert.Equal<string list>(
        [ "white_shirt"
          "collared_shirt"
          "black_dress"
          "black_coat"
          "coat_on_shoulders" ],
        placeAll tags |> List.map fst
    )

[<Fact>]
let ``スロットはテンプレートの順に並べ、袖は修飾を先に着方を後にする`` () =
    Assert.Equal<(string * Destination) list>(
        [ "black_hair", Generic "髪色"
          "white_shirt", Generic "上衣"
          "long_sleeves", Generic "袖"
          "sleeves_past_wrists", Generic "袖" ],
        placeAll [ "sleeves_past_wrists"; "white_shirt"; "long_sleeves"; "black_hair" ]
    )

[<Fact>]
let ``腕の装身具は上腕から手首へ並べる`` () =
    Assert.Equal<string list>(
        [ "armband"; "wrist_cuffs" ],
        placeAll [ "wrist_cuffs"; "armband" ] |> List.map fst
    )

[<Fact>]
let ``付け耳がある衣装の獣耳は頭の装着物に置く`` () =
    Assert.Equal<(string * Destination) list>(
        [ "pointy_ears", Generic "耳"
          "cat_ears", Generic "頭の装着物"
          "fake_animal_ears", Generic "頭の装着物" ],
        placeAll [ "cat_ears"; "pointy_ears"; "fake_animal_ears" ]
    )

[<Fact>]
let ``頭に上げた眼鏡は頭の装着物に置く`` () =
    Assert.Equal<(string * Destination) list>(
        [ "sunglasses", Generic "頭の装着物"; "eyewear_on_head", Generic "頭の装着物" ],
        placeAll [ "sunglasses"; "eyewear_on_head" ]
    )

[<Fact>]
let ``色だけのリボンは同じ衣装のリボンと同じスロットに寄せる`` () =
    Assert.Equal(Generic "髪飾り", placeAll [ "hair_ribbon"; "red_ribbon" ] |> List.last |> snd)
    Assert.Equal(Generic "首元", placeAll [ "neck_ribbon"; "red_ribbon" ] |> List.last |> snd)

[<Fact>]
let ``寄せ先の候補が複数あればテンプレートで上のスロットにする`` () =
    let placed = placeAll [ "neck_ribbon"; "hair_ribbon"; "red_ribbon" ]
    Assert.Contains(("red_ribbon", Generic "髪飾り"), placed)

[<Fact>]
let ``上衣に一続きの衣服があれば下衣が無くてもよい`` () =
    Assert.True(coversLowerBody (place template resolver [ "black_dress" ]))
    Assert.False(coversLowerBody (place template resolver [ "white_shirt" ]))

[<Fact>]
let ``validateはテンプレートに無いスロットを指す表と、置き場所の無い属性を知らせる`` () =
    let schema: Schema =
        { Order = [ attribute Identity "髪" "髪の太さ" ]
          Values = Map.empty }

    let error = Assert.Throws<TemplateError>(fun () -> validate template schema)

    Assert.Contains("髪 / 髪の太さ", error.reason, StringComparison.Ordinal)
    // テストの枠には靴のスロットが無い。
    Assert.Contains("スロット「靴」", error.reason, StringComparison.Ordinal)
