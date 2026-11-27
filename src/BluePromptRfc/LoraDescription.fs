/// LoRAの説明文から、プロンプトとして書かれたらしい語の並びを拾う。
module BluePromptRfc.LoraDescription

open System.Text.RegularExpressions

/// 小文字の語が空白で並んだ部分。
let private segmentPattern = Regex "[a-z][a-z0-9_ ]{4,60}"

/// 説明文の中の、プロンプトの語句らしい並びを現れた順に取り出す。
/// 3文字から20文字の短い小文字の語が、2語から8語並んだ部分を語句と見なす。
let phrases (description: string) : string list =
    [ for segment in segmentPattern.Matches(Str.stripHtml(description).ToLowerInvariant()) do
          let words = Str.words segment.Value

          if
              2 <= List.length words
              && List.length words <= 8
              && words |> List.forall (fun word -> 3 <= word.Length && word.Length <= 20)
          then
              yield String.concat " " words ]

/// snake_caseのタグ1つ。
[<Literal>]
let private tagExpression = "[a-z][a-z0-9_]{2,40}"

let private tagPattern = Regex(@"\A" + tagExpression + @"\z")

/// カンマ区切りで5つ以上並んだ小文字のトークンは、プロンプトらしい並びと見なす。
let private promptRunPattern =
    Regex(tagExpression + @"(?:\s*,\s*" + tagExpression + "){4,}")

/// タグとして読めるものがこの数に満たない並びは捨てる。
[<Literal>]
let private minBlockTags = 4

/// 説明文の中の、プロンプトらしいタグの並びを全て文書の順に取り出す。
let tagBlocks (description: string) : string list list =
    [ for run in promptRunPattern.Matches(Str.stripHtml(description).Replace(':', ' ')) do
          let tags = Str.splitTrimmed [| ',' |] run.Value |> List.filter tagPattern.IsMatch

          if minBlockTags <= List.length tags then
              yield tags ]

/// キャラクターのトリガーと人数のトークン。見た目の属性ではない。
let private nonAttributes = set [ "1girl"; "1boy"; "solo"; "multiple_girls" ]

/// 見た目の属性として数えるタグかどうか。
let isAttribute (tag: string) : bool =
    not (tag.Contains "blue_archive" || nonAttributes.Contains tag)
