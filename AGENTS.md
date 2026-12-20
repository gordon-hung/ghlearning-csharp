# AGENTS.md

給在這個 repo 工作的 AI 程式助理（Claude Code、Codex、Copilot 等）的協作說明。

## 專案是什麼

「C# 零基礎學習筆記」：17 章知識學習筆記與可執行的範例程式，寫給從沒寫過程式的人自學。第 1–14 章是基礎觀念與綜合範例，第 15–17 章依 Microsoft Learn〈C# 的歷史〉整理 C# 1.0 到 C# 15 的版本演進。另有「進階篇」（`advanced/`）收錄基礎之外的主題，例如執行緒安全的集合、鎖的選擇、延遲初始化與執行緒區域資料、反射與屬性標記、介面的進階寫法與共變數／反變數、表達式樹、`Span<T>`／`ref struct`／`stackalloc`、原生互通性，以及 Roslyn SDK；進階篇的效能數據由 `benchmarks/` 裡的 BenchmarkDotNet 專案量測。內容是**知識筆記**，不是課程教材：只放觀念講解、比喻、範例程式和常見錯誤，不放課程或教學的編排。

## 目錄結構

```
README.md                  總覽（英文，主要版本）
README.zh-TW.md            總覽（繁體中文）
AGENTS.md                  本檔
CLAUDE.md                  給 Claude Code 讀的入口，只用 @AGENTS.md 引入本檔
.github/copilot-instructions.md  給 GitHub Copilot 讀的入口，指向本檔
ghlearning-csharp101.slnx  方案檔，串起所有範例專案
global.json                指定 .NET 11 SDK（rollForward: latestFeature）
chapters/NN-topic/         每章一個資料夾
  README.md                筆記（英文）
  README.zh-TW.md          筆記（繁體中文）
  Program.cs               範例程式（top-level statements）
  NN-topic.csproj          主控台專案，net11.0
advanced/NN-topic/         進階篇，每篇一個資料夾，檔案結構與 chapters/ 相同
benchmarks/NN-xxx-benchmarks/  進階篇第 NN 篇的 BenchmarkDotNet 專案（只有含效能比較的篇才有）
  README.md / README.zh-TW.md  量測項目與執行方式
  Program.cs               量測程式
  results/                 BenchmarkDotNet 產生的 *-report-github.md
```

方案檔 `ghlearning-csharp101.slnx` 參照 `chapters/NN-topic/NN-topic.csproj`、`advanced/NN-topic/NN-topic.csproj` 與 `benchmarks/NN-xxx-benchmarks/NN-xxx-benchmarks.csproj` 的路徑；移動或改名資料夾時，要同步更新方案檔與所有 README、AGENTS.md 裡的路徑和連結。

## 筆記寫法

- **語言**：`README.md` 只放英文，`README.zh-TW.md` 只放繁體中文（zh-TW）。兩個檔案的內容要同步，標題下方第一行互相連結（`English ｜ [繁體中文](README.zh-TW.md)` 與 `[English](README.md) ｜ 繁體中文`）。技術名詞與程式識別字保留原文。
- **每章結構**（兩種語言相同）：標題 → 語言切換 → 一句話引言 → 重點摘要／At a glance → 觀念講解／Concepts（含比喻）→ 範例程式／Example code → C# 版本小知識／C# version notes（第 1–14 章）→ 常見錯誤／Common mistakes → 資料來源與延伸閱讀／Sources and further reading → 執行範例／Run the example → 上一章／目錄／下一章導覽（中文版連到 `README.zh-TW.md`，英文版連到 `README.md`）。
- **版本功能要兩邊都寫**：第 15–17 章介紹的語言功能如果和第 1–14 章的主題有關，要在那一章的「C# 版本小知識」補上說明並互相連結；反過來，基礎章節提到某個版本的功能，也要在第 15–17 章的表格裡找得到。
- **用詞**：以「章／Chapter」稱呼各篇。不要出現課程與教學的用語或編排，例如「課」「本課目標」「課堂」「作業」「練習」「考題」「講義」「學生」「老師」「教學提醒」，英文的 lesson、homework、exercise、quiz、exam、student、teacher、handout。範例程式裡的資料（例如 `isStudent`）不受此限。
- **不放題目**：不要新增練習題、作業、參考解答或挑戰題。
- **資料來源**：每章與每篇進階篇都有「資料來源與延伸閱讀／Sources and further reading」。優先用官方來源（Microsoft Learn、.NET 官方部落格、dotnet GitHub 文件），其次是微軟 MVP 的文章或演講。每個連結都要實際打開確認存在、內容與主題相符，不要猜網址；中文版連 `learn.microsoft.com/zh-tw/...`，英文版連不含語系的網址，只有英文的來源在中文版標註「（英文）」。找不到可靠來源或內容是自己量測的，要照實註明。
- **進階篇**：`advanced/` 獨立編號（01、02…），標題用「進階篇 第 N 篇：…」／「Advanced N: …」。結構同各章，但不寫「C# 版本小知識」，改在引言後列出前置章節、在常見錯誤後同樣放「資料來源與延伸閱讀／Sources and further reading」；導覽列連到前後篇與根目錄 README（第一篇沒有「上一篇」）。相關的基礎章節要在常見錯誤或觀念講解裡連回進階篇。新增一篇時，同步更新方案檔、根目錄兩份 README 的「進階篇」表格與 AGENTS.md。

## 範例程式慣例

- **命名**：資料夾與專案檔一律全小寫、連字號，前面加兩位數章號，例如 `07-arrays-and-lists/07-arrays-and-lists.csproj`。
- **框架**：`net11.0`（.NET 11，C# 15），`ImplicitUsings` 與 `Nullable` 開啟。每個 `.csproj` 保持和 `dotnet new console` 範本一樣精簡，不加共用的 `Directory.Build.props`。例外只有三種：`benchmarks/` 的專案多一個 `BenchmarkDotNet` 的 `PackageReference`；`advanced/08-native-interop` 多 `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>`（`LibraryImport` 與指標需要）；`advanced/09-roslyn-sdk` 多一個 `Microsoft.CodeAnalysis.CSharp`（目前 5.13.0）的 `PackageReference`。BenchmarkDotNet 目前用 `0.16.0-preview.2`，因為 BenchmarkDotNet 的正式版 0.15.8 不認得 .NET 11（執行時丟出 `GetRuntimeVersion not implemented for NotRecognized`）；等 BenchmarkDotNet 有支援 .NET 11 的正式版後，再換回正式版並重跑量測。
- **效能數據**：筆記裡的效能比較一律引用 `benchmarks/` 的 BenchmarkDotNet 報告，不寫手動用 `Stopwatch` 量的數字。量測專案放在 `benchmarks/` 而不是 `advanced/NN-topic/` 底下，以免被範例專案的 `.csproj` 一起編譯。改了量測程式要用 `dotnet run -c Release` 重跑，把 `BenchmarkDotNet.Artifacts/results/*-report-github.md`（已被 Git 忽略）複製到 `results/`，再同步更新筆記裡引用的數字。
- **程式碼**：用 top-level statements，類別寫在主程式下方；變數名稱用英文，註解與輸出文字用繁體中文。
- **同步**：兩份筆記裡的「範例程式」程式碼區塊必須和 `Program.cs` 完全一致，改一邊就要同步另外兩處。
- **筆記裡的其他程式片段**（例如「C# 版本小知識」裡的片段）也必須能編譯：優先取自某一章的 `Program.cs`，否則另外建暫存專案編譯確認後再寫進筆記。
- **.NET 與 C# 版本**：所有專案（chapters、advanced、benchmarks）一律使用同一個 .NET 版本，目前是 .NET 11（C# 15），C# 15 的功能直接寫進範例程式。要升級到新的 .NET 時，一次更新 `global.json`、所有 `.csproj` 的 `TargetFramework`、重跑 `benchmarks/` 並更新 `results/` 與筆記裡引用的數字，再把筆記與 README 裡提到版本的地方一起改掉。還沒正式發行的語言功能（預覽版）不要放進範例專案，只寫在筆記裡、標明需要的 SDK，並在 repo 外的暫存專案驗證。

## 建置與驗證

改動任何範例或筆記中的程式碼後，在根目錄執行：

```
dotnet build ghlearning-csharp101.slnx
```

應為 0 個警告、0 個錯誤。再逐章執行，確認輸出與筆記描述一致：

```
dotnet run --project chapters/NN-topic
dotnet run --project advanced/NN-topic
```

量測專案要用 Release 組態執行（Debug 組態 BenchmarkDotNet 會拒絕執行），全部跑完要幾分鐘：

```
dotnet run -c Release --project benchmarks/NN-xxx-benchmarks
```

進階篇的多執行緒範例每次執行的數字和例外都可能不同，筆記裡要寫明輸出會隨執行與機器而變。進階篇第 8 篇（原生互通性）的 Windows API 段落只在 Windows 上執行，Linux／macOS 的分支沒有實際測試，筆記裡已註明。

第 3、4、12、14 章需要從標準輸入餵資料，例如：

```
printf '95\n' | dotnet run --project chapters/04-conditionals
```

第 14 章會在目前工作目錄寫出 `ledger.csv`（已列入 `.gitignore`），測試時請在暫存資料夾執行或測完刪除。

## 版本控制

- 除非維護者明確要求，否則不要自動 commit 或 push；完成後回報變更與測試結果。
- 不要提交 `bin/`、`obj/`、`ledger.csv` 等建置或執行產物（`.gitignore` 已涵蓋）。
