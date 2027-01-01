```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 71.16 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method     | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------- |---------:|---------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| Split      | 35.00 μs | 0.691 μs | 1.034 μs |  1.00 |    0.00 | 3.1738 | 0.4272 |   41624 B |       1.000 |
| SpanLookup | 24.22 μs | 0.401 μs | 0.375 μs |  0.69 |    0.02 |      - |      - |     104 B |       0.002 |
