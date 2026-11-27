module BluePromptRfc.Test.TemplateSpec

open System
open Xunit
open BluePromptRfc.Template

let private document =
    """# 見た目タグのテンプレート

## 全体図

| 部位 | 固有 (体) | 衣装 (身に着けるもの) |
| ---- | --------- | --------------------- |
| 頭   | 光輪, 髪  | かぶり物              |

## 汎用テンプレート

### 頭

| スロット | 区分 | 記入                 | 代表的な値          |
| -------- | ---- | -------------------- | ------------------- |
| 光輪     | 固有 | 必須(ブルアカの生徒) | `halo`, `blue_halo` |
| 髪色     | 固有 | 必須                 | `black_hair`        |
| かぶり物 | 衣装 | 該当時               | `hat`               |

- 光輪は頭の先頭に書く

### 腰

| スロット | 区分 | 記入                         | 代表的な値      |
| -------- | ---- | ---------------------------- | --------------- |
| 下衣     | 衣装 | 必須(一続きの衣服の時は不要) | `pleated_skirt` |

## 汎用と特殊の分け方

### 根拠にした集計

| スロット | 人数 | 割合 | 扱い | 主なタグ |
| -------- | ---- | ---- | ---- | -------- |
| 髪の長さ | 203  | 99%  | 汎用 | `long_hair` |

## 特殊な見た目

| 種類         | 部位     | 区分 | 値の例                | 該当するキャラクターの例 |
| ------------ | -------- | ---- | --------------------- | ------------------------ |
| 特殊な瞳     | 頭       | 固有 | `slit_pupils`         | アザミ                   |
| ほくろ       | 部位ごと | 固有 | `mole_under_eye`      | アオイ                   |
| 化粧とネイル | 頭, 腰   | 衣装 | `makeup`, `red_lips`  | ユカリ                   |
"""

[<Fact>]
let ``parseは汎用テンプレートの部位とスロットを文書の順に読む`` () =
    let template = parse document

    Assert.Equal<string list>([ "頭"; "腰" ], template.Parts)

    let expected: Slot list =
        [ { Part = "頭"
            Name = "光輪"
            Division = Innate
            Requirement = Required(Some "ブルアカの生徒")
            Examples = [ "halo"; "blue_halo" ] }
          { Part = "頭"
            Name = "髪色"
            Division = Innate
            Requirement = Required None
            Examples = [ "black_hair" ] }
          { Part = "頭"
            Name = "かぶり物"
            Division = Worn
            Requirement = WhenApplicable
            Examples = [ "hat" ] }
          { Part = "腰"
            Name = "下衣"
            Division = Worn
            Requirement = Required(Some "一続きの衣服の時は不要")
            Examples = [ "pleated_skirt" ] } ]

    // 全体図や根拠にした集計のような、他の節の表は読まない。
    Assert.Equal<Slot list>(expected, template.Slots)

[<Fact>]
let ``parseは特殊な見た目の種類と書く部位を読む`` () =
    let expected: Kind list =
        [ { Name = "特殊な瞳"
            Location = Among [ "頭" ]
            Division = Innate
            Examples = [ "slit_pupils" ] }
          { Name = "ほくろ"
            Location = EachPart
            Division = Innate
            Examples = [ "mole_under_eye" ] }
          { Name = "化粧とネイル"
            Location = Among [ "頭"; "腰" ]
            Division = Worn
            Examples = [ "makeup"; "red_lips" ] } ]

    Assert.Equal<Kind list>(expected, (parse document).Kinds)

[<Fact>]
let ``tryFindSlotはスロットを名前で引く`` () =
    let template = parse document

    Assert.Equal(Some "腰", tryFindSlot template "下衣" |> Option.map _.Part)
    Assert.Equal(None, tryFindSlot template "靴")

/// 文書を書き換えて読み、送出されたTemplateErrorの理由を返す。
let private failure (original: string) (replacement: string) : string =
    let edited = document.Replace(original, replacement)
    Assert.NotEqual<string>(document, edited)
    (Assert.Throws<TemplateError>(fun () -> parse edited |> ignore)).reason

[<Fact>]
let ``区分が固有でも衣装でもなければ止まる`` () =
    let reason = failure "| 髪色     | 固有 |" "| 髪色     | 体   |"
    Assert.Contains("体", reason, StringComparison.Ordinal)

[<Fact>]
let ``記入が該当時でも必須でもなければ止まる`` () =
    let reason = failure "| 衣装 | 該当時 " "| 衣装 | 任意   "
    Assert.Contains("任意", reason, StringComparison.Ordinal)

[<Fact>]
let ``スロットの名前が重なっていれば止まる`` () =
    let reason = failure "| 髪色     | 固有 |" "| 光輪     | 固有 |"
    Assert.Contains("光輪", reason, StringComparison.Ordinal)

[<Fact>]
let ``複数の場所に載っている代表的な値があれば止まる`` () =
    let reason = failure "`hat`" "`halo`"
    Assert.Contains("halo", reason, StringComparison.Ordinal)

[<Fact>]
let ``特殊な見た目の部位が汎用テンプレートに無ければ止まる`` () =
    let reason = failure "| 頭, 腰   |" "| 頭, 尻尾 |"
    Assert.Contains("尻尾", reason, StringComparison.Ordinal)

[<Fact>]
let ``スロットの表が読めなければ止まる`` () =
    let reason = failure "## 汎用テンプレート" "## 汎用の枠"
    Assert.Contains("汎用テンプレート", reason, StringComparison.Ordinal)
