```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 75.45 GB Available
.NET SDK 11.0.101
  [Host]      : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Server      : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Workstation : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method             | Job         | Server | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0      | Gen1    | Allocated | Alloc Ratio |
|------------------- |------------ |------- |---------:|----------:|----------:|------:|--------:|----------:|--------:|----------:|------------:|
| ParallelAllocation | Server      | True   | 1.215 ms | 0.0505 ms | 0.1415 ms |  1.19 |    0.16 |  406.2500 |       - |  18.31 MB |        1.00 |
| ParallelAllocation | Workstation | False  | 1.021 ms | 0.0224 ms | 0.0649 ms |  1.00 |    0.00 | 1471.6797 | 41.9922 |  18.31 MB |        1.00 |
