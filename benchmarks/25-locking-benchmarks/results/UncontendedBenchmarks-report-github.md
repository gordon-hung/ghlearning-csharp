```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 73.91 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                 | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| LockObject             | 16.27 ns | 0.187 ns | 0.156 ns |  1.00 |    0.00 |      - |         - |          NA |
| LockType               | 14.58 ns | 0.200 ns | 0.177 ns |  0.90 |    0.01 |      - |         - |          NA |
| SemaphoreSlimWait      | 34.23 ns | 0.391 ns | 0.326 ns |  2.10 |    0.03 |      - |         - |          NA |
| SemaphoreSlimWaitAsync | 46.77 ns | 0.693 ns | 0.541 ns |  2.87 |    0.04 | 0.0055 |      72 B |          NA |
