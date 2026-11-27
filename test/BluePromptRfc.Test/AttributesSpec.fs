module BluePromptRfc.Test.AttributesSpec

open Xunit
open BluePromptRfc.Attributes

let private document =
    """# Title

## 共通ルール

- `not_a_value`

## Identity セグメント

### 髪

#### 髪色

- 選択: 単一
- 値:
    - `black_hair`
    - `white_hair`

実測頻度:

- `long hair`: 89%

#### 髪飾り

- 値:
    - `hair_ornament`
    - `black_hair`

## Outfit セグメント

### 上衣

#### 上衣

- 値:
    - shirt系:
        - `white_shirt`

## 記述の順序

#### 無関係

    - `ignored`
"""

let private hairColor = attribute Identity "髪" "髪色"
let private hairOrnament = attribute Identity "髪" "髪飾り"
let private top = attribute Outfit "上衣" "上衣"

[<Fact>]
let ``セグメントの中の値だけを読む`` () =
    // セグメントの外の節の値と、インデントの無い実測頻度の行は値ではない。
    Assert.Equal<Map<string, Target>>(
        Map
            [ "black_hair", hairColor
              "white_hair", hairColor
              "hair_ornament", hairOrnament
              "white_shirt", top ],
        (parse document).Values
    )

[<Fact>]
let ``複数の属性に載っている値は最初の属性のものになる`` () =
    Assert.Equal(hairColor, (parse document).Values["black_hair"])

[<Fact>]
let ``属性は文書の順に並ぶ`` () =
    Assert.Equal<Target list>([ hairColor; hairOrnament; top ], (parse document).Order)

[<Fact>]
let ``rankは載っている属性と載っていない属性とカテゴリだけの配置の順に並べる`` () =
    let schema = parse document
    let residual = attribute Identity "髪" "未知"
    let categoryLevel = category Identity "髪"
    let unknownCategory = category Identity "未知"

    Assert.Equal<Target list>(
        [ hairOrnament; residual; categoryLevel; unknownCategory ],
        [ unknownCategory; categoryLevel; residual; hairOrnament ]
        |> List.sortBy (rank schema)
    )
