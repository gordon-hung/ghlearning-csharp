```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 76.63 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                           | Mean      | Error    | StdDev   | Median    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |----------:|---------:|---------:|----------:|------:|--------:|-------:|----------:|------------:|
| LazyExecutionAndPublication      |  23.98 ns | 0.445 ns | 0.395 ns |  23.95 ns |  1.00 |    0.00 | 0.0073 |      96 B |        1.00 |
| LazyPublicationOnly              |  13.29 ns | 0.196 ns | 0.192 ns |  13.29 ns |  0.55 |    0.01 | 0.0049 |      64 B |        0.67 |
| LazyNone                         |  10.64 ns | 0.251 ns | 0.729 ns |  10.34 ns |  0.44 |    0.03 | 0.0049 |      64 B |        0.67 |
| LazyInitializerEnsureInitialized |  11.62 ns | 0.210 ns | 0.164 ns |  11.65 ns |  0.48 |    0.01 | 0.0018 |      24 B |        0.25 |
| LazyInitializerWithLock          |  28.27 ns | 0.321 ns | 0.251 ns |  28.31 ns |  1.18 |    0.02 | 0.0037 |      48 B |        0.50 |
| ThreadLocalCreateReadDispose     | 117.16 ns | 2.323 ns | 4.798 ns | 115.27 ns |  4.89 |    0.21 | 0.0122 |     160 B |        1.67 |
