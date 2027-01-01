```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 69.99 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method            | Mean     | Error     | StdDev    | Ratio | RatioSD |
|------------------ |---------:|----------:|----------:|------:|--------:|
| Small_16Bytes     | 1.365 μs | 0.0263 μs | 0.0259 μs |  1.00 |    0.00 |
| Large_128Bytes    | 2.310 μs | 0.0461 μs | 0.0745 μs |  1.69 |    0.06 |
| Large_128Bytes_In | 1.268 μs | 0.0199 μs | 0.0186 μs |  0.93 |    0.02 |
| Class_128Bytes    | 1.262 μs | 0.0226 μs | 0.0211 μs |  0.92 |    0.02 |
