```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 69.73 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                 | Mean       | Error     | StdDev     | Ratio  | RatioSD | Gen0     | Gen1   | Allocated  | Alloc Ratio |
|----------------------- |-----------:|----------:|-----------:|-------:|--------:|---------:|-------:|-----------:|------------:|
| List                   |   2.197 μs | 0.0964 μs |  0.2842 μs |   1.00 |    0.00 |   0.6447 | 0.0076 |    8.23 KB |        1.00 |
| ImmutableList_Add      | 171.842 μs | 3.3507 μs |  5.0151 μs |  79.47 |   10.16 |  38.3301 | 3.4180 |  491.11 KB |       59.70 |
| ImmutableArray_Add     | 250.524 μs | 9.5780 μs | 28.2409 μs | 115.86 |   19.49 | 154.7852 | 1.4648 | 1980.47 KB |      240.74 |
| ImmutableArray_Builder |   3.023 μs | 0.0603 μs |  0.1758 μs |   1.40 |    0.19 |   0.9460 | 0.0076 |   12.09 KB |        1.47 |
