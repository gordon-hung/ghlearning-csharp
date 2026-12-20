using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

// 用 Release 組態執行：dotnet run -c Release
// 不帶參數時跑全部；也可以用 --filter 只跑一部分，例如 --filter *Uncontended*
if (args.Length == 0)
    BenchmarkRunner.Run(typeof(UncontendedBenchmarks).Assembly);
else
    BenchmarkSwitcher.FromAssembly(typeof(UncontendedBenchmarks).Assembly).Run(args);

/// <summary>沒有競爭：單一執行緒進出臨界區一次，臨界區裡把計數加 1。</summary>
[MemoryDiagnoser]
public class UncontendedBenchmarks
{
    private readonly object _monitorGate = new();
    private readonly Lock _lockGate = new();
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private int _counter;

    [Benchmark(Baseline = true)]
    public int LockObject()
    {
        lock (_monitorGate) { return ++_counter; }
    }

    [Benchmark]
    public int LockType()
    {
        lock (_lockGate) { return ++_counter; }
    }

    [Benchmark]
    public int SemaphoreSlimWait()
    {
        _semaphore.Wait();
        try { return ++_counter; }
        finally { _semaphore.Release(); }
    }

    [Benchmark]
    public async Task<int> SemaphoreSlimWaitAsync()
    {
        await _semaphore.WaitAsync();
        try { return ++_counter; }
        finally { _semaphore.Release(); }
    }
}

/// <summary>有競爭：4 條執行緒同時進出同一個臨界區，每條 10,000 次。</summary>
[MemoryDiagnoser]
public class ContendedBenchmarks
{
    private const int Threads = 4;
    private const int Iterations = 10_000;
    private const int Operations = Threads * Iterations;
    private static readonly ParallelOptions Options = new() { MaxDegreeOfParallelism = Threads };

    [Benchmark(Baseline = true, OperationsPerInvoke = Operations)]
    public int LockObject()
    {
        object gate = new();
        int counter = 0;
        Parallel.For(0, Threads, Options, _ =>
        {
            for (int i = 0; i < Iterations; i++) { lock (gate) { counter++; } }
        });
        return counter;
    }

    [Benchmark(OperationsPerInvoke = Operations)]
    public int LockType()
    {
        var gate = new Lock();
        int counter = 0;
        Parallel.For(0, Threads, Options, _ =>
        {
            for (int i = 0; i < Iterations; i++) { lock (gate) { counter++; } }
        });
        return counter;
    }

    [Benchmark(OperationsPerInvoke = Operations)]
    public int SemaphoreSlimWait()
    {
        using var semaphore = new SemaphoreSlim(1, 1);
        int counter = 0;
        Parallel.For(0, Threads, Options, _ =>
        {
            for (int i = 0; i < Iterations; i++)
            {
                semaphore.Wait();
                try { counter++; }
                finally { semaphore.Release(); }
            }
        });
        return counter;
    }

    [Benchmark(OperationsPerInvoke = Operations)]
    public async Task<int> SemaphoreSlimWaitAsync()
    {
        using var semaphore = new SemaphoreSlim(1, 1);
        int counter = 0;
        await Task.WhenAll(Enumerable.Range(0, Threads).Select(_ => Task.Run(async () =>
        {
            for (int i = 0; i < Iterations; i++)
            {
                await semaphore.WaitAsync();
                try { counter++; }
                finally { semaphore.Release(); }
            }
        })));
        return counter;
    }
}
