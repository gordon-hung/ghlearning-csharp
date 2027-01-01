# 第 10 章的效能量測：record 與 struct

[English](README.md) ｜ 繁體中文

用 [BenchmarkDotNet](https://benchmarkdotnet.org/) 量測[第 10 章：record、struct 與值型別](../../02-fundamentals/10-records-and-structs/README.zh-TW.md)裡提到的效能差異。量測程式在 [`Program.cs`](Program.cs)。

### 量測項目

- **`KeyLookupBenchmarks`**：在有 1,000 個鍵的 `HashSet` 裡查詢 1,000 次，每次都建立新的鍵，鍵有一個 `int` 和一個 `string`：
  - `PlainStruct`：沒有自己寫 `Equals`、`GetHashCode` 的 `readonly struct`
  - `RecordStruct`（基準）：`readonly record struct`
  - `RecordClass`：`sealed record`
- **`PassingBenchmarks`**：呼叫 1,000 次不會內嵌的方法，把資料當參數傳進去：
  - `Small_16Bytes`（基準）：16 bytes 的 `struct`
  - `Large_128Bytes`：128 bytes 的 `struct`
  - `Large_128Bytes_In`：同一個型別，參數加上 `in`
  - `Class_128Bytes`：同樣大小的類別，只傳參考

### 量測結果

BenchmarkDotNet 產生的報告，開頭記錄了量測用的機器、系統版本與 .NET 版本：

- [KeyLookupBenchmarks 報告](results/KeyLookupBenchmarks-report-github.md)
- [PassingBenchmarks 報告](results/PassingBenchmarks-report-github.md)

怎麼看：`Mean` 是每次呼叫的平均時間；`Ratio` 是相對於同一組基準（1.00）的倍數；`Allocated` 是每次呼叫配置的記憶體（`-` 表示沒有）。`RecordClass` 配置的記憶體來自查詢用的鍵，不是查詢本身。不同機器的數字會不同，比較倍數比比較絕對時間更有意義。

### 執行量測

量測一定要用 Release 組態，全部跑完大約 3 分鐘：

```
cd benchmarks/10-records-and-structs-benchmarks
dotnet run -c Release
```

只想跑一部分時加上篩選，例如 `dotnet run -c Release -- --filter *Key*`。BenchmarkDotNet 會把結果寫到 `BenchmarkDotNet.Artifacts/`（已被 Git 忽略），要更新上面的報告，就把裡面的 `*-report-github.md` 複製到 `results/`。

---

[第 10 章](../../02-fundamentals/10-records-and-structs/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md)
