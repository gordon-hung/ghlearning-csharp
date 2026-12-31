# ghlearning-csharp

Gordon Hung Learning CSharp

English ｜ [繁體中文](README.zh-TW.md)

## C# Learning Notes: 48 Chapters from Zero to Advanced

Forty-eight chapters of notes you can read from the beginning even if you've never written a program. They start with installing the tools, build up the fundamentals of C#, introduce LINQ, async, delegates and events, and trace how the language evolved from C# 1.0 to C# 15. Once the basics are solid, they go on to the SOLID design principles and application architecture (three-tier, Clean Architecture, DDD, Vertical Slice), and to advanced topics such as reflection, generics in depth, garbage collection, performance, native interop, `System.Text.Json`, the Generic Host, ASP.NET Core web APIs, authentication and authorization, EF Core, `IHttpClientFactory`, caching and resilience, observability, unit testing, integration testing, publishing and deployment, and the Roslyn SDK. The folders follow the table of contents of the [Microsoft Learn C# documentation](https://learn.microsoft.com/dotnet/csharp/). Every chapter folder has a note (`README.md`, with a Traditional Chinese version in `README.zh-TW.md`) and a runnable example project.

## Contents

Chapters are numbered consecutively across the repository (1–48), in folder order. The folders match the top-level sections of the Microsoft Learn C# documentation (Get started, Fundamentals, What's new, LINQ, Asynchronous programming, C# concepts, Advanced topics, Roslyn SDK); sections with no content here (Tutorials, How-to articles, the programming guide, the language reference and specification) have no folder.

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

Chapters 11–15 (three-tier architecture, Clean Architecture, DDD, Vertical Slice and the comparison) are not part of the C# table of contents. They're based on the .NET architecture guides ([Common web application architectures](https://learn.microsoft.com/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures), [the microservice domain model](https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/net-core-microservice-domain-model)) and articles by a Microsoft MVP, and they follow Chapter 10 on SOLID because they apply the same design principles to a whole program.

| # | Topic |
| --- | --- |
| 7 | [Classes and objects](02-fundamentals/07-classes-and-objects/README.md) |
| 8 | [Encapsulation, properties and constructors](02-fundamentals/08-encapsulation/README.md) |
| 9 | [Inheritance, polymorphism and interfaces](02-fundamentals/09-inheritance-and-interfaces/README.md) |
| 10 | [The SOLID principles and dependency injection](02-fundamentals/10-solid-principles/README.md) |
| 11 | [Three-tier architecture: presentation, business logic and data access layers](02-fundamentals/11-three-tier-architecture/README.md) |
| 12 | [Clean Architecture: layers with dependencies pointing inward](02-fundamentals/12-clean-architecture/README.md) |
| 13 | [The DDD domain model: entities, value objects, aggregate roots and domain events](02-fundamentals/13-ddd-domain-model/README.md) |
| 14 | [Vertical Slice Architecture: organizing by feature](02-fundamentals/14-vertical-slice-architecture/README.md) |
| 15 | [Comparing the architectures: traditional layering, Clean Architecture, DDD and Vertical Slice](02-fundamentals/15-architecture-comparison/README.md) |
| 16 | [Exception handling](02-fundamentals/16-exception-handling/README.md) |

### What's new (`03-whats-new/`)

| # | Topic |
| --- | --- |
| 17 | [How C# evolved (part 1): C# 1.0–6.0](03-whats-new/17-csharp-versions-1-to-6/README.md) |
| 18 | [How C# evolved (part 2): C# 7.0–10](03-whats-new/18-csharp-versions-7-to-10/README.md) |
| 19 | [How C# evolved (part 3): C# 11–15](03-whats-new/19-csharp-versions-11-to-15/README.md) |

### LINQ (`04-linq/`)

| # | Topic |
| --- | --- |
| 20 | [Introduction to Dictionary and LINQ](04-linq/20-dictionary-and-linq/README.md) |
| 21 | [LINQ in depth: when queries run, `IQueryable`, operator pitfalls and writing your own](04-linq/21-linq-in-depth/README.md) |

### Asynchronous programming (`05-asynchronous-programming/`)

| # | Topic |
| --- | --- |
| 22 | [async/await basics](05-asynchronous-programming/22-async-await/README.md) |
| 23 | [Advanced async: cancellation, `ValueTask`, async streams and deadlocks](05-asynchronous-programming/23-advanced-async/README.md) |

### C# concepts (`06-csharp-concepts/`)

| # | Topic |
| --- | --- |
| 24 | [Methods](06-csharp-concepts/24-methods/README.md) |
| 25 | [Delegates and events: `Func`/`Action`, lambdas, closures and unsubscribing](06-csharp-concepts/25-delegates-and-events/README.md) |

### Advanced topics (`07-advanced-topics/`)

The introduction to generics is under "Fundamentals" in the official table of contents and is already covered in Chapter 6. Chapter 27 (generics in depth) covers constraints, run-time behavior and static abstract members, which are spread across the programming guide and the advanced topics, so it sits here, right before interfaces and variance. Chapter 30 (garbage collection) comes from the [Garbage collection](https://learn.microsoft.com/dotnet/standard/garbage-collection/) section of the .NET fundamentals documentation, which is not part of the C# table of contents; it comes before native interop and `Span<T>` because both chapters build on GC concepts. Chapters 33–36 (thread-safe collections, producer/consumer queues, locking, lazy initialization and thread-local data) also have no matching page in the official table of contents, so they come in the second half of this section. Chapter 37 (System.Text.Json) comes from the [JSON serialization](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/overview) section of the .NET fundamentals documentation, also outside the C# table of contents; it comes before the Generic Host because the settings files, HTTP requests and integration tests in the following chapters all use JSON. Chapter 38 (the Generic Host, configuration, logging and background services) comes from [.NET Generic Host](https://learn.microsoft.com/dotnet/core/extensions/generic-host) and related pages in the .NET fundamentals documentation, also outside the C# table of contents; it comes before `IHttpClientFactory` because the factory is registered in the same container. Chapter 39 (ASP.NET Core web APIs) comes from the [ASP.NET Core documentation](https://learn.microsoft.com/aspnet/core/fundamentals/apis), also outside the C# table of contents; it follows the Generic Host because a website is built on the same host, and the later chapters on observability and integration testing use it too. Chapter 40 (authentication and authorization) comes from the [security](https://learn.microsoft.com/aspnet/core/security/) section of the ASP.NET Core documentation, also outside the C# table of contents; it follows web APIs because it adds permissions to those endpoints. Chapter 41 (data access with EF Core) comes from the [Entity Framework Core documentation](https://learn.microsoft.com/ef/core/), also outside the C# table of contents; it also follows the Generic Host, because the lifetime of a `DbContext` builds on dependency injection scopes. Chapter 42 (`IHttpClientFactory`) comes from [IHttpClientFactory with .NET](https://learn.microsoft.com/dotnet/core/extensions/httpclient-factory) in the .NET fundamentals documentation, which isn't part of the C# table of contents either. Chapter 43 (caching and resilience) comes from [caching](https://learn.microsoft.com/aspnet/core/performance/caching/overview) in the ASP.NET Core documentation and [resilience](https://learn.microsoft.com/dotnet/core/resilience/) in the .NET fundamentals documentation, also outside the C# table of contents; it follows `IHttpClientFactory` because the standard resilience pipeline there is a ready-made combination of what this chapter covers. Chapter 44 (observability and diagnostics) comes from the [diagnostics](https://learn.microsoft.com/dotnet/core/diagnostics/) section of the .NET fundamentals documentation, also outside the C# table of contents; it follows `IHttpClientFactory` because traces travel with HTTP requests to the next service. Chapter 45 (unit testing) comes from [Testing in .NET](https://learn.microsoft.com/dotnet/core/testing/) in the .NET fundamentals documentation, also outside the C# table of contents. Chapter 46 (integration testing) comes from [Integration tests](https://learn.microsoft.com/aspnet/core/test/integration-tests) in the ASP.NET Core documentation and [Testing](https://learn.microsoft.com/ef/core/testing/) in the EF Core documentation, and follows unit testing. The test projects for both are under `tests/`. Chapter 47 (publishing and deployment) comes from [application publishing](https://learn.microsoft.com/dotnet/core/deploying/) and [containers](https://learn.microsoft.com/dotnet/core/containers/overview) in the .NET fundamentals documentation, also outside the C# table of contents; it follows testing because publishing is the last step, after a program is written and tested.

| # | Topic |
| --- | --- |
| 26 | [Reflection and attributes](07-advanced-topics/26-reflection-and-attributes/README.md) |
| 27 | [Generics in depth: constraints, boxing and generic math](07-advanced-topics/27-generics-in-depth/README.md) |
| 28 | [Interface implementation, default interface methods, covariance and contravariance](07-advanced-topics/28-interfaces-and-variance/README.md) |
| 29 | [Expression trees](07-advanced-topics/29-expression-trees/README.md) |
| 30 | [Garbage collection: the managed heap, generations, LOH/POH, the dispose pattern and observation tools](07-advanced-topics/30-garbage-collection/README.md) |
| 31 | [Native interop: P/Invoke, `LibraryImport` and `unsafe` code](07-advanced-topics/31-native-interop/README.md) |
| 32 | [`Span<T>`, `ref struct` and `stackalloc` (with `ArrayPool<T>`)](07-advanced-topics/32-span-and-stackalloc/README.md) |
| 33 | [Dictionary vs ConcurrentDictionary](07-advanced-topics/33-dictionary-vs-concurrent-dictionary/README.md) |
| 34 | [Producer/consumer queues: `Channel<T>`, `ConcurrentQueue<T>`, `BlockingCollection<T>` and TPL Dataflow](07-advanced-topics/34-producer-consumer-queues/README.md) |
| 35 | [Locking in .NET — lock vs System.Threading.Lock vs SemaphoreSlim](07-advanced-topics/35-locking-in-dotnet/README.md) |
| 36 | [`Lazy<T>` vs `LazyInitializer` vs `ThreadLocal<T>` (with `[ThreadStatic]` and `AsyncLocal<T>`)](07-advanced-topics/36-lazy-and-thread-local/README.md) |
| 37 | [System.Text.Json: converting between objects and JSON](07-advanced-topics/37-system-text-json/README.md) |
| 38 | [The Generic Host: dependency injection, configuration (`IOptions`), logging and background services](07-advanced-topics/38-generic-host/README.md) |
| 39 | [ASP.NET Core web APIs: from request to response](07-advanced-topics/39-aspnet-core-web-api/README.md) |
| 40 | [Authentication and authorization: JWT, policies, resource-based authorization and secrets](07-advanced-topics/40-authentication-and-authorization/README.md) |
| 41 | [Data access with EF Core: tracking, N+1, transactions and concurrency conflicts](07-advanced-topics/41-ef-core/README.md) |
| 42 | [`IHttpClientFactory` and using `HttpClient` correctly (with `DelegatingHandler`, retries and timeouts)](07-advanced-topics/42-ihttpclientfactory/README.md) |
| 43 | [Caching and resilience: `HybridCache`, output caching, retries and circuit breakers](07-advanced-topics/43-caching-and-resilience/README.md) |
| 44 | [Observability and diagnostics: OpenTelemetry, `dotnet-counters`, `dotnet-trace` and dumps](07-advanced-topics/44-observability/README.md) |
| 45 | [Unit testing: MSTest, xUnit, `TimeProvider` and test quality](07-advanced-topics/45-unit-testing/README.md) |
| 46 | [Integration testing: `WebApplicationFactory` and Testcontainers](07-advanced-topics/46-integration-testing/README.md) |
| 47 | [Publishing and deployment: publish modes, Native AOT and containers](07-advanced-topics/47-publishing-and-deployment/README.md) |

### Roslyn SDK (`08-roslyn-sdk/`)

| # | Topic |
| --- | --- |
| 48 | [The Roslyn SDK: syntax trees, semantic models, analyzers and source generators](08-roslyn-sdk/48-roslyn-sdk/README.md) |

### Benchmarks

The performance figures in the advanced topics are measured with [BenchmarkDotNet](https://benchmarkdotnet.org/). Each chapter with a performance comparison has its own benchmark project under `benchmarks/`, numbered the same as the chapter (Chapters 27, 28, 31, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46 and 48 have none, so they have no project), and the generated reports (with the machine and .NET version) are kept in the repository:

| # | Benchmarks | Reports |
| --- | --- | --- |
| 26 | [Reflection and attributes](benchmarks/26-reflection-benchmarks/README.md) | [property reads](benchmarks/26-reflection-benchmarks/results/PropertyReadBenchmarks-report-github.md), [attribute lookups](benchmarks/26-reflection-benchmarks/results/AttributeLookupBenchmarks-report-github.md) |
| 29 | [Expression trees](benchmarks/29-expression-tree-benchmarks/README.md) | [running and compiling](benchmarks/29-expression-tree-benchmarks/results/ExpressionInvokeBenchmarks-report-github.md) |
| 30 | [Garbage collection](benchmarks/30-gc-benchmarks/README.md) | [object allocation](benchmarks/30-gc-benchmarks/results/ObjectAllocationBenchmarks-report-github.md), [arrays and the LOH](benchmarks/30-gc-benchmarks/results/ArrayAllocationBenchmarks-report-github.md), [workstation vs server GC](benchmarks/30-gc-benchmarks/results/GcFlavorBenchmarks-report-github.md) |
| 32 | [Span<T> and temporary buffers](benchmarks/32-span-benchmarks/README.md) | [string-splitting sum](benchmarks/32-span-benchmarks/results/CsvSumBenchmarks-report-github.md), [temporary buffers](benchmarks/32-span-benchmarks/results/TempBufferBenchmarks-report-github.md) |
| 33 | [Dictionary vs ConcurrentDictionary](benchmarks/33-dictionary-benchmarks/README.md) | [single thread](benchmarks/33-dictionary-benchmarks/results/SingleThreadBenchmarks-report-github.md), [concurrent writes](benchmarks/33-dictionary-benchmarks/results/ConcurrentWriteBenchmarks-report-github.md) |
| 34 | [Producer/consumer queues](benchmarks/34-producer-consumer-benchmarks/README.md) | [unbounded](benchmarks/34-producer-consumer-benchmarks/results/UnboundedQueueBenchmarks-report-github.md), [bounded](benchmarks/34-producer-consumer-benchmarks/results/BoundedQueueBenchmarks-report-github.md) |
| 35 | [lock vs Lock vs SemaphoreSlim](benchmarks/35-locking-benchmarks/README.md) | [uncontended](benchmarks/35-locking-benchmarks/results/UncontendedBenchmarks-report-github.md), [contended](benchmarks/35-locking-benchmarks/results/ContendedBenchmarks-report-github.md) |
| 36 | [`Lazy<T>` vs `LazyInitializer` vs `ThreadLocal<T>`](benchmarks/36-lazy-benchmarks/README.md) | [read after initialization](benchmarks/36-lazy-benchmarks/results/ReadAfterInitBenchmarks-report-github.md), [first access](benchmarks/36-lazy-benchmarks/results/FirstAccessBenchmarks-report-github.md) |
| 47 | [Publishing and deployment](benchmarks/47-publishing-benchmarks/README.md) | [startup time](benchmarks/47-publishing-benchmarks/results/StartupBenchmarks-report-github.md), [file sizes](benchmarks/47-publishing-benchmarks/results/PublishSize-report-github.md) |

## Suggested reading order

Chapter numbers follow the sections of the official table of contents, not a beginner-to-advanced order. If you're starting from zero, read in this order:

1. **Get something running first (Chapter 1)**: the biggest early hurdle is getting the environment installed. Chapter 1 does just one thing: print your own words on the screen.
2. **Procedural basics (Chapters 2–5, 24, 6)**: variables, conditions, loops, methods and collections are the foundation shared by every language. Chapter 24, Methods, sits under "C# concepts" in the official table of contents, but it's best read right after loops. Jumping into OOP too early makes it hard to follow "what's running inside the object".
3. **OOP in three steps, then design principles (Chapters 7–10)**: classes and objects → encapsulation → inheritance and interfaces, one idea at a time, building on the same "pet" and "bank account" examples. Chapter 10 then uses the SOLID principles to show how to split classes and interfaces so that code stays easy to change.
4. **Application architecture (Chapters 11–15)**: SOLID scaled up to a whole program: first the original three-tier architecture and its problems, then how Clean Architecture points dependencies inward, DDD puts the rules on the objects, Vertical Slice organizes by feature, and the last chapter compares them and suggests how to choose. They make more sense once you've written a few larger programs and started to feel that "one change touches many places".
5. **Advanced collections, delegates and events, exceptions and async (Chapters 20, 25, 21, 16, 22, 23)**: these only make sense once methods and objects are clear, and they're what you use most when moving on to Web APIs and back-end work. Chapter 25, Delegates and events, also sits under "C# concepts" in the official table of contents; read it after Chapter 20, once you've used a few lambdas, and then go on to Chapter 21, LINQ in depth. Chapter 23, Advanced async, can wait until you're used to the techniques in Chapter 22, but read it before you start on back-end code and the advanced topics.
6. **How C# evolved (Chapters 17–19)**: what each C# version added, from 1.0 to 15, and which version the syntax in the other chapters comes from. Chapters 1–16 and 20–25 each have a "C# version notes" section that links here.
7. **Advanced topics and the Roslyn SDK (Chapters 26–48)**: topics that build on the fundamentals, such as reflection, generic constraints and generic math, advanced interface techniques, expression trees, garbage collection, native interop, `Span<T>` and performance, thread safety, producer/consumer queues, `System.Text.Json`, the Generic Host, ASP.NET Core web APIs, authentication and authorization, EF Core, `IHttpClientFactory`, caching and resilience, observability, unit testing, integration testing, publishing and deployment, and the Roslyn SDK. Read them once the basics are comfortable.

## How each chapter is organized

- **At a glance**: the concepts covered, in one short list.
- **Concepts**: one idea at a time, an everyday analogy first, then code.
- **Example code**: the `Program.cs` in the chapter folder, ready to run.
- **C# version notes** (Chapters 1–16 and 20–25): which C# version the syntax in the chapter comes from, with links to Chapters 17–19.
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

Examples in the other sections run the same way, for example `dotnet run --project 07-advanced-topics/33-dictionary-vs-concurrent-dictionary`.

Benchmarks live under `benchmarks/` and must run in the Release configuration (a full run takes several minutes):

```
dotnet run -c Release --project benchmarks/33-dictionary-benchmarks
```

Run the unit tests for Chapter 45:

```
dotnet test tests/45-unit-testing-tests
dotnet test tests/45-unit-testing-xunit-tests
```

Run the integration tests for Chapter 46 (half of them need Docker and are skipped without it):

```
dotnet test tests/46-integration-testing-tests
```

Build all 60 projects at once: the examples for the 48 chapters, the 9 benchmark projects and the 3 test projects (the `ghlearning-csharp.slnx` solution includes every project and can also be opened with C# Dev Kit in VS Code):

```
dotnet build ghlearning-csharp.slnx
```

The examples for Chapters 3, 4 and 16 wait for input in the terminal. Comments, prompts and output in the examples are in Traditional Chinese.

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
├── 02-fundamentals/           Fundamentals: Chapters 7–16
├── 03-whats-new/              What's new: Chapters 17–19
├── 04-linq/                   LINQ: Chapters 20–21
├── 05-asynchronous-programming/  Asynchronous programming: Chapters 22–23
├── 06-csharp-concepts/        C# concepts: Chapters 24–25
├── 07-advanced-topics/        Advanced topics: Chapters 26–47
├── 08-roslyn-sdk/             Roslyn SDK: Chapter 48
├── tests/                     test projects for Chapters 45 and 46
│   ├── 45-unit-testing-tests/        MSTest version
│   ├── 45-unit-testing-xunit-tests/  xUnit version
│   └── 46-integration-testing-tests/ integration tests (MSTest, Testcontainers)
└── benchmarks/
    ├── 26-reflection-benchmarks/   BenchmarkDotNet project for Chapter 26 (same number as the chapter)
    │   └── results/                BenchmarkDotNet reports (Markdown)
    ├── 29-expression-tree-benchmarks/
    ├── 30-gc-benchmarks/
    ├── 32-span-benchmarks/
    ├── 33-dictionary-benchmarks/
    ├── 34-producer-consumer-benchmarks/
    ├── 35-locking-benchmarks/
    └── 36-lazy-benchmarks/
```

## Sources

- [.NET support policy (versions and support dates)](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- [.NET download page](https://dotnet.microsoft.com/en-us/download/dotnet)
- [Microsoft Learn: Install .NET on Windows](https://learn.microsoft.com/dotnet/core/install/windows)
- [Microsoft Learn: The history of C#](https://learn.microsoft.com/dotnet/csharp/whats-new/csharp-version-history)

Every example, including the C# 15 features in Chapter 19, has been built and run with .NET SDK 11.0.101 (.NET 11.0.1). The benchmark reports were produced on .NET 11.0.1 with BenchmarkDotNet 0.16.0-preview.2, because the latest stable release, 0.15.8, doesn't recognize .NET 11 yet; see each report for the full environment.
