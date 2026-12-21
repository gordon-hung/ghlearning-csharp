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
