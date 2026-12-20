# ghlearning-csharp101

Gordon Hung Learning CSharp 101

English ｜ [繁體中文](README.zh-TW.md)

## C# from Zero: Learning Notes for Complete Beginners

Seventeen chapters of notes that start from installing the tools, cover the fundamentals of C#, and go all the way to async/await and a small app that ties everything together, followed by a tour of how the language evolved from C# 1.0 to C# 15, plus an Advanced section for topics beyond the basics. They're written for people who have never written a program. Every chapter folder has a note (`README.md`, with a Traditional Chinese version in `README.zh-TW.md`) and a runnable example project.

## Contents

| # | Topic |
| --- | --- |
| 1 | [Setting up the development environment and your first program](chapters/01-environment/README.md) |
| 2 | [Variables and data types](chapters/02-variables-and-types/README.md) |
| 3 | [Input, output, arithmetic and strings](chapters/03-input-output/README.md) |
| 4 | [Conditions](chapters/04-conditionals/README.md) |
| 5 | [Loops](chapters/05-loops/README.md) |
| 6 | [Methods](chapters/06-methods/README.md) |
| 7 | [Arrays and List](chapters/07-arrays-and-lists/README.md) |
| 8 | [Classes and objects](chapters/08-classes-and-objects/README.md) |
| 9 | [Encapsulation, properties and constructors](chapters/09-encapsulation/README.md) |
| 10 | [Inheritance, polymorphism and interfaces](chapters/10-inheritance-and-interfaces/README.md) |
| 11 | [Introduction to Dictionary and LINQ](chapters/11-dictionary-and-linq/README.md) |
| 12 | [Exception handling](chapters/12-exception-handling/README.md) |
| 13 | [async/await basics](chapters/13-async-await/README.md) |
| 14 | [Putting it together: a ledger app, and where to go next](chapters/14-final-project-ledger/README.md) |
| 15 | [How C# evolved (part 1): C# 1.0–6.0](chapters/15-csharp-versions-1-to-6/README.md) |
| 16 | [How C# evolved (part 2): C# 7.0–10](chapters/16-csharp-versions-7-to-10/README.md) |
| 17 | [How C# evolved (part 3): C# 11–15](chapters/17-csharp-versions-11-to-15/README.md) |

### Advanced

Topics that go past the basics, for after Chapters 1–14. Numbered separately, in the `advanced/` folder.

| # | Topic |
| --- | --- |
| 1 | [Dictionary vs ConcurrentDictionary](advanced/01-dictionary-vs-concurrent-dictionary/README.md) |
| 2 | [Locking in .NET — lock vs System.Threading.Lock vs SemaphoreSlim](advanced/02-locking-in-dotnet/README.md) |
| 3 | [`Lazy<T>` vs `LazyInitializer` vs `ThreadLocal<T>` (with `[ThreadStatic]` and `AsyncLocal<T>`)](advanced/03-lazy-and-thread-local/README.md) |
| 4 | [Reflection and attributes](advanced/04-reflection-and-attributes/README.md) |
| 5 | [Interface implementation, default interface methods, covariance and contravariance](advanced/05-interfaces-and-variance/README.md) |
| 6 | [Expression trees](advanced/06-expression-trees/README.md) |
| 7 | [`Span<T>`, `ref struct` and `stackalloc` (with `ArrayPool<T>`)](advanced/07-span-and-stackalloc/README.md) |
| 8 | [Native interop: P/Invoke, `LibraryImport` and `unsafe` code](advanced/08-native-interop/README.md) |
| 9 | [The Roslyn SDK: syntax trees, semantic models, analyzers and source generators](advanced/09-roslyn-sdk/README.md) |

The performance figures in the Advanced notes are measured with [BenchmarkDotNet](https://benchmarkdotnet.org/). Each topic with a performance comparison has its own benchmark project under `benchmarks/` (Advanced 5, 8 and 9 have none, so they have no project), and the generated reports (with the machine and .NET version) are kept in the repository:

| # | Benchmarks | Reports |
| --- | --- | --- |
| 1 | [Dictionary vs ConcurrentDictionary](benchmarks/01-dictionary-benchmarks/README.md) | [single thread](benchmarks/01-dictionary-benchmarks/results/SingleThreadBenchmarks-report-github.md), [concurrent writes](benchmarks/01-dictionary-benchmarks/results/ConcurrentWriteBenchmarks-report-github.md) |
| 2 | [lock vs Lock vs SemaphoreSlim](benchmarks/02-locking-benchmarks/README.md) | [uncontended](benchmarks/02-locking-benchmarks/results/UncontendedBenchmarks-report-github.md), [contended](benchmarks/02-locking-benchmarks/results/ContendedBenchmarks-report-github.md) |
| 3 | [`Lazy<T>` vs `LazyInitializer` vs `ThreadLocal<T>`](benchmarks/03-lazy-benchmarks/README.md) | [read after initialization](benchmarks/03-lazy-benchmarks/results/ReadAfterInitBenchmarks-report-github.md), [first access](benchmarks/03-lazy-benchmarks/results/FirstAccessBenchmarks-report-github.md) |
| 4 | [Reflection and attributes](benchmarks/04-reflection-benchmarks/README.md) | [property reads](benchmarks/04-reflection-benchmarks/results/PropertyReadBenchmarks-report-github.md), [attribute lookups](benchmarks/04-reflection-benchmarks/results/AttributeLookupBenchmarks-report-github.md) |
| 6 | [Expression trees](benchmarks/06-expression-tree-benchmarks/README.md) | [running and compiling](benchmarks/06-expression-tree-benchmarks/results/ExpressionInvokeBenchmarks-report-github.md) |
| 7 | [Span<T> and temporary buffers](benchmarks/07-span-benchmarks/README.md) | [string-splitting sum](benchmarks/07-span-benchmarks/results/CsvSumBenchmarks-report-github.md), [temporary buffers](benchmarks/07-span-benchmarks/results/TempBufferBenchmarks-report-github.md) |

## Suggested reading order

1. **Get something running first (Chapter 1)**: the biggest early hurdle is getting the environment installed. Chapter 1 does just one thing: print your own words on the screen.
2. **Procedural basics (Chapters 2–7)**: variables, conditions, loops, methods and collections are the foundation shared by every language. Jumping into OOP too early makes it hard to follow "what's running inside the object".
3. **OOP in three steps (Chapters 8–10)**: classes and objects → encapsulation → inheritance and interfaces, one idea at a time, building on the same "pet" and "bank account" examples.
4. **Advanced collections, exceptions and async (Chapters 11–13)**: all three only make sense once methods and objects are clear, and they're what you use most when moving on to Web APIs and back-end work.
5. **Putting it together (Chapter 14)**: everything is combined into a console "ledger" app, showing how the concepts fit together.
6. **How C# evolved (Chapters 15–17)**: what each C# version added, from 1.0 to 15, and which version the syntax in earlier chapters comes from. Chapters 1–14 each have a "C# version notes" section that links here.
7. **Advanced**: topics that build on the fundamentals, such as thread safety, reflection, advanced interface techniques, expression trees, `Span<T>` and performance, native interop and the Roslyn SDK. Read them once Chapters 1–14 are comfortable.

## How each chapter is organized

- **At a glance**: the concepts covered, in one short list.
- **Concepts**: one idea at a time, an everyday analogy first, then code.
- **Example code**: the `Program.cs` in the chapter folder, ready to run.
- **C# version notes** (Chapters 1–14): which C# version the syntax in the chapter comes from, with links to Chapters 15–17.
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

The `global.json` at the root pins the .NET 11 SDK (any 11.0 version from 11.0.100 up), so the examples build with .NET 11 and C# 15 even when other SDKs are also installed. See [Chapter 1](chapters/01-environment/README.md) for detailed setup steps.

## Running the examples

Run one chapter's example:

```
cd chapters/05-loops
dotnet run
```

Or name the project from the root:

```
dotnet run --project chapters/05-loops
```

Advanced examples live under `advanced/`, for example `dotnet run --project advanced/01-dictionary-vs-concurrent-dictionary`.

Benchmarks live under `benchmarks/` and must run in the Release configuration (a full run takes several minutes):

```
dotnet run -c Release --project benchmarks/01-dictionary-benchmarks
```

Build all 32 projects at once: the 17 chapters, the 9 Advanced topics and their 6 benchmark projects (the `ghlearning-csharp101.slnx` solution includes every project and can also be opened with C# Dev Kit in VS Code):

```
dotnet build ghlearning-csharp101.slnx
```

The examples for Chapters 3, 4, 12 and 14 wait for input in the terminal. Comments, prompts and output in the examples are in Traditional Chinese.

## Repository layout

```
ghlearning-csharp101/
├── README.md                  this file (English)
├── README.zh-TW.md            Traditional Chinese version
├── AGENTS.md                  notes for AI coding agents
├── ghlearning-csharp101.slnx  solution containing every example project
├── global.json                pins the .NET 11 SDK
├── chapters/
│   ├── 01-environment/
│   │   ├── README.md          note (English)
│   │   ├── README.zh-TW.md    note (Traditional Chinese)
│   │   ├── Program.cs         example code
│   │   └── 01-environment.csproj
│   ├── 02-variables-and-types/
│   └── … (17 chapters, same layout)
├── advanced/
│   ├── 01-dictionary-vs-concurrent-dictionary/   Advanced section, same layout
│   ├── 02-locking-in-dotnet/
│   ├── 03-lazy-and-thread-local/
│   ├── 04-reflection-and-attributes/
│   ├── 05-interfaces-and-variance/
│   ├── 06-expression-trees/
│   ├── 07-span-and-stackalloc/
│   ├── 08-native-interop/
│   └── 09-roslyn-sdk/
└── benchmarks/
    ├── 01-dictionary-benchmarks/   BenchmarkDotNet project for Advanced 1
    │   └── results/                BenchmarkDotNet reports (Markdown)
    ├── 02-locking-benchmarks/
    ├── 03-lazy-benchmarks/
    ├── 04-reflection-benchmarks/
    ├── 06-expression-tree-benchmarks/
    └── 07-span-benchmarks/
```

## Sources

- [.NET support policy (versions and support dates)](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- [.NET download page](https://dotnet.microsoft.com/en-us/download/dotnet)
- [Microsoft Learn: Install .NET on Windows](https://learn.microsoft.com/dotnet/core/install/windows)
- [Microsoft Learn: The history of C#](https://learn.microsoft.com/dotnet/csharp/whats-new/csharp-version-history)

Every example, including the C# 15 features in Chapter 17, has been built and run with .NET SDK 11.0.101 (.NET 11.0.1). The benchmark reports were produced on .NET 11.0.1 with BenchmarkDotNet 0.16.0-preview.2, because the latest stable release, 0.15.8, doesn't recognize .NET 11 yet; see each report for the full environment.
