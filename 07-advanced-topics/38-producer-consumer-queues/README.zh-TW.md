# 第 38 章：生產者／消費者佇列：Channel<T>、ConcurrentQueue<T>、BlockingCollection<T> 與 TPL Dataflow

[English](README.md) ｜ 繁體中文

一邊不斷產生工作（收到的訂單、要寄的信、要處理的檔案），另一邊把工作取出來處理，中間需要一個多執行緒都能安全使用的佇列，這就是生產者／消費者模式。.NET 內建四種常見的選擇：`Channel<T>`、`ConcurrentQueue<T>`、`BlockingCollection<T>`，以及 TPL Dataflow 的 `BufferBlock<T>`。它們都能「放進去、取出來」，差別在沒資料時怎麼等、塞滿時怎麼辦、怎麼通知「不會再有資料了」，以及怎麼取消。這一章把四者放在一起比較，並用 BenchmarkDotNet 量出差距。

前置知識：[第 26 章 非同步 async/await 基礎](../../05-asynchronous-programming/26-async-await/README.zh-TW.md)、[第 37 章 Dictionary 與 ConcurrentDictionary](../37-dictionary-vs-concurrent-dictionary/README.zh-TW.md)、[第 39 章 .NET 的鎖](../39-locking-in-dotnet/README.zh-TW.md)（`SemaphoreSlim` 與阻塞的概念）。

### 重點摘要

- **執行模型**：`Channel<T>` 和 `BufferBlock<T>` 用 `await` 等資料，等待時不佔執行緒；`BlockingCollection<T>` 的 `Take` 會讓執行緒停在原地等；`ConcurrentQueue<T>` 沒有等待機制，沒資料時 `TryDequeue` 立刻回傳 `false`
- **背壓與容量**：`Channel.CreateBounded` 用 `BoundedChannelFullMode` 決定滿了怎麼辦（`Wait`、`DropNewest`、`DropOldest`、`DropWrite`）；Dataflow 用 `BoundedCapacity`，滿了 `Post` 回傳 `false`、`SendAsync` 會等空位；`BlockingCollection<T>` 的 `Add` 會阻塞；`ConcurrentQueue<T>` 沒有上限
- **完成**：Channel 用 `Writer.Complete()`，讀完剩下的資料後 `Reader.Completion` 才完成；`BlockingCollection<T>` 用 `CompleteAdding()`；Dataflow 用 `Complete()` 與 `Completion`，串接區塊時要設 `PropagateCompletion` 完成才會往下傳；`ConcurrentQueue<T>` 沒有完成的概念
- **取消**：Channel、`BlockingCollection<T>`、Dataflow 的等待方法都收 `CancellationToken`；Dataflow 區塊還能在建立時帶 token，取消後整個區塊停止並清掉緩衝
- **怎麼選**：新寫的非同步程式用 `Channel<T>`；需要多階段處理管線、平行度控制時用 TPL Dataflow；同步的舊程式碼用 `BlockingCollection<T>`；`ConcurrentQueue<T>` 適合當作執行緒安全的集合，不適合單獨拿來做會等待的佇列

### 觀念講解

**比喻：** 四種佇列像四種餐廳出餐口。`ConcurrentQueue<T>` 是一張檯子，服務生要自己一直走過去看有沒有菜；`BlockingCollection<T>` 是服務生站在出餐口前一直等，等的時候什麼事都不能做；`Channel<T>` 是出餐口裝了呼叫鈴，菜好了才叫服務生，等的時候服務生可以去招呼客人；TPL Dataflow 是一整條自動化生產線，出餐口只是其中一站，後面還可以接切菜站、擺盤站。出餐口只放得下幾盤菜時（容量），廚房做太快就得決定：等一下（`Wait`），還是把哪一盤倒掉（`Drop…`）。

#### 執行模型：沒資料時怎麼等

範例第 1 段用四種佇列做同一件事：生產者放入 1 到 5，消費者加總。

- **`Channel<T>`**：`await foreach (… in reader.ReadAllAsync())` 讀取。沒有資料時，`WaitToReadAsync` 回傳的是還沒完成的 `ValueTask`，消費者在 `await` 處讓出執行緒，資料到了才繼續。
- **`BufferBlock<T>`**：`await OutputAvailableAsync()` 再 `ReceiveAsync()`，等待方式和 Channel 一樣是非同步的。
- **`BlockingCollection<T>`**：`foreach (… in GetConsumingEnumerable())` 讀取，沒資料時執行緒就停在那裡。消費者多的時候，每個都要佔一條執行緒。
- **`ConcurrentQueue<T>`**：只有 `TryDequeue`，沒資料就回傳 `false`。範例只好自己約定一個 `producerDone` 旗標，消費者沒資料時用 `SpinWait` 空轉或讓出執行緒再檢查，等於自己寫等待機制。官方文件說明 `ConcurrentQueue<T>` 不使用鎖，而是靠 `Interlocked` 操作達成執行緒安全；`BlockingCollection<T>` 預設底下用的就是 `ConcurrentQueue<T>`，再加上阻塞與容量控制。

#### 背壓與容量控制

生產者比消費者快時，佇列會越堆越多，最後可能把記憶體用光。限制佇列容量、讓生產者在滿的時候慢下來或捨棄資料，叫做背壓（back pressure）。官方文件說明：Channel 的寫入端比讀取端快時，寫入端就會感受到背壓。

範例第 2 段建立容量 3 的 Channel，用 `TryWrite` 連續寫入 1 到 6，比較四種 `BoundedChannelFullMode`：

| `FullMode` | 滿了以後 | `TryWrite(4..6)` | 最後留下 | 被丟掉 |
| --- | --- | --- | --- | --- |
| `Wait`（預設） | `WriteAsync` 等空位，`TryWrite` 立刻回傳 `false` | `F F F` | 1, 2, 3 | 無（寫入被拒絕） |
| `DropNewest` | 丟掉佇列裡**最新**的一筆，讓新的寫進來 | `T T T` | 1, 2, 6 | 3, 4, 5 |
| `DropOldest` | 丟掉佇列裡**最舊**的一筆，讓新的寫進來 | `T T T` | 4, 5, 6 | 1, 2, 3 |
| `DropWrite` | 丟掉**正在寫入**的這一筆 | `T T T` | 1, 2, 3 | 4, 5, 6 |

要注意，三種 `Drop` 模式下 `TryWrite` 一律回傳 `true`，生產者不會知道資料被丟了。想知道丟了什麼，用 `Channel.CreateBounded(options, itemDropped)` 傳入回呼，範例就是靠它列出被丟掉的項目。`Wait` 模式下改用 `WriteAsync`，範例顯示容量 1 已滿時 `WriteAsync(2)` 不會完成，讀走一筆之後才完成。

其他三種的容量控制：

- **TPL Dataflow**：`DataflowBlockOptions.BoundedCapacity` 設定區塊最多緩衝幾筆。滿了以後，`Post` 立刻回傳 `false`（被拒絕，資料不會進去）；`SendAsync` 回傳的 `Task<bool>` 會先不完成，等區塊有空位、真的收下這筆資料才變成 `true`。範例中 `Post(1..5)` 得到 `T T T F F`，`SendAsync(6)` 在收走一筆之後才完成並回傳 `True`。
- **`BlockingCollection<T>`**：建立時傳入 `boundedCapacity`。滿了以後 `TryAdd` 回傳 `false`，`Add` 會阻塞呼叫它的執行緒，直到有空位。範例用 `Task.Run` 包住 `Add(6)`，因為它會佔住一條執行緒等待。
- **`ConcurrentQueue<T>`**：沒有容量上限，放進 1000 筆就是 1000 筆。要限制只能自己在外面計數。

#### 完成：通知「不會再有資料了」

消費者需要知道「佇列空了」到底是「暫時沒資料」還是「以後都不會有了」，否則不知道什麼時候可以結束。

- **Channel**：生產者呼叫 `Writer.Complete()`。之後 `TryWrite` 回傳 `false`，`WriteAsync` 丟出 `ChannelClosedException`。`Reader.Completion` 是「之後再也不會有資料可讀」時才完成的 `Task`，所以範例中還有 2 筆沒讀時它是 `False`，讀完才變成 `True`。`ReadAllAsync` 的 `await foreach` 也是在這時候結束。
- **`BlockingCollection<T>`**：生產者呼叫 `CompleteAdding()`。之後 `Add` 丟出 `InvalidOperationException`；`IsAddingCompleted` 立刻是 `true`，`IsCompleted` 要等資料都取完才是 `true`，這時 `GetConsumingEnumerable` 的 `foreach` 結束。
- **TPL Dataflow**：呼叫區塊的 `Complete()`，之後 `Post` 回傳 `false`，`Completion` 在區塊處理完所有資料後完成。用 `LinkTo` 串接區塊時，要在 `DataflowLinkOptions` 設 `PropagateCompletion = true`，上游完成才會自動通知下游。範例第 3 段的最後兩行顯示：沒有設定時，上游已經完成，下游的 `ActionBlock` 卻一直不會完成，等它的程式就會卡住。
- **`ConcurrentQueue<T>`**：沒有完成的概念，範例只能自己用 `Volatile` 讀寫一個旗標。

#### 取消

範例第 4 段用一個已經取消的 `CancellationToken` 呼叫各種等待方法：

- `Channel` 的 `Reader.ReadAsync(token)`、`BufferBlock` 的 `ReceiveAsync(token)` 丟出 `TaskCanceledException`；`BlockingCollection<T>.Take(token)` 丟出 `OperationCanceledException`。`TaskCanceledException` 繼承自 `OperationCanceledException`，所以 `catch (OperationCanceledException)` 兩種都接得到。
- Dataflow 區塊還可以在建立時用 `DataflowBlockOptions.CancellationToken` 帶入 token。官方文件說明，token 取消後區塊會做完目前這一筆、不再處理後續資料，並清掉緩衝的訊息；`Completion` 會變成已取消狀態。範例中 `Completion.IsCanceled` 是 `True`，之後 `Post` 也回傳 `False`。
- `ConcurrentQueue<T>` 的方法都不會等待，所以沒有收 token 的版本。

#### 比較總表

| | `Channel<T>` | `ConcurrentQueue<T>` | `BlockingCollection<T>` | TPL Dataflow（`BufferBlock<T>`） |
| --- | --- | --- | --- | --- |
| 沒資料時 | `await`，不佔執行緒 | 立刻回傳 `false`，要自己輪詢 | 阻塞執行緒 | `await`，不佔執行緒 |
| 容量上限 | `CreateBounded` | 無 | `boundedCapacity` | `BoundedCapacity` |
| 滿了以後 | `FullMode`：等待或三種丟棄 | 不會滿 | `Add` 阻塞、`TryAdd` 回傳 `false` | `Post` 回傳 `false`、`SendAsync` 等待 |
| 完成 | `Writer.Complete()`、`Reader.Completion` | 無，自己約定 | `CompleteAdding()`、`IsCompleted` | `Complete()`、`Completion`、`PropagateCompletion` |
| 取消 | 方法收 `CancellationToken` | 無 | `Take`／`TryTake`／`Add` 收 token | 方法收 token，區塊也能帶 token |
| 適合 | 新寫的非同步程式 | 只需要執行緒安全的集合 | 同步的既有程式 | 多階段處理管線、平行度控制 |

#### 適用情境

- **`Channel<T>`**：ASP.NET Core 背景服務（見[第 42 章](../42-generic-host/README.zh-TW.md)）的工作佇列、把 Web API 收到的請求交給背景處理、非同步的串流處理。生產者和消費者都是 `async` 時的預設選擇，滿了怎麼辦也能明確指定。
- **TPL Dataflow**：資料要經過好幾個處理步驟（下載 → 解析 → 寫入資料庫），每一步要各自控制平行度與容量時。`BufferBlock<T>` 只是其中最單純的區塊，Dataflow 的價值在 `TransformBlock`、`ActionBlock` 串成的管線。
- **`BlockingCollection<T>`**：已經是同步、以執行緒為單位設計的程式（例如固定幾條工作執行緒），或需要指定底層集合（`ConcurrentStack<T>` 做後進先出）。
- **`ConcurrentQueue<T>`**：多條執行緒都要放東西進去、之後再統一處理，不需要「等資料」的情境，例如收集記錄或統計資料。要拿它當會等待的佇列，就得像範例一樣自己補上等待與完成，通常不如直接用 `Channel<T>`。

#### 用 BenchmarkDotNet 量測的結果

[量測報告](../../benchmarks/38-producer-consumer-benchmarks/README.zh-TW.md)的設定是一個生產者、一個消費者，傳遞 100,000 個整數，時間是整批傳完的平均。數字取自 i7-12700、.NET 11.0.1，換一台機器會不同，比較倍數比比較絕對時間更有意義。

沒有容量上限：

| 寫法 | 平均時間 | 倍數 | 配置的記憶體 |
| --- | ---: | ---: | ---: |
| `Channel<T>`（基準，`TryWrite` + `ReadAllAsync`） | 4.23 ms | 1.00 | 115 KB |
| `ConcurrentQueue<T>` + `SpinWait` | 3.74 ms | 0.88 | 269 KB |
| `BlockingCollection<T>`（`Add` + `GetConsumingEnumerable`） | 18.31 ms | 4.33 | 117 KB |
| `BufferBlock<T>`（`Post` + `OutputAvailableAsync`） | 11.10 ms | 2.62 | 745 KB |

容量上限 100（生產者常常要等空位）：

| 寫法 | 平均時間 | 倍數 | 配置的記憶體 |
| --- | ---: | ---: | ---: |
| `Channel<T>`（基準，`await WriteAsync`） | 14.29 ms | 1.00 | 2.87 KB |
| `BlockingCollection<T>`（`Add`） | 28.16 ms | 2.03 | 26.09 KB |
| `BufferBlock<T>`（`await SendAsync`） | 33.87 ms | 2.44 | 4,943 KB |

怎麼解讀：

- 沒有容量上限時，`ConcurrentQueue<T>` 比 `Channel<T>` 快一點，因為它什麼都不管；但它的消費者沒資料時一直在空轉，而且沒有完成與取消，這些都要自己寫。`Channel<T>` 用差不多的速度換到了非同步等待、完成與取消。
- `BlockingCollection<T>` 在兩種情境都是 `Channel<T>` 的 2 到 4 倍時間，等待時還佔住執行緒。
- TPL Dataflow 比 `Channel<T>` 慢、配置的記憶體也多，有容量上限時 `SendAsync` 配置了約 4.9 MB，是 `Channel<T>` 的上千倍。只是當佇列用的話選 `Channel<T>`；需要 Dataflow 的管線、平行度控制時，這是換取這些功能的代價。
- 有容量上限的量測，標準差比較大（`StdDev` 欄），因為生產者與消費者輪流等待，受執行緒排程影響較多。

### 範例程式

```csharp
using System.Collections.Concurrent;
using System.Threading.Channels;
using System.Threading.Tasks.Dataflow;

// 1. 執行模型：同樣把 1 到 5 交給一個消費者，差別在「沒有資料時怎麼等」
Console.WriteLine("== 1. 執行模型 ==");
Console.WriteLine($"Channel 加總：{await SumWithChannelAsync()}（消費者用 await 等，不佔執行緒）");
Console.WriteLine($"BlockingCollection 加總：{SumWithBlockingCollection()}（消費者的執行緒卡在 Take 上等）");
Console.WriteLine($"ConcurrentQueue 加總：{SumWithConcurrentQueue()}（沒有等待機制，消費者要自己反覆檢查）");
Console.WriteLine($"BufferBlock 加總：{await SumWithBufferBlockAsync()}（消費者用 await 等，不佔執行緒）");

ConcurrentQueue<int> emptyQueue = new ConcurrentQueue<int>();
Channel<int> emptyChannel = Channel.CreateUnbounded<int>();
Console.WriteLine($"空的 ConcurrentQueue.TryDequeue：{emptyQueue.TryDequeue(out _)}，立刻回傳");
Console.WriteLine($"空的 Channel：TryRead {emptyChannel.Reader.TryRead(out _)}，WaitToReadAsync 完成了嗎？{emptyChannel.Reader.WaitToReadAsync().IsCompleted}");

// 2. 背壓與容量：容量 3 的佇列，連續寫入 1 到 6
Console.WriteLine("== 2. 背壓與容量 ==");
foreach (BoundedChannelFullMode mode in Enum.GetValues<BoundedChannelFullMode>())
{
    List<int> dropped = [];
    Channel<int> bounded = Channel.CreateBounded<int>(new BoundedChannelOptions(3) { FullMode = mode }, item => dropped.Add(item));
    string writes = string.Join(" ", Enumerable.Range(1, 6).Select(i => bounded.Writer.TryWrite(i) ? "T" : "F"));
    bounded.Writer.Complete();
    List<int> remaining = [];
    await foreach (int item in bounded.Reader.ReadAllAsync())
    {
        remaining.Add(item);
    }
    Console.WriteLine($"{mode,-10} TryWrite：{writes}，留下 [{string.Join(", ", remaining)}]，被丟掉 [{string.Join(", ", dropped)}]");
}

Channel<int> waiting = Channel.CreateBounded<int>(1);
await waiting.Writer.WriteAsync(1);
Task pendingWrite = waiting.Writer.WriteAsync(2).AsTask();
Console.WriteLine($"Channel 容量 1 已滿：WriteAsync(2) 完成了嗎？{pendingWrite.IsCompleted}");
await waiting.Reader.ReadAsync();
await pendingWrite;
Console.WriteLine($"讀走一筆之後，WriteAsync(2) 完成了嗎？{pendingWrite.IsCompleted}");

BufferBlock<int> buffer = new BufferBlock<int>(new DataflowBlockOptions { BoundedCapacity = 3 });
string posts = string.Join(" ", Enumerable.Range(1, 5).Select(i => buffer.Post(i) ? "T" : "F"));
Task<bool> pendingSend = buffer.SendAsync(6);
Console.WriteLine($"BufferBlock 容量 3：Post 1 到 5 → {posts}，SendAsync(6) 完成了嗎？{pendingSend.IsCompleted}");
await buffer.ReceiveAsync();
Console.WriteLine($"收走一筆之後，SendAsync(6) 的結果：{await pendingSend}");

using (BlockingCollection<int> blocking = new BlockingCollection<int>(boundedCapacity: 3))
{
    string adds = string.Join(" ", Enumerable.Range(1, 5).Select(i => blocking.TryAdd(i) ? "T" : "F"));
    Task blockedAdd = Task.Run(() => blocking.Add(6));   // 佔住一條執行緒等空位
    await Task.Delay(100);
    Console.WriteLine($"BlockingCollection 容量 3：TryAdd 1 到 5 → {adds}，Add(6) 完成了嗎？{blockedAdd.IsCompleted}");
    blocking.Take();
    await blockedAdd;
    Console.WriteLine($"取走一筆之後，Add(6) 完成了嗎？{blockedAdd.IsCompleted}");
}

ConcurrentQueue<int> unbounded = new ConcurrentQueue<int>();
for (int i = 0; i < 1_000; i++)
{
    unbounded.Enqueue(i);
}
Console.WriteLine($"ConcurrentQueue 沒有容量上限：放進 1000 筆，Count = {unbounded.Count}");

// 3. 完成：告訴消費者「不會再有新資料了」
Console.WriteLine("== 3. 完成 ==");
Channel<int> finishing = Channel.CreateUnbounded<int>();
finishing.Writer.TryWrite(1);
finishing.Writer.TryWrite(2);
finishing.Writer.Complete();
Console.WriteLine($"Channel Complete 之後：TryWrite(3) → {finishing.Writer.TryWrite(3)}，WriteAsync(3) → {await CatchAsync(() => finishing.Writer.WriteAsync(3).AsTask())}");
Console.WriteLine($"還有資料沒讀，Reader.Completion 完成了嗎？{finishing.Reader.Completion.IsCompleted}");
int readCount = 0;
await foreach (int _ in finishing.Reader.ReadAllAsync())
{
    readCount++;
}
Console.WriteLine($"讀完 {readCount} 筆之後，Reader.Completion 完成了嗎？{finishing.Reader.Completion.IsCompleted}");

using (BlockingCollection<int> adding = new BlockingCollection<int>())
{
    adding.Add(1);
    adding.CompleteAdding();
    Console.WriteLine($"BlockingCollection CompleteAdding 之後：Add(2) → {await CatchAsync(() => Task.Run(() => adding.Add(2)))}");
    Console.WriteLine($"IsAddingCompleted = {adding.IsAddingCompleted}，IsCompleted = {adding.IsCompleted}（還有 1 筆）");
    foreach (int _ in adding.GetConsumingEnumerable())
    {
    }
    Console.WriteLine($"GetConsumingEnumerable 取完之後，IsCompleted = {adding.IsCompleted}");
}

Console.WriteLine($"Dataflow 有 PropagateCompletion：下游完成了嗎？{await RunPipelineAsync(propagateCompletion: true)}");
Console.WriteLine($"Dataflow 沒有 PropagateCompletion：下游完成了嗎？{await RunPipelineAsync(propagateCompletion: false)}");

// 4. 取消：消費者等到一半，不想等了
Console.WriteLine("== 4. 取消 ==");
using CancellationTokenSource cts = new CancellationTokenSource();
cts.Cancel();
Console.WriteLine($"Channel.Reader.ReadAsync(已取消的 token) → {await CatchAsync(() => Channel.CreateUnbounded<int>().Reader.ReadAsync(cts.Token).AsTask())}");
Console.WriteLine($"BlockingCollection.Take(已取消的 token) → {await CatchAsync(() => Task.Run(() => new BlockingCollection<int>().Take(cts.Token)))}");
Console.WriteLine($"BufferBlock.ReceiveAsync(已取消的 token) → {await CatchAsync(() => new BufferBlock<int>().ReceiveAsync(cts.Token))}");
BufferBlock<int> cancelledBlock = new BufferBlock<int>(new DataflowBlockOptions { CancellationToken = cts.Token });
await CatchAsync(() => cancelledBlock.Completion);
Console.WriteLine($"建立時帶已取消 token 的 BufferBlock：Completion.IsCanceled = {cancelledBlock.Completion.IsCanceled}，Post(1) → {cancelledBlock.Post(1)}");

static async Task<int> SumWithChannelAsync()
{
    Channel<int> channel = Channel.CreateUnbounded<int>();
    Task<int> consumer = Task.Run(async () =>
    {
        int total = 0;
        await foreach (int item in channel.Reader.ReadAllAsync())
        {
            total += item;
        }
        return total;
    });
    for (int i = 1; i <= 5; i++)
    {
        await channel.Writer.WriteAsync(i);
    }
    channel.Writer.Complete();
    return await consumer;
}

static int SumWithBlockingCollection()
{
    using BlockingCollection<int> collection = new BlockingCollection<int>();
    Task<int> consumer = Task.Run(() =>
    {
        int total = 0;
        foreach (int item in collection.GetConsumingEnumerable())
        {
            total += item;
        }
        return total;
    });
    for (int i = 1; i <= 5; i++)
    {
        collection.Add(i);
    }
    collection.CompleteAdding();
    return consumer.Result;
}

static int SumWithConcurrentQueue()
{
    ConcurrentQueue<int> queue = new ConcurrentQueue<int>();
    bool producerDone = false;   // ConcurrentQueue 沒有「完成」的概念，只能自己約定
    Task<int> consumer = Task.Run(() =>
    {
        int total = 0;
        SpinWait spinner = new SpinWait();
        while (!Volatile.Read(ref producerDone) || !queue.IsEmpty)
        {
            if (queue.TryDequeue(out int item))
            {
                total += item;
            }
            else
            {
                spinner.SpinOnce();   // 沒資料就空轉或讓出執行緒，再檢查一次
            }
        }
        return total;
    });
    for (int i = 1; i <= 5; i++)
    {
        queue.Enqueue(i);
    }
    Volatile.Write(ref producerDone, true);
    return consumer.Result;
}

static async Task<int> SumWithBufferBlockAsync()
{
    BufferBlock<int> block = new BufferBlock<int>();
    Task<int> consumer = Task.Run(async () =>
    {
        int total = 0;
        while (await block.OutputAvailableAsync())
        {
            total += await block.ReceiveAsync();
        }
        return total;
    });
    for (int i = 1; i <= 5; i++)
    {
        await block.SendAsync(i);
    }
    block.Complete();
    return await consumer;
}

static async Task<bool> RunPipelineAsync(bool propagateCompletion)
{
    BufferBlock<int> source = new BufferBlock<int>();
    int total = 0;
    ActionBlock<int> sink = new ActionBlock<int>(item => total += item);
    source.LinkTo(sink, new DataflowLinkOptions { PropagateCompletion = propagateCompletion });
    source.Post(1);
    source.Post(2);
    source.Complete();
    await source.Completion;
    Task finished = await Task.WhenAny(sink.Completion, Task.Delay(500));
    return finished == sink.Completion;
}

static async Task<string> CatchAsync(Func<Task> action)
{
    try
    {
        await action();
        return "沒有例外";
    }
    catch (Exception ex)
    {
        return ex.GetType().Name;
    }
}
```

執行後依序是：

- **第 1 段**：四種寫法的加總都是 `15`。空的 `ConcurrentQueue.TryDequeue` 立刻回傳 `False`；空的 Channel 的 `TryRead` 是 `False`，`WaitToReadAsync` 還沒完成。
- **第 2 段**：四種 `FullMode` 的結果如上面的表格。Channel 容量 1 已滿時 `WriteAsync(2)` 沒有完成，讀走一筆後完成。`BufferBlock` 的 `Post` 是 `T T T F F`，`SendAsync(6)` 先不完成，收走一筆後回傳 `True`。`BlockingCollection` 的 `TryAdd` 是 `T T T F F`，`Add(6)` 卡住，取走一筆後完成。`ConcurrentQueue` 放進 1000 筆，`Count = 1000`。
- **第 3 段**：Channel `Complete` 之後 `TryWrite(3)` 是 `False`，`WriteAsync(3)` 丟出 `ChannelClosedException`；`Reader.Completion` 在讀完 2 筆後才完成。`BlockingCollection` `CompleteAdding` 之後 `Add(2)` 丟出 `InvalidOperationException`，取完之後 `IsCompleted` 才是 `True`。Dataflow 有 `PropagateCompletion` 時下游完成（`True`），沒有時不會完成（`False`）。
- **第 4 段**：`ReadAsync`、`ReceiveAsync` 丟出 `TaskCanceledException`，`Take` 丟出 `OperationCanceledException`；帶著已取消 token 建立的 `BufferBlock`，`Completion.IsCanceled` 是 `True`，`Post(1)` 是 `False`。

範例第 2 段的 `Task.Delay(100)` 只是讓 `Add(6)` 有時間開始執行；`Add(6)` 在容量滿時一定會阻塞，所以輸出不受機器快慢影響。第 3 段的 `Task.Delay(500)` 是等待下游完成的上限，沒有 `PropagateCompletion` 時下游永遠不會完成。

### 常見錯誤

- **拿 `ConcurrentQueue<T>` 寫忙碌等待的消費者**：`while (!queue.TryDequeue(...)) { }` 沒資料時會把一個 CPU 核心吃滿。需要等資料就用 `Channel<T>` 或 `BlockingCollection<T>`。
- **在 `async` 程式裡用 `BlockingCollection<T>`**：`Take` 和 `GetConsumingEnumerable` 會佔住執行緒，在 ASP.NET Core 這類以執行緒集區為主的環境裡，等待的消費者一多就會拖慢整個服務。改用 `Channel<T>`。
- **用了 `Drop` 模式卻以為資料都有寫進去**：`DropNewest`、`DropOldest`、`DropWrite` 下 `TryWrite` 一律回傳 `true`。資料不能丟的就用 `Wait`；可以丟的話用 `itemDropped` 回呼記錄丟了什麼。
- **對有容量上限的 Dataflow 區塊用 `Post` 而沒有檢查回傳值**：滿了 `Post` 會回傳 `false`，資料就這樣不見了。需要等空位就用 `await SendAsync(...)`，並檢查回傳的 `bool`。
- **忘了 `Complete()` 或 `CompleteAdding()`**：消費者的 `await foreach` 或 `foreach` 永遠不會結束，程式卡在最後一步。生產者結束時一定要通知完成，發生例外時也一樣（Channel 可以 `Complete(exception)` 把例外傳給消費者）。
- **用 `LinkTo` 串接 Dataflow 區塊卻沒有設 `PropagateCompletion`**：上游完成了，下游的 `Completion` 卻永遠不會完成。
- **`BlockingCollection<T>` 用完沒有 `Dispose`**：它實作 `IDisposable`，用 `using` 包起來。

### 資料來源與延伸閱讀

- [Microsoft Learn：System.Threading.Channels 程式庫](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/channels)（這一章的主要來源：`BoundedChannelFullMode` 的行為、背壓、生產者與消費者 API）
- [Microsoft Learn：BoundedChannelFullMode 列舉](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.channels.boundedchannelfullmode)
- [Microsoft Learn：Channel.CreateBounded 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.channels.channel.createbounded)（`itemDropped` 回呼）
- [Microsoft Learn：ChannelReader<T>.Completion 屬性](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.channels.channelreader-1.completion)
- [Microsoft Learn：執行緒安全集合](https://learn.microsoft.com/zh-tw/dotnet/standard/collections/thread-safe/)（`ConcurrentQueue<T>` 以 `Interlocked` 達成執行緒安全）
- [Microsoft Learn：BlockingCollection 概觀](https://learn.microsoft.com/zh-tw/dotnet/standard/collections/thread-safe/blockingcollection-overview)（容量與阻塞、`CompleteAdding`、預設底層集合）
- [Microsoft Learn：BlockingCollection<T>.Add 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.collections.concurrent.blockingcollection-1.add)
- [Microsoft Learn：資料流（工作平行程式庫）](https://learn.microsoft.com/zh-tw/dotnet/standard/parallel-programming/dataflow-task-parallel-library)（`Post` 與 `SendAsync`、完成、取消；.NET 6 起內建）
- [Microsoft Learn：實作生產者-消費者資料流模式](https://learn.microsoft.com/zh-tw/dotnet/standard/parallel-programming/how-to-implement-a-producer-consumer-dataflow-pattern)
- [Microsoft Learn：DataflowBlock.Post 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.tasks.dataflow.dataflowblock.post)
- [Microsoft Learn：DataflowBlock.SendAsync 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.tasks.dataflow.dataflowblock.sendasync)（延後接收）
- [Microsoft Learn：DataflowBlockOptions.BoundedCapacity 屬性](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.tasks.dataflow.dataflowblockoptions.boundedcapacity)
- [Microsoft Learn：DataflowLinkOptions.PropagateCompletion 屬性](https://learn.microsoft.com/zh-tw/dotnet/api/system.threading.tasks.dataflow.dataflowlinkoptions.propagatecompletion)
- [.NET Blog：An Introduction to System.Threading.Channels（英文）](https://devblogs.microsoft.com/dotnet/an-introduction-to-system-threading-channels/)

以上連結皆於 2026-12-21 實際開啟確認。範例裡各種例外的型別與 `Drop` 模式的結果，是在 .NET 11.0.1 上實際執行得到的。這一章的效能數據出自本 repo 的 [BenchmarkDotNet 報告](../../benchmarks/38-producer-consumer-benchmarks/README.zh-TW.md)，量測環境記錄在報告開頭。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。`System.Threading.Channels` 和 `System.Threading.Tasks.Dataflow` 都內建在 .NET 11 裡，不需要另外安裝套件。

```
cd 07-advanced-topics/38-producer-consumer-queues
dotnet run
```

---

[← 上一章](../37-dictionary-vs-concurrent-dictionary/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../39-locking-in-dotnet/README.zh-TW.md)
