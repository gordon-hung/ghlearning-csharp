# 第 28 章的效能量測：Span<T> 與暫存緩衝區

[English](README.md) ｜ 繁體中文

用 [BenchmarkDotNet](https://benchmarkdotnet.org/) 量測[第 28 章：Span<T>、ref struct 與 stackalloc](../../07-advanced-topics/28-span-and-stackalloc/README.zh-TW.md)裡提到的效能差異。量測程式在 [`Program.cs`](Program.cs)。

### 量測項目

- **`CsvSumBenchmarks`**：把一行逗號分隔的 100 個數字加總。比較 `string.Split` 後逐一 `int.Parse`（基準），和 `ReadOnlySpan<char>` 的 `Split` 只取得每一段的 `Range`、直接解析 Span。
- **`TempBufferBenchmarks`**：需要一塊暫存緩衝區、填滿後讀一個值。比較 `new byte[size]`（基準）、`stackalloc byte[size]` 和 `ArrayPool<byte>.Shared.Rent`／`Return`，大小分別是 64 與 1024 個位元組。

都在單一執行緒上量測。

### 量測結果

BenchmarkDotNet 產生的報告，開頭記錄了量測用的機器、系統版本與 .NET 版本：

- [CsvSumBenchmarks 報告](results/CsvSumBenchmarks-report-github.md)
- [TempBufferBenchmarks 報告](results/TempBufferBenchmarks-report-github.md)

怎麼看：`Mean` 是每次呼叫的平均時間；`Ratio` 是相對於基準（1.00）的倍數；`Allocated` 是每次呼叫配置的記憶體，`-` 代表完全沒有配置。`TempBufferBenchmarks` 的 `Size` 欄是緩衝區大小，每種大小各自以 `NewArray` 為基準。不同機器的數字會不同，比較倍數比比較絕對時間更有意義。

### 執行量測

量測一定要用 Release 組態，全部跑完大約 7 分鐘：

```
cd benchmarks/28-span-benchmarks
dotnet run -c Release
```

只想跑一部分時加上篩選，例如 `dotnet run -c Release -- --filter *CsvSum*`。BenchmarkDotNet 會把結果寫到 `BenchmarkDotNet.Artifacts/`（已被 Git 忽略），要更新上面的報告，就把裡面的 `*-report-github.md` 複製到 `results/`。

---

[第 28 章](../../07-advanced-topics/28-span-and-stackalloc/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md)
