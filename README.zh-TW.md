# ghlearning-csharp101

Gordon Hung Learning CSharp 101

[English](README.md) ｜ 繁體中文

## C# 零基礎學習筆記：給完全新手的 17 章

這份筆記分 17 章，從安裝工具開始，涵蓋 C# 的基礎觀念，一路走到 async/await，再用一個小程式把所有觀念串起來，再整理 C# 從 1.0 到 15 的版本演進，最後另有「進階篇」收錄基礎之外的主題。寫給從沒寫過程式的人。每一章都是一個資料夾，裡面有筆記（英文 `README.md`、繁體中文 `README.zh-TW.md`）和可以直接執行的範例專案。

## 目錄

| 章 | 主題 |
| --- | --- |
| 1 | [開發環境建置與第一個程式](chapters/01-environment/README.zh-TW.md) |
| 2 | [變數與資料型別](chapters/02-variables-and-types/README.zh-TW.md) |
| 3 | [輸入輸出、運算與字串](chapters/03-input-output/README.zh-TW.md) |
| 4 | [條件判斷](chapters/04-conditionals/README.zh-TW.md) |
| 5 | [迴圈](chapters/05-loops/README.zh-TW.md) |
| 6 | [方法](chapters/06-methods/README.zh-TW.md) |
| 7 | [陣列與 List](chapters/07-arrays-and-lists/README.zh-TW.md) |
| 8 | [類別與物件](chapters/08-classes-and-objects/README.zh-TW.md) |
| 9 | [封裝、屬性與建構函式](chapters/09-encapsulation/README.zh-TW.md) |
| 10 | [繼承、多型與介面](chapters/10-inheritance-and-interfaces/README.zh-TW.md) |
| 11 | [Dictionary 與 LINQ 入門](chapters/11-dictionary-and-linq/README.zh-TW.md) |
| 12 | [例外處理](chapters/12-exception-handling/README.zh-TW.md) |
| 13 | [非同步 async/await 基礎](chapters/13-async-await/README.zh-TW.md) |
| 14 | [綜合範例：記帳本與延伸方向](chapters/14-final-project-ledger/README.zh-TW.md) |
| 15 | [C# 版本演進（一）：C# 1.0–6.0](chapters/15-csharp-versions-1-to-6/README.zh-TW.md) |
| 16 | [C# 版本演進（二）：C# 7.0–10](chapters/16-csharp-versions-7-to-10/README.zh-TW.md) |
| 17 | [C# 版本演進（三）：C# 11–15](chapters/17-csharp-versions-11-to-15/README.zh-TW.md) |

### 進階篇

基礎之外的主題，適合讀完第 1–14 章之後再看。獨立編號，放在 `advanced/` 資料夾。

| 篇 | 主題 |
| --- | --- |
| 1 | [Dictionary 與 ConcurrentDictionary](advanced/01-dictionary-vs-concurrent-dictionary/README.zh-TW.md) |
| 2 | [.NET 的鎖：lock、Lock 與 SemaphoreSlim](advanced/02-locking-in-dotnet/README.zh-TW.md) |
| 3 | [`Lazy<T>`、`LazyInitializer` 與 `ThreadLocal<T>`（含 `[ThreadStatic]` 與 `AsyncLocal<T>`）](advanced/03-lazy-and-thread-local/README.zh-TW.md) |
| 4 | [反射與屬性標記（attribute）](advanced/04-reflection-and-attributes/README.zh-TW.md) |
| 5 | [介面實作、預設介面方法與共變數／反變數](advanced/05-interfaces-and-variance/README.zh-TW.md) |
| 6 | [表達式樹（expression tree）](advanced/06-expression-trees/README.zh-TW.md) |
| 7 | [`Span<T>`、`ref struct` 與 `stackalloc`（含 `ArrayPool<T>`）](advanced/07-span-and-stackalloc/README.zh-TW.md) |
| 8 | [原生互通性：P/Invoke、`LibraryImport` 與 `unsafe` 程式碼](advanced/08-native-interop/README.zh-TW.md) |
| 9 | [Roslyn SDK：語法樹、語意模型、分析器與原始碼產生器](advanced/09-roslyn-sdk/README.zh-TW.md) |

進階篇裡的效能數據用 [BenchmarkDotNet](https://benchmarkdotnet.org/) 量測。有效能比較的篇在 `benchmarks/` 有自己的量測專案（第 5、8、9 篇沒有效能比較，所以沒有），產生的報告（含機器與 .NET 版本）也放在 repo 裡：

| 篇 | 量測專案 | 報告 |
| --- | --- | --- |
| 1 | [Dictionary 與 ConcurrentDictionary](benchmarks/01-dictionary-benchmarks/README.zh-TW.md) | [單執行緒](benchmarks/01-dictionary-benchmarks/results/SingleThreadBenchmarks-report-github.md)、[多執行緒寫入](benchmarks/01-dictionary-benchmarks/results/ConcurrentWriteBenchmarks-report-github.md) |
| 2 | [lock、Lock 與 SemaphoreSlim](benchmarks/02-locking-benchmarks/README.zh-TW.md) | [沒有競爭](benchmarks/02-locking-benchmarks/results/UncontendedBenchmarks-report-github.md)、[有競爭](benchmarks/02-locking-benchmarks/results/ContendedBenchmarks-report-github.md) |
| 3 | [`Lazy<T>`、`LazyInitializer` 與 `ThreadLocal<T>`](benchmarks/03-lazy-benchmarks/README.zh-TW.md) | [初始化後讀取](benchmarks/03-lazy-benchmarks/results/ReadAfterInitBenchmarks-report-github.md)、[第一次取值](benchmarks/03-lazy-benchmarks/results/FirstAccessBenchmarks-report-github.md) |
| 4 | [反射與屬性標記](benchmarks/04-reflection-benchmarks/README.zh-TW.md) | [讀屬性](benchmarks/04-reflection-benchmarks/results/PropertyReadBenchmarks-report-github.md)、[讀屬性標記](benchmarks/04-reflection-benchmarks/results/AttributeLookupBenchmarks-report-github.md) |
| 6 | [表達式樹](benchmarks/06-expression-tree-benchmarks/README.zh-TW.md) | [執行與編譯](benchmarks/06-expression-tree-benchmarks/results/ExpressionInvokeBenchmarks-report-github.md) |
| 7 | [Span<T> 與暫存緩衝區](benchmarks/07-span-benchmarks/README.zh-TW.md) | [切字串加總](benchmarks/07-span-benchmarks/results/CsvSumBenchmarks-report-github.md)、[暫存緩衝區](benchmarks/07-span-benchmarks/results/TempBufferBenchmarks-report-github.md) |

## 建議閱讀順序

1. **先能跑，再談概念（第 1 章）**：剛開始最大的門檻是「環境裝不起來」。第 1 章只做一件事：讓螢幕印出自己寫的字。
2. **程序式基礎（第 2–7 章）**：變數、判斷、迴圈、方法、集合是所有語言共通的地基。太早跳進 OOP，會連「物件裡在跑什麼」都看不懂。
3. **OOP 分三步（第 8–10 章）**：類別與物件 → 封裝 → 繼承與介面，一次只加一個觀念，沿用同一個「寵物」和「銀行帳戶」例子往上疊。
4. **集合進階、例外、非同步（第 11–13 章）**：這三個主題都要先懂方法和物件才有意義，也是銜接 Web API 與後端開發最常用到的部分。
5. **綜合範例（第 14 章）**：把前面全部串成一個「記帳本」主控台程式，看各章觀念如何組合。
6. **C# 版本演進（第 15–17 章）**：C# 從 1.0 到 15 每個版本加了什麼，以及前面各章的寫法來自哪一版。第 1–14 章各有一節「C# 版本小知識」連到這裡。
7. **進階篇**：建立在基礎之上的主題，例如執行緒安全、反射、介面的進階寫法、表達式樹、`Span<T>` 與效能、原生互通性與 Roslyn SDK。熟悉第 1–14 章之後再讀。

## 每章的結構

- **重點摘要**：這一章涵蓋的觀念，一份簡短清單。
- **觀念講解**：一次一個觀念，先給生活比喻，再給程式碼。
- **範例程式**：就是該章資料夾裡的 `Program.cs`，可以直接執行。
- **C# 版本小知識**（第 1–14 章）：這一章的寫法來自哪個 C# 版本，並連到第 15–17 章。
- **常見錯誤**：新手最常卡住的地方，以及怎麼排除。
- **資料來源與延伸閱讀**：這一章依據的官方文件（Microsoft Learn、.NET 官方部落格、dotnet GitHub），每個連結都實際打開確認過。

## 學習建議

- **親手打字**，不要複製貼上。打錯字、看到紅線，正是學會的過程。
- 每段新程式碼先問自己「我猜它會印出什麼？」再按執行。猜錯比直接看答案記得更牢。
- **讀錯誤訊息**。看到紅字不用慌，找出行號和關鍵字，養成讀錯誤的習慣。
- 範例變數名稱用英文，註解用中文，習慣業界寫法又不被英文卡住。

## 環境需求

- [.NET 11 SDK](https://dotnet.microsoft.com/en-us/download/dotnet)（標準期限支援 STS，支援到 2028 年 11 月 14 日）。Windows 可在終端機執行：

  ```
  winget install Microsoft.DotNet.SDK.11
  ```

- [Visual Studio Code](https://code.visualstudio.com/) 加上擴充功能 [C# Dev Kit](https://marketplace.visualstudio.com/items?itemName=ms-dotnettools.csdevkit)
- 安裝後確認版本（看到 11.0 開頭即可）：

  ```
  dotnet --version
  ```

根目錄的 `global.json` 指定使用 .NET 11 SDK（11.0.100 以上的 11.0 版本），電腦同時裝了其他版本的 SDK 時，也會用 .NET 11 與 C# 15 建置範例。詳細安裝步驟見[第 1 章](chapters/01-environment/README.zh-TW.md)。

## 如何執行範例

執行單一章的範例：

```
cd chapters/05-loops
dotnet run
```

或在根目錄指定專案：

```
dotnet run --project chapters/05-loops
```

進階篇的範例放在 `advanced/` 底下，例如 `dotnet run --project advanced/01-dictionary-vs-concurrent-dictionary`。

效能量測放在 `benchmarks/` 底下，一定要用 Release 組態執行（全部跑完需要幾分鐘）：

```
dotnet run -c Release --project benchmarks/01-dictionary-benchmarks
```

一次建置全部 32 個專案，也就是 17 章、進階篇 9 篇，以及進階篇的 6 個量測專案（方案檔 `ghlearning-csharp101.slnx` 串起所有專案，也可以用 VS Code 的 C# Dev Kit 開啟）：

```
dotnet build ghlearning-csharp101.slnx
```

第 3、4、12、14 章的範例會等你在終端機輸入資料。

## 專案結構

```
ghlearning-csharp101/
├── README.md                  英文版總覽
├── README.zh-TW.md            本檔：繁體中文版總覽
├── AGENTS.md                  給 AI 程式助理的協作說明
├── ghlearning-csharp101.slnx  方案檔，包含所有範例專案
├── global.json                指定 .NET 11 SDK
├── chapters/
│   ├── 01-environment/
│   │   ├── README.md          筆記（英文）
│   │   ├── README.zh-TW.md    筆記（繁體中文）
│   │   ├── Program.cs         範例程式
│   │   └── 01-environment.csproj
│   ├── 02-variables-and-types/
│   └── …（共 17 章，結構相同）
├── advanced/
│   ├── 01-dictionary-vs-concurrent-dictionary/   進階篇，結構相同
│   ├── 02-locking-in-dotnet/
│   ├── 03-lazy-and-thread-local/
│   ├── 04-reflection-and-attributes/
│   ├── 05-interfaces-and-variance/
│   ├── 06-expression-trees/
│   ├── 07-span-and-stackalloc/
│   ├── 08-native-interop/
│   └── 09-roslyn-sdk/
└── benchmarks/
    ├── 01-dictionary-benchmarks/   進階篇第 1 篇的 BenchmarkDotNet 專案
    │   └── results/                BenchmarkDotNet 量測報告（Markdown）
    ├── 02-locking-benchmarks/
    ├── 03-lazy-benchmarks/
    ├── 04-reflection-benchmarks/
    ├── 06-expression-tree-benchmarks/
    └── 07-span-benchmarks/
```

## 資料來源

- [.NET 支援政策（版本與支援期限）](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- [.NET 下載頁](https://dotnet.microsoft.com/en-us/download/dotnet)
- [Microsoft Learn：在 Windows 安裝 .NET](https://learn.microsoft.com/dotnet/core/install/windows)
- [Microsoft Learn：C# 的歷史](https://learn.microsoft.com/zh-tw/dotnet/csharp/whats-new/csharp-version-history)

所有範例程式（包含第 17 章的 C# 15 功能）皆已用 .NET SDK 11.0.101（.NET 11.0.1）實際編譯執行。效能報告在 .NET 11.0.1 上產生，使用 BenchmarkDotNet 0.16.0-preview.2，因為最新的正式版 0.15.8 還不認得 .NET 11；完整環境見各份報告。
