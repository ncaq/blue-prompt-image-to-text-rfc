/// 出現回数の集計。
module BluePromptRfc.Frequency

/// 出現回数の多い順に並べる。同じ回数のものは先に現れた順。
let count (items: 'T seq) : ('T * int) list when 'T: equality =
    items |> Seq.countBy id |> List.ofSeq |> List.sortByDescending snd

/// 出現回数の多い順に並べる。同じ回数のものは名前の順。
let countByName (items: string seq) : (string * int) list =
    items
    |> Seq.countBy id
    |> List.ofSeq
    |> List.sortBy (fun (name, count) -> -count, name)

/// 上位limit件を「回数、タブ、項目」の行にする。
let lines (limit: int) (counts: (string * int) list) : string list =
    counts
    |> List.truncate limit
    |> List.map (fun (item, count) -> $"%d{count}\t%s{item}")
