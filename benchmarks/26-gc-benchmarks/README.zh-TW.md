# 第 26 章的效能量測：記憶體回收

[English](README.md) ｜ 繁體中文

用 [BenchmarkDotNet](https://benchmarkdotnet.org/) 量測[第 26 章：記憶體回收](../../07-advanced-topics/26-garbage-collection/README.zh-TW.md)裡提到的效能差異。量測程式在 [`Program.cs`](Program.cs)。

### 量測項目

- **`ObjectAllocationBenchmarks`**：每次呼叫建立 1,000 個有兩個 `int` 的物件，存進一個 16 格的陣列（讓物件確實配置在堆積上，不被 JIT 最佳化掉）：
  - `Struct`：結構
  - `Class`（基準）：類別
  - `ClassWithFinalizer`：有空 finalizer 的類別
- **`ArrayAllocationBenchmarks`**：每次呼叫取得一個 `byte` 陣列：
  - `New_80KB`（基準）：`new byte[80_000]`，在小型物件堆積
  - `New_90KB_LOH`：`new byte[90_000]`，超過 85,000 bytes，在大型物件堆積（LOH）
  - `ArrayPool_90KB`：從 `ArrayPool<byte>.Shared` 借 90,000 bytes 再歸還
- **`GcFlavorBenchmarks`**：8 條執行緒（`Parallel.For`）各建立 100,000 個短命的小物件，同一個量測用兩個 job 執行：`Workstation`（工作站 GC，基準）與 `Server`（伺服器 GC，`WithGcServer(true)`）。

### 量測結果

BenchmarkDotNet 產生的報告，開頭記錄了量測用的機器、系統版本與 .NET 版本：

- [ObjectAllocationBenchmarks 報告](results/ObjectAllocationBenchmarks-report-github.md)
- [ArrayAllocationBenchmarks 報告](results/ArrayAllocationBenchmarks-report-github.md)
- [GcFlavorBenchmarks 報告](results/GcFlavorBenchmarks-report-github.md)

怎麼看：`Mean` 是每次呼叫的平均時間；`Ratio` 是相對於同一組基準（1.00）的倍數；`Allocated` 是每次呼叫配置的記憶體；`Gen0`、`Gen1`、`Gen2` 是每 1,000 次呼叫發生幾次該代回收（`-` 表示沒有）。`GcFlavorBenchmarks` 的 `Job` 欄分出工作站與伺服器 GC。不同機器的數字會不同，比較倍數比比較絕對時間更有意義；伺服器 GC 的結果和 CPU 核心數關係很大。

### 執行量測

量測一定要用 Release 組態，全部跑完大約 7 分鐘：

```
cd benchmarks/26-gc-benchmarks
dotnet run -c Release
```

只想跑一部分時加上篩選，例如 `dotnet run -c Release -- --filter *Array*`。BenchmarkDotNet 會把結果寫到 `BenchmarkDotNet.Artifacts/`（已被 Git 忽略），要更新上面的報告，就把裡面的 `*-report-github.md` 複製到 `results/`。

---

[第 26 章](../../07-advanced-topics/26-garbage-collection/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md)
