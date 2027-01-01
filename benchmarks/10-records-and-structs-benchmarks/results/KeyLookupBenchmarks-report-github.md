```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 69.99 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method       | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|------------- |-----------:|----------:|----------:|------:|--------:|--------:|----------:|------------:|
| PlainStruct  | 117.756 μs | 1.7463 μs | 1.5480 μs | 12.51 |    0.35 | 14.0381 |  184010 B |          NA |
| RecordStruct |   9.418 μs | 0.1879 μs | 0.2377 μs |  1.00 |    0.00 |       - |         - |          NA |
| RecordClass  |  17.273 μs | 0.3389 μs | 0.6196 μs |  1.84 |    0.08 |  2.4414 |   32000 B |          NA |
