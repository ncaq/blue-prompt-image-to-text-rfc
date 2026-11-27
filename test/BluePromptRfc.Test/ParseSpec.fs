module BluePromptRfc.Test.ParseSpec

open Xunit
open XParsec
open XParsec.CharParsers
open BluePromptRfc

/// `key=数字`の形の項目。値の自然数を読む。
let private item: Parse.TextParser<int> = pstring "key=" >>. Parse.natural

[<Fact>]
let ``wholeは文字列の全体を読めた時だけ値を返す`` () =
    Assert.Equal(Some 12, Parse.whole item "key=12")
    // 読み残しがあれば読めなかったものとする。
    Assert.Equal(None, Parse.whole item "key=12 rest")
    Assert.Equal(None, Parse.whole item "other")

[<Fact>]
let ``searchは最も手前で成功する場所を読む`` () =
    Assert.Equal(Some 1, Parse.search item "a key=1, key=2")
    Assert.Equal(None, Parse.search item "nothing here")

[<Fact>]
let ``searchは途中まで読めて失敗した場所から先も探す`` () =
    // `key=`まで読んでから失敗しても、読み進めた位置へ取り残されない。
    Assert.Equal(Some 3, Parse.search item "key=x key=3")

[<Fact>]
let ``searchAllは成功する場所を全て読む`` () =
    Assert.Equal<int list>([ 1; 2 ], Parse.searchAll item "a key=1, key=x key=2 b")
    Assert.Equal<int list>([], Parse.searchAll item "nothing here")

[<Fact>]
let ``textUntilは終端の手前の文字と終端の結果を読む`` () =
    Assert.Equal(Some("name ", 7), Parse.whole (Parse.textUntil item) "name key=7")

[<Fact>]
let ``textBeforeは終端を読み進めない`` () =
    Assert.Equal(
        Some struct ("name ", 7),
        Parse.whole (Parse.textBefore item .>>. item) "name key=7"
    )

[<Fact>]
let ``beforeは終端より手前の部分を返し終端が無ければ全体を返す`` () =
    Assert.Equal("name ", Parse.before item "name key=7 rest")
    Assert.Equal("name only", Parse.before item "name only")

[<Fact>]
let ``removeは成功する部分を全て取り除く`` () =
    Assert.Equal("a  b ", Parse.remove item "a key=1 b key=22")

[<Fact>]
let ``matchedは読み進めた範囲の文字列を返す`` () =
    Assert.Equal(Some "key=12", Parse.whole (Parse.matched item) "key=12")

[<Fact>]
let ``blanksは全角の空白も空白として読む`` () =
    // 全角の空白(U+3000)は符号位置から作る。
    let wide = string<char> (char 0x3000)
    Assert.Equal(Some 1, Parse.whole (Parse.blanks >>. item) (" " + wide + "key=1"))

[<Fact>]
let ``inParensは半角と全角の括弧の中身を読む`` () =
    let open' = string<char> (char 0xFF08)
    let close = string<char> (char 0xFF09)

    Assert.Equal<string list>(
        [ "Blue Archive"; "天童アリス" ],
        Parse.searchAll Parse.inParens ("Aris (Blue Archive) " + open' + "天童アリス" + close)
    )
