module BluePromptRfc.Test.CharacterListSpec

open Xunit
open BluePromptRfc.CharacterList

let private body =
    String.concat
        "\r\n"
        [ "h3#feds. General Student Council"
          "* [[Rin (Blue Archive)|Nanagami Rin]] / 七神 リン"
          "h5#foreclosure. [[Foreclosure Task Force (blue archive)|]] [tn]note[/tn]"
          "* [[Hoshino (Blue Archive)|]] / 小鳥遊 ホシノ"
          "* [[Pandemonium Society Member (blue archive)|]]"
          "Some prose line"
          "h3#abydos. Abydos"
          "* [[Hoshino (Blue Archive)|Takanashi Hoshino]]" ]

[<Fact>]
let ``headingTitleは訳注とリンクの記法を取り除く`` () =
    Assert.Equal("Foo (blue archive)", headingTitle " [[Foo (blue archive)|]] [tn]x[/tn] ")
    Assert.Equal("Plain", headingTitle "Plain")

[<Fact>]
let ``parseは見出しの学校と部活を付けてキャラクターを読む`` () =
    Assert.Equal<Entry list>(
        [ { School = Some "General Student Council"
            Section = None
            Tag = "Rin (Blue Archive)"
            Display = Some "Nanagami Rin"
            Japanese = Some "七神 リン" }
          { School = Some "General Student Council"
            Section = Some "Foreclosure Task Force (blue archive)"
            Tag = "Hoshino (Blue Archive)"
            Display = None
            Japanese = Some "小鳥遊 ホシノ" }
          { School = Some "General Student Council"
            Section = Some "Foreclosure Task Force (blue archive)"
            Tag = "Pandemonium Society Member (blue archive)"
            Display = None
            Japanese = None }
          // 学校の見出しで部活は外れる。
          { School = Some "Abydos"
            Section = None
            Tag = "Hoshino (Blue Archive)"
            Display = Some "Takanashi Hoshino"
            Japanese = None } ],
        parse body
    )

[<Fact>]
let ``dedupeは同じタグの最初の1件を残す`` () =
    let unique = dedupe (parse body)

    Assert.Equal<string list>(
        [ "Rin (Blue Archive)"
          "Hoshino (Blue Archive)"
          "Pandemonium Society Member (blue archive)" ],
        unique |> List.map _.Tag
    )

    Assert.Equal(Some "General Student Council", unique[1].School)
