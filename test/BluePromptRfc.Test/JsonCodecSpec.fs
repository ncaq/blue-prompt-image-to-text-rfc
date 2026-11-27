module BluePromptRfc.Test.JsonCodecSpec

open System
open Xunit
open BluePromptRfc

/// 符号位置から文字列を作る。ソースへ絵文字や全角形を直接書かないため。
let private scalar (codePoint: int) : string = Char.ConvertFromUtf32 codePoint

[<Fact>]
let ``日本語と絵文字と特殊な空白はエスケープせずそのまま書く`` () =
    // かな、絵文字(基本多言語面の外)、ノーブレークスペース、全角の空白。
    let text = "ヒナ" + scalar 0x1F525 + scalar 0xA0 + scalar 0x3000 + "<p>&amp;'</p>"

    let json = JsonCodec.serialize [ text ]

    Assert.Contains(text, json)
    Assert.DoesNotContain("\\u", json)
    Assert.Equal<string list>([ text ], JsonCodec.deserialize<string list> json)

[<Fact>]
let ``JSONとして必要な文字はエスケープして書く`` () =
    let text = "a\"b\\c\nd\te" + scalar 0x01

    let json = JsonCodec.serialize [ text ]

    Assert.Contains("a\\\"b\\\\c\\nd\\te\\u0001", json)
    Assert.Equal<string list>([ text ], JsonCodec.deserialize<string list> json)

[<Fact>]
let ``キーはcamelCaseで値の無い項目はnullで書く`` () =
    // blue-promptから同じレコードの書き方で読めるように、blue-promptと同じ規則にする。
    let entry: CharacterList.Entry =
        { School = Some "Abydos"
          Section = None
          Tag = "Hoshino (Blue Archive)"
          Display = None
          Japanese = Some "小鳥遊 ホシノ" }

    let json = JsonCodec.serialize entry

    Assert.Contains("\"school\": \"Abydos\"", json)
    Assert.Contains("\"section\": null", json)
    Assert.Equal(entry, JsonCodec.deserialize<CharacterList.Entry> json)
