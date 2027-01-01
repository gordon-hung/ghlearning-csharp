```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 69.73 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method           | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------- |----------:|---------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| HashSet          |  18.97 μs | 0.370 μs | 0.576 μs |  1.00 |    0.00 | 1.6785 | 0.1221 |  21.66 KB |        1.00 |
| FrozenSet        | 104.01 μs | 2.069 μs | 3.282 μs |  5.49 |    0.24 | 7.9346 | 0.8545 | 102.28 KB |        4.72 |
| ImmutableHashSet | 188.51 μs | 3.338 μs | 3.123 μs |  9.95 |    0.34 | 4.1504 | 0.4883 |  54.77 KB |        2.53 |
