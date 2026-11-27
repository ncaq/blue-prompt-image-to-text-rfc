module BluePromptRfc.Test.LoraDescriptionSpec

open Xunit
open BluePromptRfc

[<Fact>]
let ``phrasesは短い小文字の語が並んだ部分を取り出す`` () =
    Assert.Equal<string list>(
        [ "long hair"; "white shirt and skirt" ],
        LoraDescription.phrases "<p>Long Hair, white shirt and skirt.</p><p>OK</p>"
    )

[<Fact>]
let ``phrasesは1語だけの部分と長すぎる語を含む部分を捨てる`` () =
    Assert.Equal<string list>(
        [],
        LoraDescription.phrases "single, with supercalifragilisticexpialidocious word"
    )

[<Fact>]
let ``tagBlocksはカンマ区切りで5つ以上並んだタグを取り出す`` () =
    // 5つに満たない並びは捨てる。
    Assert.Equal<string list list>(
        [ [ "solo"; "halo"; "white_hair"; "long_hair"; "purple_eyes" ] ],
        LoraDescription.tagBlocks
            "<p>Prompt: solo, halo, white_hair, long_hair, purple_eyes</p><p>short, list</p>"
    )

[<Fact>]
let ``isAttributeはトリガーと人数のトークンを属性として数えない`` () =
    Assert.True(LoraDescription.isAttribute "white_hair")
    Assert.False(LoraDescription.isAttribute "hina_(blue_archive)")
    Assert.False(LoraDescription.isAttribute "1girl")
