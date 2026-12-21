# 第 24 章的效能量測：Dictionary 與 ConcurrentDictionary

[English](README.md) ｜ 繁體中文

用 [BenchmarkDotNet](https://benchmarkdotnet.org/) 量測[第 24 章：Dictionary 與 ConcurrentDictionary](../../07-advanced-topics/24-dictionary-vs-concurrent-dictionary/README.zh-TW.md)裡提到的效能差異。量測程式在 [`Program.cs`](Program.cs)。

### 量測項目

- **`SingleThreadBenchmarks`**（1,000 筆資料、單一執行緒），依分類比較：
  - `Add`：在新的 `Dictionary`／`ConcurrentDictionary` 新增 1,000 筆
  - `Lookup`：對 `Dictionary`／`ConcurrentDictionary`／`FrozenDictionary` 呼叫 1,000 次 `TryGetValue`
  - `Count`：讀一次 `Count`，另外比較 `ConcurrentDictionary.IsEmpty`
  - `ToArray`：把全部內容複製成陣列
- **`ConcurrentWriteBenchmarks`**：4 條執行緒各對 10 個 key 之一累加 10,000 次，比較 `Dictionary` + `lock` 與 `ConcurrentDictionary.AddOrUpdate`。時間是每一次累加的平均（`OperationsPerInvoke`）。

### 量測結果

BenchmarkDotNet 產生的報告，開頭記錄了量測用的機器、系統版本與 .NET 版本：

- [SingleThreadBenchmarks 報告](results/SingleThreadBenchmarks-report-github.md)
- [ConcurrentWriteBenchmarks 報告](results/ConcurrentWriteBenchmarks-report-github.md)

怎麼看：`Mean` 是每次呼叫的平均時間；`Ratio` 是相對於同一組基準（1.00）的倍數；`Allocated` 是每次呼叫配置的記憶體。`Dictionary.Count` 只是讀一個欄位，不到 1 ns，所以 `ConcurrentDictionary.Count` 的倍數才會那麼大。不同機器的數字會不同，比較倍數比比較絕對時間更有意義。

### 執行量測

量測一定要用 Release 組態，全部跑完大約 6 分鐘：

```
cd benchmarks/24-dictionary-benchmarks
dotnet run -c Release
```

只想跑一部分時加上篩選，例如 `dotnet run -c Release -- --filter *Count*`。BenchmarkDotNet 會把結果寫到 `BenchmarkDotNet.Artifacts/`（已被 Git 忽略），要更新上面的報告，就把裡面的 `*-report-github.md` 複製到 `results/`。

---

[第 24 章](../../07-advanced-topics/24-dictionary-vs-concurrent-dictionary/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md)
