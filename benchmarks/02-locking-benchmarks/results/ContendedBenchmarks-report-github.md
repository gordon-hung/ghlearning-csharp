```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.10GHz, 1 CPU, 20 logical and 12 physical cores
.NET SDK 10.0.405
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method                 | Mean      | Error    | StdDev   | Median    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------- |----------:|---------:|---------:|----------:|------:|--------:|-------:|----------:|------------:|
| LockObject             |  41.08 ns | 0.788 ns | 2.077 ns |  40.45 ns |  1.00 |    0.07 |      - |         - |          NA |
| LockType               |  68.03 ns | 1.332 ns | 1.911 ns |  68.32 ns |  1.66 |    0.09 |      - |         - |          NA |
| SemaphoreSlimWait      |  57.45 ns | 1.002 ns | 1.338 ns |  57.02 ns |  1.40 |    0.07 |      - |         - |          NA |
| SemaphoreSlimWaitAsync | 399.57 ns | 7.977 ns | 8.192 ns | 401.17 ns |  9.75 |    0.51 | 0.0063 |      88 B |          NA |
