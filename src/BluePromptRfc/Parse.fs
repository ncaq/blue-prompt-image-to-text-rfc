/// XParsecのパーサを文字列へ当てるための部品。
///
/// XParsecの連接は途中で失敗しても読み進めた位置を戻さず、
/// 位置を戻すのは`<|>`や`opt`や`manyTill`のような分岐と繰り返しの側になっている。
/// ここの部品はどれも失敗した時に位置を戻すので、失敗を気にせず組み合わせられる。
module BluePromptRfc.Parse

open System
open XParsec
open XParsec.CharParsers
open XParsec.Parsers

/// 文字列を読むパーサ。利用者の状態は使わない。
type TextParser<'T> = Parser<'T, char, unit, ReadableString>

/// 文字列の先頭からパーサで読む。読み残しがあってもよい。
let private run (parser: TextParser<'T>) (input: string) : 'T option =
    match parser (Reader.ofString input ()) with
    | Ok value -> Some value
    | Error _ -> None

/// 文字列の全体をパーサで読む。読み残しがある時も含めて、読めなければNone。
let whole (parser: TextParser<'T>) (input: string) : 'T option = run (parser .>> eof) input

/// 文字列の中で、パーサが最初に成功する場所を探して読む。
/// 手前から1文字ずつ進めて試すので、正規表現の検索と同じく最も手前の一致になる。
let search (parser: TextParser<'T>) (input: string) : 'T option =
    run (manyTill anyChar parser |>> fun struct (_, found) -> found) input

/// 文字列の中で、パーサが成功する場所を重ならないように全て探して読む。
let searchAll (parser: TextParser<'T>) (input: string) : 'T list =
    run (many (manyTill anyChar parser |>> fun struct (_, found) -> found)) input
    |> Option.map List.ofSeq
    |> Option.defaultValue []

/// 終端のパーサが成功するまでの文字と、終端の結果を読む。
/// 終端が成功する最も手前の位置で止まる。
let textUntil (terminator: TextParser<'T>) : TextParser<string * 'T> =
    manyTill anyChar terminator
    |>> fun struct (chars, found) -> String(chars.AsSpan()), found

/// 終端のパーサが成功する位置の手前までの文字を読む。終端は読み進めない。
let textBefore (terminator: TextParser<'T>) : TextParser<string> =
    textUntil (lookAhead terminator) |>> fst

/// 文字列の中で、終端のパーサが最初に成功する位置より手前の部分。
/// どこでも成功しなければ全体。
let before (terminator: TextParser<'T>) (input: string) : string =
    run (textBefore terminator) input |> Option.defaultValue input

/// 文字列から、パーサが成功する部分を全て取り除く。
let remove (parser: TextParser<'T>) (input: string) : string =
    let piece: TextParser<string> = (parser >>% "") <|> (anyChar |>> string<char>)

    run (many piece |>> String.concat "") input |> Option.defaultValue input

/// パーサが読み進めた範囲の文字列。
/// 細かい部品の結果を組み立て直さずに、読んだ範囲をそのまま値にしたい時に使う。
let matched (parser: TextParser<'T>) : TextParser<string> =
    fun reader ->
        let start = reader.Index

        match parser reader with
        | Ok _ -> Ok(String(reader.Input.AsSpan(start, reader.Index - start)))
        | Error error ->
            reader.Index <- start
            Error error

/// 残りの文字を全て読む。
let rest: TextParser<string> = manyChars anyChar

/// 0文字以上の空白。全角の空白なども空白として読む。
let blanks: TextParser<unit> = skipManySatisfies Char.IsWhiteSpace

/// 1文字以上の空白。
let blanks1: TextParser<unit> = skipMany1Satisfies Char.IsWhiteSpace

/// 1文字以上の数字が表す自然数。
let natural: TextParser<int> = many1Chars digit |>> int

/// 全角の開き括弧と閉じ括弧。
/// ソースへ全角形を直接書かないように、符号位置から作る。
let private fullwidthOpen = char 0xFF08

let private fullwidthClose = char 0xFF09

/// 開き括弧。全角でも書かれる。
let openParen: TextParser<char> = anyOf [ '('; fullwidthOpen ]

/// 閉じ括弧。全角でも書かれる。
let closeParen: TextParser<char> = anyOf [ ')'; fullwidthClose ]

/// 括弧で囲まれた、1文字以上の中身。
let inParens: TextParser<string> =
    openParen >>. many1Chars (satisfy (fun c -> c <> ')' && c <> fullwidthClose))
    .>> closeParen

/// Markdownの見出しの行の題名。`#`を階層の数だけ並べ、空白を1つ挟んで題名が続く。
let heading (level: int) : TextParser<string> =
    pstring (String('#', level) + " ") >>. many1Chars anyChar |>> _.Trim()

/// Markdownのインラインコードの、1文字以上の中身。バッククォートで囲む。
let inlineCode: TextParser<string> =
    pchar '`' >>. many1Chars (satisfy (fun c -> c <> '`')) .>> pchar '`'
