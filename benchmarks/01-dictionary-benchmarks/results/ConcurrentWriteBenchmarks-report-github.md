```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.10GHz, 1 CPU, 20 logical and 12 physical cores
.NET SDK 10.0.405
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method                          | Mean     | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |---------:|---------:|---------:|------:|--------:|----------:|------------:|
| DictionaryWithLock              | 47.59 ns | 0.754 ns | 1.763 ns |  1.00 |    0.05 |         - |          NA |
| ConcurrentDictionaryAddOrUpdate | 39.21 ns | 0.767 ns | 0.753 ns |  0.83 |    0.03 |         - |          NA |
