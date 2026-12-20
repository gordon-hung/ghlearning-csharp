```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 73.14 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                       | Categories | Mean           | Error       | StdDev      | Median         | Ratio  | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|----------------------------- |----------- |---------------:|------------:|------------:|---------------:|-------:|--------:|--------:|-------:|----------:|------------:|
| Add_Dictionary               | Add        |  7,113.7367 ns | 154.4319 ns | 445.5714 ns |  6,918.4990 ns |   1.00 |    0.00 |  5.5847 | 1.1139 |   73168 B |        1.00 |
| Add_ConcurrentDictionary     | Add        | 38,059.3907 ns | 757.8030 ns | 671.7726 ns | 38,026.3947 ns |   5.37 |    0.33 | 11.3525 | 3.7231 |  149096 B |        2.04 |
|                              |            |                |             |             |                |        |         |         |        |           |             |
| Count_Dictionary             | Count      |      0.9713 ns |   0.0126 ns |   0.0105 ns |      0.9715 ns |   1.00 |    0.00 |       - |      - |         - |          NA |
| Count_ConcurrentDictionary   | Count      |    230.5889 ns |   2.6323 ns |   2.0552 ns |    229.9754 ns | 237.42 |    3.21 |       - |      - |         - |          NA |
| IsEmpty_ConcurrentDictionary | Count      |      2.3980 ns |   0.0308 ns |   0.0257 ns |      2.3963 ns |   2.47 |    0.04 |       - |      - |         - |          NA |
|                              |            |                |             |             |                |        |         |         |        |           |             |
| Lookup_Dictionary            | Lookup     |  1,640.0716 ns |  27.7677 ns |  21.6792 ns |  1,640.2241 ns |   1.00 |    0.00 |       - |      - |         - |          NA |
| Lookup_ConcurrentDictionary  | Lookup     |  1,292.0397 ns |  22.8329 ns |  19.0665 ns |  1,284.7507 ns |   0.79 |    0.02 |       - |      - |         - |          NA |
| Lookup_FrozenDictionary      | Lookup     |    532.7107 ns |  10.1721 ns |   9.9904 ns |    530.2626 ns |   0.32 |    0.01 |       - |      - |         - |          NA |
|                              |            |                |             |             |                |        |         |         |        |           |             |
| ToArray_Dictionary           | ToArray    |    858.6009 ns |  16.9986 ns |  36.9535 ns |    848.4941 ns |   1.00 |    0.00 |  0.6142 |      - |    8024 B |        1.00 |
| ToArray_ConcurrentDictionary | ToArray    |  1,299.8305 ns |  22.3188 ns |  29.7949 ns |  1,302.1952 ns |   1.52 |    0.07 |  0.6142 |      - |    8024 B |        1.00 |
