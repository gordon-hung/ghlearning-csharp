```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 76.09 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                     | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Direct                     |  2.162 ns | 0.0311 ns | 0.0260 ns |  1.00 |    0.00 |      - |         - |          NA |
| CachedDelegate             |  3.091 ns | 0.0490 ns | 0.0409 ns |  1.43 |    0.02 |      - |         - |          NA |
| CachedPropertyInfoGetValue |  8.210 ns | 0.1576 ns | 0.3255 ns |  3.80 |    0.16 | 0.0024 |      32 B |          NA |
| CachedMethodInfoInvoke     |  7.913 ns | 0.1549 ns | 0.1591 ns |  3.66 |    0.08 | 0.0024 |      32 B |          NA |
| LookupEveryTime            | 15.460 ns | 0.2578 ns | 0.4842 ns |  7.15 |    0.24 | 0.0024 |      32 B |          NA |
