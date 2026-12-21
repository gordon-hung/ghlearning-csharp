# 第 1 章：開發環境建置與第一個程式

[English](README.md) ｜ 繁體中文

目標很單純：讓自己的電腦能用 .NET 11 執行自己寫的 Hello World。

### 重點摘要

- .NET、SDK、C# 三者的關係
- 安裝 .NET 11 SDK 與 Visual Studio Code，並用指令確認版本
- 建立、執行一個主控台程式，修改輸出文字

### 觀念講解

**C#、.NET、SDK 是什麼？** 用「做菜」比喻：C# 是食譜用的語言；.NET 是整間廚房（爐子、鍋具、冰箱）；SDK 是「廚房 + 工具箱」的完整安裝包。寫程式的人要裝 SDK。

**版本選擇：** 這份筆記使用 **.NET 11**，2026 年 11 月 10 日發行，屬於標準期限支援（STS）。STS 現在提供兩年支援，所以 .NET 11 支援到 2028 年 11 月 14 日，和目前的長期支援版本（LTS）.NET 10 同一天結束。用 .NET 11，所有範例都能直接使用最新的 C# 15；如果工作上統一使用 LTS，C# 14 以前的範例在 .NET 10 也能執行。（[.NET 支援政策](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)）

### 安裝步驟

1. **Windows**：開啟「終端機」，輸入下面指令安裝 .NET 11 SDK。也可以到 [.NET 下載頁](https://dotnet.microsoft.com/en-us/download/dotnet) 下載安裝檔。

   ```
   winget install Microsoft.DotNet.SDK.11
   ```
2. **macOS**：到 [.NET 下載頁](https://dotnet.microsoft.com/en-us/download/dotnet) 選 .NET 11.0，下載對應晶片（Arm64 或 x64）的 SDK 安裝檔。
3. 安裝 [Visual Studio Code](https://code.visualstudio.com/)，再從擴充功能市集安裝 [C# Dev Kit](https://marketplace.visualstudio.com/items?itemName=ms-dotnettools.csdevkit)。若電腦還沒有 .NET，C# Dev Kit 也會幫忙安裝。
4. 重新開啟終端機，確認安裝成功（看到 11.0 開頭即可）：

   ```
   dotnet --version
   ```

（安裝方式出處：[Microsoft Learn：在 Windows 安裝 .NET](https://learn.microsoft.com/dotnet/core/install/windows)）

### 範例程式：建立第一個專案

```
dotnet new console -n HelloWorld
cd HelloWorld
dotnet run
```

範本產生的 `Program.cs` 只有一行，執行會印出 `Hello, World!`。改成自己的句子：

```csharp
// 第一個 C# 程式
Console.WriteLine("Hello, World!");
Console.WriteLine("我是小明，今天開始學 C#！");
```

三個重點：`Console.WriteLine` 是「在螢幕印一行字」；文字要用英文雙引號包起來；每一句結尾要有分號 `;`，就像中文句子的句號。

**補充小技巧：** .NET 10 起可以不建專案，直接把程式存成 `hello.cs`，再執行 `dotnet run hello.cs`。適合快速試小片段。

### C# 版本小知識

- **語言版本跟著 .NET 走**：每個 .NET 版本都有預設的 C# 版本。.NET 11 預設是 C# 15（這份筆記的範例都用它），.NET 10 是 C# 14。專案檔不必另外寫 `<LangVersion>`。
- **只寫一行就能跑，是 C# 9 的「頂層陳述式」**。C# 9 以前，同樣的 Hello World 要寫成這樣：

  ```csharp
  using System;

  namespace HelloWorld
  {
      class Program
      {
          static void Main(string[] args)
          {
              Console.WriteLine("Hello, World!");
          }
      }
  }
  ```

  網路上的舊資料常看到這種寫法，兩者效果相同，編譯器會自動幫頂層陳述式包上 `Main`。
- **不用寫 `using System;`**：專案檔開啟了 `ImplicitUsings`，背後是 C# 10 的 `global using`，常用的命名空間已經自動匯入。
- 各版本的完整整理見 [第 11 章](../../03-whats-new/11-csharp-versions-1-to-6/README.zh-TW.md)、[第 12 章](../../03-whats-new/12-csharp-versions-7-to-10/README.zh-TW.md)、[第 13 章](../../03-whats-new/13-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **用了中文全形符號**：全形引號 `“ ”`、全形分號 `；` 會造成編譯錯誤。打符號前先把輸入法切回英文。
- **大小寫打錯**：`console.writeline` 會錯。C# 區分大小寫，`Console` 的 C 要大寫。
- **`dotnet` 找不到指令**：安裝完要關掉再重開終端機。
- **中文變亂碼**：舊版 Windows 命令提示字元可能出現亂碼。改用「Windows 終端機」或 VS Code 內建終端機通常就解決了。

### 資料來源與延伸閱讀

- [Microsoft Learn：.NET 簡介](https://learn.microsoft.com/zh-tw/dotnet/core/introduction)
- [Microsoft Learn：在 Windows 上安裝 .NET](https://learn.microsoft.com/zh-tw/dotnet/core/install/windows)
- [Visual Studio Code 文件：Getting Started with C# in VS Code（英文）](https://code.visualstudio.com/docs/csharp/get-started)
- [Microsoft Learn：建立 .NET 主控台應用程式（Visual Studio Code）](https://learn.microsoft.com/zh-tw/dotnet/core/tutorials/create-console-app?pivots=vscode)
- [Microsoft Learn：dotnet new](https://learn.microsoft.com/zh-tw/dotnet/core/tools/dotnet-new)
- [Microsoft Learn：dotnet run](https://learn.microsoft.com/zh-tw/dotnet/core/tools/dotnet-run)
- [Microsoft Learn：最上層陳述式](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/program-structure/top-level-statements)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 01-get-started/01-environment
dotnet run
```

（repo 裡已經建好專案，等同上面 `dotnet new console` 之後再改寫 `Program.cs` 的結果。）

---

[目錄](../../README.zh-TW.md) ｜ [下一章 →](../02-variables-and-types/README.zh-TW.md)
