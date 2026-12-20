# AGENTS.md

給在這個 repo 工作的 AI 程式助理（Claude Code、Codex、Copilot 等）的協作說明。

## 專案是什麼

「C# 零基礎教學講義：給完全新手的 14 堂課」的講義與範例程式。目標讀者是從沒寫過程式的完全新手。內容來源是一份 Claude Doc 講義，搬進 repo 時**只保留講義和示範程式，刻意拿掉課堂練習、課後作業與參考解答**。

## 目錄結構

```
README.md                  課程總覽（繁體中文 + English）
AGENTS.md                  本檔
ghlearning-csharp101.slnx  方案檔，串起所有範例專案
global.json                指定 .NET 10 SDK（rollForward: latestFeature）
lessons/NN-topic/          每課一個資料夾
  README.md                講義（繁體中文 + English）
  Program.cs               示範程式（top-level statements）
  NN-topic.csproj          主控台專案，net10.0
```

## 慣例

- **命名**：資料夾與專案檔一律全小寫、連字號，前面加兩位數課號，例如 `07-arrays-and-lists/07-arrays-and-lists.csproj`。
- **框架**：`net10.0`（.NET 10 LTS），`ImplicitUsings` 與 `Nullable` 開啟。每個 `.csproj` 保持和 `dotnet new console` 範本一樣精簡，不加共用的 `Directory.Build.props`，讓新手打開就看得懂。
- **示範程式**：用 top-level statements，類別寫在主程式下方；變數名稱用英文，註解與輸出文字用繁體中文。`Program.cs` 必須和講義裡「示範程式」的程式碼區塊一致，改一邊就要同步另一邊（中英兩段都有同一份程式碼）。
- **講義 README 結構**：標題（中文）→ 英文標題 → 語言切換連結 → `## 繁體中文` → `## English` → 上一課／目錄／下一課導覽。每個語言段落依序包含：本課目標、講解重點（含比喻）、示範程式、常見錯誤與教學提醒、執行本課範例。
- **不放作業**：不要新增課堂練習、課後作業、參考解答或加分挑戰。第 14 課的記帳本完整程式屬於「範例程式」，保留。
- **語言**：說明文字使用繁體中文（zh-TW）並附英文版；技術名詞與程式識別字保留原文。

## 建置與驗證

改動任何範例或講義中的程式碼後，在根目錄執行：

```
dotnet build ghlearning-csharp101.slnx
```

應為 0 個警告、0 個錯誤。再逐課執行確認輸出與講義描述一致：

```
dotnet run --project lessons/NN-topic
```

第 3、4、12、14 課需要從標準輸入餵資料，例如：

```
printf '95\n' | dotnet run --project lessons/04-conditionals
```

第 14 課會在目前工作目錄寫出 `ledger.csv`（已列入 `.gitignore`），測試時請在暫存資料夾執行或測完刪除。

## 版本控制

- 不要自動 commit 或 push，完成後回報變更與測試結果，由維護者決定是否提交。
- 不要提交 `bin/`、`obj/`、`ledger.csv` 等建置或執行產物（`.gitignore` 已涵蓋）。
