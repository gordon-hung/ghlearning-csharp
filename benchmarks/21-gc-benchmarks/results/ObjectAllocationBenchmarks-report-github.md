```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 75.45 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method             | Mean        | Error       | StdDev      | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------- |------------:|------------:|------------:|------:|--------:|-------:|-------:|----------:|------------:|
| Struct             |    381.7 ns |     4.68 ns |     3.66 ns |  0.11 |    0.00 |      - |      - |         - |        0.00 |
| Class              |  3,460.7 ns |    66.72 ns |    95.69 ns |  1.00 |    0.00 | 1.8349 |      - |   24000 B |        1.00 |
| ClassWithFinalizer | 90,489.2 ns | 1,804.48 ns | 4,035.98 ns | 26.17 |    1.36 | 1.8311 | 1.7090 |   24000 B |        1.00 |
