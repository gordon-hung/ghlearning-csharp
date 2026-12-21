```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 73.14 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                          | Mean     | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |---------:|---------:|---------:|------:|--------:|----------:|------------:|
| DictionaryWithLock              | 70.71 ns | 1.426 ns | 4.205 ns |  1.00 |    0.00 |         - |          NA |
| ConcurrentDictionaryAddOrUpdate | 41.44 ns | 0.826 ns | 0.983 ns |  0.59 |    0.04 |         - |          NA |
