```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 76.32 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method            | Mean          | Error       | StdDev      | Ratio     | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------ |--------------:|------------:|------------:|----------:|--------:|-------:|-------:|----------:|------------:|
| Lambda            |      1.134 ns |   0.0226 ns |   0.0403 ns |      1.00 |    0.00 |      - |      - |         - |          NA |
| CachedCompiled    |      1.924 ns |   0.0342 ns |   0.0285 ns |      1.70 |    0.06 |      - |      - |         - |          NA |
| CachedInterpreted |     42.359 ns |   0.8258 ns |   1.4463 ns |     37.40 |    1.79 | 0.0141 |      - |     184 B |          NA |
| CompileEveryTime  | 19,328.772 ns | 379.3940 ns | 556.1109 ns | 17,066.17 |  755.50 | 0.3052 | 0.2747 |    4286 B |          NA |
