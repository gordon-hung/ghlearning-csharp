# Chapter 31: Producer/consumer queues: Channel<T>, ConcurrentQueue<T>, BlockingCollection<T>, and TPL Dataflow

English ｜ [繁體中文](README.zh-TW.md)

One side keeps producing work (incoming orders, emails to send, files to process) and the other side takes it out and handles it. In between you need a queue that many threads can use safely: that is the producer/consumer pattern. .NET ships four common choices: `Channel<T>`, `ConcurrentQueue<T>`, `BlockingCollection<T>`, and TPL Dataflow's `BufferBlock<T>`. All of them let you put items in and take them out. They differ in how they wait when there is no data, what happens when they are full, how they signal "no more data is coming," and how they are canceled. This chapter compares the four side by side and measures the differences with BenchmarkDotNet.

Background: [Chapter 21 async/await basics](../../05-asynchronous-programming/21-async-await/README.md), [Chapter 30 Dictionary and ConcurrentDictionary](../30-dictionary-vs-concurrent-dictionary/README.md), [Chapter 32 Locking in .NET](../32-locking-in-dotnet/README.md) (`SemaphoreSlim` and what blocking means).

### At a glance

- **Execution model**: `Channel<T>` and `BufferBlock<T>` wait for data with `await` and hold no thread while waiting; `BlockingCollection<T>.Take` parks the thread where it is; `ConcurrentQueue<T>` has no waiting at all, and `TryDequeue` returns `false` right away when it is empty
- **Backpressure and capacity**: `Channel.CreateBounded` uses `BoundedChannelFullMode` to decide what happens when full (`Wait`, `DropNewest`, `DropOldest`, `DropWrite`); Dataflow uses `BoundedCapacity`, where a full block makes `Post` return `false` and `SendAsync` wait for room; `BlockingCollection<T>.Add` blocks; `ConcurrentQueue<T>` has no limit
- **Completion**: a channel uses `Writer.Complete()`, and `Reader.Completion` completes only after the remaining items are read; `BlockingCollection<T>` uses `CompleteAdding()`; Dataflow uses `Complete()` and `Completion`, and linked blocks pass completion on only when `PropagateCompletion` is set; `ConcurrentQueue<T>` has no notion of completion
- **Cancellation**: the waiting methods of channels, `BlockingCollection<T>`, and Dataflow all accept a `CancellationToken`; a Dataflow block can also take a token when it is created, and canceling it stops the whole block and clears its buffer
- **Which to pick**: `Channel<T>` for new asynchronous code; TPL Dataflow for multi-stage pipelines with per-stage parallelism; `BlockingCollection<T>` for existing synchronous code; `ConcurrentQueue<T>` as a thread-safe collection, not on its own as a queue you wait on

### Concepts

**Analogy:** the four queues are four kinds of restaurant pass-through windows. `ConcurrentQueue<T>` is a bare counter: the waiter has to keep walking over to check whether a dish is ready. `BlockingCollection<T>` is a waiter standing at the window doing nothing else until a dish arrives. `Channel<T>` is a window with a bell: the waiter is called only when a dish is ready and can serve guests in the meantime. TPL Dataflow is a whole automated line, where the window is just one station and more stations (chopping, plating) can be chained after it. When the window holds only a few plates (capacity) and the kitchen is too fast, someone has to decide: wait a moment (`Wait`), or throw a plate away (`Drop…`).

#### Execution model: how to wait when there is no data

Section 1 of the example does the same job with all four queues: the producer adds 1 to 5 and the consumer sums them.

- **`Channel<T>`**: reads with `await foreach (… in reader.ReadAllAsync())`. With no data, `WaitToReadAsync` returns a `ValueTask` that has not completed, so the consumer gives its thread back at the `await` and resumes only when data arrives.
- **`BufferBlock<T>`**: `await OutputAvailableAsync()` and then `ReceiveAsync()`; it waits asynchronously just like a channel.
- **`BlockingCollection<T>`**: reads with `foreach (… in GetConsumingEnumerable())`, and the thread just stops there when there is no data. With many consumers, each one occupies a thread.
- **`ConcurrentQueue<T>`**: has only `TryDequeue`, which returns `false` when empty. The example has to agree on its own `producerDone` flag, and the consumer uses `SpinWait` to spin or yield and check again, which means writing the waiting yourself. The official docs explain that `ConcurrentQueue<T>` uses no locks and relies on `Interlocked` operations for thread safety; `BlockingCollection<T>` uses a `ConcurrentQueue<T>` underneath by default and adds blocking and capacity control on top.

#### Backpressure and capacity control

When the producer is faster than the consumer, the queue keeps growing and can eventually run out of memory. Limiting the queue's capacity so the producer slows down or drops items when it is full is called back pressure. The official docs put it this way: when the channel's writer is faster than its reader, the writer experiences back pressure.

Section 2 of the example creates a channel with capacity 3, calls `TryWrite` for 1 to 6, and compares the four `BoundedChannelFullMode` values:

| `FullMode` | When full | `TryWrite(4..6)` | Left in the channel | Dropped |
| --- | --- | --- | --- | --- |
| `Wait` (default) | `WriteAsync` waits for room, `TryWrite` returns `false` at once | `F F F` | 1, 2, 3 | none (writes are refused) |
| `DropNewest` | drops the **newest** item in the channel to make room | `T T T` | 1, 2, 6 | 3, 4, 5 |
| `DropOldest` | drops the **oldest** item in the channel to make room | `T T T` | 4, 5, 6 | 1, 2, 3 |
| `DropWrite` | drops the item **being written** | `T T T` | 1, 2, 3 | 4, 5, 6 |

Note that in all three `Drop` modes `TryWrite` always returns `true`, so the producer never learns that an item was dropped. To find out what was dropped, pass a callback to `Channel.CreateBounded(options, itemDropped)`; that is how the example lists the dropped items. In `Wait` mode use `WriteAsync` instead: the example shows that when a capacity-1 channel is full, `WriteAsync(2)` does not complete until one item is read.

Capacity control in the other three:

- **TPL Dataflow**: `DataflowBlockOptions.BoundedCapacity` sets how many items a block buffers at most. When it is full, `Post` returns `false` at once (declined; the item does not go in), while the `Task<bool>` returned by `SendAsync` stays incomplete until the block has room and actually accepts the item, and then becomes `true`. In the example `Post(1..5)` gives `T T T F F`, and `SendAsync(6)` completes with `True` only after one item is received.
- **`BlockingCollection<T>`**: pass `boundedCapacity` to the constructor. When it is full, `TryAdd` returns `false` and `Add` blocks the calling thread until there is room. The example wraps `Add(6)` in `Task.Run` because it holds a thread while it waits.
- **`ConcurrentQueue<T>`**: has no capacity limit; add 1000 items and it holds 1000. Limiting it means counting on your own.

#### Completion: signaling "no more data is coming"

A consumer needs to know whether "the queue is empty" means "nothing right now" or "nothing ever again," or it cannot tell when to stop.

- **Channel**: the producer calls `Writer.Complete()`. After that, `TryWrite` returns `false` and `WriteAsync` throws `ChannelClosedException`. `Reader.Completion` is a `Task` that completes when no more data will ever be available, so in the example it is `False` while 2 items are still unread and `True` once they are read. The `await foreach` over `ReadAllAsync` ends at the same moment.
- **`BlockingCollection<T>`**: the producer calls `CompleteAdding()`. After that, `Add` throws `InvalidOperationException`; `IsAddingCompleted` is `true` right away, and `IsCompleted` becomes `true` only after all items are taken, which is when the `foreach` over `GetConsumingEnumerable` ends.
- **TPL Dataflow**: call the block's `Complete()`; after that `Post` returns `false`, and `Completion` completes once the block has processed all its data. When you link blocks with `LinkTo`, set `PropagateCompletion = true` in `DataflowLinkOptions` so that completing the upstream block automatically notifies the downstream one. The last two lines of section 3 show that without it, the upstream block has completed but the downstream `ActionBlock` never does, and any code awaiting it hangs.
- **`ConcurrentQueue<T>`**: has no notion of completion; the example can only read and write its own flag with `Volatile`.

#### Cancellation

Section 4 of the example calls each waiting method with a token that is already canceled:

- The channel's `Reader.ReadAsync(token)` and `BufferBlock`'s `ReceiveAsync(token)` throw `TaskCanceledException`; `BlockingCollection<T>.Take(token)` throws `OperationCanceledException`. `TaskCanceledException` derives from `OperationCanceledException`, so `catch (OperationCanceledException)` catches both.
- A Dataflow block can also receive a token at creation through `DataflowBlockOptions.CancellationToken`. According to the official docs, once the token is canceled the block finishes the current item, stops processing further items, and clears its buffered messages; `Completion` ends in the canceled state. In the example `Completion.IsCanceled` is `True`, and `Post` then returns `False`.
- None of `ConcurrentQueue<T>`'s methods wait, so it has no overloads that take a token.

#### Comparison table

| | `Channel<T>` | `ConcurrentQueue<T>` | `BlockingCollection<T>` | TPL Dataflow (`BufferBlock<T>`) |
| --- | --- | --- | --- | --- |
| No data | `await`, holds no thread | returns `false` at once; poll yourself | blocks the thread | `await`, holds no thread |
| Capacity limit | `CreateBounded` | none | `boundedCapacity` | `BoundedCapacity` |
| When full | `FullMode`: wait or one of three drops | never full | `Add` blocks, `TryAdd` returns `false` | `Post` returns `false`, `SendAsync` waits |
| Completion | `Writer.Complete()`, `Reader.Completion` | none; agree on your own | `CompleteAdding()`, `IsCompleted` | `Complete()`, `Completion`, `PropagateCompletion` |
| Cancellation | methods take a `CancellationToken` | none | `Take`/`TryTake`/`Add` take a token | methods take a token; the block can too |
| Best for | new asynchronous code | just a thread-safe collection | existing synchronous code | multi-stage pipelines with parallelism control |

#### When to use which

- **`Channel<T>`**: work queues for ASP.NET Core background services (see [Chapter 34](../34-generic-host/README.md)), handing requests received by a Web API off to background processing, asynchronous stream processing. It is the default choice when both producer and consumer are `async`, and it lets you state exactly what happens when it is full.
- **TPL Dataflow**: data that goes through several processing steps (download → parse → write to a database), where each step needs its own parallelism and capacity. `BufferBlock<T>` is only the simplest block; Dataflow's value is in pipelines of `TransformBlock` and `ActionBlock`.
- **`BlockingCollection<T>`**: code that is already synchronous and designed around threads (for example a fixed set of worker threads), or that needs a specific underlying collection (`ConcurrentStack<T>` for last-in, first-out).
- **`ConcurrentQueue<T>`**: many threads add items that get processed together later, with no need to wait for data, such as collecting logs or statistics. Using it as a queue you wait on means adding waiting and completion yourself, as the example does, which is usually worse than just using `Channel<T>`.

#### Results measured with BenchmarkDotNet

The [benchmark reports](../../benchmarks/31-producer-consumer-benchmarks/README.md) use one producer and one consumer passing 100,000 integers; the time is the average for the whole batch. The numbers come from an i7-12700 on .NET 11.0.1 and will differ on other machines; compare the ratios rather than the absolute times.

Unbounded:

| Approach | Mean | Ratio | Allocated |
| --- | ---: | ---: | ---: |
| `Channel<T>` (baseline, `TryWrite` + `ReadAllAsync`) | 4.23 ms | 1.00 | 115 KB |
| `ConcurrentQueue<T>` + `SpinWait` | 3.74 ms | 0.88 | 269 KB |
| `BlockingCollection<T>` (`Add` + `GetConsumingEnumerable`) | 18.31 ms | 4.33 | 117 KB |
| `BufferBlock<T>` (`Post` + `OutputAvailableAsync`) | 11.10 ms | 2.62 | 745 KB |

Bounded to 100 items (the producer often has to wait for room):

| Approach | Mean | Ratio | Allocated |
| --- | ---: | ---: | ---: |
| `Channel<T>` (baseline, `await WriteAsync`) | 14.29 ms | 1.00 | 2.87 KB |
| `BlockingCollection<T>` (`Add`) | 28.16 ms | 2.03 | 26.09 KB |
| `BufferBlock<T>` (`await SendAsync`) | 33.87 ms | 2.44 | 4,943 KB |

How to read them:

- Unbounded, `ConcurrentQueue<T>` is slightly faster than `Channel<T>` because it does nothing else; but its consumer spins while there is no data, and it has no completion or cancellation, all of which you have to write yourself. `Channel<T>` trades about the same speed for asynchronous waiting, completion, and cancellation.
- `BlockingCollection<T>` takes 2 to 4 times as long as `Channel<T>` in both scenarios, and holds a thread while it waits.
- TPL Dataflow is slower than `Channel<T>` and allocates more; in the bounded case `SendAsync` allocates about 4.9 MB, over a thousand times what `Channel<T>` does. If all you need is a queue, pick `Channel<T>`; when you need Dataflow's pipelines and parallelism control, this is the price of those features.
- The bounded measurements have a larger standard deviation (the `StdDev` column) because the producer and consumer take turns waiting, so thread scheduling has more influence.

### Example code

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

The output, section by section:

- **Section 1**: all four sums are `15`. `TryDequeue` on an empty `ConcurrentQueue` returns `False` immediately; on an empty channel `TryRead` is `False` and `WaitToReadAsync` has not completed.
- **Section 2**: the four `FullMode` results match the table above. With a full capacity-1 channel, `WriteAsync(2)` has not completed, and completes after one read. `BufferBlock`'s `Post` gives `T T T F F`, and `SendAsync(6)` stays incomplete until one item is received, then returns `True`. `BlockingCollection`'s `TryAdd` gives `T T T F F`, `Add(6)` is stuck, and completes after one take. `ConcurrentQueue` holds 1000 items, `Count = 1000`.
- **Section 3**: after the channel's `Complete`, `TryWrite(3)` is `False` and `WriteAsync(3)` throws `ChannelClosedException`; `Reader.Completion` completes only after the 2 items are read. After `BlockingCollection`'s `CompleteAdding`, `Add(2)` throws `InvalidOperationException`, and `IsCompleted` is `True` only once everything is taken. With `PropagateCompletion` the Dataflow downstream block completes (`True`); without it, it never does (`False`).
- **Section 4**: `ReadAsync` and `ReceiveAsync` throw `TaskCanceledException`, `Take` throws `OperationCanceledException`; for a `BufferBlock` created with an already-canceled token, `Completion.IsCanceled` is `True` and `Post(1)` is `False`.

The `Task.Delay(100)` in section 2 only gives `Add(6)` time to start; `Add(6)` always blocks while the collection is full, so the output does not depend on how fast the machine is. The `Task.Delay(500)` in section 3 is an upper bound on waiting for the downstream block, which never completes without `PropagateCompletion`.

### Common mistakes

- **Busy-waiting consumers on `ConcurrentQueue<T>`**: `while (!queue.TryDequeue(...)) { }` pins a CPU core while there is no data. If you need to wait for data, use `Channel<T>` or `BlockingCollection<T>`.
- **Using `BlockingCollection<T>` in `async` code**: `Take` and `GetConsumingEnumerable` hold a thread, and in a thread-pool–driven environment such as ASP.NET Core, many waiting consumers slow the whole service down. Use `Channel<T>` instead.
- **Using a `Drop` mode and assuming everything was written**: with `DropNewest`, `DropOldest`, and `DropWrite`, `TryWrite` always returns `true`. If items must not be lost, use `Wait`; if they may be, record what was dropped with the `itemDropped` callback.
- **Calling `Post` on a bounded Dataflow block without checking the result**: when the block is full, `Post` returns `false` and the item is simply gone. To wait for room, use `await SendAsync(...)` and check the returned `bool`.
- **Forgetting `Complete()` or `CompleteAdding()`**: the consumer's `await foreach` or `foreach` never ends, and the program hangs at the last step. The producer must always signal completion, including when it fails (a channel can `Complete(exception)` to pass the exception to the consumer).
- **Linking Dataflow blocks with `LinkTo` without `PropagateCompletion`**: the upstream block completes but the downstream block's `Completion` never does.
- **Not disposing `BlockingCollection<T>`**: it implements `IDisposable`; wrap it in `using`.

### Sources and further reading

- [Microsoft Learn: System.Threading.Channels library](https://learn.microsoft.com/dotnet/core/extensions/channels) (main source for this chapter: `BoundedChannelFullMode` behavior, back pressure, producer and consumer APIs)
- [Microsoft Learn: BoundedChannelFullMode enum](https://learn.microsoft.com/dotnet/api/system.threading.channels.boundedchannelfullmode)
- [Microsoft Learn: Channel.CreateBounded method](https://learn.microsoft.com/dotnet/api/system.threading.channels.channel.createbounded) (the `itemDropped` callback)
- [Microsoft Learn: ChannelReader<T>.Completion property](https://learn.microsoft.com/dotnet/api/system.threading.channels.channelreader-1.completion)
- [Microsoft Learn: Thread-safe collections](https://learn.microsoft.com/dotnet/standard/collections/thread-safe/) (`ConcurrentQueue<T>` uses `Interlocked` for thread safety)
- [Microsoft Learn: BlockingCollection overview](https://learn.microsoft.com/dotnet/standard/collections/thread-safe/blockingcollection-overview) (bounding and blocking, `CompleteAdding`, the default underlying collection)
- [Microsoft Learn: BlockingCollection<T>.Add method](https://learn.microsoft.com/dotnet/api/system.collections.concurrent.blockingcollection-1.add)
- [Microsoft Learn: Dataflow (Task Parallel Library)](https://learn.microsoft.com/dotnet/standard/parallel-programming/dataflow-task-parallel-library) (`Post` and `SendAsync`, completion, cancellation; included in .NET 6 and later)
- [Microsoft Learn: How to implement a producer-consumer dataflow pattern](https://learn.microsoft.com/dotnet/standard/parallel-programming/how-to-implement-a-producer-consumer-dataflow-pattern)
- [Microsoft Learn: DataflowBlock.Post method](https://learn.microsoft.com/dotnet/api/system.threading.tasks.dataflow.dataflowblock.post)
- [Microsoft Learn: DataflowBlock.SendAsync method](https://learn.microsoft.com/dotnet/api/system.threading.tasks.dataflow.dataflowblock.sendasync) (postponement)
- [Microsoft Learn: DataflowBlockOptions.BoundedCapacity property](https://learn.microsoft.com/dotnet/api/system.threading.tasks.dataflow.dataflowblockoptions.boundedcapacity)
- [Microsoft Learn: DataflowLinkOptions.PropagateCompletion property](https://learn.microsoft.com/dotnet/api/system.threading.tasks.dataflow.dataflowlinkoptions.propagatecompletion)
- [.NET Blog: An Introduction to System.Threading.Channels](https://devblogs.microsoft.com/dotnet/an-introduction-to-system-threading-channels/)

All links were opened and checked on 2026-12-21. The exception types and the `Drop` mode results in the example come from actually running it on .NET 11.0.1. The performance numbers in this chapter come from this repo's [BenchmarkDotNet reports](../../benchmarks/31-producer-consumer-benchmarks/README.md); the measurement environment is recorded at the top of each report.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs). `System.Threading.Channels` and `System.Threading.Tasks.Dataflow` are both part of .NET 11, so no extra packages are needed.

```
cd 07-advanced-topics/31-producer-consumer-queues
dotnet run
```

---

[← Previous](../30-dictionary-vs-concurrent-dictionary/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../32-locking-in-dotnet/README.md)
