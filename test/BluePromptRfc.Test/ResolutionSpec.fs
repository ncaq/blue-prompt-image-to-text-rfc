module BluePromptRfc.Test.ResolutionSpec

open Xunit
open BluePromptRfc.Attributes
open BluePromptRfc.Resolution

let private hairColor = attribute Identity "髪" "髪色"

let private resolver: Resolver =
    { Schema =
        { Order = [ hairColor ]
          Values = Map [ "black_hair", hairColor ] }
      Wd14Category = Map [ "indoors", "background"; "red_choker", "jewelry" ] }

[<Fact>]
let ``トリガータグは衣装のトリガーになる`` () =
    Assert.Equal(Trigger "hina_(blue_archive)", resolve resolver "hina_(blue_archive)")

[<Theory>]
[<InlineData("1girl")>]
[<InlineData("SOLO")>]
[<InlineData("official_alternate_costume")>]
[<InlineData("standing")>]
let ``見た目ではないメタタグは除く`` (tag: string) =
    Assert.Equal(Meta None, resolve resolver tag)

[<Fact>]
let ``文書の値は属性まで決まる`` () =
    Assert.Equal(Look("black_hair", hairColor, None), resolve resolver "black_hair")

[<Fact>]
let ``手で対応付けたタグは属性まで決まる`` () =
    Assert.Equal(Look("braid", attribute Identity "髪" "編み", None), resolve resolver "braid")

[<Fact>]
let ``WD14が見た目ではないカテゴリへ入れているタグは除く`` () =
    Assert.Equal(Meta None, resolve resolver "indoors")

[<Fact>]
let ``WD14のカテゴリからはカテゴリまで決まる`` () =
    Assert.Equal(
        Look("red_choker", category Outfit "小物 (Outfit)", None),
        resolve resolver "red_choker"
    )

[<Fact>]
let ``どの辞書にも無いタグは名前から推測する`` () =
    Assert.Equal(
        Look("mystery_hairpiece", category Identity "髪", None),
        resolve resolver "mystery_hairpiece"
    )

[<Fact>]
let ``壊れたトークンは直して注記を残す`` () =
    Assert.Equal(
        Look("habit", residual["habit"], Some "hab -> habit (truncated)"),
        resolve resolver "hab"
    )

[<Fact>]
let ``直せない壊れたトークンは注記を残して除く`` () =
    Assert.Equal(Meta(Some "j (1-char fragment, dropped)"), resolve resolver "j")

[<Fact>]
let ``繋がって壊れたトークンの注記は繋がる前の並びを見せる`` () =
    Assert.Equal(
        "absurdresrown_pantyhose -> absurdres + brown_pantyhose (run-on)",
        dirtNote "absurdresrown_pantyhose" dirt["absurdresrown_pantyhose"]
    )

[<Fact>]
let ``手で対応付けた表に同じタグが2回載っていない`` () =
    // 同じタグが2つの置き場所に載っていると、後ろのものが黙って勝ってしまう。
    Assert.Equal(residualGroups |> List.sumBy (snd >> List.length), Map.count residual)

[<Theory>]
[<InlineData("odd_hair_thing", "髪")>]
[<InlineData("glowing_eye", "体")>]
let ``guessTargetは人物に固有の見た目らしいタグをIdentityへ置く`` (tag: string, expected: string) =
    Assert.Equal(category Identity expected, guessTarget tag)

[<Fact>]
let ``guessTargetはそれ以外のタグを上衣へ置く`` () =
    Assert.Equal(category Outfit "上衣", guessTarget "plain_thing")
