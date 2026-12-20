```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.10GHz, 1 CPU, 20 logical and 12 physical cores
.NET SDK 10.0.405
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method                       | Categories | Mean           | Error       | StdDev        | Median         | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|----------------------------- |----------- |---------------:|------------:|--------------:|---------------:|------:|--------:|--------:|-------:|----------:|------------:|
| Add_Dictionary               | Add        |  7,183.7778 ns | 142.0465 ns |   184.7006 ns |  7,173.1522 ns |  1.00 |    0.04 |  5.5847 | 1.1139 |   73168 B |        1.00 |
| Add_ConcurrentDictionary     | Add        | 38,290.9330 ns | 745.5084 ns | 1,182.4554 ns | 38,094.7479 ns |  5.33 |    0.21 | 11.3525 | 3.7231 |  149096 B |        2.04 |
|                              |            |                |             |               |                |       |         |         |        |           |             |
| Count_Dictionary             | Count      |      0.0023 ns |   0.0039 ns |     0.0033 ns |      0.0006 ns |     ? |       ? |       - |      - |         - |           ? |
| Count_ConcurrentDictionary   | Count      |    216.2987 ns |   4.3384 ns |     4.8221 ns |    215.5149 ns |     ? |       ? |       - |      - |         - |           ? |
| IsEmpty_ConcurrentDictionary | Count      |      1.5030 ns |   0.0299 ns |     0.0250 ns |      1.5026 ns |     ? |       ? |       - |      - |         - |           ? |
|                              |            |                |             |               |                |       |         |         |        |           |             |
| Lookup_Dictionary            | Lookup     |  1,695.0152 ns |  19.8407 ns |    16.5679 ns |  1,690.9687 ns |  1.00 |    0.01 |       - |      - |         - |          NA |
| Lookup_ConcurrentDictionary  | Lookup     |  1,290.6591 ns |  19.1536 ns |    15.9941 ns |  1,295.7905 ns |  0.76 |    0.01 |       - |      - |         - |          NA |
| Lookup_FrozenDictionary      | Lookup     |    539.7369 ns |   7.5318 ns |     6.2894 ns |    539.8507 ns |  0.32 |    0.00 |       - |      - |         - |          NA |
|                              |            |                |             |               |                |       |         |         |        |           |             |
| ToArray_Dictionary           | ToArray    |    794.8047 ns |  15.7657 ns |    30.7498 ns |    793.2135 ns |  1.00 |    0.05 |  0.6142 |      - |    8024 B |        1.00 |
| ToArray_ConcurrentDictionary | ToArray    |  1,253.6295 ns |  24.8675 ns |    32.3348 ns |  1,255.4496 ns |  1.58 |    0.07 |  0.6142 |      - |    8024 B |        1.00 |
