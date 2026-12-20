using System.Linq.Expressions;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

// 用 Release 組態執行：dotnet run -c Release
// 不帶參數時跑全部；也可以用 --filter 只跑一部分，例如 --filter *Compile*
if (args.Length == 0)
    BenchmarkRunner.Run(typeof(ExpressionInvokeBenchmarks).Assembly);
else
    BenchmarkSwitcher.FromAssembly(typeof(ExpressionInvokeBenchmarks).Assembly).Run(args);

/// <summary>執行同一個判斷 age >= 18：一般 Lambda、編譯過的表達式樹、解譯模式、每次都重新編譯。</summary>
[MemoryDiagnoser]
public class ExpressionInvokeBenchmarks
{
    private static readonly Expression<Func<int, bool>> s_expression = age => age >= 18;
    private static readonly Func<int, bool> s_lambda = age => age >= 18;
    private static readonly Func<int, bool> s_compiled = s_expression.Compile();
    private static readonly Func<int, bool> s_interpreted = s_expression.Compile(preferInterpretation: true);

    private readonly int _age = 20;

    [Benchmark(Baseline = true)]
    public bool Lambda() => s_lambda(_age);

    [Benchmark]
    public bool CachedCompiled() => s_compiled(_age);

    [Benchmark]
    public bool CachedInterpreted() => s_interpreted(_age);

    [Benchmark]
    public bool CompileEveryTime() => s_expression.Compile()(_age);
}
