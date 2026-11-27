namespace BluePromptRfc

open System.IO

/// リポジトリのルート。
type Repository = { Root: string }

/// リポジトリの中の文書とデータファイルの場所。
/// どのファイルがどの型の中身を持つかをここ1箇所で決める。
module Repository =
    /// どの親ディレクトリにも属性の文書が見つからなかった時の、探し始めたディレクトリ。
    exception NotFound of start: string with
        override this.Message = $"%s{this.start}とその親ディレクトリのどこにも00-attributes.mdがありません"

    /// リポジトリのルートにしか無いファイル。
    [<Literal>]
    let private rootMarker = "00-attributes.md"

    /// startから親へ辿って、属性の文書を持つディレクトリをリポジトリのルートとする。
    let find (start: string) : Repository =
        let rec search (directory: DirectoryInfo) : Repository =
            match directory with
            | null -> raise (NotFound(start = start))
            | directory when File.Exists(Path.Combine(directory.FullName, rootMarker)) ->
                { Root = directory.FullName }
            | directory -> search directory.Parent

        search (DirectoryInfo(Path.GetFullPath start))

    /// 属性の分類を定める文書。
    let attributes (repository: Repository) : string =
        Path.Combine(repository.Root, rootMarker)

    /// 見た目のタグを書く枠を定める文書。
    let appearanceTemplate (repository: Repository) : string =
        Path.Combine(repository.Root, "03-appearance-template.md")

    /// 取得したデータと、それを加工したデータを置くディレクトリ。
    let dataDirectory (repository: Repository) : string = Path.Combine(repository.Root, "data")

    let private data (repository: Repository) (name: string) : string =
        Path.Combine(dataDirectory repository, name)

    /// ダウンロードしたまま解析していない一次資料の置き場所。
    let private raw (repository: Repository) (name: string) : string =
        Path.Combine(dataDirectory repository, "raw", name)

    /// danbooruのwikiのキャラクター一覧のページのJSON。
    let rawCharacterList (repository: Repository) : string =
        raw repository "danbooru_list_of_blue_archive_characters.json"

    /// 200キャラLoRAのガイド記事のページ。
    let rawGuideArticle (repository: Repository) : string =
        raw repository "civitai_article_4893.html"

    /// WD14 Taggerのタグ辞書。
    let wd14Tags (repository: Repository) : string = data repository "wd14_tags.csv"

    let civitaiModels (repository: Repository) : JsonFile<Civitai.Models> =
        JsonFile(data repository "civitai_models.json")

    let civitaiDetails (repository: Repository) : JsonFile<Civitai.Detail list> =
        JsonFile(data repository "civitai_details.json")

    let danbooruTags (repository: Repository) : JsonFile<Danbooru.Vocabulary> =
        JsonFile(data repository "danbooru_tags.json")

    /// キャラクターごとの、投稿に一緒に付いている一般タグの頻度。
    let danbooruRelatedTags (repository: Repository) : JsonFile<Danbooru.Profile list> =
        JsonFile(data repository "danbooru_related_tags.json")

    /// 体の特徴のスロットごとの、その特徴を持つキャラクターの人数。
    let slotCoverage (repository: Repository) : JsonFile<SlotCoverage.Report> =
        JsonFile(data repository "slot_coverage.json")

    let characterList (repository: Repository) : JsonFile<CharacterList.Entry list> =
        JsonFile(data repository "ba_char_list.json")

    let guidePrompts (repository: Repository) : JsonFile<Guide.Character list> =
        JsonFile(data repository "ba_200char_prompts.json")

    let animaLoras (repository: Repository) : JsonFile<AnimaLora.Lora list> =
        JsonFile(data repository "ba_anima_structured.json")

    /// 全キャラLoRAの説明文の中の、プロンプトらしいタグの並び。
    let tagBlocks (repository: Repository) : JsonFile<string list list> =
        JsonFile(data repository "ba_char_blocks.json")

    /// ブルーアーカイブのLoRAの説明文に繰り返し現れる語句の回数。
    let phraseCounts (repository: Repository) : string = data repository "ba_tokens.txt"

    /// ブルーアーカイブのLoRAに付けられたタグの回数。
    let modelTagCounts (repository: Repository) : string = data repository "ba_tags.txt"

    /// WD14のgeneralのタグの使用回数の順位表。
    let wd14Ranking (repository: Repository) : string = data repository "wd14_top_by_count.txt"

    /// WD14のgeneralのタグを見た目の属性のグループへ振り分けた辞書。
    let wd14Categories (repository: Repository) : JsonFile<Map<string, string list>> =
        JsonFile(data repository "wd14_categorized.json")

    let appearanceDataset (repository: Repository) : JsonFile<Dataset.Character list> =
        JsonFile(data repository "appearance_dataset.json")

    let appearance (repository: Repository) : JsonFile<Appearance.Character list> =
        JsonFile(data repository "appearance.json")

    /// 人が読むための外見記述の生成結果。
    let appearanceDescriptions (repository: Repository) : string =
        data repository "appearance_descriptions.md"

    /// 外見記述を見た目のテンプレートに当てはめた、衣装ごとの記入結果を置くディレクトリ。
    /// 中身は全て生成物で、生成し直す時に置き換える。
    let appearanceSheets (repository: Repository) : string = data repository "appearance_sheets"

    /// 記入結果のディレクトリの目次の、ディレクトリからの相対パス。
    let appearanceSheetsIndex: string = "index.md"
