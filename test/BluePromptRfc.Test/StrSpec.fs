module BluePromptRfc.Test.StrSpec

open Xunit
open BluePromptRfc

[<Theory>]
[<InlineData("Hina (Blue Archive)", "hina")>]
[<InlineData("hina (blue archive)", "hina")>]
[<InlineData("hina_(blue_archive)", "hina")>]
[<InlineData("Kisaki (blue_archive)", "kisaki")>]
// 全角括弧(U+FF08とU+FF09)で書かれた接尾辞。
[<InlineData("Hoshino \uFF08Blue Archive\uFF09", "hoshino")>]
[<InlineData("Pandemonium Society Member (blue archive)", "pandemonium_society_member")>]
[<InlineData("Sensei", "sensei")>]
let ``baseTagはキャラクターのタグを基底名へ揃える`` (tag: string, expected: string) =
    Assert.Equal(expected, Str.baseTag tag)

[<Fact>]
let ``stripHtmlはタグと実体参照を空白へ置き換える`` () =
    Assert.Equal(" a b c ", Str.stripHtml "<p>a&amp;b&#39;c</p>")

[<Fact>]
let ``squashは空白の連なりを1つへ潰して前後を落とす`` () =
    Assert.Equal("a b", Str.squash "  a \n\t b  ")

[<Fact>]
let ``wordsは空白で区切って空の語を作らない`` () =
    Assert.Equal<string list>([ "a"; "b"; "c" ], Str.words "  a b\n\tc ")

[<Fact>]
let ``splitTrimmedは前後の空白を落として空の項目を除く`` () =
    Assert.Equal<string list>(
        [ "long hair"; "horns" ],
        Str.splitTrimmed [| ',' |] "long hair, horns ,"
    )

[<Fact>]
let ``cjkRunsはかなと漢字の連なりを前から取り出す`` () =
    Assert.Equal<string list>([ "空崎"; "ヒナ" ], Str.cjkRuns "Sorasaki 空崎 ヒナ (-)")
