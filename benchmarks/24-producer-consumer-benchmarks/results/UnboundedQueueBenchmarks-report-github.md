```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 76.1 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                       | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|----------------------------- |----------:|----------:|----------:|----------:|------:|--------:|---------:|---------:|---------:|----------:|------------:|
| Channel_Unbounded            |  4.234 ms | 0.0831 ms | 0.0816 ms |  4.247 ms |  1.00 |    0.00 |   7.8125 |   7.8125 |   7.8125 | 115.28 KB |        1.00 |
| ConcurrentQueue_SpinWait     |  3.736 ms | 0.1831 ms | 0.5370 ms |  3.747 ms |  0.88 |    0.13 |  58.5938 |  58.5938 |  58.5938 | 268.66 KB |        2.33 |
| BlockingCollection_Unbounded | 18.307 ms | 0.7520 ms | 2.2174 ms | 19.112 ms |  4.33 |    0.53 |        - |        - |        - | 116.62 KB |        1.01 |
| BufferBlock_Unbounded        | 11.096 ms | 0.2141 ms | 0.2629 ms | 11.026 ms |  2.62 |    0.08 | 109.3750 | 109.3750 | 109.3750 | 745.36 KB |        6.47 |
