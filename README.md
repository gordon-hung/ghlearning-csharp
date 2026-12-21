# ghlearning-csharp

Gordon Hung Learning CSharp 101

English ｜ [繁體中文](README.zh-TW.md)

## C# from Zero: Learning Notes for Complete Beginners

Twenty-seven chapters of notes for people who have never written a program. They start from installing the tools, cover the fundamentals of C#, LINQ and async, trace how the language evolved from C# 1.0 to C# 15, and go on to advanced topics such as reflection, garbage collection, performance, native interop and the Roslyn SDK. The folders follow the table of contents of the [Microsoft Learn C# documentation](https://learn.microsoft.com/dotnet/csharp/). Every chapter folder has a note (`README.md`, with a Traditional Chinese version in `README.zh-TW.md`) and a runnable example project.

## Contents

Chapters are numbered consecutively across the repository (1–27), in folder order. The folders match the top-level sections of the Microsoft Learn C# documentation (Get started, Fundamentals, What's new, LINQ, Asynchronous programming, C# concepts, Advanced topics, Roslyn SDK); sections with no content here (Tutorials, How-to articles, the programming guide, the language reference and specification) have no folder.

### Get started (`01-get-started/`)

| # | Topic |
| --- | --- |
| 1 | [Setting up the development environment and your first program](01-get-started/01-environment/README.md) |
| 2 | [Variables and data types](01-get-started/02-variables-and-types/README.md) |
| 3 | [Input, output, arithmetic and strings](01-get-started/03-input-output/README.md) |
| 4 | [Conditions](01-get-started/04-conditionals/README.md) |
| 5 | [Loops](01-get-started/05-loops/README.md) |
| 6 | [Arrays and List](01-get-started/06-arrays-and-lists/README.md) |

### Fundamentals (`02-fundamentals/`)

| # | Topic |
| --- | --- |
| 7 | [Classes and objects](02-fundamentals/07-classes-and-objects/README.md) |
| 8 | [Encapsulation, properties and constructors](02-fundamentals/08-encapsulation/README.md) |
| 9 | [Inheritance, polymorphism and interfaces](02-fundamentals/09-inheritance-and-interfaces/README.md) |
| 10 | [Exception handling](02-fundamentals/10-exception-handling/README.md) |

### What's new (`03-whats-new/`)

| # | Topic |
| --- | --- |
| 11 | [How C# evolved (part 1): C# 1.0–6.0](03-whats-new/11-csharp-versions-1-to-6/README.md) |
| 12 | [How C# evolved (part 2): C# 7.0–10](03-whats-new/12-csharp-versions-7-to-10/README.md) |
| 13 | [How C# evolved (part 3): C# 11–15](03-whats-new/13-csharp-versions-11-to-15/README.md) |

### LINQ (`04-linq/`)

| # | Topic |
| --- | --- |
| 14 | [Introduction to Dictionary and LINQ](04-linq/14-dictionary-and-linq/README.md) |

### Asynchronous programming (`05-asynchronous-programming/`)

| # | Topic |
| --- | --- |
| 15 | [async/await basics](05-asynchronous-programming/15-async-await/README.md) |

### C# concepts (`06-csharp-concepts/`)

| # | Topic |
| --- | --- |
| 16 | [Methods](06-csharp-concepts/16-methods/README.md) |

### Advanced topics (`07-advanced-topics/`)

Chapter 20 (garbage collection) comes from the [Garbage collection](https://learn.microsoft.com/dotnet/standard/garbage-collection/) section of the .NET fundamentals documentation, which is not part of the C# table of contents; it comes before native interop and `Span<T>` because both chapters build on GC concepts. Chapters 23–26 (thread-safe collections, producer/consumer queues, locking, lazy initialization and thread-local data) also have no matching page in the official table of contents, so they come last in this section.

| # | Topic |
| --- | --- |
| 17 | [Reflection and attributes](07-advanced-topics/17-reflection-and-attributes/README.md) |
| 18 | [Interface implementation, default interface methods, covariance and contravariance](07-advanced-topics/18-interfaces-and-variance/README.md) |
| 19 | [Expression trees](07-advanced-topics/19-expression-trees/README.md) |
| 20 | [Garbage collection: the managed heap, generations, LOH/POH, the dispose pattern and observation tools](07-advanced-topics/20-garbage-collection/README.md) |
| 21 | [Native interop: P/Invoke, `LibraryImport` and `unsafe` code](07-advanced-topics/21-native-interop/README.md) |
| 22 | [`Span<T>`, `ref struct` and `stackalloc` (with `ArrayPool<T>`)](07-advanced-topics/22-span-and-stackalloc/README.md) |
| 23 | [Dictionary vs ConcurrentDictionary](07-advanced-topics/23-dictionary-vs-concurrent-dictionary/README.md) |
| 24 | [Producer/consumer queues: `Channel<T>`, `ConcurrentQueue<T>`, `BlockingCollection<T>` and TPL Dataflow](07-advanced-topics/24-producer-consumer-queues/README.md) |
| 25 | [Locking in .NET — lock vs System.Threading.Lock vs SemaphoreSlim](07-advanced-topics/25-locking-in-dotnet/README.md) |
| 26 | [`Lazy<T>` vs `LazyInitializer` vs `ThreadLocal<T>` (with `[ThreadStatic]` and `AsyncLocal<T>`)](07-advanced-topics/26-lazy-and-thread-local/README.md) |

### Roslyn SDK (`08-roslyn-sdk/`)

| # | Topic |
| --- | --- |
| 27 | [The Roslyn SDK: syntax trees, semantic models, analyzers and source generators](08-roslyn-sdk/27-roslyn-sdk/README.md) |

### Benchmarks

The performance figures in the advanced topics are measured with [BenchmarkDotNet](https://benchmarkdotnet.org/). Each chapter with a performance comparison has its own benchmark project under `benchmarks/`, numbered the same as the chapter (Chapters 18, 21 and 27 have none, so they have no project), and the generated reports (with the machine and .NET version) are kept in the repository:

| # | Benchmarks | Reports |
| --- | --- | --- |
| 17 | [Reflection and attributes](benchmarks/17-reflection-benchmarks/README.md) | [property reads](benchmarks/17-reflection-benchmarks/results/PropertyReadBenchmarks-report-github.md), [attribute lookups](benchmarks/17-reflection-benchmarks/results/AttributeLookupBenchmarks-report-github.md) |
| 19 | [Expression trees](benchmarks/19-expression-tree-benchmarks/README.md) | [running and compiling](benchmarks/19-expression-tree-benchmarks/results/ExpressionInvokeBenchmarks-report-github.md) |
| 20 | [Garbage collection](benchmarks/20-gc-benchmarks/README.md) | [object allocation](benchmarks/20-gc-benchmarks/results/ObjectAllocationBenchmarks-report-github.md), [arrays and the LOH](benchmarks/20-gc-benchmarks/results/ArrayAllocationBenchmarks-report-github.md), [workstation vs server GC](benchmarks/20-gc-benchmarks/results/GcFlavorBenchmarks-report-github.md) |
| 22 | [Span<T> and temporary buffers](benchmarks/22-span-benchmarks/README.md) | [string-splitting sum](benchmarks/22-span-benchmarks/results/CsvSumBenchmarks-report-github.md), [temporary buffers](benchmarks/22-span-benchmarks/results/TempBufferBenchmarks-report-github.md) |
| 23 | [Dictionary vs ConcurrentDictionary](benchmarks/23-dictionary-benchmarks/README.md) | [single thread](benchmarks/23-dictionary-benchmarks/results/SingleThreadBenchmarks-report-github.md), [concurrent writes](benchmarks/23-dictionary-benchmarks/results/ConcurrentWriteBenchmarks-report-github.md) |
| 24 | [Producer/consumer queues](benchmarks/24-producer-consumer-benchmarks/README.md) | [unbounded](benchmarks/24-producer-consumer-benchmarks/results/UnboundedQueueBenchmarks-report-github.md), [bounded](benchmarks/24-producer-consumer-benchmarks/results/BoundedQueueBenchmarks-report-github.md) |
| 25 | [lock vs Lock vs SemaphoreSlim](benchmarks/25-locking-benchmarks/README.md) | [uncontended](benchmarks/25-locking-benchmarks/results/UncontendedBenchmarks-report-github.md), [contended](benchmarks/25-locking-benchmarks/results/ContendedBenchmarks-report-github.md) |
| 26 | [`Lazy<T>` vs `LazyInitializer` vs `ThreadLocal<T>`](benchmarks/26-lazy-benchmarks/README.md) | [read after initialization](benchmarks/26-lazy-benchmarks/results/ReadAfterInitBenchmarks-report-github.md), [first access](benchmarks/26-lazy-benchmarks/results/FirstAccessBenchmarks-report-github.md) |

## Suggested reading order

Chapter numbers follow the sections of the official table of contents, not a beginner-to-advanced order. If you're starting from zero, read in this order:

1. **Get something running first (Chapter 1)**: the biggest early hurdle is getting the environment installed. Chapter 1 does just one thing: print your own words on the screen.
2. **Procedural basics (Chapters 2–5, 16, 6)**: variables, conditions, loops, methods and collections are the foundation shared by every language. Chapter 16, Methods, sits under "C# concepts" in the official table of contents, but it's best read right after loops. Jumping into OOP too early makes it hard to follow "what's running inside the object".
3. **OOP in three steps (Chapters 7–9)**: classes and objects → encapsulation → inheritance and interfaces, one idea at a time, building on the same "pet" and "bank account" examples.
4. **Advanced collections, exceptions and async (Chapters 14, 10, 15)**: all three only make sense once methods and objects are clear, and they're what you use most when moving on to Web APIs and back-end work.
5. **How C# evolved (Chapters 11–13)**: what each C# version added, from 1.0 to 15, and which version the syntax in the other chapters comes from. Chapters 1–10 and 14–16 each have a "C# version notes" section that links here.
6. **Advanced topics and the Roslyn SDK (Chapters 17–27)**: topics that build on the fundamentals, such as reflection, advanced interface techniques, expression trees, garbage collection, native interop, `Span<T>` and performance, thread safety, producer/consumer queues and the Roslyn SDK. Read them once the basics are comfortable.

## How each chapter is organized

- **At a glance**: the concepts covered, in one short list.
- **Concepts**: one idea at a time, an everyday analogy first, then code.
- **Example code**: the `Program.cs` in the chapter folder, ready to run.
- **C# version notes** (Chapters 1–10 and 14–16): which C# version the syntax in the chapter comes from, with links to Chapters 11–13.
- **Common mistakes**: where beginners get stuck most often, and how to get unstuck.
- **Sources and further reading**: the official documentation (Microsoft Learn, the .NET Blog, dotnet on GitHub) each chapter is based on; every link was opened and checked.

## Learning tips

- **Type the code yourself** instead of copying and pasting. Typos and red squiggles are exactly how learning happens.
- Before running a new piece of code, ask yourself "what do I think it will print?" A wrong guess sticks better than seeing the answer.
- **Read the error messages.** Red text is not a reason to panic: find the line number and the keywords, and make reading errors a habit.
- Variable names in the examples are in English and comments are in Chinese, so you get used to industry style without being blocked by English.

## Requirements

- [.NET 11 SDK](https://dotnet.microsoft.com/en-us/download/dotnet) (Standard Term Support, supported until November 14, 2028). On Windows, run in a terminal:

  ```
  winget install Microsoft.DotNet.SDK.11
  ```

- [Visual Studio Code](https://code.visualstudio.com/) with the [C# Dev Kit](https://marketplace.visualstudio.com/items?itemName=ms-dotnettools.csdevkit) extension
- Check the version after installing (anything starting with 11.0 is fine):

  ```
  dotnet --version
  ```

The `global.json` at the root pins the .NET 11 SDK (any 11.0 version from 11.0.100 up), so the examples build with .NET 11 and C# 15 even when other SDKs are also installed. See [Chapter 1](01-get-started/01-environment/README.md) for detailed setup steps.

## Running the examples

Run one chapter's example:

```
cd 01-get-started/05-loops
dotnet run
```

Or name the project from the root:

```
dotnet run --project 01-get-started/05-loops
```

Examples in the other sections run the same way, for example `dotnet run --project 07-advanced-topics/23-dictionary-vs-concurrent-dictionary`.

Benchmarks live under `benchmarks/` and must run in the Release configuration (a full run takes several minutes):

```
dotnet run -c Release --project benchmarks/23-dictionary-benchmarks
```

Build all 35 projects at once: the examples for the 27 chapters and the 8 benchmark projects (the `ghlearning-csharp.slnx` solution includes every project and can also be opened with C# Dev Kit in VS Code):

```
dotnet build ghlearning-csharp.slnx
```

The examples for Chapters 3, 4 and 10 wait for input in the terminal. Comments, prompts and output in the examples are in Traditional Chinese.

## Repository layout

```
ghlearning-csharp/
├── README.md                  this file (English)
├── README.zh-TW.md            Traditional Chinese version
├── AGENTS.md                  notes for AI coding agents
├── CLAUDE.md                  entry point for Claude Code, imports AGENTS.md
├── .github/copilot-instructions.md  entry point for GitHub Copilot, points to AGENTS.md
├── ghlearning-csharp.slnx     solution containing every example project
├── global.json                pins the .NET 11 SDK
├── 01-get-started/             Get started (folders follow the Microsoft Learn C# docs sections)
│   ├── 01-environment/
│   │   ├── README.md          note (English)
│   │   ├── README.zh-TW.md    note (Traditional Chinese)
│   │   ├── Program.cs         example code
│   │   └── 01-environment.csproj
│   ├── 02-variables-and-types/
│   └── … (Chapters 1–6, same layout)
├── 02-fundamentals/           Fundamentals: Chapters 7–10
├── 03-whats-new/              What's new: Chapters 11–13
├── 04-linq/                   LINQ: Chapter 14
├── 05-asynchronous-programming/  Asynchronous programming: Chapter 15
├── 06-csharp-concepts/        C# concepts: Chapter 16
├── 07-advanced-topics/        Advanced topics: Chapters 17–26
├── 08-roslyn-sdk/             Roslyn SDK: Chapter 27
└── benchmarks/
    ├── 17-reflection-benchmarks/   BenchmarkDotNet project for Chapter 17 (same number as the chapter)
    │   └── results/                BenchmarkDotNet reports (Markdown)
    ├── 19-expression-tree-benchmarks/
    ├── 20-gc-benchmarks/
    ├── 22-span-benchmarks/
    ├── 23-dictionary-benchmarks/
    ├── 24-producer-consumer-benchmarks/
    ├── 25-locking-benchmarks/
    └── 26-lazy-benchmarks/
```

## Sources

- [.NET support policy (versions and support dates)](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- [.NET download page](https://dotnet.microsoft.com/en-us/download/dotnet)
- [Microsoft Learn: Install .NET on Windows](https://learn.microsoft.com/dotnet/core/install/windows)
- [Microsoft Learn: The history of C#](https://learn.microsoft.com/dotnet/csharp/whats-new/csharp-version-history)

Every example, including the C# 15 features in Chapter 13, has been built and run with .NET SDK 11.0.101 (.NET 11.0.1). The benchmark reports were produced on .NET 11.0.1 with BenchmarkDotNet 0.16.0-preview.2, because the latest stable release, 0.15.8, doesn't recognize .NET 11 yet; see each report for the full environment.
