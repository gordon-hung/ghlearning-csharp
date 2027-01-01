# 第 34 章：記憶體回收（GC）：受控堆積、世代、LOH／POH 與 Dispose 模式

[English](README.md) ｜ 繁體中文

C# 寫 `new` 之後，從來不用寫「釋放記憶體」，因為 .NET 的記憶體回收器（garbage collector，GC）會自動找出不再使用的物件，把它們的記憶體收回來。這一章說明 GC 怎麼配置與回收記憶體、世代與大型物件堆積是什麼、工作站與伺服器 GC 的差別，以及 GC 管不到的原生資源要怎麼用 `Dispose` 模式和 `SafeHandle` 釋放，最後介紹觀察 GC 的方法。GC 不在 C# 文件的目錄裡，而是在 .NET 基礎文件的[記憶體回收](https://learn.microsoft.com/zh-tw/dotnet/standard/garbage-collection/)區。

前置知識：[第 7 章 類別與物件](../../02-fundamentals/07-classes-and-objects/README.zh-TW.md)（值型別與參考型別）、[第 20 章 例外處理](../../02-fundamentals/20-exception-handling/README.zh-TW.md)（`using` 與 `IDisposable`）。

### 重點摘要

- **受控堆積**：參考型別的物件配置在受控堆積上，配置只是把指標往後移，幾乎和在堆疊上配置一樣快；GC 從根（靜態欄位、區域變數、GC handle 等）出發，找不到的物件就是垃圾，回收後把活著的物件壓縮在一起
- **世代**：新物件在第 0 代，撐過一次回收升到第 1 代、再撐過升到第 2 代；大部分物件在第 0 代就死了，所以 GC 多半只回收第 0 代，便宜又快
- **LOH 與 POH**：85,000 bytes 以上的物件放在大型物件堆積（LOH），只在第 2 代回收時一起回收，平常不壓縮；`GC.AllocateArray(..., pinned: true)` 配置在釘選物件堆積（POH），永遠不會被搬動
- **GC 的種類**：工作站 GC 是一般程式的預設，伺服器 GC 每個邏輯 CPU 一個堆積、多條執行緒一起回收，吞吐量高但吃資源；背景 GC（預設開啟）讓第 2 代回收時程式還能繼續跑
- **原生資源**：GC 只管受控記憶體，檔案 handle 這類原生資源要靠 `Dispose` 釋放；優先用 `SafeHandle` 包裝，不要自己寫 finalizer；用 `using` 確保一定會呼叫 `Dispose`
- **少用的工具**：`GC.Collect` 幾乎不需要呼叫；`GC.KeepAlive` 讓物件至少活到某一行；弱參考讓物件「能用就用，被回收了就重建」
- **觀察**：程式裡用 `GC.CollectionCount`、`GC.GetGCMemoryInfo`、`GC.GetTotalAllocatedBytes`，程式外用 `dotnet-counters`

### 觀念講解

**比喻：** 受控堆積像一間自助餐廳的長桌。新客人（新物件）一律從桌子尾端接著坐下，帶位很快。清潔人員（GC）不定時巡一下，看哪些座位已經沒人在用（沒有任何變數指向它），把垃圾收走，再請還在吃的客人往前坐、把空位併到後面。剛坐下的客人通常很快就吃完離開，所以清潔人員最常只巡靠門口的新區（第 0 代）；待很久的老客人移到裡面的區域（第 2 代），很少去打擾。帶了大行李的客人（大型物件）安排在另一區（LOH），搬動太累，所以不請他們挪位。至於客人借走的雨傘（原生資源），清潔人員不會幫忙還，要客人自己還（`Dispose`）。

#### 受控堆積與配置

程式啟動時，執行階段保留一段連續的位址空間，叫做受控堆積（managed heap）。所有參考型別的物件都配置在這裡：受控堆積記著「下一個物件放哪裡」的指標，配置新物件只要把指標往後加，官方文件說這幾乎和在堆疊上配置一樣快。

範例第 1 段用 `GC.GetAllocatedBytesForCurrentThread()` 量配置了多少記憶體（x64）：

| 程式 | 配置 | 原因 |
| --- | --- | --- |
| `new PointClass(1, 2)`（類別，兩個 `int`） | 24 bytes | 物件標頭與型別資訊 16 bytes，加上兩個 `int` 8 bytes |
| `new PointStruct(1, 2)`（結構，兩個 `int`） | 0 bytes | 結構的值直接放在變數裡，這裡的區域變數不需要堆積 |
| `new int[10]` | 64 bytes | 陣列標頭與長度，加上 40 bytes 的元素 |

結構不是「永遠在堆疊上」：它放在變數所在的地方，當成類別的欄位或陣列元素時就跟著在堆積上，轉型成 `object`（boxing）時也會配置。[第 36 章](../36-span-and-stackalloc/README.zh-TW.md)的 `stackalloc` 和 `Span<T>` 就是利用這一點避開堆積配置。

**什麼時候回收、怎麼判斷誰還活著：** 第 0 代的配置量超過門檻（門檻會隨執行動態調整）、系統記憶體不足，或呼叫 `GC.Collect` 時，就會回收。GC 從應用程式的根（root）出發，包括靜態欄位、執行緒堆疊上的區域變數、CPU 暫存器、GC handle 與 finalization 佇列，找出所有走得到的物件；走不到的就是垃圾。回收分三個階段：標記活著的物件、更新指向會被搬動物件的參考、壓縮（把活著的物件往前搬，空間併到後面）。回收開始前，除了觸發回收的執行緒，所有受控執行緒都會暫停。

#### 世代：第 0、1、2 代

GC 的設計建立在一個觀察上：新物件通常很快就沒用了，舊物件通常會活很久。所以受控堆積分成三代，分開處理：

- **第 0 代**：新配置的小物件都在這裡。回收最頻繁，大部分物件在這一代就被回收。
- **第 1 代**：撐過一次第 0 代回收的物件，是短命與長命物件之間的緩衝。
- **第 2 代**：撐過第 1 代回收的物件，例如整個程式期間都在用的快取或靜態資料。撐過第 2 代回收的物件還是留在第 2 代。

回收某一代，會連同比它年輕的世代一起回收，所以第 2 代回收也叫完整回收（full GC），範例第 6 段的 `GC.Collect()` 讓三個計數各加 1 就是這個原因。範例第 2 段用 `GC.GetGeneration` 看同一個物件的世代：剛建立是第 0 代，`GC.Collect(0)` 之後是第 1 代，`GC.Collect(1)` 之後是第 2 代，之後再怎麼回收都停在第 2 代（`GC.MaxGeneration` 是 2）。

#### 大型物件堆積（LOH）與釘選物件堆積（POH）

85,000 bytes 以上的物件（通常是陣列）放在大型物件堆積（large object heap，LOH）。LOH 有時被稱為「第 3 代」，但它在邏輯上是跟第 2 代一起回收的，所以 `GC.GetGeneration` 回傳 2。範例第 3 段顯示 `new byte[84_000]` 在第 0 代、`new byte[85_000]` 在第 2 代。

LOH 和一般的小型物件堆積有幾個不同：

- **不壓縮**：搬動大物件太貴，GC 只把 LOH 上的死物件串成可重複使用的空閒清單（sweep）。需要時可以設定 `GCSettings.LargeObjectHeapCompactionMode` 讓下一次完整回收順便壓縮 LOH。
- **配置貴**：.NET 保證新物件的記憶體都是清空的，大物件的配置成本主要就是清空記憶體。
- **會觸發第 2 代回收**：LOH 的配置量超過門檻時觸發的是第 2 代回收。大量配置又丟掉短命的大陣列，會讓程式頻繁做完整回收。官方建議把大物件做成池重複使用，例如 `ArrayPool<T>`（下方量測有比較）。

.NET 5 加入了釘選物件堆積（pinned object heap，POH）。用 `GC.AllocateArray<T>(length, pinned: true)` 配置的陣列放在 POH，永遠不會被 GC 搬動，適合要長時間把位址交給原生程式碼的緩衝區，不必像[第 35 章](../35-native-interop/README.zh-TW.md)的 `fixed` 那樣每次釘住。範例中 POH 上的陣列同樣回報第 2 代。`GC.GetGCMemoryInfo().GenerationInfo` 依序是 Gen0、Gen1、Gen2、LOH、POH 五個區域，範例印出每一區回收後的大小。

#### 工作站 GC 與伺服器 GC

| | 工作站 GC | 伺服器 GC |
| --- | --- | --- |
| 預設 | 獨立執行的程式（主控台、桌面程式）的預設 | 要另外設定；由主機裝載的程式（例如 ASP.NET）由主機決定用哪一種 |
| 回收在哪裡執行 | 觸發回收的那條使用者執行緒，一般優先權 | 每個邏輯 CPU 一條專用執行緒（Windows 上是最高優先權） |
| 堆積 | 一個 | 每個邏輯 CPU 一個，同時回收 |
| 特性 | 資源用量小，適合用戶端程式 | 堆積一樣大時回收比較快、吞吐量高，但很吃資源 |

只有一個邏輯 CPU 的機器一律使用工作站 GC。同一台機器跑很多個用伺服器 GC 的行程時，它們會互相搶 CPU；官方建議跑上百個執行個體時，改用工作站 GC 並關閉背景 GC。伺服器 GC 從 .NET 9 起預設啟用 DATAS（Dynamic adaptation to application sizes），讓堆積大小隨應用程式長期存活的資料量調整。

**背景 GC**：第 2 代回收比較久，背景 GC 讓它在專用的背景執行緒上進行，期間程式繼續執行，需要時還能插進第 0、1 代的回收（這種插進來的回收叫前景回收，會暫停所有受控執行緒）。背景 GC 只用在第 2 代，預設開啟，工作站與伺服器 GC 都支援；它取代了 .NET Framework 早期的「並行 GC」。

**怎麼設定**：在 `.csproj` 加 `<ServerGarbageCollection>true</ServerGarbageCollection>` 改用伺服器 GC，加 `<ConcurrentGarbageCollection>false</ConcurrentGarbageCollection>` 關閉背景 GC；也可以用 `runtimeconfig.json` 的 `System.GC.Server`、`System.GC.Concurrent`，或環境變數 `DOTNET_gcServer`、`DOTNET_gcConcurrent`。範例第 4 段印出目前的設定：預設是 `IsServerGC = False`、`LatencyMode = Interactive`（啟用背景 GC）；設定 `DOTNET_gcServer=1` 再執行會變成 `IsServerGC = True`，設定 `DOTNET_gcConcurrent=0` 則 `LatencyMode` 變成 `Batch`（關閉背景 GC）。

#### finalizer 與 Dispose 模式

GC 只管受控記憶體。檔案 handle、視窗 handle、網路連線、用 `Marshal.AllocHGlobal` 配置的記憶體這類原生資源，GC 知道包裝它的物件什麼時候死了，卻不知道怎麼釋放資源本身。釋放原生資源有兩條路：

- **`Dispose`（確定性釋放）**：使用者用完就呼叫，資源立刻歸還。用 `using` 陳述式或 `using` 宣告，離開範圍時一定會呼叫，就算中途丟出例外也一樣（見[第 20 章](../../02-fundamentals/20-exception-handling/README.zh-TW.md)）。
- **finalizer（保底）**：C# 用 `~類別名稱()` 宣告。使用者忘了 `Dispose` 時，GC 發現物件死了，會把它交給 finalizer 執行緒呼叫 finalizer。執行時間不確定、執行順序不確定；而且官方文件說明，有 finalizer 的物件至少要兩次回收才能收回記憶體：第一次回收發現它死了，先排進佇列執行 finalizer，下一次回收才真正收走。.NET 5 以後，程式結束時也不會執行還沒執行的 finalizer。

範例第 5 段實際示範：

- 忘了 `Dispose` 的物件 A，回收一次後由 finalizer 釋放。這時短弱參考已經失效（`False`），但追蹤復活的長弱參考還指得到它（`True`），因為記憶體還沒收走；再回收一次，長弱參考才失效。這就是「至少兩次回收」。
- 用 `using` 包起來的物件 B，離開範圍時由 `Dispose` 釋放，`Dispose` 裡呼叫了 `GC.SuppressFinalize(this)`，之後的回收不會再執行它的 finalizer，輸出只有「B 由 Dispose 釋放」一次。

**標準的 Dispose 模式**：

- `Dispose()` 呼叫 `Dispose(true)`，再呼叫 `GC.SuppressFinalize(this)`。
- 沒有 `sealed` 的類別提供 `protected virtual void Dispose(bool disposing)`：`disposing` 為 `true` 表示是使用者呼叫的，可以釋放其他受控物件；為 `false` 表示是 finalizer 呼叫的，只能釋放原生資源，因為其他受控物件可能已經先被 finalize 了。
- `Dispose` 要能重複呼叫，第二次之後什麼都不做。

**優先用 `SafeHandle`**：官方建議把原生資源包在 `SafeHandle` 的衍生類別裡，而不是自己寫 finalizer。`SafeHandle` 自己有 finalizer，並保證 `ReleaseHandle` 只會被呼叫一次；擁有它的類別只要 `sealed`、實作 `IDisposable`，在 `Dispose` 裡轉交給它，完全不用寫 finalizer。.NET 內建 `SafeFileHandle`、`SafeWaitHandle`、`SafeRegistryHandle` 等。範例的 `NativeMemoryHandle` 繼承 `SafeHandleZeroOrMinusOneIsInvalid`，包裝 `Marshal.AllocHGlobal` 的記憶體：`Dispose` 兩次，`ReleaseHandle` 只執行一次；忘了 `Dispose` 的那個，回收後由 `SafeHandle` 的 finalizer 釋放。[第 35 章](../35-native-interop/README.zh-TW.md)的 P/Invoke 也建議用 `SafeHandle` 傳遞 handle。

#### GC.Collect、GC.KeepAlive 與弱參考

- **`GC.Collect`**：強制回收。官方文件說幾乎所有情況都不需要呼叫，GC 會自己挑最好的時機；頻繁強制回收反而會拖慢效能。少數例外是程式在某個時間點剛釋放大量記憶體（例如關掉一個很大的視窗）。`GC.Collect(generation, GCCollectionMode.Optimized)` 讓 GC 自己判斷值不值得回收。這一章的範例呼叫 `GC.Collect` 只是為了示範行為。
- **`GC.KeepAlive(obj)`**：讓物件至少活到呼叫 `KeepAlive` 的那一行。JIT 最佳化後的程式碼裡，區域變數最後一次被使用之後，物件就可能被回收，即使方法還沒結束。如果只把物件裡的原生 handle 交給原生程式碼、之後不再碰物件本身，物件可能在原生程式碼還在用 handle 時就被 finalize，handle 跟著被釋放。範例第 6 段的兩個方法取出 `Handle` 之後強制回收：沒有 `KeepAlive` 的那個，在 Release 組態（`dotnet run -c Release`）下物件已經被 finalize（`True`）；有 `KeepAlive` 的那個不會（`False`）。Debug 組態（預設的 `dotnet run`）不做這種最佳化，區域變數會活到方法結束，所以兩個都是 `False`。把 `SafeHandle` 傳給 P/Invoke 時，平台叫用會在呼叫期間保住它，不需要自己寫 `KeepAlive`（見 `SafeHandle` 的官方說明）。
- **弱參考（`WeakReference<T>`）**：一般的參考是強參考，只要還指著，物件就不會被回收。弱參考允許 GC 回收物件，但在回收前還能透過 `TryGetTarget` 取回強參考繼續用。適合佔很多記憶體、但被回收了也能重建的物件，例如大型快取。範例中還有強參考時，回收之後 `TryGetTarget` 是 `True`；只剩弱參考時是 `False`。官方建議不要對小物件用弱參考（弱參考本身就差不多大），也不要拿它代替正式的快取策略。

#### 觀察 GC

在程式裡：

| API | 回傳什麼 |
| --- | --- |
| `GC.CollectionCount(generation)` | 程式啟動以來，該代被回收了幾次（回收高世代也會算進低世代） |
| `GC.GetAllocatedBytesForCurrentThread()`、`GC.GetTotalAllocatedBytes()` | 目前執行緒、整個行程累計配置了多少 bytes |
| `GC.GetGCMemoryInfo()` | 最近一次回收的資訊：第幾次（`Index`）、回收哪一代、有沒有壓縮、是不是背景回收、堆積大小、暫停時間百分比、各區域大小 |
| `GC.GetTotalPauseDuration()` | 程式啟動以來 GC 暫停程式的總時間 |
| `GCSettings.IsServerGC`、`GCSettings.LatencyMode` | 目前用的 GC 種類與延遲模式 |

範例第 7 段配置 100 萬個 `byte[100]`（約 127 MB），期間大約有 9 次第 0 代回收、沒有第 1、2 代回收，因為這些陣列一配置完就沒用了，全部死在第 0 代。

在程式外，用 `dotnet-counters` 即時觀察執行中的行程（安裝：`dotnet tool install --global dotnet-counters`）：

```
dotnet-counters monitor --name 34-garbage-collection --counters System.Runtime[dotnet.gc.collections,dotnet.gc.heap.total_allocated,dotnet.gc.last_collection.heap.size]
```

`dotnet.gc.collections` 依 `gen0`／`gen1`／`gen2` 分別列出回收次數，`dotnet.gc.last_collection.heap.size` 依 `gen0`、`gen1`、`gen2`、`loh`、`poh` 列出各區域大小。這些 `System.Runtime` 計量從 .NET 9 開始提供，.NET 8 以前的程式會改顯示舊的 EventCounters（例如 `gen-0-gc-count`）。`dotnet-counters` 適合觀察長時間執行的程式，例如 Web 服務；本章的範例不到一秒就結束，沒有實際用它觀察。實際的輸出，以及用 `dotnet-gcdump`、`dotnet-dump` 找出誰留住記憶體，見[第 49 章](../49-observability/README.zh-TW.md)；從症狀一路找到要改的方法，見[第 37 章](../37-performance-and-memory/README.zh-TW.md)。

#### 用 BenchmarkDotNet 量測的結果

[量測報告](../../benchmarks/34-gc-benchmarks/README.zh-TW.md)的數字取自 i7-12700、.NET 11.0.1，換一台機器會不同，比較倍數比比較絕對時間更有意義。`Gen0`／`Gen1`／`Gen2` 欄是每 1,000 次呼叫發生幾次該代回收。

每次呼叫建立 1,000 個兩個 `int` 的物件：

| 寫法 | 平均時間 | 倍數 | 配置的記憶體 | 每千次呼叫的回收 |
| --- | ---: | ---: | ---: | --- |
| 結構 | 0.38 μs | 0.11 | 0 B | 沒有 |
| 類別（基準） | 3.46 μs | 1.00 | 24,000 B | Gen0 1.83 |
| 有（空的）finalizer 的類別 | 90.49 μs | 26.17 | 24,000 B | Gen0 1.83、Gen1 1.71 |

每次呼叫取得一個陣列：

| 寫法 | 平均時間 | 倍數 | 配置的記憶體 | 每千次呼叫的回收 |
| --- | ---: | ---: | ---: | --- |
| `new byte[80_000]`（小型物件堆積，基準） | 2,481 ns | 1.00 | 80,024 B | Gen0 6.10、Gen1 1.52 |
| `new byte[90_000]`（LOH） | 5,500 ns | 2.24 | 90,042 B | Gen0、Gen1、Gen2 各 28.56 |
| `ArrayPool<byte>.Shared` 借 90,000 bytes 再歸還 | 7.1 ns | 0.003 | 0 B | 沒有 |

8 條執行緒各建立 100,000 個小物件（每次呼叫共配置 18.31 MB）：

| GC | 平均時間 | 倍數 | 每千次呼叫的回收 |
| --- | ---: | ---: | --- |
| 工作站 GC（基準） | 1.02 ms | 1.00 | Gen0 1,471.68、Gen1 41.99 |
| 伺服器 GC | 1.22 ms | 1.19 | Gen0 406.25 |

怎麼解讀：

- 類別和結構存的資料一樣，類別每個物件要 24 bytes 的堆積配置，時間約是結構的 9 倍，還會引發第 0 代回收。
- 加上一個什麼都不做的 finalizer，配置一樣多，時間卻變成 26 倍：每個物件都要登記到 finalization 佇列，死掉時還要先排隊執行 finalizer，所以撐過回收、升到第 1 代（`Gen1` 欄）。這就是不要寫空 finalizer 的原因。
- 只差 10 KB，90,000 bytes 的陣列落在 LOH，時間是 80,000 bytes 的 2.2 倍，而且大約每 35 次配置就觸發一次第 2 代回收；80,000 bytes 的陣列只引發少量第 0、1 代回收。用 `ArrayPool<T>` 重複使用同一塊緩衝區，完全不配置。
- 伺服器 GC 每個 CPU 一個堆積，回收次數少很多（406 次對 1,472 次），但在這個短時間、堆積很小的量測裡，每次呼叫反而慢一點。伺服器 GC 的優勢在大堆積、長時間高吞吐量的服務；要不要換，應該用自己的工作負載實測，不要只看這個數字。

### 範例程式

```csharp
using System.Runtime;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

// 1. 受控堆積與配置：參考型別配置在受控堆積上，結構放在變數所在的位置
Console.WriteLine("== 1. 受控堆積與配置 ==");
long before = GC.GetAllocatedBytesForCurrentThread();
Holder.Keep = new PointClass(1, 2);
long classBytes = GC.GetAllocatedBytesForCurrentThread() - before;

before = GC.GetAllocatedBytesForCurrentThread();
PointStruct point = new PointStruct(1, 2);
long structBytes = GC.GetAllocatedBytesForCurrentThread() - before;

before = GC.GetAllocatedBytesForCurrentThread();
Holder.Keep = new int[10];
long arrayBytes = GC.GetAllocatedBytesForCurrentThread() - before;

Console.WriteLine($"new PointClass(1, 2)：配置 {classBytes} bytes");
Console.WriteLine($"new PointStruct(1, 2)：配置 {structBytes} bytes（X = {point.X}）");
Console.WriteLine($"new int[10]：配置 {arrayBytes} bytes");

// 2. 世代：新物件在第 0 代，撐過一次回收就升一代，最多到第 2 代
Console.WriteLine("== 2. 世代 ==");
object survivor = new object();
Console.WriteLine($"GC.MaxGeneration = {GC.MaxGeneration}");
Console.WriteLine($"剛建立：第 {GC.GetGeneration(survivor)} 代");
GC.Collect(0);
Console.WriteLine($"撐過第 0 代回收：第 {GC.GetGeneration(survivor)} 代");
GC.Collect(1);
Console.WriteLine($"再撐過第 1 代回收：第 {GC.GetGeneration(survivor)} 代");
GC.Collect();
Console.WriteLine($"完整回收之後：還是第 {GC.GetGeneration(survivor)} 代");

// 3. 大型物件堆積（LOH）與釘選物件堆積（POH）
Console.WriteLine("== 3. LOH 與 POH ==");
byte[] small = new byte[84_000];
byte[] large = new byte[85_000];
byte[] pinned = GC.AllocateArray<byte>(1_000, pinned: true);
Console.WriteLine($"new byte[84_000]：第 {GC.GetGeneration(small)} 代（小型物件堆積）");
Console.WriteLine($"new byte[85_000]：第 {GC.GetGeneration(large)} 代（LOH，跟著第 2 代一起回收）");
Console.WriteLine($"GC.AllocateArray(pinned: true)：第 {GC.GetGeneration(pinned)} 代（POH）");
GC.Collect();
GCMemoryInfo heapInfo = GC.GetGCMemoryInfo();
string[] heapNames = ["Gen0", "Gen1", "Gen2", "LOH", "POH"];
for (int i = 0; i < heapInfo.GenerationInfo.Length; i++)
{
    Console.WriteLine($"  {heapNames[i],-4} 回收後大小：{heapInfo.GenerationInfo[i].SizeAfterBytes:N0} bytes");
}
GC.KeepAlive(small);
GC.KeepAlive(large);
GC.KeepAlive(pinned);

// 4. GC 的種類：工作站或伺服器、是否使用背景 GC
Console.WriteLine("== 4. 工作站與伺服器 GC、背景 GC ==");
Console.WriteLine($"GCSettings.IsServerGC = {GCSettings.IsServerGC}");
Console.WriteLine($"GCSettings.LatencyMode = {GCSettings.LatencyMode}（Interactive 表示啟用背景 GC，Batch 表示關閉）");

// 5. finalizer 與 Dispose 模式
Console.WriteLine("== 5. finalizer、Dispose 與 SafeHandle ==");
Log.Lines.Clear();
(WeakReference shortRef, WeakReference longRef) = CreateForgottenResource();
GC.Collect();
GC.WaitForPendingFinalizers();
Console.WriteLine($"忘了 Dispose，回收一次之後：{string.Join("、", Log.Lines)}");
Console.WriteLine($"  短弱參考還活著嗎？{shortRef.IsAlive}；長弱參考（追蹤復活）還活著嗎？{longRef.IsAlive}");
GC.Collect();
Console.WriteLine($"  再回收一次之後，長弱參考還活著嗎？{longRef.IsAlive}");

Log.Lines.Clear();
using (FinalizableResource resource = new FinalizableResource("B"))
{
    Log.Lines.Add("使用 B");
}
GC.Collect();
GC.WaitForPendingFinalizers();
Console.WriteLine($"用 using 包起來：{string.Join("、", Log.Lines)}");

Log.Lines.Clear();
NativeBuffer buffer = new NativeBuffer(64);
buffer.Dispose();
buffer.Dispose();
Console.WriteLine($"SafeHandle 包裝的原生記憶體，Dispose 兩次：{string.Join("、", Log.Lines)}，IsClosed = {buffer.IsClosed}");

Log.Lines.Clear();
CreateForgottenBuffer();
GC.Collect();
GC.WaitForPendingFinalizers();
Console.WriteLine($"SafeHandle 忘了 Dispose，回收之後：{string.Join("、", Log.Lines)}");

// 6. GC.Collect、GC.KeepAlive 與弱參考
Console.WriteLine("== 6. GC.Collect、KeepAlive 與弱參考 ==");
int gen0 = GC.CollectionCount(0), gen1 = GC.CollectionCount(1), gen2 = GC.CollectionCount(2);
GC.Collect();
Console.WriteLine($"GC.Collect() 一次：Gen0 +{GC.CollectionCount(0) - gen0}，Gen1 +{GC.CollectionCount(1) - gen1}，Gen2 +{GC.CollectionCount(2) - gen2}");

byte[] strong = new byte[1_000];
WeakReference<byte[]> withStrong = new WeakReference<byte[]>(strong);
WeakReference<byte[]> weakOnly = CreateWeakOnly();
GC.Collect();
Console.WriteLine($"還有強參考時，回收之後弱參考取得到嗎？{withStrong.TryGetTarget(out _)}");
Console.WriteLine($"只剩弱參考時，回收之後弱參考取得到嗎？{weakOnly.TryGetTarget(out _)}");
GC.KeepAlive(strong);

Console.WriteLine($"方法還沒結束，物件就被 finalize 了嗎？沒有 KeepAlive：{FinalizedWithoutKeepAlive()}，有 KeepAlive：{FinalizedWithKeepAlive()}");

// 7. 觀察 GC：計數、配置量、暫停時間與最近一次回收的資訊
Console.WriteLine("== 7. 觀察 GC ==");
gen0 = GC.CollectionCount(0);
gen1 = GC.CollectionCount(1);
gen2 = GC.CollectionCount(2);
long allocatedBefore = GC.GetTotalAllocatedBytes();
for (int i = 0; i < 1_000_000; i++)
{
    Holder.Keep = new byte[100];
}
Console.WriteLine($"配置 100 萬個 byte[100]：約 {(GC.GetTotalAllocatedBytes() - allocatedBefore) / 1_000_000} MB");
Console.WriteLine($"期間的回收次數：Gen0 +{GC.CollectionCount(0) - gen0}，Gen1 +{GC.CollectionCount(1) - gen1}，Gen2 +{GC.CollectionCount(2) - gen2}");
GCMemoryInfo last = GC.GetGCMemoryInfo();
Console.WriteLine($"最近一次回收：第 {last.Index} 次，第 {last.Generation} 代，壓縮 = {last.Compacted}，背景 = {last.Concurrent}");
Console.WriteLine($"受控堆積大小 {last.HeapSizeBytes / 1024:N0} KB，暫停時間佔 {last.PauseTimePercentage:0.##}%");
Console.WriteLine($"程式啟動以來 GC 暫停的總時間：{GC.GetTotalPauseDuration().TotalMilliseconds:0.##} ms");

// 建立一個沒有 Dispose 的物件，回傳指向它的短弱參考與長弱參考
[MethodImpl(MethodImplOptions.NoInlining)]
static (WeakReference, WeakReference) CreateForgottenResource()
{
    FinalizableResource resource = new FinalizableResource("A");
    return (new WeakReference(resource), new WeakReference(resource, trackResurrection: true));
}

[MethodImpl(MethodImplOptions.NoInlining)]
static void CreateForgottenBuffer()
{
    _ = new NativeBuffer(32);
}

// 建立物件後只留下弱參考，沒有任何變數指向它
[MethodImpl(MethodImplOptions.NoInlining)]
static WeakReference<byte[]> CreateWeakOnly() => new WeakReference<byte[]>(new byte[1_000]);

// 取出原生資源的 handle 之後就不再碰物件本身；最佳化過的程式碼裡，GC 可能在方法結束前就認定物件沒用了
[MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.AggressiveOptimization)]
static bool FinalizedWithoutKeepAlive()
{
    StrongBox<bool> finalized = new StrongBox<bool>();
    FinalizableResource resource = new FinalizableResource("C") { OnFinalized = () => finalized.Value = true };
    IntPtr handle = resource.Handle;
    GC.Collect();
    GC.WaitForPendingFinalizers();
    return finalized.Value && handle != IntPtr.Zero;   // 這時還在使用 handle，假裝原生程式碼還在用它
}

[MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.AggressiveOptimization)]
static bool FinalizedWithKeepAlive()
{
    StrongBox<bool> finalized = new StrongBox<bool>();
    FinalizableResource resource = new FinalizableResource("D") { OnFinalized = () => finalized.Value = true };
    IntPtr handle = resource.Handle;
    GC.Collect();
    GC.WaitForPendingFinalizers();
    bool result = finalized.Value && handle != IntPtr.Zero;
    GC.KeepAlive(resource);   // 讓 resource 至少活到這一行
    return result;
}

static class Holder
{
    public static object? Keep;
}

static class Log
{
    public static readonly List<string> Lines = [];
}

class PointClass(int x, int y)
{
    public int X = x;
    public int Y = y;
}

struct PointStruct(int x, int y)
{
    public int X = x;
    public int Y = y;
}

// 示範用：直接持有原生資源、自己寫 finalizer 的類別（實務上優先改用 SafeHandle）
// 為了讓輸出看得到 finalizer 有沒有執行，才在 finalizer 裡寫 Log、呼叫委派；實務上 finalizer 只該釋放原生資源
class FinalizableResource : IDisposable
{
    private readonly string _name;
    private bool _disposed;

    public FinalizableResource(string name)
    {
        _name = name;
        Handle = new IntPtr(42);
    }

    public IntPtr Handle { get; }

    public Action? OnFinalized { get; set; }

    ~FinalizableResource()
    {
        Dispose(disposing: false);
        OnFinalized?.Invoke();
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;
        if (OnFinalized is null)
        {
            Log.Lines.Add(disposing ? $"{_name} 由 Dispose 釋放" : $"{_name} 由 finalizer 釋放");
        }
    }
}

// 用 SafeHandle 包裝 Marshal.AllocHGlobal 配置的原生記憶體
sealed class NativeMemoryHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    public NativeMemoryHandle(int size) : base(ownsHandle: true)
    {
        SetHandle(Marshal.AllocHGlobal(size));
    }

    protected override bool ReleaseHandle()
    {
        Marshal.FreeHGlobal(handle);
        Log.Lines.Add("ReleaseHandle 釋放原生記憶體");
        return true;
    }
}

// 擁有 SafeHandle 的類別：sealed、不需要自己寫 finalizer，Dispose 只要轉交給 SafeHandle
sealed class NativeBuffer : IDisposable
{
    private readonly NativeMemoryHandle _handle;

    public NativeBuffer(int size)
    {
        _handle = new NativeMemoryHandle(size);
    }

    public bool IsClosed => _handle.IsClosed;

    public void Dispose() => _handle.Dispose();
}
```

執行後依序是（第 3、7 段的大小、次數與時間會隨執行與機器而變）：

- **第 1 段**：類別配置 24 bytes、結構 0 bytes、`int[10]` 64 bytes。
- **第 2 段**：`GC.MaxGeneration = 2`，物件依序是第 0、1、2 代，完整回收後還是第 2 代。
- **第 3 段**：`byte[84_000]` 第 0 代，`byte[85_000]` 與 POH 上的陣列第 2 代，接著列出 Gen0、Gen1、Gen2、LOH、POH 回收後的大小，LOH 約 85 KB 就是那個 `byte[85_000]`。
- **第 4 段**：`IsServerGC = False`、`LatencyMode = Interactive`。
- **第 5 段**：「A 由 finalizer 釋放」，短弱參考 `False`、長弱參考 `True`，再回收一次後長弱參考 `False`；「使用 B、B 由 Dispose 釋放」；`SafeHandle` 兩次都只印一次「ReleaseHandle 釋放原生記憶體」，`IsClosed = True`。
- **第 6 段**：`GC.Collect()` 讓 Gen0、Gen1、Gen2 各加 1；有強參考時弱參考 `True`，只剩弱參考時 `False`；`KeepAlive` 那一行在 Debug 組態是 `False`、`False`，Release 組態是 `True`、`False`。
- **第 7 段**：配置約 127 MB，回收次數、最近一次回收的資訊與暫停時間每次執行都不同。

### 常見錯誤

- **忘了 `Dispose`，以為 GC 會處理**：GC 不會呼叫 `Dispose`，只會在很久以後（甚至永遠不會）執行 finalizer。檔案、連線、`ThreadLocal<T>`（見[第 41 章](../41-lazy-and-thread-local/README.zh-TW.md)）這類實作 `IDisposable` 的物件，一律用 `using`。`HttpClient` 是例外：不要每個請求建立再釋放一個，見[第 47 章](../47-ihttpclientfactory/README.zh-TW.md)。
- **自己寫 finalizer 包原生資源**：容易寫錯，物件也要多撐一次回收。改用 `SafeHandle`。只有受控資源的類別完全不需要 finalizer。
- **寫空的 finalizer**：每個有 finalizer 的物件都會登記到 finalization 佇列，空的 finalizer 只會白白拖慢配置與回收（見下方量測）。
- **在 finalizer 裡存取其他受控物件**：它們可能已經先被 finalize 了。finalizer（`Dispose(false)`）只釋放原生資源。
- **在程式裡到處呼叫 `GC.Collect()`**：打亂 GC 的自我調整，還會把短命物件提早升到高世代。想知道記憶體用量，用 `GC.GetGCMemoryInfo` 或 `dotnet-counters`，不要靠強制回收。
- **反覆配置又丟掉大陣列**：每個 85,000 bytes 以上的陣列都在 LOH，會觸發第 2 代回收。重複使用緩衝區，或用 `ArrayPool<T>`（見[第 36 章](../36-span-and-stackalloc/README.zh-TW.md)）。
- **以為物件會活到方法結束**：Release 組態下，物件在最後一次被使用後就可能被回收。只把原生 handle 交出去時，要用 `SafeHandle` 或 `GC.KeepAlive`。
- **用靜態集合或事件忘了取消訂閱，造成「記憶體洩漏」**：GC 只回收走不到的物件；被靜態欄位、快取或事件訂閱指著的物件永遠走得到，就永遠不會被回收。事件怎麼取消訂閱見[第 29 章](../../06-csharp-concepts/29-delegates-and-events/README.zh-TW.md)。

### 資料來源與延伸閱讀

- [Microsoft Learn：記憶體回收](https://learn.microsoft.com/zh-tw/dotnet/standard/garbage-collection/)
- [Microsoft Learn：記憶體回收的基本概念](https://learn.microsoft.com/zh-tw/dotnet/standard/garbage-collection/fundamentals)（受控堆積、根、世代、回收的階段；這一章的主要來源）
- [Microsoft Learn：Windows 系統上的大型物件堆積](https://learn.microsoft.com/zh-tw/dotnet/standard/garbage-collection/large-object-heap)（85,000 bytes 門檻、不壓縮、效能影響）
- [Microsoft Learn：工作站與伺服器記憶體回收](https://learn.microsoft.com/zh-tw/dotnet/standard/garbage-collection/workstation-server-gc)
- [Microsoft Learn：背景記憶體回收](https://learn.microsoft.com/zh-tw/dotnet/standard/garbage-collection/background-gc)
- [Microsoft Learn：記憶體回收的執行階段設定選項](https://learn.microsoft.com/zh-tw/dotnet/core/runtime-config/garbage-collector)（`System.GC.Server`、`System.GC.Concurrent`、對應的 MSBuild 屬性與環境變數、DATAS）
- [Microsoft Learn：GCLatencyMode 列舉](https://learn.microsoft.com/zh-tw/dotnet/api/system.runtime.gclatencymode)
- [Microsoft Learn：實作 Dispose 方法](https://learn.microsoft.com/zh-tw/dotnet/standard/garbage-collection/implementing-dispose)（Dispose 模式、`SafeHandle`）
- [Microsoft Learn：SafeHandle 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.runtime.interopservices.safehandle)（避免 handle 在平台叫用期間被提早回收）
- [Microsoft Learn：Object.Finalize 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.object.finalize)（finalization 佇列、至少兩次回收、`SafeHandle` 替代方案）
- [Microsoft Learn：完成項（C# 程式設計手冊）](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/classes-and-structs/finalizers)（不要寫空的 finalizer；.NET 5 以後結束時不執行 finalizer）
- [Microsoft Learn：強制回收](https://learn.microsoft.com/zh-tw/dotnet/standard/garbage-collection/induced)（`GC.Collect` 與 `GCCollectionMode`）
- [Microsoft Learn：GC.KeepAlive 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.gc.keepalive)
- [Microsoft Learn：弱式參考](https://learn.microsoft.com/zh-tw/dotnet/standard/garbage-collection/weak-references)
- [Microsoft Learn：GC.AllocateArray 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.gc.allocatearray)
- [Microsoft Learn：.NET 執行階段計量](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/built-in-metrics-runtime)（`dotnet.gc.collections`、各區域大小，含 POH）
- [Microsoft Learn：調查效能計數器（dotnet-counters）](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/dotnet-counters)

以上連結皆於 2026-12-21 實際開啟確認。範例裡的配置大小、世代、finalizer 與弱參考的行為，以及 `DOTNET_gcServer`、`DOTNET_gcConcurrent` 的效果，是在 .NET 11.0.1（Windows x64）上實際執行得到的；`GC.KeepAlive` 那一行的 Debug／Release 差異也分別執行確認過。這一章的效能數據出自本 repo 的 [BenchmarkDotNet 報告](../../benchmarks/34-gc-benchmarks/README.zh-TW.md)，量測環境記錄在報告開頭。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 07-advanced-topics/34-garbage-collection
dotnet run
```

想看 `GC.KeepAlive` 在最佳化後的差異，改用 Release 組態：`dotnet run -c Release`。想換成伺服器 GC 或關閉背景 GC，在 Git Bash 裡分別執行 `DOTNET_gcServer=1 dotnet run`、`DOTNET_gcConcurrent=0 dotnet run`（PowerShell 先執行 `$env:DOTNET_gcServer = "1"`）。

---

[← 上一章](../33-expression-trees/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../35-native-interop/README.zh-TW.md)
