```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 71.16 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method    | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| NewString | 67.05 ns | 0.887 ns | 0.741 ns |  1.00 |    0.00 | 0.0042 |      56 B |        1.00 |
| TryWrite  | 52.38 ns | 1.037 ns | 1.273 ns |  0.78 |    0.02 |      - |         - |        0.00 |
