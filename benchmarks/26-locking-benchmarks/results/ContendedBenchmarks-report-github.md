```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 73.91 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                 | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------- |----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| LockObject             |  70.31 ns | 1.328 ns | 2.028 ns |  1.00 |    0.00 |      - |         - |          NA |
| LockType               |  68.76 ns | 1.367 ns | 1.729 ns |  0.98 |    0.04 |      - |         - |          NA |
| SemaphoreSlimWait      |  63.31 ns | 1.255 ns | 1.839 ns |  0.90 |    0.04 |      - |         - |          NA |
| SemaphoreSlimWaitAsync | 392.15 ns | 7.027 ns | 7.519 ns |  5.58 |    0.19 | 0.0063 |      83 B |          NA |
