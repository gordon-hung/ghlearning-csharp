```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 75.45 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method         | Mean         | Error      | StdDev      | Median       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|--------------- |-------------:|-----------:|------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| New_80KB       | 2,480.575 ns | 93.4754 ns | 266.6907 ns | 2,360.800 ns | 1.000 |    0.00 |  6.0959 |  1.5221 |       - |   80024 B |        1.00 |
| New_90KB_LOH   | 5,500.056 ns | 74.6376 ns |  58.2722 ns | 5,511.353 ns | 2.241 |    0.22 | 28.5645 | 28.5645 | 28.5645 |   90042 B |        1.13 |
| ArrayPool_90KB |     7.101 ns |  0.1112 ns |   0.1280 ns |     7.077 ns | 0.003 |    0.00 |       - |       - |       - |         - |        0.00 |
