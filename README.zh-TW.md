# ghlearning-csharp

Gordon Hung Learning CSharp

[English](README.md) ｜ 繁體中文

## C# 學習筆記：從零基礎到進階的 55 章

這份筆記共 55 章，從沒寫過程式的人也能從頭讀起：從安裝工具開始，打好 C# 的基礎觀念（包含 record、可為 Null 參考型別、模式比對、迭代器與集合），認識 LINQ、非同步、委派與事件，並整理 C# 從 1.0 到 15 的版本演進。基礎打穩之後，再延伸到 SOLID 設計原則與應用程式架構（三層架構、Clean Architecture、DDD、Vertical Slice），以及反射、泛型深入、記憶體回收、效能、原生互通性、`System.Text.Json`、Generic Host、ASP.NET Core Web API、驗證與授權、EF Core、`IHttpClientFactory`、快取與韌性、可觀測性、單元測試、整合測試、MSBuild、NuGet、發佈與部署，以及 Roslyn SDK 等進階主題。資料夾依 [Microsoft Learn C# 文件](https://learn.microsoft.com/zh-tw/dotnet/csharp/)的目錄分區，每一章都是一個資料夾，裡面有筆記（英文 `README.md`、繁體中文 `README.zh-TW.md`）和可以直接執行的範例專案。

## 目錄

章號在全 repo 連續編號（1–55），依資料夾順序排列。資料夾對應 Microsoft Learn C# 文件的頂層區塊（入門、基礎、新功能、LINQ、非同步程式設計、語言概念、進階主題、Roslyn SDK），沒有內容的區塊（教學、操作說明、程式設計手冊、語言參考與規格）不另建資料夾。

### 入門（`01-get-started/`）

| 章 | 主題 |
| --- | --- |
| 1 | [開發環境建置與第一個程式](01-get-started/01-environment/README.zh-TW.md) |
| 2 | [變數與資料型別](01-get-started/02-variables-and-types/README.zh-TW.md) |
| 3 | [輸入輸出、運算與字串](01-get-started/03-input-output/README.zh-TW.md) |
| 4 | [條件判斷](01-get-started/04-conditionals/README.zh-TW.md) |
| 5 | [迴圈](01-get-started/05-loops/README.zh-TW.md) |
| 6 | [陣列與 List](01-get-started/06-arrays-and-lists/README.zh-TW.md) |

### 基礎（`02-fundamentals/`）

第 15–19 章（三層架構、Clean Architecture、DDD、Vertical Slice 與架構比較）在 C# 目錄裡沒有，內容取自 .NET 架構指南（[常見的 Web 應用程式架構](https://learn.microsoft.com/zh-tw/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)、[微服務領域模型](https://learn.microsoft.com/zh-tw/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/net-core-microservice-domain-model)）與微軟 MVP 的文章；放在第 14 章 SOLID 之後，因為它們是同一組設計原則放大到整個程式。

| 章 | 主題 |
| --- | --- |
| 7 | [類別與物件](02-fundamentals/07-classes-and-objects/README.zh-TW.md) |
| 8 | [封裝、屬性與建構函式](02-fundamentals/08-encapsulation/README.zh-TW.md) |
| 9 | [繼承、多型與介面](02-fundamentals/09-inheritance-and-interfaces/README.zh-TW.md) |
| 10 | [record、struct 與值型別](02-fundamentals/10-records-and-structs/README.zh-TW.md) |
| 11 | [可為 Null 參考型別](02-fundamentals/11-nullable-reference-types/README.zh-TW.md) |
| 12 | [模式比對深入](02-fundamentals/12-pattern-matching/README.zh-TW.md) |
| 13 | [迭代器與集合深入](02-fundamentals/13-iterators-and-collections/README.zh-TW.md) |
| 14 | [SOLID 五大原則與依賴注入](02-fundamentals/14-solid-principles/README.zh-TW.md) |
| 15 | [三層架構：展示層、商業邏輯層與資料存取層](02-fundamentals/15-three-tier-architecture/README.zh-TW.md) |
| 16 | [Clean Architecture：依賴朝內的分層](02-fundamentals/16-clean-architecture/README.zh-TW.md) |
| 17 | [DDD 領域模型：實體、值物件、聚合根與領域事件](02-fundamentals/17-ddd-domain-model/README.zh-TW.md) |
| 18 | [Vertical Slice Architecture：依功能切片](02-fundamentals/18-vertical-slice-architecture/README.zh-TW.md) |
| 19 | [架構比較：傳統分層、Clean Architecture、DDD 與 Vertical Slice](02-fundamentals/19-architecture-comparison/README.zh-TW.md) |
| 20 | [例外處理](02-fundamentals/20-exception-handling/README.zh-TW.md) |

### 新功能（`03-whats-new/`）

| 章 | 主題 |
| --- | --- |
| 21 | [C# 版本演進（一）：C# 1.0–6.0](03-whats-new/21-csharp-versions-1-to-6/README.zh-TW.md) |
| 22 | [C# 版本演進（二）：C# 7.0–10](03-whats-new/22-csharp-versions-7-to-10/README.zh-TW.md) |
| 23 | [C# 版本演進（三）：C# 11–15](03-whats-new/23-csharp-versions-11-to-15/README.zh-TW.md) |

### LINQ（`04-linq/`）

| 章 | 主題 |
| --- | --- |
| 24 | [Dictionary 與 LINQ 入門](04-linq/24-dictionary-and-linq/README.zh-TW.md) |
| 25 | [LINQ 深入：執行時機、`IQueryable`、常用運算子的陷阱與自訂運算子](04-linq/25-linq-in-depth/README.zh-TW.md) |

### 非同步程式設計（`05-asynchronous-programming/`）

| 章 | 主題 |
| --- | --- |
| 26 | [非同步 async/await 基礎](05-asynchronous-programming/26-async-await/README.zh-TW.md) |
| 27 | [非同步進階：取消、`ValueTask`、非同步串流與死結](05-asynchronous-programming/27-advanced-async/README.zh-TW.md) |

### 語言概念（`06-csharp-concepts/`）

| 章 | 主題 |
| --- | --- |
| 28 | [方法](06-csharp-concepts/28-methods/README.zh-TW.md) |
| 29 | [委派與事件：`Func`／`Action`、Lambda、閉包與取消訂閱](06-csharp-concepts/29-delegates-and-events/README.zh-TW.md) |

### 進階主題（`07-advanced-topics/`）

第 31 章（泛型深入）的入門部分在官方目錄的「基礎」區，已經寫在第 6 章；這一章談的約束、執行階段行為與靜態抽象成員，分散在程式設計手冊與進階主題，所以放在這裡，緊接在介面與共變數／反變數之前。第 34 章（記憶體回收）出自 .NET 基礎文件的[記憶體回收](https://learn.microsoft.com/zh-tw/dotnet/standard/garbage-collection/)區，C# 目錄裡沒有；放在原生互通性與 `Span<T>` 之前，因為這兩章都建立在 GC 的觀念上。第 37 章（效能與記憶體）對應 C# 目錄的「[效能工程](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/performance/)」，和第 36 章同一區；接在記憶體回收與 `Span<T>` 之後，因為它把這兩章的觀念用在實際找問題的流程。第 38–41 章（執行緒安全的集合、生產者／消費者佇列、鎖、延遲初始化與執行緒區域資料）在官方目錄也沒有對應的頁面，放在這個區塊的後半。第 42 章（System.Text.Json）出自 .NET 基礎文件的 [JSON 序列化](https://learn.microsoft.com/zh-tw/dotnet/standard/serialization/system-text-json/overview)區，也不在 C# 目錄裡；放在 Generic Host 之前，因為後面幾章的設定檔、HTTP 請求與整合測試都用 JSON。第 43 章（Generic Host、設定、日誌與背景服務）出自 .NET 基礎文件的[.NET 泛型主機](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/generic-host)與相關頁面，也不在 C# 目錄裡；放在 `IHttpClientFactory` 之前，因為後者就是登記在同一個容器裡。第 44 章（ASP.NET Core Web API）出自 [ASP.NET Core 文件](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/apis)，也不在 C# 目錄裡；放在 Generic Host 之後，因為網站就是建立在同一個主機上，再往後的可觀測性與整合測試也會用到它。第 45 章（驗證與授權）出自 ASP.NET Core 文件的[安全性](https://learn.microsoft.com/zh-tw/aspnet/core/security/)區，同樣不在 C# 目錄裡；接在 Web API 之後，因為它就是替那些端點加上權限。第 46 章（EF Core 資料存取）出自 [Entity Framework Core 文件](https://learn.microsoft.com/zh-tw/ef/core/)，同樣不在 C# 目錄裡；也放在 Generic Host 之後，因為 `DbContext` 的生命週期建立在依賴注入的 scope 上。第 47 章（`IHttpClientFactory`）出自 .NET 基礎文件的[使用 IHttpClientFactory](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/httpclient-factory)，同樣不在 C# 目錄裡。第 48 章（快取與韌性）出自 ASP.NET Core 文件的[快取](https://learn.microsoft.com/zh-tw/aspnet/core/performance/caching/overview)與 .NET 基礎文件的[復原性](https://learn.microsoft.com/zh-tw/dotnet/core/resilience/)，同樣不在 C# 目錄裡；接在 `IHttpClientFactory` 之後，因為那一章的標準韌性管線就是這一章的現成組合。第 49 章（可觀測性與診斷）出自 .NET 基礎文件的[診斷與檢測](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/)區，同樣不在 C# 目錄裡；放在 `IHttpClientFactory` 之後，因為追蹤會隨著 HTTP 請求傳到下一個服務。第 50 章（單元測試）出自 .NET 基礎文件的[在 .NET 中測試](https://learn.microsoft.com/zh-tw/dotnet/core/testing/)，也不在 C# 目錄裡。第 51 章（整合測試）出自 ASP.NET Core 文件的[整合測試](https://learn.microsoft.com/zh-tw/aspnet/core/test/integration-tests)與 EF Core 文件的[測試](https://learn.microsoft.com/zh-tw/ef/core/testing/)，接在單元測試之後。這兩章的測試專案在 `tests/`。第 52 章（MSBuild）出自 [MSBuild 文件](https://learn.microsoft.com/zh-tw/visualstudio/msbuild/msbuild)與 .NET 基礎文件的[專案 SDK](https://learn.microsoft.com/zh-tw/dotnet/core/project-sdk/overview)，第 53 章（NuGet）出自 [NuGet 文件](https://learn.microsoft.com/zh-tw/nuget/)，都不在 C# 目錄裡；放在測試與發佈之間，因為建置與還原是自動化測試和發佈的共同基礎，而 NuGet 的設定又建立在 MSBuild 的屬性與項目之上。第 54 章（發佈與部署）出自 .NET 基礎文件的[應用程式發佈](https://learn.microsoft.com/zh-tw/dotnet/core/deploying/)與[容器](https://learn.microsoft.com/zh-tw/dotnet/core/containers/overview)，也不在 C# 目錄裡；放在測試之後，因為發佈是寫好、測過之後的最後一步。

| 章 | 主題 |
| --- | --- |
| 30 | [反射與屬性標記（attribute）](07-advanced-topics/30-reflection-and-attributes/README.zh-TW.md) |
| 31 | [泛型深入：約束、裝箱與泛型數學](07-advanced-topics/31-generics-in-depth/README.zh-TW.md) |
| 32 | [介面實作、預設介面方法與共變數／反變數](07-advanced-topics/32-interfaces-and-variance/README.zh-TW.md) |
| 33 | [表達式樹（expression tree）](07-advanced-topics/33-expression-trees/README.zh-TW.md) |
| 34 | [記憶體回收（GC）：受控堆積、世代、LOH／POH、Dispose 模式與觀察工具](07-advanced-topics/34-garbage-collection/README.zh-TW.md) |
| 35 | [原生互通性：P/Invoke、`LibraryImport` 與 `unsafe` 程式碼](07-advanced-topics/35-native-interop/README.zh-TW.md) |
| 36 | [`Span<T>`、`ref struct` 與 `stackalloc`（含 `ArrayPool<T>`）](07-advanced-topics/36-span-and-stackalloc/README.zh-TW.md) |
| 37 | [效能與記憶體：找出並減少多餘的配置（含 `Memory<T>` 與 `dotnet-gcdump`）](07-advanced-topics/37-performance-and-memory/README.zh-TW.md) |
| 38 | [Dictionary 與 ConcurrentDictionary](07-advanced-topics/38-dictionary-vs-concurrent-dictionary/README.zh-TW.md) |
| 39 | [生產者／消費者佇列：`Channel<T>`、`ConcurrentQueue<T>`、`BlockingCollection<T>` 與 TPL Dataflow](07-advanced-topics/39-producer-consumer-queues/README.zh-TW.md) |
| 40 | [.NET 的鎖：lock、Lock 與 SemaphoreSlim](07-advanced-topics/40-locking-in-dotnet/README.zh-TW.md) |
| 41 | [`Lazy<T>`、`LazyInitializer` 與 `ThreadLocal<T>`（含 `[ThreadStatic]` 與 `AsyncLocal<T>`）](07-advanced-topics/41-lazy-and-thread-local/README.zh-TW.md) |
| 42 | [System.Text.Json：物件與 JSON 的轉換](07-advanced-topics/42-system-text-json/README.zh-TW.md) |
| 43 | [Generic Host：依賴注入、設定（`IOptions`）、日誌與背景服務](07-advanced-topics/43-generic-host/README.zh-TW.md) |
| 44 | [ASP.NET Core Web API：請求從進來到回應](07-advanced-topics/44-aspnet-core-web-api/README.zh-TW.md) |
| 45 | [驗證與授權：JWT、policy、資源型授權與密鑰管理](07-advanced-topics/45-authentication-and-authorization/README.zh-TW.md) |
| 46 | [EF Core 資料存取：追蹤、N+1、交易與並行衝突](07-advanced-topics/46-ef-core/README.zh-TW.md) |
| 47 | [`IHttpClientFactory` 與 `HttpClient` 的正確用法（含 `DelegatingHandler`、重試與逾時）](07-advanced-topics/47-ihttpclientfactory/README.zh-TW.md) |
| 48 | [快取與韌性：`HybridCache`、輸出快取、重試與斷路器](07-advanced-topics/48-caching-and-resilience/README.zh-TW.md) |
| 49 | [可觀測性與診斷：OpenTelemetry、`dotnet-counters`、`dotnet-trace` 與傾印](07-advanced-topics/49-observability/README.zh-TW.md) |
| 50 | [單元測試：MSTest、xUnit、`TimeProvider` 與測試的品質](07-advanced-topics/50-unit-testing/README.zh-TW.md) |
| 51 | [整合測試：`WebApplicationFactory` 與 Testcontainers](07-advanced-topics/51-integration-testing/README.zh-TW.md) |
| 52 | [MSBuild：專案檔、共用設定與增量建置](07-advanced-topics/52-msbuild/README.zh-TW.md) |
| 53 | [NuGet 與相依管理：版本、鎖定檔與弱點稽核](07-advanced-topics/53-nuget-and-dependencies/README.zh-TW.md) |
| 54 | [發佈與部署：發佈模式、原生 AOT 與容器](07-advanced-topics/54-publishing-and-deployment/README.zh-TW.md) |

### Roslyn SDK（`08-roslyn-sdk/`）

| 章 | 主題 |
| --- | --- |
| 55 | [Roslyn SDK：語法樹、語意模型、分析器與原始碼產生器](08-roslyn-sdk/55-roslyn-sdk/README.zh-TW.md) |

### 效能量測

筆記裡的效能數據用 [BenchmarkDotNet](https://benchmarkdotnet.org/) 量測。有效能比較的章在 `benchmarks/` 有自己的量測專案，資料夾編號和章號相同（第 30 章起，第 31、32、35、42、43、44、45、46、47、48、49、50、51、52、53、55 章沒有效能比較，所以沒有），產生的報告（含機器與 .NET 版本）也放在 repo 裡：

| 章 | 量測專案 | 報告 |
| --- | --- | --- |
| 10 | [record 與 struct](benchmarks/10-records-and-structs-benchmarks/README.zh-TW.md) | [當成鍵](benchmarks/10-records-and-structs-benchmarks/results/KeyLookupBenchmarks-report-github.md)、[傳給方法](benchmarks/10-records-and-structs-benchmarks/results/PassingBenchmarks-report-github.md) |
| 13 | [集合](benchmarks/13-collections-benchmarks/README.zh-TW.md) | [查詢](benchmarks/13-collections-benchmarks/results/ContainsBenchmarks-report-github.md)、[建立](benchmarks/13-collections-benchmarks/results/CreateSetBenchmarks-report-github.md)、[逐一加入](benchmarks/13-collections-benchmarks/results/AddOneByOneBenchmarks-report-github.md)、[走訪](benchmarks/13-collections-benchmarks/results/IterateBenchmarks-report-github.md) |
| 30 | [反射與屬性標記](benchmarks/30-reflection-benchmarks/README.zh-TW.md) | [讀屬性](benchmarks/30-reflection-benchmarks/results/PropertyReadBenchmarks-report-github.md)、[讀屬性標記](benchmarks/30-reflection-benchmarks/results/AttributeLookupBenchmarks-report-github.md) |
| 33 | [表達式樹](benchmarks/33-expression-tree-benchmarks/README.zh-TW.md) | [執行與編譯](benchmarks/33-expression-tree-benchmarks/results/ExpressionInvokeBenchmarks-report-github.md) |
| 34 | [記憶體回收](benchmarks/34-gc-benchmarks/README.zh-TW.md) | [物件配置](benchmarks/34-gc-benchmarks/results/ObjectAllocationBenchmarks-report-github.md)、[陣列與 LOH](benchmarks/34-gc-benchmarks/results/ArrayAllocationBenchmarks-report-github.md)、[工作站與伺服器 GC](benchmarks/34-gc-benchmarks/results/GcFlavorBenchmarks-report-github.md) |
| 36 | [Span<T> 與暫存緩衝區](benchmarks/36-span-benchmarks/README.zh-TW.md) | [切字串加總](benchmarks/36-span-benchmarks/results/CsvSumBenchmarks-report-github.md)、[暫存緩衝區](benchmarks/36-span-benchmarks/results/TempBufferBenchmarks-report-github.md) |
| 37 | [效能與記憶體](benchmarks/37-performance-and-memory-benchmarks/README.zh-TW.md) | [字串接合](benchmarks/37-performance-and-memory-benchmarks/results/JoinBenchmarks-report-github.md)、[忽略大小寫](benchmarks/37-performance-and-memory-benchmarks/results/IgnoreCaseBenchmarks-report-github.md)、[字數統計](benchmarks/37-performance-and-memory-benchmarks/results/WordCountBenchmarks-report-github.md)、[格式化](benchmarks/37-performance-and-memory-benchmarks/results/FormatBenchmarks-report-github.md)、[看不見的配置](benchmarks/37-performance-and-memory-benchmarks/results/HiddenAllocationBenchmarks-report-github.md) |
| 38 | [Dictionary 與 ConcurrentDictionary](benchmarks/38-dictionary-benchmarks/README.zh-TW.md) | [單執行緒](benchmarks/38-dictionary-benchmarks/results/SingleThreadBenchmarks-report-github.md)、[多執行緒寫入](benchmarks/38-dictionary-benchmarks/results/ConcurrentWriteBenchmarks-report-github.md) |
| 39 | [生產者／消費者佇列](benchmarks/39-producer-consumer-benchmarks/README.zh-TW.md) | [沒有容量上限](benchmarks/39-producer-consumer-benchmarks/results/UnboundedQueueBenchmarks-report-github.md)、[有容量上限](benchmarks/39-producer-consumer-benchmarks/results/BoundedQueueBenchmarks-report-github.md) |
| 40 | [lock、Lock 與 SemaphoreSlim](benchmarks/40-locking-benchmarks/README.zh-TW.md) | [沒有競爭](benchmarks/40-locking-benchmarks/results/UncontendedBenchmarks-report-github.md)、[有競爭](benchmarks/40-locking-benchmarks/results/ContendedBenchmarks-report-github.md) |
| 41 | [`Lazy<T>`、`LazyInitializer` 與 `ThreadLocal<T>`](benchmarks/41-lazy-benchmarks/README.zh-TW.md) | [初始化後讀取](benchmarks/41-lazy-benchmarks/results/ReadAfterInitBenchmarks-report-github.md)、[第一次取值](benchmarks/41-lazy-benchmarks/results/FirstAccessBenchmarks-report-github.md) |
| 54 | [發佈與部署](benchmarks/54-publishing-benchmarks/README.zh-TW.md) | [啟動時間](benchmarks/54-publishing-benchmarks/results/StartupBenchmarks-report-github.md)、[檔案大小](benchmarks/54-publishing-benchmarks/results/PublishSize-report-github.md) |

## 建議閱讀順序

章號跟著官方目錄的分區走，不是由淺入深的順序。從零開始的話，建議照下面的順序讀：

1. **先能跑，再談概念（第 1 章）**：剛開始最大的門檻是「環境裝不起來」。第 1 章只做一件事：讓螢幕印出自己寫的字。
2. **程序式基礎（第 2–5、28、6 章）**：變數、判斷、迴圈、方法、集合是所有語言共通的地基。第 28 章「方法」在官方目錄歸在「語言概念」，但建議讀完迴圈就接著讀。太早跳進 OOP，會連「物件裡在跑什麼」都看不懂。
3. **OOP 分三步，再談設計原則（第 7–12、14 章）**：類別與物件 → 封裝 → 繼承與介面，一次只加一個觀念，沿用同一個「寵物」和「銀行帳戶」例子往上疊。第 10–12 章接著補上三個每天都會用到的工具：record 與 struct、可為 Null 參考型別、模式比對。最後用第 14 章的 SOLID 原則，看類別和介面怎麼切分，程式才好改。
4. **應用程式架構（第 15–19 章）**：把 SOLID 的想法放大到整個程式：先看最早的三層架構和它的問題，再看 Clean Architecture 怎麼讓依賴朝內、DDD 把規則寫進物件、Vertical Slice 依功能切片，最後一章比較它們並給選擇建議。寫過幾個比較大的程式、開始覺得「改一處要動很多地方」時再讀，體會會更深。
5. **集合進階、委派與事件、例外、非同步（第 24、29、13、25、20、26、27 章）**：這幾個主題都要先懂方法和物件才有意義，也是銜接 Web API 與後端開發最常用到的部分。第 29 章「委派與事件」在官方目錄同樣歸在「語言概念」，建議在第 24 章用過 Lambda 之後接著讀，再讀第 13 章「迭代器與集合深入」和第 25 章「LINQ 深入」。第 27 章「非同步進階」可以等第 26 章的寫法用熟了再讀，但要在開始寫後端程式和進階主題之前讀完。
6. **C# 版本演進（第 21–23 章）**：C# 從 1.0 到 15 每個版本加了什麼，以及其他各章的寫法來自哪一版。第 1–20、24–29 章各有一節「C# 版本小知識」連到這裡。
7. **進階主題與 Roslyn SDK（第 30–55 章）**：建立在基礎之上的主題，例如反射、泛型的約束與泛型數學、介面的進階寫法、表達式樹、記憶體回收、原生互通性、`Span<T>`、效能與記憶體、執行緒安全、生產者／消費者佇列、`System.Text.Json`、Generic Host、ASP.NET Core Web API、驗證與授權、EF Core、`IHttpClientFactory`、快取與韌性、可觀測性、單元測試、整合測試、MSBuild、NuGet、發佈與部署，以及 Roslyn SDK。熟悉前面的基礎之後再讀。

## 每章的結構

- **重點摘要**：這一章涵蓋的觀念，一份簡短清單。
- **觀念講解**：一次一個觀念，先給生活比喻，再給程式碼。
- **範例程式**：就是該章資料夾裡的 `Program.cs`，可以直接執行。
- **C# 版本小知識**（第 1–20、24–29 章）：這一章的寫法來自哪個 C# 版本，並連到第 21–23 章。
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

根目錄的 `global.json` 指定使用 .NET 11 SDK（11.0.100 以上的 11.0 版本），電腦同時裝了其他版本的 SDK 時，也會用 .NET 11 與 C# 15 建置範例。詳細安裝步驟見[第 1 章](01-get-started/01-environment/README.zh-TW.md)。

## 如何執行範例

執行單一章的範例：

```
cd 01-get-started/05-loops
dotnet run
```

或在根目錄指定專案：

```
dotnet run --project 01-get-started/05-loops
```

其他區塊的範例用法相同，例如 `dotnet run --project 07-advanced-topics/38-dictionary-vs-concurrent-dictionary`。

效能量測放在 `benchmarks/` 底下，一定要用 Release 組態執行（全部跑完需要幾分鐘）：

```
dotnet run -c Release --project benchmarks/38-dictionary-benchmarks
```

執行第 50 章的單元測試：

```
dotnet test tests/50-unit-testing-tests
dotnet test tests/50-unit-testing-xunit-tests
```

執行第 51 章的整合測試（其中一半需要 Docker，沒有時會略過）：

```
dotnet test tests/51-integration-testing-tests
```

一次建置全部 70 個專案，也就是 55 章的範例、12 個量測專案和 3 個測試專案（方案檔 `ghlearning-csharp.slnx` 串起所有專案，也可以用 VS Code 的 C# Dev Kit 開啟）：

```
dotnet build ghlearning-csharp.slnx
```

第 3、4、20 章的範例會等你在終端機輸入資料。

## 專案結構

```
ghlearning-csharp/
├── README.md                  英文版總覽
├── README.zh-TW.md            本檔：繁體中文版總覽
├── AGENTS.md                  給 AI 程式助理的協作說明
├── CLAUDE.md                  給 Claude Code 的入口，引入 AGENTS.md
├── .github/copilot-instructions.md  給 GitHub Copilot 的入口，指向 AGENTS.md
├── ghlearning-csharp.slnx     方案檔，包含所有範例專案
├── global.json                指定 .NET 11 SDK
├── 01-get-started/             入門（依 Microsoft Learn C# 文件的區塊分資料夾）
│   ├── 01-environment/
│   │   ├── README.md          筆記（英文）
│   │   ├── README.zh-TW.md    筆記（繁體中文）
│   │   ├── Program.cs         範例程式
│   │   └── 01-environment.csproj
│   ├── 02-variables-and-types/
│   └── …（第 1–6 章，結構相同）
├── 02-fundamentals/           基礎：第 7–20 章
├── 03-whats-new/              新功能：第 21–23 章
├── 04-linq/                   LINQ：第 24–25 章
├── 05-asynchronous-programming/  非同步程式設計：第 26–27 章
├── 06-csharp-concepts/        語言概念：第 28–29 章
├── 07-advanced-topics/        進階主題：第 30–54 章
├── 08-roslyn-sdk/             Roslyn SDK：第 55 章
├── tests/                     第 50、51 章的測試專案
│   ├── 50-unit-testing-tests/        MSTest 版
│   ├── 50-unit-testing-xunit-tests/  xUnit 版
│   └── 51-integration-testing-tests/ 整合測試（MSTest、Testcontainers）
└── benchmarks/
    ├── 10-records-and-structs-benchmarks/
    ├── 13-collections-benchmarks/
    ├── 30-reflection-benchmarks/   第 30 章的 BenchmarkDotNet 專案（編號與章號相同）
    │   └── results/                BenchmarkDotNet 量測報告（Markdown）
    ├── 33-expression-tree-benchmarks/
    ├── 34-gc-benchmarks/
    ├── 36-span-benchmarks/
    ├── 37-performance-and-memory-benchmarks/
    ├── 38-dictionary-benchmarks/
    ├── 39-producer-consumer-benchmarks/
    ├── 40-locking-benchmarks/
    └── 41-lazy-benchmarks/
```

## 資料來源

- [.NET 支援政策（版本與支援期限）](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- [.NET 下載頁](https://dotnet.microsoft.com/en-us/download/dotnet)
- [Microsoft Learn：在 Windows 安裝 .NET](https://learn.microsoft.com/dotnet/core/install/windows)
- [Microsoft Learn：C# 的歷史](https://learn.microsoft.com/zh-tw/dotnet/csharp/whats-new/csharp-version-history)

所有範例程式（包含第 23 章的 C# 15 功能）皆已用 .NET SDK 11.0.101（.NET 11.0.1）實際編譯執行。效能報告在 .NET 11.0.1 上產生，使用 BenchmarkDotNet 0.16.0-preview.2，因為最新的正式版 0.15.8 還不認得 .NET 11；完整環境見各份報告。
