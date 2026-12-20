```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 76.09 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                      | Mean       | Error     | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |-----------:|----------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| Cached                      |   1.114 ns | 0.0219 ns |  0.0261 ns |   1.00 |    0.00 |      - |         - |          NA |
| GetCustomAttributeEveryTime | 425.473 ns | 7.2192 ns | 12.0617 ns | 382.22 |   13.76 | 0.0157 |     208 B |          NA |
| IsDefinedEveryTime          | 147.907 ns | 2.8468 ns |  3.1642 ns | 132.87 |    4.09 | 0.0072 |      96 B |          NA |
