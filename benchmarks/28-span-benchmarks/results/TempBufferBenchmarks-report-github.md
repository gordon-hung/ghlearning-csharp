```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 76.11 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method            | Size | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------ |----- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| **NewArray**          | **64**   |  **5.419 ns** | **0.1073 ns** | **0.2790 ns** |  **1.00** |    **0.00** | **0.0067** |      **88 B** |        **1.00** |
| StackAlloc        | 64   |  2.729 ns | 0.0433 ns | 0.0362 ns |  0.50 |    0.03 |      - |         - |        0.00 |
| RentFromArrayPool | 64   | 10.620 ns | 0.0818 ns | 0.0639 ns |  1.96 |    0.10 |      - |         - |        0.00 |
|                   |      |           |           |           |       |         |        |           |             |
| **NewArray**          | **1024** | **47.720 ns** | **0.9462 ns** | **2.3209 ns** |  **1.00** |    **0.00** | **0.0802** |    **1048 B** |        **1.00** |
| StackAlloc        | 1024 | 27.109 ns | 0.4851 ns | 0.4537 ns |  0.57 |    0.03 |      - |         - |        0.00 |
| RentFromArrayPool | 1024 | 20.265 ns | 0.4031 ns | 1.0620 ns |  0.43 |    0.03 |      - |         - |        0.00 |
