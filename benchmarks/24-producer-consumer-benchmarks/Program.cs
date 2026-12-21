using System.Collections.Concurrent;
using System.Threading.Channels;
using System.Threading.Tasks.Dataflow;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

// 用 Release 組態執行：dotnet run -c Release
// 不帶參數時跑全部；也可以用 --filter 只跑一部分，例如 --filter *Bounded*
if (args.Length == 0)
    BenchmarkRunner.Run(typeof(UnboundedQueueBenchmarks).Assembly);
else
    BenchmarkSwitcher.FromAssembly(typeof(UnboundedQueueBenchmarks).Assembly).Run(args);

/// <summary>沒有容量上限：一個生產者、一個消費者，傳遞 100,000 個整數。</summary>
[MemoryDiagnoser]
public class UnboundedQueueBenchmarks
{
    private const int Count = 100_000;

    [Benchmark(Baseline = true)]
    public async Task<long> Channel_Unbounded()
    {
        Channel<int> channel = Channel.CreateUnbounded<int>(new UnboundedChannelOptions { SingleReader = true, SingleWriter = true });
        Task<long> consumer = Task.Run(async () =>
        {
            long total = 0;
            await foreach (int item in channel.Reader.ReadAllAsync())
            {
                total += item;
            }
            return total;
        });
        for (int i = 0; i < Count; i++)
        {
            channel.Writer.TryWrite(i);
        }
        channel.Writer.Complete();
        return await consumer;
    }

    [Benchmark]
    public async Task<long> ConcurrentQueue_SpinWait()
    {
        ConcurrentQueue<int> queue = new ConcurrentQueue<int>();
        bool done = false;
        Task<long> consumer = Task.Run(() =>
        {
            long total = 0;
            SpinWait spinner = new SpinWait();
            while (!Volatile.Read(ref done) || !queue.IsEmpty)
            {
                if (queue.TryDequeue(out int item))
                {
                    total += item;
                }
                else
                {
                    spinner.SpinOnce();
                }
            }
            return total;
        });
        for (int i = 0; i < Count; i++)
        {
            queue.Enqueue(i);
        }
        Volatile.Write(ref done, true);
        return await consumer;
    }

    [Benchmark]
    public async Task<long> BlockingCollection_Unbounded()
    {
        using BlockingCollection<int> collection = new BlockingCollection<int>();
        Task<long> consumer = Task.Run(() =>
        {
            long total = 0;
            foreach (int item in collection.GetConsumingEnumerable())
            {
                total += item;
            }
            return total;
        });
        for (int i = 0; i < Count; i++)
        {
            collection.Add(i);
        }
        collection.CompleteAdding();
        return await consumer;
    }

    [Benchmark]
    public async Task<long> BufferBlock_Unbounded()
    {
        BufferBlock<int> block = new BufferBlock<int>();
        Task<long> consumer = Task.Run(async () =>
        {
            long total = 0;
            while (await block.OutputAvailableAsync())
            {
                while (block.TryReceive(out int item))
                {
                    total += item;
                }
            }
            return total;
        });
        for (int i = 0; i < Count; i++)
        {
            block.Post(i);
        }
        block.Complete();
        return await consumer;
    }
}

/// <summary>容量上限 100：生產者比消費者快時要等空位，一個生產者、一個消費者，傳遞 100,000 個整數。</summary>
[MemoryDiagnoser]
public class BoundedQueueBenchmarks
{
    private const int Count = 100_000;
    private const int Capacity = 100;

    [Benchmark(Baseline = true)]
    public async Task<long> Channel_Bounded_Wait()
    {
        Channel<int> channel = Channel.CreateBounded<int>(new BoundedChannelOptions(Capacity) { SingleReader = true, SingleWriter = true });
        Task<long> consumer = Task.Run(async () =>
        {
            long total = 0;
            await foreach (int item in channel.Reader.ReadAllAsync())
            {
                total += item;
            }
            return total;
        });
        for (int i = 0; i < Count; i++)
        {
            await channel.Writer.WriteAsync(i);
        }
        channel.Writer.Complete();
        return await consumer;
    }

    [Benchmark]
    public async Task<long> BlockingCollection_Bounded()
    {
        using BlockingCollection<int> collection = new BlockingCollection<int>(Capacity);
        Task<long> consumer = Task.Run(() =>
        {
            long total = 0;
            foreach (int item in collection.GetConsumingEnumerable())
            {
                total += item;
            }
            return total;
        });
        for (int i = 0; i < Count; i++)
        {
            collection.Add(i);
        }
        collection.CompleteAdding();
        return await consumer;
    }

    [Benchmark]
    public async Task<long> BufferBlock_Bounded_SendAsync()
    {
        BufferBlock<int> block = new BufferBlock<int>(new DataflowBlockOptions { BoundedCapacity = Capacity });
        Task<long> consumer = Task.Run(async () =>
        {
            long total = 0;
            while (await block.OutputAvailableAsync())
            {
                while (block.TryReceive(out int item))
                {
                    total += item;
                }
            }
            return total;
        });
        for (int i = 0; i < Count; i++)
        {
            await block.SendAsync(i);
        }
        block.Complete();
        return await consumer;
    }
}
