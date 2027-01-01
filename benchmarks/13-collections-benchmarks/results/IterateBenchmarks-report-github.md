```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 69.73 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method         | Mean       | Error     | StdDev    | Median     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |-----------:|----------:|----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| List           |   606.4 ns |  11.80 ns |  18.02 ns |   613.1 ns |  1.00 |    0.00 |      - |         - |          NA |
| ImmutableArray |   458.1 ns |   5.48 ns |   5.13 ns |   457.2 ns |  0.76 |    0.02 |      - |         - |          NA |
| ImmutableList  | 8,152.8 ns | 154.53 ns | 183.96 ns | 8,219.8 ns | 13.46 |    0.51 |      - |         - |          NA |
| Iterator       | 2,844.5 ns |  56.53 ns | 149.92 ns | 2,915.0 ns |  4.70 |    0.29 | 0.0038 |      72 B |          NA |
