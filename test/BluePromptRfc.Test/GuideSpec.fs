module BluePromptRfc.Test.GuideSpec

open Falco.Markup
open Xunit
open BluePromptRfc
open BluePromptRfc.Guide

/// danbooruのwikiへのリンク。記事と同じく括弧をパーセントエンコードする。
let private wikiLink (tag: string) (text: string) : XmlNode =
    let encoded = tag.Replace("(", "%28").Replace(")", "%29")

    Elem.a [ Attr.href $"https://danbooru.donmai.us/wiki_pages/%s{encoded}" ] [ Text.raw text ]

/// プロンプトのブロック。
let private prompt (text: string) : XmlNode =
    Elem.pre [] [ Elem.code [] [ Text.raw text ] ]

/// 記事の本文を模したHTML。
let private article: string =
    [ Elem.h3 [ Attr.id "dtext-gehenna" ] [ Elem.strong [] [ Text.raw "Gehenna Academy" ] ]
      Elem.p
          []
          [ Elem.a [ Attr.href "#" ] [ Elem.strong [] [ Text.raw "Prefect Team &amp; Friends" ] ] ]
      Elem.p [] [ wikiLink "hina_(blue_archive)" "Sorasaki Hina"; Text.raw " / 空崎 ヒナ (-)" ]
      prompt @"hina_\(blue_archive\),1girl,white_hair,"
      Elem.hr []
      prompt @"1girl,hina_\(dress\)_\(blue_archive\),purple_dress"
      Elem.p [] [ wikiLink "arona_(blue_archive)" "Arona "; Text.raw "アロナ 阿罗娜" ]
      Elem.p [] [ Text.raw "Legend without a wiki link" ]
      Elem.p [] [ wikiLink "list_of_blue_archive_characters" "Not a character" ]
      Elem.p [] [ wikiLink "hina_(blue_archive)" "Sorasaki Hina" ] ]
    |> List.map renderNode
    |> String.concat ""

[<Fact>]
let ``japaneseNameはかなを含む並びを優先する`` () =
    Assert.Equal(Some "アロナ", japaneseName "阿罗娜 アロナ")
    Assert.Equal(Some "阿罗娜", japaneseName "阿罗娜")
    Assert.Equal(None, japaneseName "")

[<Fact>]
let ``detectCostumeはバージョン付きのトリガータグから衣装を決める`` () =
    Assert.Equal("dress", detectCostume "hina" "1girl,hina_(dress)_(blue_archive)")
    Assert.Equal("normal", detectCostume "hina" "hina_(blue_archive),1girl")

[<Fact>]
let ``parseArticleは見出しと名前の行とプロンプトをキャラクターへまとめる`` () =
    Assert.Equal<Character list>(
        [ { Name = Some "Sorasaki Hina"
            // かなを含む並びだけを採るので姓は欠ける。
            // 日本語の名前はキャラクター一覧を優先する理由になっている。
            Japanese = Some "ヒナ"
            Note = Some "-"
            School = Some "Gehenna Academy"
            // 実体参照は文字へ戻す。
            Section = Some "Prefect Team & Friends"
            BaseTag = "hina"
            Costumes =
              [ { Name = "normal"
                  Prompt = "hina_(blue_archive),1girl,white_hair"
                  Tags = [ "hina_(blue_archive)"; "1girl"; "white_hair" ] }
                { Name = "dress"
                  Prompt = "1girl,hina_(dress)_(blue_archive),purple_dress"
                  Tags = [ "1girl"; "hina_(dress)_(blue_archive)"; "purple_dress" ] } ] }
          { Name = Some "Arona"
            Japanese = Some "アロナ"
            Note = None
            School = Some "Gehenna Academy"
            Section = Some "Prefect Team & Friends"
            BaseTag = "arona"
            Costumes = [] } ],
        parseArticle article
    )

[<Fact>]
let ``articleHtmlはページの埋め込みデータから記事の本文を取り出す`` () =
    // 本文は値を平らに並べた配列の中にあり、記事のオブジェクトが添字で指している。
    let state =
        JsonCodec.serialize [ box {| title = 1; content = 2 |}; box "題名"; box article ]

    let nextData =
        JsonCodec.serialize {| props = {| pageProps = {| trpcState = state |} |} |}

    let page =
        Elem.html
            []
            [ Elem.body
                  []
                  [ Elem.script
                        [ Attr.id "__NEXT_DATA__"; Attr.type' "application/json" ]
                        [ Text.raw nextData ] ] ]
        |> renderNode

    Assert.Equal(article, articleHtml page)

[<Fact>]
let ``articleHtmlは埋め込みデータの無いページでは止まる`` () =
    Assert.Throws<ArticleNotFound>(fun () -> articleHtml "<html><body></body></html>" |> ignore)
    |> ignore

[<Fact>]
let ``backfillNamesは名前の無いキャラクターをキャラクター一覧から補う`` () =
    let characters: Character list =
        [ { Name = None
            Japanese = None
            Note = None
            School = None
            Section = None
            BaseTag = "kisaki"
            Costumes = [] } ]

    let characterList: CharacterList.Entry list =
        [ { School = None
            Section = None
            Tag = "Kisaki (blue_archive)"
            Display = Some "Ryuuge Kisaki"
            Japanese = Some "竜華 キサキ" } ]

    let filled = List.exactlyOne (backfillNames characterList characters)
    Assert.Equal(Some "Ryuuge Kisaki", filled.Name)
    Assert.Equal(Some "竜華 キサキ", filled.Japanese)
