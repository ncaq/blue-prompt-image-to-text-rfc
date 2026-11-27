/// ネットワークから情報源を取得して、`data/`と`data/raw/`へ保存する処理。
module BluePromptRfc.Fetch

open System
open System.IO
open System.Threading.Tasks

/// 取得先の一式。テストではローカルサーバへ向ける。
type Endpoints =
    {
        /// danbooruのサイト。タグ検索とwikiページ。
        Danbooru: Http.Endpoint
        /// CivitaiのAPI。
        CivitaiApi: Http.Endpoint
        /// Civitaiのサイト。記事のページ。
        CivitaiSite: Http.Endpoint
    }

/// 本番の取得先。CivitaiのAPIキーは環境変数から読む。
let production () : Endpoints =
    { Danbooru = Danbooru.endpoint
      CivitaiApi =
        Civitai.endpoint (Str.nonEmpty (Environment.GetEnvironmentVariable Civitai.apiKeyVariable))
      CivitaiSite = Http.endpoint "https://civitai.com/" }

/// 1つの検索クエリで集めるモデルの件数の上限。
[<Literal>]
let private modelsPerQuery = 200

/// 説明文を取得するモデルのid。
let private detailModelIds: int list =
    [ Civitai.allCharactersModelId
      // 初音ミク(ブルーアーカイブ)。
      57382
      // ケイ。
      2318415
      // 空崎ヒナ。Anima系LoRA。
      2790332
      // ケイ(新しい体)。
      2371881 ]

/// danbooruのwikiのキャラクター一覧のページを、解析せずそのまま保存する。
let characterList (endpoints: Endpoints) (repository: Repository) : Task<unit> =
    task {
        let! page =
            Http.get id endpoints.Danbooru "wiki_pages/list_of_blue_archive_characters.json" []

        // ダウンロードしたままの状態で残すため、JSONを整形し直さない。
        TextFile.write (Repository.rawCharacterList repository) page
        printfn $"saved %s{Repository.rawCharacterList repository}"
    }

/// 200キャラLoRAのガイド記事のページを、解析せずそのまま保存する。
let guideArticle (endpoints: Endpoints) (repository: Repository) : Task<unit> =
    task {
        let! page = Http.get id endpoints.CivitaiSite "articles/4893" []
        TextFile.write (Repository.rawGuideArticle repository) page
        printfn $"saved %s{Repository.rawGuideArticle repository}"
    }

/// アニメのキャラクターの記述の調査に使うLoRAのモデルを、検索クエリごとに集める。
let civitaiModels (endpoints: Endpoints) (repository: Repository) : Task<unit> =
    task {
        let search (label: string) (query: (string * string) list) : Task<Civitai.Model list> =
            task {
                printfn $"fetching %s{label}"
                let! models = Civitai.fetchModels endpoints.CivitaiApi modelsPerQuery query
                do! Http.pause endpoints.CivitaiApi
                return models
            }

        let! topRated = search "top_rated" [ "sort", "Highest Rated" ]
        let! topDownloads = search "top_downloads" [ "sort", "Most Downloaded" ]

        let! blueArchiveSearch =
            search "blue_archive_search" [ "query", "blue archive"; "sort", "Most Downloaded" ]

        let! blueArchiveTag =
            search "blue_archive_tag" [ "query", "blue_archive"; "sort", "Most Downloaded" ]

        let! buruakaSearch = search "buruaka_search" [ "query", "ブルアカ"; "sort", "Most Downloaded" ]

        JsonFile.write
            (Repository.civitaiModels repository)
            { TopRated = topRated
              TopDownloads = topDownloads
              BlueArchiveSearch = blueArchiveSearch
              BlueArchiveTag = blueArchiveTag
              BuruakaSearch = buruakaSearch }
    }

/// 特定のモデルの、省略されていない説明文を取得する。
let civitaiDetails (endpoints: Endpoints) (repository: Repository) : Task<unit> =
    task {
        let! details =
            detailModelIds
            |> Http.sequential endpoints.CivitaiApi (fun modelId ->
                task {
                    let! detail = Civitai.fetchDetail endpoints.CivitaiApi modelId
                    printfn $"  %d{modelId}: %d{detail.Description.Length} chars - %s{detail.Name}"
                    return detail
                })

        JsonFile.write (Repository.civitaiDetails repository) details
    }

/// キャラクターごとに、投稿に一緒に付いている一般タグの頻度を取得する。
/// 対象は、保存してあるdanbooruのwikiのキャラクター一覧に載っている全員。
let danbooruRelatedTags (endpoints: Endpoints) (repository: Repository) : Task<unit> =
    task {
        let page =
            File.ReadAllText(Repository.rawCharacterList repository)
            |> JsonCodec.deserialize<CharacterList.WikiPage>

        let tags =
            CharacterList.parse page.Body
            |> List.map CharacterList.danbooruTag
            |> List.distinct
            |> List.sort

        printfn $"fetching related tags of %d{List.length tags} characters"

        let! profiles =
            tags
            |> Http.sequential endpoints.Danbooru (Danbooru.fetchProfile endpoints.Danbooru)

        JsonFile.write (Repository.danbooruRelatedTags repository) profiles
    }

/// danbooruのタグの語彙を集め、`00-attributes.md`の属性値の実在を確かめる。
let danbooruTags (endpoints: Endpoints) (repository: Repository) : Task<unit> =
    task {
        let schema = Attributes.parse (File.ReadAllText(Repository.attributes repository))

        let! vocabulary =
            Danbooru.fetchVocabulary endpoints.Danbooru Danbooru.categoryPatterns schema

        JsonFile.write (Repository.danbooruTags repository) vocabulary

        let categories = Map.count vocabulary.Categories
        let names = vocabulary.Categories |> Map.toSeq |> Seq.sumBy (snd >> List.length)
        let values = Map.count vocabulary.AttributeValues

        let existing =
            vocabulary.AttributeValues
            |> Map.filter (fun _ validation -> Option.isSome validation.Tag)
            |> Map.count

        printfn $"categories: %d{categories}, total tag names: %d{names}"
        printfn $"attribute values: %d{values}, exist in danbooru: %d{existing}"
    }

/// 全ての情報源を順に取得する。
let all (endpoints: Endpoints) (repository: Repository) : Task<unit> =
    task {
        let steps: (string * (Endpoints -> Repository -> Task<unit>)) list =
            [ "danbooru-character-list", characterList
              "danbooru-related-tags", danbooruRelatedTags
              "guide-article", guideArticle
              "civitai-models", civitaiModels
              "civitai-details", civitaiDetails
              "danbooru-tags", danbooruTags ]

        for name, step in steps do
            printfn $"== %s{name}"
            do! step endpoints repository
    }
