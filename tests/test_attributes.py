from blue_prompt_rfc.attributes import Target, parse_attributes

DOC = """\
# Title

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


def test_parses_values_in_segments() -> None:
    schema = parse_attributes(DOC)
    assert schema.value_map == {
        "black_hair": Target("Identity", "髪", "髪色"),
        "white_hair": Target("Identity", "髪", "髪色"),
        "hair_ornament": Target("Identity", "髪", "髪飾り"),
        "white_shirt": Target("Outfit", "上衣", "上衣"),
    }


def test_first_attribute_wins_for_duplicate_value() -> None:
    assert parse_attributes(DOC).value_map["black_hair"].attribute == "髪色"


def test_order_follows_document() -> None:
    assert parse_attributes(DOC).order == [
        Target("Identity", "髪", "髪色"),
        Target("Identity", "髪", "髪飾り"),
        Target("Outfit", "上衣", "上衣"),
    ]


def test_rank_puts_known_then_residual_then_category_level() -> None:
    schema = parse_attributes(DOC)
    known = Target("Identity", "髪", "髪飾り")
    residual = Target("Identity", "髪", "未知")
    category_level = Target("Identity", "髪")
    unknown_category = Target("Identity", "未知")
    ranked = sorted([unknown_category, category_level, residual, known], key=schema.rank)
    assert ranked == [known, residual, category_level, unknown_category]
