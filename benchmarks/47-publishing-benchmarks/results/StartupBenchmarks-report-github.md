```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10253)
12th Gen Intel Core i7-12700 2.11GHz, 1 CPU, 20 logical and 12 physical cores
Memory: 127.77 GB Total, 71.03 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-XICVPN : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

IterationCount=20  RunStrategy=Monitoring  WarmupCount=3  

```
| Method          | Mode             | Mean      | Error     | StdDev    |
|---------------- |----------------- |----------:|----------:|----------:|
| **StartAndRespond** | **1 framework-dep.** | **265.95 ms** | **15.894 ms** | **18.304 ms** |
| **StartAndRespond** | **2 self-contained** | **270.68 ms** | **32.598 ms** | **37.539 ms** |
| **StartAndRespond** | **3 single-file**    | **266.47 ms** | **24.149 ms** | **27.810 ms** |
| **StartAndRespond** | **4 trimmed**        | **725.46 ms** | **44.844 ms** | **51.642 ms** |
| **StartAndRespond** | **5 trimmed + R2R**  | **185.02 ms** | **26.560 ms** | **30.586 ms** |
| **StartAndRespond** | **6 native AOT**     |  **63.20 ms** |  **4.796 ms** |  **5.523 ms** |
