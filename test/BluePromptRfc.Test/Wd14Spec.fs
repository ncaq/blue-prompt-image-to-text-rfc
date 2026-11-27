module BluePromptRfc.Test.Wd14Spec

open Xunit
open BluePromptRfc

[<Fact>]
let ``CSVを読んでgeneralのタグだけを残す`` () =
    let tags =
        Wd14.parse (
            "tag_id,name,category,count\n"
            + "1,general,9,10\n"
            + "2,long_hair,0,5\n"
            + "3,hina_(blue_archive),4,3\n"
            + "4,general,0,1\n"
            + "5,empty_count,0,\n"
        )

    // 使用回数が空欄の行は0回として読む。
    let emptyCount: Wd14.Tag =
        { Name = "empty_count"
          Category = 0
          Count = 0 }

    Assert.Equal(emptyCount, tags[4])

    // レーティングの擬似タグはgeneralのカテゴリで載っていても除く。
    Assert.Equal<string list>(
        [ "long_hair"; "empty_count" ],
        Wd14.generalTags tags |> List.map _.Name
    )

[<Fact>]
let ``引用符で囲まれたタグ名を読む`` () =
    let tags =
        Wd14.parse ("tag_id,name,category,count\n" + "612924,\"don't_say_\"\"lazy\"\"\",0,1048\n")

    Assert.Equal("don't_say_\"lazy\"", (List.exactlyOne tags).Name)

[<Fact>]
let ``rankByCountは使用回数の多い順に並べ同じ回数は元の順を保つ`` () =
    let tag (name: string) (count: int) : Wd14.Tag =
        { Name = name
          Category = 0
          Count = count }

    Assert.Equal<string list>(
        [ "b"; "a"; "c" ],
        Wd14.rankByCount [ tag "a" 1; tag "b" 2; tag "c" 1 ] |> List.map _.Name
    )

[<Fact>]
let ``coverageは先頭n件が全体に占める割合を返す`` () =
    let ranked: Wd14.Tag list =
        [ 5; 3; 2 ]
        |> List.mapi (fun index count ->
            { Name = $"%d{index}"
              Category = 0
              Count = count })

    // タグの件数を超える10件は除く。
    Assert.Equal<(int * float) list>([ 1, 0.5; 2, 0.8 ], Wd14.coverage [ 1; 2; 10 ] ranked)

[<Fact>]
let ``rankingLineは使用回数を右に揃える`` () =
    Assert.Equal(
        "   4225150  1girl",
        Wd14.rankingLine
            { Name = "1girl"
              Category = 0
              Count = 4225150 }
    )

[<Theory>]
[<InlineData("long_hair", "hair_style")>]
[<InlineData("blonde_hair", "hair_color")>]
[<InlineData("blue_eyes", "eye_color")>]
[<InlineData("long_sleeves", "clothing_top")>]
// 色の付いた衣類は、色の付いた衣類の規則まで落ちる。
[<InlineData("white_shirt", "clothing_detail")>]
[<InlineData("pleated_skirt", "clothing_bottom")>]
[<InlineData("fox_ears", "creature")>]
[<InlineData("outdoors", "background")>]
[<InlineData("upper_body", "camera")>]
[<InlineData("1girl", "person_count")>]
[<InlineData("navy_dress", "clothing_detail")>]
[<InlineData("absolutely_unknown", "misc")>]
let ``classifyは最初に一致した規則のカテゴリへ振り分ける`` (tag: string, category: string) =
    Assert.Equal(category, Wd14Category.classify tag)

[<Fact>]
let ``パターンは規則をまたいで重複しない`` () =
    // 重複したパターンは後ろのものが決して一致しないので、書き間違いを見つける。
    let patterns = Wd14Category.patterns |> List.collect snd
    Assert.Equal(List.length patterns, patterns |> List.distinct |> List.length)

[<Fact>]
let ``どの規則にも一致しないタグのカテゴリが最後に並ぶ`` () =
    Assert.Equal(Wd14Category.fallbackCategory, List.last Wd14Category.categories)

[<Fact>]
let ``categorizeは規則の順に全てのカテゴリを並べ空のカテゴリも残す`` () =
    let categorized = Wd14Category.categorize [ "blue_eyes"; "long_hair"; "red_eyes" ]

    Assert.Equal<string list>(Wd14Category.categories, categorized |> List.map fst)

    Assert.Equal<(string * string list) list>(
        [ "hair_style", [ "long_hair" ]; "eye_color", [ "blue_eyes"; "red_eyes" ] ],
        categorized |> List.filter (fun (_, names) -> not (List.isEmpty names))
    )
