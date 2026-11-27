module BluePromptRfc.Test.SlotCoverageSpec

open Xunit
open BluePromptRfc

let private profile
    (tag: string)
    (postCount: int)
    (frequencies: (string * float) list)
    : Danbooru.Profile =
    { Tag = tag
      PostCount = postCount
      Frequencies = Map frequencies }

let private profiles: Danbooru.Profile list =
    [ profile
          "hina_(blue_archive)"
          5000
          [ "1girl", 0.9
            "long_hair", 0.8
            "horns", 0.7
            "demon_horns", 0.5
            // 頻度が低いタグは、衣装違いなどで時々付くだけなので特徴に数えない。
            "wings", 0.2 ]
      profile
          "hoshino_(blue_archive)"
          4000
          [ "1girl", 0.9; "long_hair", 0.6; "fake_horns", 0.9; "fang", 0.4 ]
      // 投稿が少ないキャラクターは頻度が安定しないので対象にしない。
      profile "rare_(blue_archive)" 50 [ "1girl", 0.9; "long_hair", 0.9; "horns", 0.9 ]
      // 男性のキャラクターは対象にしない。
      profile "sensei_(blue_archive)" 9000 [ "1boy", 0.8; "1girl", 0.3; "long_hair", 0.9 ] ]

/// スロットの名前で集計を引く。
let private slot (name: string) : SlotCoverage.Coverage =
    (SlotCoverage.report profiles).Slots
    |> List.find (fun coverage -> coverage.Slot = name)

[<Fact>]
let ``投稿の少ないキャラクターと男性のキャラクターは対象にしない`` () =
    Assert.Equal(2, (SlotCoverage.report profiles).Characters)

[<Fact>]
let ``スロットに当てはまる典型的な特徴を持つキャラクターを数える`` () =
    let horns = slot "角"

    Assert.Equal(1, horns.Characters)
    Assert.Equal(0.5, horns.Share)
    // 付け角は体の部位ではないので数えない。
    Assert.Equal<string list>([ "hina" ], horns.BaseTags)

    Assert.Equal<(string * int) list>(
        [ "demon_horns", 1; "horns", 1 ],
        horns.Tags |> List.map (fun count -> count.Tag, count.Characters)
    )

[<Fact>]
let ``頻度の低いタグは典型的な特徴に数えない`` () = Assert.Equal(0, (slot "翼").Characters)

[<Fact>]
let ``スロットは人数の多い順に並ぶ`` () =
    let slots = (SlotCoverage.report profiles).Slots

    Assert.Equal<string list>(
        [ "髪の長さ"; "角"; "牙" ],
        slots
        |> List.filter (fun coverage -> 0 < coverage.Characters)
        |> List.map _.Slot
    )

    Assert.Equal<int list>(
        slots |> List.map _.Characters |> List.sortDescending,
        slots |> List.map _.Characters
    )
