```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 71.16 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method           | Mean       | Error    | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------- |-----------:|---------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| ForeachList      |   596.9 ns | 11.61 ns | 18.75 ns |  1.00 |    0.00 |      - |      - |         - |          NA |
| ForeachInterface |   805.8 ns | 15.78 ns | 15.49 ns |  1.35 |    0.05 |      - |      - |         - |          NA |
| CapturingLambda  | 1,920.1 ns | 24.52 ns | 21.74 ns |  3.22 |    0.11 | 0.3281 | 0.0038 |    4328 B |          NA |
| StaticLambda     | 1,828.2 ns | 36.45 ns | 57.82 ns |  3.07 |    0.14 | 0.3281 | 0.0019 |    4304 B |          NA |
