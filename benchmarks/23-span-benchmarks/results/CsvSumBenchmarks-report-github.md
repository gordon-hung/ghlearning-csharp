```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 76.11 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method      | Mean       | Error    | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------ |-----------:|---------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| StringSplit | 1,184.3 ns | 33.54 ns | 96.77 ns |  1.00 |    0.00 | 0.3014 | 0.0038 |    3952 B |        1.00 |
| SpanSplit   |   762.5 ns | 13.91 ns | 12.33 ns |  0.65 |    0.05 |      - |      - |         - |        0.00 |
