```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 71.16 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method             | Mean      | Error     | StdDev    | Median    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|----------:|----------:|------:|-------:|----------:|------------:|
| ToLowerThenCompare | 43.583 ns | 0.8637 ns | 1.3947 ns | 43.774 ns |  1.00 | 0.0049 |      64 B |        1.00 |
| OrdinalIgnoreCase  |  8.759 ns | 0.1741 ns | 0.4367 ns |  8.950 ns |  0.20 |      - |         - |        0.00 |
