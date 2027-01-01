```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 76.1 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                        | Mean     | Error    | StdDev   | Median   | Ratio | RatioSD | Gen0     | Allocated  | Alloc Ratio |
|------------------------------ |---------:|---------:|---------:|---------:|------:|--------:|---------:|-----------:|------------:|
| Channel_Bounded_Wait          | 14.29 ms | 0.856 ms | 2.525 ms | 13.61 ms |  1.00 |    0.00 |        - |    2.87 KB |        1.00 |
| BlockingCollection_Bounded    | 28.16 ms | 0.810 ms | 2.388 ms | 28.62 ms |  2.03 |    0.38 |        - |   26.09 KB |        9.08 |
| BufferBlock_Bounded_SendAsync | 33.87 ms | 0.658 ms | 1.651 ms | 33.32 ms |  2.44 |    0.42 | 357.1429 | 4943.04 KB |    1,720.49 |
