```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 76.63 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                           | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| LazyExecutionAndPublication      | 0.9717 ns | 0.0194 ns | 0.0302 ns |  1.00 |    0.00 |         - |          NA |
| LazyPublicationOnly              | 0.9649 ns | 0.0163 ns | 0.0188 ns |  0.99 |    0.03 |         - |          NA |
| LazyNone                         | 1.0846 ns | 0.0206 ns | 0.0212 ns |  1.12 |    0.04 |         - |          NA |
| LazyInitializerEnsureInitialized | 1.1208 ns | 0.0220 ns | 0.0390 ns |  1.15 |    0.05 |         - |          NA |
| LazyInitializerWithLock          | 1.0993 ns | 0.0213 ns | 0.0189 ns |  1.13 |    0.04 |         - |          NA |
| ThreadLocalValue                 | 1.5815 ns | 0.0241 ns | 0.0189 ns |  1.63 |    0.05 |         - |          NA |
| ThreadStaticField                | 1.0936 ns | 0.0151 ns | 0.0126 ns |  1.13 |    0.04 |         - |          NA |
| AsyncLocalValue                  | 1.8903 ns | 0.0147 ns | 0.0123 ns |  1.95 |    0.06 |         - |          NA |
