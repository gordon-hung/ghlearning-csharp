# 第 13 章的效能量測：集合

[English](README.md) ｜ 繁體中文

用 [BenchmarkDotNet](https://benchmarkdotnet.org/) 量測[第 13 章：迭代器與集合深入](../../02-fundamentals/13-iterators-and-collections/README.zh-TW.md)裡提到的效能差異。量測程式在 [`Program.cs`](Program.cs)。

### 量測項目

- **`ContainsBenchmarks`**：1,000 個字串的集合，每個字串都查詢一次（用內容相同、物件不同的字串）：`List`、`HashSet`（基準）、`FrozenSet`、`ImmutableHashSet`。
- **`CreateSetBenchmarks`**：從 1,000 個字串建立集合：`HashSet`（基準）、`FrozenSet`、`ImmutableHashSet`。
- **`AddOneByOneBenchmarks`**：從空的集合開始，一個一個加入 1,000 個整數：
  - `List`（基準）：`List<int>.Add`
  - `ImmutableList_Add`、`ImmutableArray_Add`：每次 `Add` 都得到新的集合
  - `ImmutableArray_Builder`：先放進 `Builder`，最後轉成 `ImmutableArray`
- **`IterateBenchmarks`**：用 `foreach` 加總 1,000 個整數：`List`（基準）、`ImmutableArray`、`ImmutableList`，以及 `Iterator`（用 `yield return` 包一層）。

### 量測結果

BenchmarkDotNet 產生的報告，開頭記錄了量測用的機器、系統版本與 .NET 版本：

- [ContainsBenchmarks 報告](results/ContainsBenchmarks-report-github.md)
- [CreateSetBenchmarks 報告](results/CreateSetBenchmarks-report-github.md)
- [AddOneByOneBenchmarks 報告](results/AddOneByOneBenchmarks-report-github.md)
- [IterateBenchmarks 報告](results/IterateBenchmarks-report-github.md)

怎麼看：`Mean` 是每次呼叫的平均時間；`Ratio` 是相對於同一組基準（1.00）的倍數；`Allocated` 是每次呼叫配置的記憶體（`-` 表示沒有）。不同機器的數字會不同，比較倍數比比較絕對時間更有意義。

### 執行量測

量測一定要用 Release 組態，全部跑完大約 10 分鐘：

```
cd benchmarks/13-collections-benchmarks
dotnet run -c Release
```

只想跑一部分時加上篩選，例如 `dotnet run -c Release -- --filter *Contains*`。BenchmarkDotNet 會把結果寫到 `BenchmarkDotNet.Artifacts/`（已被 Git 忽略），要更新上面的報告，就把裡面的 `*-report-github.md` 複製到 `results/`。

---

[第 13 章](../../02-fundamentals/13-iterators-and-collections/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md)
