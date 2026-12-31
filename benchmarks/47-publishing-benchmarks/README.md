# Benchmarks for Chapter 47: Publishing and deployment

English ｜ [繁體中文](README.zh-TW.md)

[BenchmarkDotNet](https://benchmarkdotnet.org/) measurements for the sizes and startup times in [Chapter 47: Publishing and deployment](../../07-advanced-topics/47-publishing-and-deployment/README.md). The benchmark code is in [`Program.cs`](Program.cs).

### What is measured

The program first publishes the Chapter 47 example in six modes and then measures startup time:

- `1 framework-dep.`: the default, framework-dependent
- `2 self-contained`: carries the runtime
- `3 single-file`: self-contained as a single file
- `4 trimmed`: also trimmed
- `5 trimmed + R2R`: also ReadyToRun
- `6 native AOT`: Native AOT

**`StartupBenchmarks`** starts a completely new process each time, which creates the website, answers the first request and exits; the whole run is measured. Each mode is warmed up 3 times and then measured 20 times.

### Results

- [StartupBenchmarks report](results/StartupBenchmarks-report-github.md) (startup time, including the machine, OS and .NET version)
- [Number and size of published files](results/PublishSize-report-github.md) (added up by the benchmark program, not produced by BenchmarkDotNet)

How to read them: `Mean` is the average time. Starting a process is affected by the disk cache, antivirus software and other programs, so `Error` is larger than in ordinary benchmarks; the differences between 1, 2 and 3 are within the error and don't mean that one is faster. The very first run of a file is slower still, which is what the warmup excludes.

### Run the benchmarks

Benchmarks must run in the Release configuration; everything takes about 2 minutes. Native AOT needs the C++ linker tools (see Chapter 47):

```
cd benchmarks/47-publishing-benchmarks
dotnet run -c Release
```

The published files go to the system's temporary folder and are deleted at the end. Results are written to `BenchmarkDotNet.Artifacts/` (ignored by Git); to update the reports above, copy the `*-report-github.md` files into `results/`.

---

[Chapter 47](../../07-advanced-topics/47-publishing-and-deployment/README.md) ｜ [Contents](../../README.md)
