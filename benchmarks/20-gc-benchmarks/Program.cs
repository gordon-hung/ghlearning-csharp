using System.Buffers;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;

// 用 Release 組態執行：dotnet run -c Release
// 不帶參數時跑全部；也可以用 --filter 只跑一部分，例如 --filter *Array*
if (args.Length == 0)
    BenchmarkRunner.Run(typeof(ObjectAllocationBenchmarks).Assembly);
else
    BenchmarkSwitcher.FromAssembly(typeof(ObjectAllocationBenchmarks).Assembly).Run(args);

/// <summary>每次呼叫建立 1,000 個小物件，比較結構、一般類別與有 finalizer 的類別。</summary>
[MemoryDiagnoser]
public class ObjectAllocationBenchmarks
{
    private const int Count = 1_000;

    // 把物件存進陣列，讓它「逃出」方法，避免 JIT 把它配置在堆疊上而量不到配置
    private readonly object?[] _sink = new object?[16];
    private readonly PointStruct[] _structSink = new PointStruct[16];

    [Benchmark]
    public void Struct()
    {
        for (int i = 0; i < Count; i++)
        {
            _structSink[i & 15] = new PointStruct(i, i);
        }
    }

    [Benchmark(Baseline = true)]
    public void Class()
    {
        for (int i = 0; i < Count; i++)
        {
            _sink[i & 15] = new PointClass(i, i);
        }
    }

    [Benchmark]
    public void ClassWithFinalizer()
    {
        for (int i = 0; i < Count; i++)
        {
            _sink[i & 15] = new FinalizablePoint(i, i);
        }
    }
}

/// <summary>每次呼叫取得一個陣列：小型物件堆積、大型物件堆積（LOH），以及用 ArrayPool 重複使用。</summary>
[MemoryDiagnoser]
public class ArrayAllocationBenchmarks
{
    private byte[]? _sink;

    [Benchmark(Baseline = true)]
    public void New_80KB()
    {
        _sink = new byte[80_000];
    }

    [Benchmark]
    public void New_90KB_LOH()
    {
        _sink = new byte[90_000];
    }

    [Benchmark]
    public void ArrayPool_90KB()
    {
        byte[] buffer = ArrayPool<byte>.Shared.Rent(90_000);
        buffer[0] = 1;
        ArrayPool<byte>.Shared.Return(buffer);
    }
}

/// <summary>8 條執行緒同時配置大量短命的小物件，比較工作站 GC 與伺服器 GC。</summary>
[MemoryDiagnoser]
[Config(typeof(GcFlavorConfig))]
public class GcFlavorBenchmarks
{
    private const int Threads = 8;
    private const int PerThread = 100_000;

    [Benchmark]
    public long ParallelAllocation()
    {
        long total = 0;
        Parallel.For(0, Threads, new ParallelOptions { MaxDegreeOfParallelism = Threads }, _ =>
        {
            object?[] keep = new object?[16];
            long local = 0;
            for (int i = 0; i < PerThread; i++)
            {
                PointClass point = new PointClass(i, i);
                keep[i & 15] = point;
                local += point.X;
            }
            Interlocked.Add(ref total, local);
        });
        return total;
    }

    private sealed class GcFlavorConfig : ManualConfig
    {
        public GcFlavorConfig()
        {
            AddJob(Job.Default.WithGcServer(false).WithId("Workstation").AsBaseline());
            AddJob(Job.Default.WithGcServer(true).WithId("Server"));
        }
    }
}

public struct PointStruct(int x, int y)
{
    public int X = x;
    public int Y = y;
}

public class PointClass(int x, int y)
{
    public int X = x;
    public int Y = y;
}

public class FinalizablePoint(int x, int y)
{
    public int X = x;
    public int Y = y;

    ~FinalizablePoint()
    {
    }
}
