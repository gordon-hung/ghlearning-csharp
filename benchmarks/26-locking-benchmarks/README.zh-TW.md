# 第 26 章的效能量測：lock、Lock 與 SemaphoreSlim

[English](README.md) ｜ 繁體中文

用 [BenchmarkDotNet](https://benchmarkdotnet.org/) 量測[第 26 章：.NET 的鎖](../../08-advanced-topics/26-locking-in-dotnet/README.zh-TW.md)裡提到的效能差異。量測程式在 [`Program.cs`](Program.cs)。

### 量測項目

每個項目都是進出一次臨界區、在裡面把計數加 1，分別使用 `lock (object)`（基準）、`lock` 一個 `System.Threading.Lock`、`SemaphoreSlim.Wait`／`Release`，以及 `await SemaphoreSlim.WaitAsync()`／`Release`。

- **`UncontendedBenchmarks`**：單一執行緒，鎖永遠是空的。
- **`ContendedBenchmarks`**：4 條執行緒同時搶同一把鎖，各進出 10,000 次。時間是每次進出的平均（`OperationsPerInvoke`），也分攤了一小部分啟動執行緒的成本。

### 量測結果

BenchmarkDotNet 產生的報告，開頭記錄了量測用的機器、系統版本與 .NET 版本：

- [UncontendedBenchmarks 報告](results/UncontendedBenchmarks-report-github.md)
- [ContendedBenchmarks 報告](results/ContendedBenchmarks-report-github.md)

怎麼看：`Mean` 是每次進出的平均時間；`Ratio` 是相對於 `lock (object)`（1.00）的倍數；`Allocated` 是每次呼叫配置的記憶體。有競爭時的結果很受核心數與執行緒數影響，比較倍數比比較絕對時間更有意義；真的要因為效能做選擇，請量測自己的工作負載。

### 執行量測

量測一定要用 Release 組態，全部跑完大約 4 分鐘：

```
cd benchmarks/26-locking-benchmarks
dotnet run -c Release
```

只想跑一部分時加上篩選，例如 `dotnet run -c Release -- --filter *Uncontended*`。BenchmarkDotNet 會把結果寫到 `BenchmarkDotNet.Artifacts/`（已被 Git 忽略），要更新上面的報告，就把裡面的 `*-report-github.md` 複製到 `results/`。

---

[第 26 章](../../08-advanced-topics/26-locking-in-dotnet/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md)
