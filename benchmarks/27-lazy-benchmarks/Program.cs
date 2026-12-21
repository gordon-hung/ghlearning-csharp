using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

// 用 Release 組態執行：dotnet run -c Release
// 不帶參數時跑全部；也可以用 --filter 只跑一部分，例如 --filter *ReadAfterInit*
if (args.Length == 0)
    BenchmarkRunner.Run(typeof(ReadAfterInitBenchmarks).Assembly);
else
    BenchmarkSwitcher.FromAssembly(typeof(ReadAfterInitBenchmarks).Assembly).Run(args);

/// <summary>已經初始化之後再讀一次值：比較每次存取的成本。</summary>
[MemoryDiagnoser]
public class ReadAfterInitBenchmarks
{
    private static readonly Func<object> Factory = () => new object();

    [ThreadStatic] private static object? s_threadStatic;

    private readonly Lazy<object> _executionAndPublication = new(Factory, LazyThreadSafetyMode.ExecutionAndPublication);
    private readonly Lazy<object> _publicationOnly = new(Factory, LazyThreadSafetyMode.PublicationOnly);
    private readonly Lazy<object> _none = new(Factory, LazyThreadSafetyMode.None);
    private readonly ThreadLocal<object> _threadLocal = new(Factory);
    private readonly AsyncLocal<object> _asyncLocal = new();
    private object? _initializerTarget;
    private object? _lockedTarget;
    private bool _lockedInitialized;
    private object? _syncLock;

    [GlobalSetup]
    public void Setup()
    {
        _ = _executionAndPublication.Value;
        _ = _publicationOnly.Value;
        _ = _none.Value;
        _ = _threadLocal.Value;
        _asyncLocal.Value = new object();
        s_threadStatic = new object();
        LazyInitializer.EnsureInitialized(ref _initializerTarget, Factory);
        LazyInitializer.EnsureInitialized(ref _lockedTarget, ref _lockedInitialized, ref _syncLock, Factory);
    }

    [GlobalCleanup]
    public void Cleanup() => _threadLocal.Dispose();

    [Benchmark(Baseline = true)]
    public object LazyExecutionAndPublication() => _executionAndPublication.Value;

    [Benchmark]
    public object LazyPublicationOnly() => _publicationOnly.Value;

    [Benchmark]
    public object LazyNone() => _none.Value;

    [Benchmark]
    public object LazyInitializerEnsureInitialized() => LazyInitializer.EnsureInitialized(ref _initializerTarget, Factory);

    [Benchmark]
    public object? LazyInitializerWithLock() => LazyInitializer.EnsureInitialized(ref _lockedTarget, ref _lockedInitialized, ref _syncLock, Factory);

    [Benchmark]
    public object ThreadLocalValue() => _threadLocal.Value!;

    [Benchmark]
    public object? ThreadStaticField() => s_threadStatic;

    [Benchmark]
    public object? AsyncLocalValue() => _asyncLocal.Value;
}

/// <summary>建立並第一次取值：比較初始化的成本與配置的記憶體。</summary>
[MemoryDiagnoser]
public class FirstAccessBenchmarks
{
    private static readonly Func<object> Factory = () => new object();

    [Benchmark(Baseline = true)]
    public object LazyExecutionAndPublication() => new Lazy<object>(Factory, LazyThreadSafetyMode.ExecutionAndPublication).Value;

    [Benchmark]
    public object LazyPublicationOnly() => new Lazy<object>(Factory, LazyThreadSafetyMode.PublicationOnly).Value;

    [Benchmark]
    public object LazyNone() => new Lazy<object>(Factory, LazyThreadSafetyMode.None).Value;

    [Benchmark]
    public object LazyInitializerEnsureInitialized()
    {
        object? target = null;
        return LazyInitializer.EnsureInitialized(ref target, Factory);
    }

    [Benchmark]
    public object? LazyInitializerWithLock()
    {
        object? target = null;
        bool initialized = false;
        object? syncLock = null;
        return LazyInitializer.EnsureInitialized(ref target, ref initialized, ref syncLock, Factory);
    }

    [Benchmark]
    public object ThreadLocalCreateReadDispose()
    {
        using var local = new ThreadLocal<object>(Factory);
        return local.Value!;
    }
}
