# AGENTS.md

給在這個 repo 工作的 AI 程式助理（Claude Code、Codex、Copilot 等）的協作說明。

## 專案是什麼

「C# 學習筆記：從零基礎到進階的 55 章」：知識學習筆記與可執行的範例程式，從沒寫過程式的人也能從頭自學，基礎之後延伸到應用程式架構與進階主題。資料夾依 Microsoft Learn C# 文件（[zh-TW 首頁](https://learn.microsoft.com/zh-tw/dotnet/csharp/)，目錄來源是 dotnet/docs 的 `docs/csharp/toc.yml`）的頂層區塊分區：入門（第 1–6 章）、基礎（第 7–20 章：類別與物件、record 與 struct、可為 Null 參考型別、模式比對、迭代器與集合、SOLID、例外處理等；其中第 15–19 章的應用程式架構取自 .NET 架構指南，C# 目錄沒有）、新功能（第 21–23 章，依〈C# 的歷史〉整理 C# 1.0 到 C# 15 的版本演進）、LINQ（第 24–25 章：入門與深入）、非同步程式設計（第 26–27 章：基礎與進階）、語言概念（第 28–29 章：方法、委派與事件）、進階主題（第 30–54 章：反射與屬性標記、泛型深入（入門在第 6 章）、介面的進階寫法與共變數／反變數、表達式樹、記憶體回收（取自 .NET 基礎文件的「記憶體回收」區，C# 目錄沒有）、原生互通性、`Span<T>`／`ref struct`／`stackalloc`、效能與記憶體（找出並減少配置）、執行緒安全的集合、生產者／消費者佇列、鎖的選擇、延遲初始化與執行緒區域資料、`System.Text.Json`、Generic Host、ASP.NET Core Web API、驗證與授權（這兩章取自 ASP.NET Core 文件）、EF Core（取自 Entity Framework Core 文件）、`IHttpClientFactory`、快取與韌性（快取取自 ASP.NET Core 文件）、可觀測性與診斷、單元測試、整合測試（取自 ASP.NET Core 與 EF Core 文件）、MSBuild（取自 MSBuild 文件）、NuGet 與相依管理（取自 NuGet 文件）、發佈與部署（其餘都取自 .NET 基礎文件，C# 目錄沒有））、Roslyn SDK（第 55 章）。筆記的效能數據由 `benchmarks/` 裡的 BenchmarkDotNet 專案量測。內容是**知識筆記**，不是課程教材：只放觀念講解、比喻、範例程式和常見錯誤，不放課程或教學的編排。

## 目錄結構

```
README.md                  總覽（英文，主要版本）
README.zh-TW.md            總覽（繁體中文）
AGENTS.md                  本檔
CLAUDE.md                  給 Claude Code 讀的入口，只用 @AGENTS.md 引入本檔
.github/copilot-instructions.md  給 GitHub Copilot 讀的入口，指向本檔
ghlearning-csharp.slnx     方案檔，串起所有範例專案
global.json                指定 .NET 11 SDK（rollForward: latestFeature）
SS-section/                依 Microsoft Learn C# 文件頂層區塊分的資料夾，SS 是區塊順序：
                           01-get-started、02-fundamentals、03-whats-new、04-linq、05-asynchronous-programming、
                           06-csharp-concepts、07-advanced-topics、08-roslyn-sdk
                           （官方的教學、操作說明、程式設計手冊、語言參考與規格沒有內容，不建資料夾）
  NN-topic/                每章一個資料夾，NN 是全 repo 連續的章號
    README.md              筆記（英文）
    README.zh-TW.md        筆記（繁體中文）
    Program.cs             範例程式（top-level statements）
    NN-topic.csproj        主控台專案，net11.0
benchmarks/NN-xxx-benchmarks/  第 NN 章的 BenchmarkDotNet 專案，NN 與章號相同（只有含效能比較的章才有）
  README.md / README.zh-TW.md  量測項目與執行方式
  Program.cs               量測程式
  results/                 BenchmarkDotNet 產生的 *-report-github.md
tests/NN-xxx-tests/        第 NN 章的測試專案，NN 與章號相同（第 50 章：50-unit-testing-tests 用 MSTest，
                           50-unit-testing-xunit-tests 用 xUnit v3，兩邊測同一組規則；
                           第 51 章：51-integration-testing-tests 用 MSTest 與 Testcontainers）
  Tests.cs                 測試程式
```

方案檔 `ghlearning-csharp.slnx` 參照 `SS-section/NN-topic/NN-topic.csproj` 、`benchmarks/NN-xxx-benchmarks/NN-xxx-benchmarks.csproj` 與 `tests/NN-xxx-tests/NN-xxx-tests.csproj` 的路徑；移動或改名資料夾時，要同步更新方案檔、各章導覽列與所有 README、AGENTS.md 裡的路徑和連結。章號依資料夾順序排，不代表由淺入深的閱讀順序；建議閱讀順序寫在根目錄兩份 README。

## 筆記寫法

- **語言**：`README.md` 只放英文，`README.zh-TW.md` 只放繁體中文（zh-TW）。兩個檔案的內容要同步，標題下方第一行互相連結（`English ｜ [繁體中文](README.zh-TW.md)` 與 `[English](README.md) ｜ 繁體中文`）。技術名詞與程式識別字保留原文。
- **每章結構**（兩種語言相同）：標題 → 語言切換 → 一句話引言 → 重點摘要／At a glance → 觀念講解／Concepts（含比喻）→ 範例程式／Example code → C# 版本小知識／C# version notes（第 1–20、24–29 章）→ 常見錯誤／Common mistakes → 資料來源與延伸閱讀／Sources and further reading → 執行範例／Run the example → 上一章／目錄／下一章導覽，依章號串起全部章節，跨資料夾也一樣（中文版連到 `README.zh-TW.md`，英文版連到 `README.md`；第 1 章沒有上一章，第 55 章沒有下一章）。
- **版本功能要兩邊都寫**：第 21–23 章（`03-whats-new/`）介紹的語言功能如果和其他章的主題有關，要在那一章的「C# 版本小知識」補上說明並互相連結（進階主題的章沒有這一節，就在第 21–23 章的表格連到它）；反過來，其他章提到某個版本的功能，也要在第 21–23 章的表格裡找得到。
- **用詞**：以「第 N 章／Chapter N」稱呼每一章（包括進階主題與 Roslyn SDK）。不要出現課程與教學的用語或編排，例如「課」「本課目標」「課堂」「作業」「練習」「考題」「講義」「學生」「老師」「教學提醒」，英文的 lesson、homework、exercise、quiz、exam、student、teacher、handout。範例程式裡的資料（例如 `isStudent`）不受此限。
- **不放題目**：不要新增練習題、作業、參考解答或挑戰題。
- **資料來源**：每一章都有「資料來源與延伸閱讀／Sources and further reading」。優先用官方來源（Microsoft Learn、.NET 官方部落格、dotnet GitHub 文件），其次是微軟 MVP 的文章或演講。每個連結都要實際打開確認存在、內容與主題相符，不要猜網址；中文版連 `learn.microsoft.com/zh-tw/...`，英文版連不含語系的網址，只有英文的來源在中文版標註「（英文）」。找不到可靠來源或內容是自己量測的，要照實註明。
- **進階主題與 Roslyn SDK 的章**（`07-advanced-topics/`、`08-roslyn-sdk/`）：標題同樣用「第 N 章：…」／「Chapter N: …」。結構同其他章，但不寫「C# 版本小知識」，改在引言後列出「前置知識／Background」；相關的基礎章節要在常見錯誤或觀念講解裡連到這些章。
- **新增一章**：依 Microsoft Learn C# 文件的目錄決定放在哪個區塊資料夾；該區塊還沒有資料夾就依官方順序新建。章號全 repo 連續，插在中間時後面的章（含資料夾、專案檔、`benchmarks/` 與 `tests/` 編號、所有連結與「第 N 章」字樣）都要一起重新編號。同步更新方案檔、根目錄兩份 README 的目錄表與 AGENTS.md。

## 範例程式慣例

- **命名**：資料夾與專案檔一律全小寫、連字號，前面加兩位數章號，例如 `01-get-started/06-arrays-and-lists/06-arrays-and-lists.csproj`；區塊資料夾也用兩位數順序加官方區塊名稱，例如 `02-fundamentals`。
- **框架**：`net11.0`（.NET 11，C# 15），`ImplicitUsings` 與 `Nullable` 開啟。每個 `.csproj` 保持和 `dotnet new console` 範本一樣精簡，不加共用的 `Directory.Build.props`，也不用中央套件管理與鎖定檔（第 52、53 章只在暫存資料夾裡示範這些設定，不要放進 repo）。例外只有十六種：`benchmarks/` 的專案多一個 `BenchmarkDotNet` 的 `PackageReference`；`02-fundamentals/14-solid-principles` 多一個 `Microsoft.Extensions.DependencyInjection`（目前 11.0.1）的 `PackageReference`（示範依賴注入）；`07-advanced-topics/35-native-interop` 多 `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>`（`LibraryImport` 與指標需要）；`07-advanced-topics/43-generic-host` 多一個 `Microsoft.Extensions.Hosting`（目前 11.0.1）的 `PackageReference`；`07-advanced-topics/44-aspnet-core-web-api` 是 Web 專案（`Microsoft.NET.Sdk.Web`，沒有另外的套件）；`07-advanced-topics/45-authentication-and-authorization` 是 Web 專案，多 `Microsoft.AspNetCore.Authentication.JwtBearer`（目前 11.0.1）與 `Microsoft.Bcl.Cryptography`（目前 11.0.1）兩個 `PackageReference`（後者是為了蓋掉前者間接帶進的 10.0.2，那一版有已知弱點 CVE-2026-128145；等 `JwtBearer` 改用修正版後就可以拿掉，筆記裡的說明也要一起改）；`07-advanced-topics/46-ef-core` 多一個 `Microsoft.EntityFrameworkCore.Sqlite`（目前 11.0.1）的 `PackageReference`；`07-advanced-topics/47-ihttpclientfactory` 多 `Microsoft.Extensions.Http.Resilience`（目前 11.1.0）與 `Refit.HttpClientFactory`（目前 18.2.1）兩個 `PackageReference`；`07-advanced-topics/48-caching-and-resilience` 是 Web 專案，多 `Microsoft.Extensions.Caching.Hybrid`（目前 11.1.0）與 `Microsoft.Extensions.Resilience`（目前 11.1.0）兩個 `PackageReference`；`07-advanced-topics/49-observability` 多 `Microsoft.Extensions.Hosting`（目前 11.0.1）與 `OpenTelemetry.Extensions.Hosting`（目前 1.22.0）兩個 `PackageReference`；`07-advanced-topics/51-integration-testing` 是 Web 專案（`Microsoft.NET.Sdk.Web`，和 `dotnet new web` 一樣沒有 `OutputType`），多 `Microsoft.EntityFrameworkCore.Sqlite`（目前 11.0.1）與 `Npgsql.EntityFrameworkCore.PostgreSQL`（目前 11.0.0）兩個 `PackageReference`；`07-advanced-topics/54-publishing-and-deployment` 是 Web 專案，沒有另外的套件，多 `ContainerRepository` 屬性與 `ContainerDefaultArgs` 項目（SDK 產生容器映像時使用）；`08-roslyn-sdk/55-roslyn-sdk` 多一個 `Microsoft.CodeAnalysis.CSharp`（目前 5.13.0）的 `PackageReference`；`tests/50-unit-testing-tests` 沿用 `dotnet new mstest` 範本，有 `MSTest`（目前 4.5.3）與 `Microsoft.Extensions.TimeProvider.Testing`（目前 11.1.0）兩個 `PackageReference` 和被測專案的 `ProjectReference`；`tests/50-unit-testing-xunit-tests` 有 `xunit.v3.mtp-off`（目前 4.0.4）、`xunit.runner.visualstudio`（目前 4.0.2）、`Microsoft.NET.Test.Sdk`（目前 18.13.0）與同一個 `TimeProvider.Testing` 套件（`xunit.v3` 預設搭配 Microsoft.Testing.Platform，在這個 repo 的 VSTest 模式下 `dotnet test` 會失敗，所以用 `mtp-off`）；`tests/51-integration-testing-tests` 沿用 `dotnet new mstest` 範本，有 `Microsoft.AspNetCore.Mvc.Testing`（目前 11.0.1）、`MSTest`（目前 4.5.3）與 `Testcontainers.PostgreSql`（目前 4.17.0）三個 `PackageReference` 和被測專案的 `ProjectReference`。BenchmarkDotNet 目前用 `0.16.0-preview.2`，因為 BenchmarkDotNet 的正式版 0.15.8 不認得 .NET 11（執行時丟出 `GetRuntimeVersion not implemented for NotRecognized`）；等 BenchmarkDotNet 有支援 .NET 11 的正式版後，再換回正式版並重跑量測。
- **效能數據**：筆記裡的效能比較一律引用 `benchmarks/` 的 BenchmarkDotNet 報告，不寫手動用 `Stopwatch` 量的數字。量測專案放在 `benchmarks/` 而不是章的資料夾底下，以免被範例專案的 `.csproj` 一起編譯。改了量測程式要用 `dotnet run -c Release` 重跑，把 `BenchmarkDotNet.Artifacts/results/*-report-github.md`（已被 Git 忽略）複製到 `results/`，再同步更新筆記裡引用的數字。
- **程式碼**：用 top-level statements，類別寫在主程式下方；變數名稱用英文，註解與輸出文字用繁體中文。
- **同步**：兩份筆記裡的「範例程式」程式碼區塊必須和 `Program.cs` 完全一致，改一邊就要同步另外兩處；第 50 章的兩個 `Tests.cs` 也一樣，而且改了其中一個框架的測試，另一個要跟著改。第 51 章的 `Tests.cs` 同樣要和兩份筆記一致。
- **筆記裡的其他程式片段**（例如「C# 版本小知識」裡的片段）也必須能編譯：優先取自某一章的 `Program.cs`，否則另外建暫存專案編譯確認後再寫進筆記。
- **.NET 與 C# 版本**：所有專案（各區塊的章與 benchmarks）一律使用同一個 .NET 版本，目前是 .NET 11（C# 15），C# 15 的功能直接寫進範例程式。要升級到新的 .NET 時，一次更新 `global.json`、所有 `.csproj` 的 `TargetFramework`、重跑 `benchmarks/` 並更新 `results/` 與筆記裡引用的數字，再把筆記與 README 裡提到版本的地方一起改掉。還沒正式發行的語言功能（預覽版）不要放進範例專案，只寫在筆記裡、標明需要的 SDK，並在 repo 外的暫存專案驗證。

## 建置與驗證

改動任何範例或筆記中的程式碼後，在根目錄執行：

```
dotnet build ghlearning-csharp.slnx
```

應為 0 個警告、0 個錯誤。再逐章執行，確認輸出與筆記描述一致：

```
dotnet run --project SS-section/NN-topic
```

測試專案用 `dotnet test` 執行，應全數通過：

```
dotnet test tests/50-unit-testing-tests
dotnet test tests/50-unit-testing-xunit-tests
dotnet test tests/51-integration-testing-tests
```

量測專案要用 Release 組態執行（Debug 組態 BenchmarkDotNet 會拒絕執行），全部跑完要幾分鐘：

```
dotnet run -c Release --project benchmarks/NN-xxx-benchmarks
```

第 37 章的範例量的是 Debug 組態下的配置位元組數，升級 .NET 後要重跑並更新輸出；它的 `load` 參數會故意大量配置、讓快取只增不減，給診斷工具觀察用，不要當成問題修掉，改了要重跑筆記裡的工具輸出。第 38–41 章的多執行緒範例每次執行的數字和例外都可能不同，筆記裡要寫明輸出會隨執行與機器而變。第 35 章（原生互通性）的 Windows API 段落只在 Windows 上執行，Linux／macOS 的分支沒有實際測試，筆記裡已註明。第 43 章的設定檔由範例寫在系統的暫存資料夾並在結束時刪除，不要改成讀專案資料夾裡的檔案（執行時會改內容）；範例的主機都先 `ClearProviders()`，避免把示範用的錯誤寫進 Windows 事件記錄檔。第 44 章的範例啟動網站後用 `HttpClient` 對自己發出請求，跑完自動結束；它固定用 Production 環境、只開 `127.0.0.1` 上由系統挑選的連接埠，不要改成固定的埠號。第 45 章的範例做法相同，而且金鑰每次隨機產生、Data Protection 的金鑰只放在記憶體，不要改成固定的密鑰或寫進使用者資料夾，也不要連外部登入服務。第 46 章的範例用 SQLite 的記憶體資料庫，不要改成需要另外安裝的資料庫；筆記裡的 SQL 由 EF Core 產生，升級 EF Core 後要重跑並更新輸出。第 47 章的範例只連自己在 `127.0.0.1` 開的小伺服器，不要改成連外網；`TIME_WAIT` 的條數由作業系統決定，可能不同。第 48 章的範例不需要 Redis，用包一層的記憶體快取代替（直接登記 `AddDistributedMemoryCache` 時 `HybridCache` 不會把它當成第二層）；裡面的等待時間都留了餘裕，調短會讓輸出不穩定。第 49 章的範例只輸出到主控台，不要改成需要後端；TraceId 與 SpanId 換成代號印出，輸出每次相同。它的 `load` 參數是給診斷工具觀察用的負載，筆記裡的工具輸出是實際執行的結果，升級工具或 .NET 後要重跑。第 51 章是網站，`dotnet run` 會一直執行到按 Ctrl+C，用 `curl` 或測試驗證；它的 PostgreSQL 測試需要 Docker，沒有時會標成略過，回報結果時要寫明略過幾個。第 52、53 章的範例在系統的暫存資料夾建立示範專案，再呼叫 `dotnet`，結束時刪除；示範用的 `Directory.Build.props`、`Directory.Packages.props`、`nuget.config` 不要改成放在 repo 裡，否則會影響其他專案。第 53 章的套件、弱點清單與快取都由程式自己產生，不要改成連 nuget.org；筆記裡 `JwtBearer` 的例子是 2027-01-01 對 nuget.org 實際執行的結果，和第 45 章的說明要一起更新。升級 SDK 後兩章都要重跑並更新輸出。第 54 章的範例不帶參數時跑完自動結束，也不需要 Docker；`Dockerfile` 和筆記裡的程式碼區塊必須一致，`benchmarks/54-publishing-benchmarks` 會實際發佈這個專案，所以原生 AOT 需要 C++ 連結工具。改了這一章的程式，要再用 `-p:PublishAot=true` 發佈一次，確認沒有 `IL` 開頭的警告而且能執行。不要把發佈的輸出放在專案資料夾的 `bin/` 以外，否則下次建置會被收進去。映像檔不要推送到 registry，測完要刪除；.NET 11 的 SDK 在 Windows 上會優先把映像檔放進 `wslc`，要放進 Docker 就加 `-p:LocalRegistry=Docker`。

第 3、4、20 章需要從標準輸入餵資料，例如：

```
printf '95\n' | dotnet run --project 01-get-started/04-conditionals
```

## 版本控制

- 除非維護者明確要求，否則不要自動 commit 或 push；完成後回報變更與測試結果。
- 不要提交 `bin/`、`obj/`、`BenchmarkDotNet.Artifacts/` 等建置或執行產物（`.gitignore` 已涵蓋）。
