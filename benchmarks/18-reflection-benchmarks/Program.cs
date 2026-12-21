using System.Reflection;
using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

// 用 Release 組態執行：dotnet run -c Release
// 不帶參數時跑全部；也可以用 --filter 只跑一部分，例如 --filter *PropertyRead*
if (args.Length == 0)
    BenchmarkRunner.Run(typeof(PropertyReadBenchmarks).Assembly);
else
    BenchmarkSwitcher.FromAssembly(typeof(PropertyReadBenchmarks).Assembly).Run(args);

/// <summary>讀一個屬性的值：直接讀、透過委派、透過反射。</summary>
[MemoryDiagnoser]
public class PropertyReadBenchmarks
{
    private static readonly PropertyInfo s_priceProperty = typeof(Product).GetProperty(nameof(Product.Price))!;
    private static readonly MethodInfo s_priceGetter = s_priceProperty.GetMethod!;
    private static readonly Func<Product, decimal> s_priceDelegate = s_priceGetter.CreateDelegate<Func<Product, decimal>>();

    private readonly Product _product = new() { Price = 35m };

    [Benchmark(Baseline = true)]
    public decimal Direct() => _product.Price;

    [Benchmark]
    public decimal CachedDelegate() => s_priceDelegate(_product);

    [Benchmark]
    public object? CachedPropertyInfoGetValue() => s_priceProperty.GetValue(_product);

    [Benchmark]
    public object? CachedMethodInfoInvoke() => s_priceGetter.Invoke(_product, null);

    [Benchmark]
    public object? LookupEveryTime() => _product.GetType().GetProperty(nameof(Product.Price))!.GetValue(_product);
}

/// <summary>讀屬性標記：每次都用反射查，或查一次就存起來。</summary>
[MemoryDiagnoser]
public class AttributeLookupBenchmarks
{
    private static readonly PropertyInfo s_priceProperty = typeof(Product).GetProperty(nameof(Product.Price))!;
    private static readonly BetweenAttribute s_cached = s_priceProperty.GetCustomAttribute<BetweenAttribute>()!;

    [Benchmark(Baseline = true)]
    public double Cached() => s_cached.Max;

    [Benchmark]
    public double GetCustomAttributeEveryTime() => s_priceProperty.GetCustomAttribute<BetweenAttribute>()!.Max;

    [Benchmark]
    public bool IsDefinedEveryTime() => s_priceProperty.IsDefined(typeof(BetweenAttribute));
}

public class Product
{
    // 不讓 JIT 把 getter 內嵌掉，直接讀才是一次真正的方法呼叫，比較才公平
    [Between(0, 10000)]
    public decimal Price { [MethodImpl(MethodImplOptions.NoInlining)] get; set; }
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class BetweenAttribute(double min, double max) : Attribute
{
    public double Min { get; } = min;
    public double Max { get; } = max;
}
