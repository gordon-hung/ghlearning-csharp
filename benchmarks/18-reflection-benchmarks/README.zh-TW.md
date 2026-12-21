# 第 18 章的效能量測：反射與屬性標記

[English](README.md) ｜ 繁體中文

用 [BenchmarkDotNet](https://benchmarkdotnet.org/) 量測[第 18 章：反射與屬性標記](../../07-advanced-topics/18-reflection-and-attributes/README.zh-TW.md)裡提到的效能差異。量測程式在 [`Program.cs`](Program.cs)。

### 量測項目

- **`PropertyReadBenchmarks`**：讀一次 `decimal` 屬性的成本。比較直接讀（基準）、用 `CreateDelegate` 建立並存起來的委派、存起來的 `PropertyInfo.GetValue`、存起來的 `MethodInfo.Invoke`，以及每次都重新 `GetProperty` 再 `GetValue`。屬性的 getter 標了 `[MethodImpl(MethodImplOptions.NoInlining)]`，避免 JIT 把直接讀內嵌成幾乎零成本，讓基準是一次真正的方法呼叫。
- **`AttributeLookupBenchmarks`**：讀屬性上的屬性標記的成本。比較查一次就存起來的屬性標記物件（基準）、每次 `GetCustomAttribute<T>()`，以及每次 `IsDefined`。

兩組都在單一執行緒上量測。

### 量測結果

BenchmarkDotNet 產生的報告，開頭記錄了量測用的機器、系統版本與 .NET 版本：

- [PropertyReadBenchmarks 報告](results/PropertyReadBenchmarks-report-github.md)
- [AttributeLookupBenchmarks 報告](results/AttributeLookupBenchmarks-report-github.md)

怎麼看：`Mean` 是每次呼叫的平均時間；`Ratio` 是相對於同一組基準（1.00）的倍數；`Allocated` 是每次呼叫配置的記憶體。不同機器的數字會不同，比較倍數比比較絕對時間更有意義。

### 執行量測

量測一定要用 Release 組態，全部跑完大約 4 分鐘：

```
cd benchmarks/18-reflection-benchmarks
dotnet run -c Release
```

只想跑一部分時加上篩選，例如 `dotnet run -c Release -- --filter *PropertyRead*`。BenchmarkDotNet 會把結果寫到 `BenchmarkDotNet.Artifacts/`（已被 Git 忽略），要更新上面的報告，就把裡面的 `*-report-github.md` 複製到 `results/`。

---

[第 18 章](../../07-advanced-topics/18-reflection-and-attributes/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md)
