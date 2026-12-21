# 第 24 章的效能量測：生產者／消費者佇列

[English](README.md) ｜ 繁體中文

用 [BenchmarkDotNet](https://benchmarkdotnet.org/) 量測[第 24 章：生產者／消費者佇列](../../08-advanced-topics/24-producer-consumer-queues/README.zh-TW.md)裡提到的效能差異。量測程式在 [`Program.cs`](Program.cs)。

### 量測項目

每個量測都是一個生產者、一個消費者（用 `Task.Run` 執行），傳遞 100,000 個整數，消費者把它們加總。時間是整批傳完的時間。

- **`UnboundedQueueBenchmarks`**（沒有容量上限）：
  - `Channel_Unbounded`（基準）：`Channel.CreateUnbounded`（`SingleReader`、`SingleWriter`），`TryWrite` 寫入，`ReadAllAsync` 讀取
  - `ConcurrentQueue_SpinWait`：`Enqueue` 寫入，消費者用 `TryDequeue` 加 `SpinWait` 輪詢，靠 `Volatile` 旗標知道生產者結束
  - `BlockingCollection_Unbounded`：`Add` 寫入，`GetConsumingEnumerable` 讀取
  - `BufferBlock_Unbounded`：`Post` 寫入，`OutputAvailableAsync` 加 `TryReceive` 讀取
- **`BoundedQueueBenchmarks`**（容量上限 100，生產者要等空位）：
  - `Channel_Bounded_Wait`（基準）：`Channel.CreateBounded`（`FullMode` 預設的 `Wait`），`await WriteAsync` 寫入
  - `BlockingCollection_Bounded`：`boundedCapacity` 100，`Add` 寫入
  - `BufferBlock_Bounded_SendAsync`：`BoundedCapacity` 100，`await SendAsync` 寫入

### 量測結果

BenchmarkDotNet 產生的報告，開頭記錄了量測用的機器、系統版本與 .NET 版本：

- [UnboundedQueueBenchmarks 報告](results/UnboundedQueueBenchmarks-report-github.md)
- [BoundedQueueBenchmarks 報告](results/BoundedQueueBenchmarks-report-github.md)

怎麼看：`Mean` 是每次呼叫（傳完 100,000 筆）的平均時間；`Ratio` 是相對於同一組基準（1.00）的倍數；`Allocated` 是每次呼叫配置的記憶體。生產者與消費者在不同執行緒上跑，結果受執行緒排程影響，`StdDev` 比單執行緒的量測大。不同機器的數字會不同，比較倍數比比較絕對時間更有意義。

### 執行量測

量測一定要用 Release 組態，全部跑完大約 8 分鐘：

```
cd benchmarks/24-producer-consumer-benchmarks
dotnet run -c Release
```

只想跑一部分時加上篩選，例如 `dotnet run -c Release -- --filter *Bounded*`。BenchmarkDotNet 會把結果寫到 `BenchmarkDotNet.Artifacts/`（已被 Git 忽略），要更新上面的報告，就把裡面的 `*-report-github.md` 複製到 `results/`。

---

[第 24 章](../../08-advanced-topics/24-producer-consumer-queues/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md)
