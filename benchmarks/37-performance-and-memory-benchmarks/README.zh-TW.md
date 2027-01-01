# 第 37 章的效能量測：效能與記憶體

[English](README.md) ｜ 繁體中文

用 [BenchmarkDotNet](https://benchmarkdotnet.org/) 量測[第 37 章：效能與記憶體](../../07-advanced-topics/37-performance-and-memory/README.zh-TW.md)裡提到的效能差異。量測程式在 [`Program.cs`](Program.cs)。

### 量測項目

- **`JoinBenchmarks`**：把 5 個與 1,000 個字串用逗號接成一個：`PlusEquals`（迴圈裡用 `+=`，基準）、`Builder`（`StringBuilder`）、`Join`（`string.Join`）。前兩種結尾多一個逗號。
- **`IgnoreCaseBenchmarks`**：比較兩個 21 個字元、只有大小寫不同的字串：`ToLowerThenCompare`（基準）、`OrdinalIgnoreCase`。
- **`WordCountBenchmarks`**：計算 1,000 個字裡每個字的次數：`Split`（基準）切出字串再查字典；`SpanLookup` 用 `GetAlternateLookup<ReadOnlySpan<char>>()` 直接查。
- **`FormatBenchmarks`**：把一個整數與一個 `decimal` 放進插補字串：`NewString`（基準）產生新字串；`TryWrite` 寫進既有的緩衝區。
- **`HiddenAllocationBenchmarks`**：1,000 個整數的清單：
  - `ForeachList`（基準）、`ForeachInterface`：直接走訪，以及透過 `IEnumerable<int>` 走訪
  - `CapturingLambda`、`StaticLambda`：`FindAll` 的 Lambda 有沒有用到外面的變數

### 量測結果

BenchmarkDotNet 產生的報告，開頭記錄了量測用的機器、系統版本與 .NET 版本：

- [JoinBenchmarks 報告](results/JoinBenchmarks-report-github.md)
- [IgnoreCaseBenchmarks 報告](results/IgnoreCaseBenchmarks-report-github.md)
- [WordCountBenchmarks 報告](results/WordCountBenchmarks-report-github.md)
- [FormatBenchmarks 報告](results/FormatBenchmarks-report-github.md)
- [HiddenAllocationBenchmarks 報告](results/HiddenAllocationBenchmarks-report-github.md)

怎麼看：`Mean` 是每次呼叫的平均時間；`Ratio` 是相對於同一組基準（1.00）的倍數；`Allocated` 是每次呼叫配置的記憶體（`-` 表示沒有）。`JoinBenchmarks` 的兩個數量各有自己的基準。不同機器的數字會不同，比較倍數比比較絕對時間更有意義。

### 執行量測

量測一定要用 Release 組態，全部跑完大約 9 分鐘：

```
cd benchmarks/37-performance-and-memory-benchmarks
dotnet run -c Release
```

只想跑一部分時加上篩選，例如 `dotnet run -c Release -- --filter *Join*`。BenchmarkDotNet 會把結果寫到 `BenchmarkDotNet.Artifacts/`（已被 Git 忽略），要更新上面的報告，就把裡面的 `*-report-github.md` 複製到 `results/`。

---

[第 37 章](../../07-advanced-topics/37-performance-and-memory/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md)
