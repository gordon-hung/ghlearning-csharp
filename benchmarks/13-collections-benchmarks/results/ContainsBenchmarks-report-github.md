```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 69.73 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method           | Mean        | Error     | StdDev    | Ratio  | RatioSD |
|----------------- |------------:|----------:|----------:|-------:|--------:|
| List             | 1,810.03 μs | 32.772 μs | 30.655 μs | 120.72 |    3.68 |
| HashSet          |    15.00 μs |  0.295 μs |  0.384 μs |   1.00 |    0.00 |
| FrozenSet        |    13.61 μs |  0.256 μs |  0.240 μs |   0.91 |    0.03 |
| ImmutableHashSet |    43.38 μs |  0.502 μs |  0.445 μs |   2.89 |    0.08 |
