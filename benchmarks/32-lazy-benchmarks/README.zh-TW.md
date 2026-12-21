# 第 32 章的效能量測：`Lazy<T>`、`LazyInitializer` 與 `ThreadLocal<T>`

[English](README.md) ｜ 繁體中文

用 [BenchmarkDotNet](https://benchmarkdotnet.org/) 量測[第 32 章：`Lazy<T>`、`LazyInitializer` 與 `ThreadLocal<T>`](../../07-advanced-topics/32-lazy-and-thread-local/README.zh-TW.md)裡提到的效能差異。量測程式在 [`Program.cs`](Program.cs)。

### 量測項目

- **`ReadAfterInitBenchmarks`**：值已經初始化之後，再讀一次的成本。比較 `Lazy<T>` 的三種模式（基準是預設的 `ExecutionAndPublication`）、`LazyInitializer.EnsureInitialized` 的兩種多載、`ThreadLocal<T>.Value`、`[ThreadStatic]` 欄位與 `AsyncLocal<T>.Value`。
- **`FirstAccessBenchmarks`**：建立並第一次取值的成本與配置的記憶體。比較 `Lazy<T>` 的三種模式（基準是 `ExecutionAndPublication`）、`LazyInitializer` 的兩種多載，以及建立、讀取再 `Dispose` 一個 `ThreadLocal<T>`。每次都只建立一個 `object`，所以 `Allocated` 裡超過一個 `object` 的部分就是各工具本身的成本。

兩組都在單一執行緒上量測，沒有競爭；多條執行緒同時初始化時的行為差異見[第 32 章](../../07-advanced-topics/32-lazy-and-thread-local/README.zh-TW.md)的範例程式。

### 量測結果

BenchmarkDotNet 產生的報告，開頭記錄了量測用的機器、系統版本與 .NET 版本：

- [ReadAfterInitBenchmarks 報告](results/ReadAfterInitBenchmarks-report-github.md)
- [FirstAccessBenchmarks 報告](results/FirstAccessBenchmarks-report-github.md)

怎麼看：`Mean` 是每次呼叫的平均時間；`Ratio` 是相對於同一組基準（1.00）的倍數；`Allocated` 是每次呼叫配置的記憶體。不同機器的數字會不同，比較倍數比比較絕對時間更有意義。

### 執行量測

量測一定要用 Release 組態，全部跑完大約 5 分鐘：

```
cd benchmarks/32-lazy-benchmarks
dotnet run -c Release
```

只想跑一部分時加上篩選，例如 `dotnet run -c Release -- --filter *ReadAfterInit*`。BenchmarkDotNet 會把結果寫到 `BenchmarkDotNet.Artifacts/`（已被 Git 忽略），要更新上面的報告，就把裡面的 `*-report-github.md` 複製到 `results/`。

---

[第 32 章](../../07-advanced-topics/32-lazy-and-thread-local/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md)
