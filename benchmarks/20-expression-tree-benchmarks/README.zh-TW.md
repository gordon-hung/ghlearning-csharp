# 第 20 章的效能量測：表達式樹

[English](README.md) ｜ 繁體中文

用 [BenchmarkDotNet](https://benchmarkdotnet.org/) 量測[第 20 章：表達式樹](../../08-advanced-topics/20-expression-trees/README.zh-TW.md)裡提到的效能差異。量測程式在 [`Program.cs`](Program.cs)。

### 量測項目

- **`ExpressionInvokeBenchmarks`**：執行同一個判斷 `age >= 18` 一次的成本。比較一般 Lambda 建立的委派（基準）、`Compile()` 一次就存起來的委派、用 `Compile(preferInterpretation: true)` 建立並存起來的解譯模式委派，以及每次都重新 `Compile()` 再呼叫。

在單一執行緒上量測。

### 量測結果

BenchmarkDotNet 產生的報告，開頭記錄了量測用的機器、系統版本與 .NET 版本：

- [ExpressionInvokeBenchmarks 報告](results/ExpressionInvokeBenchmarks-report-github.md)

怎麼看：`Mean` 是每次呼叫的平均時間；`Ratio` 是相對於基準（1.00）的倍數；`Allocated` 是每次呼叫配置的記憶體。不同機器的數字會不同，比較倍數比比較絕對時間更有意義。

### 執行量測

量測一定要用 Release 組態，全部跑完大約 2 分鐘：

```
cd benchmarks/20-expression-tree-benchmarks
dotnet run -c Release
```

只想跑一部分時加上篩選，例如 `dotnet run -c Release -- --filter *Compile*`。BenchmarkDotNet 會把結果寫到 `BenchmarkDotNet.Artifacts/`（已被 Git 忽略），要更新上面的報告，就把裡面的 `*-report-github.md` 複製到 `results/`。

---

[第 20 章](../../08-advanced-topics/20-expression-trees/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md)
