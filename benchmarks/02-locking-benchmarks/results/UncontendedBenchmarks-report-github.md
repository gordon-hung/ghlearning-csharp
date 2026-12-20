```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.10GHz, 1 CPU, 20 logical and 12 physical cores
.NET SDK 10.0.405
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method                 | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| LockObject             | 14.65 ns | 0.216 ns | 0.168 ns |  1.00 |    0.02 |      - |         - |          NA |
| LockType               | 13.42 ns | 0.294 ns | 0.339 ns |  0.92 |    0.02 |      - |         - |          NA |
| SemaphoreSlimWait      | 32.25 ns | 0.591 ns | 0.494 ns |  2.20 |    0.04 |      - |         - |          NA |
| SemaphoreSlimWaitAsync | 38.32 ns | 0.715 ns | 0.634 ns |  2.62 |    0.05 | 0.0055 |      72 B |          NA |
