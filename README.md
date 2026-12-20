# ghlearning-csharp101

Gordon Hung Learning CSharp 101

[繁體中文](#繁體中文) ｜ [English](#english)

## 繁體中文

### C# 零基礎教學講義：給完全新手的 14 堂課

這份講義分 14 堂課，每堂約 90 分鐘，帶完全沒寫過程式的學生從安裝工具走到 async/await，最後做一個小專案收尾。每一課都是一個資料夾，裡面有中英雙語的講義 `README.md` 和可以直接執行的範例專案。

### 課程目錄

| 課 | 主題 | 資料夾 |
| --- | --- | --- |
| 1 | 開發環境建置與第一個程式 | [lessons/01-environment](lessons/01-environment/README.md) |
| 2 | 變數與資料型別 | [lessons/02-variables-and-types](lessons/02-variables-and-types/README.md) |
| 3 | 輸入輸出、運算與字串 | [lessons/03-input-output](lessons/03-input-output/README.md) |
| 4 | 條件判斷 | [lessons/04-conditionals](lessons/04-conditionals/README.md) |
| 5 | 迴圈 | [lessons/05-loops](lessons/05-loops/README.md) |
| 6 | 方法 | [lessons/06-methods](lessons/06-methods/README.md) |
| 7 | 陣列與 List | [lessons/07-arrays-and-lists](lessons/07-arrays-and-lists/README.md) |
| 8 | 類別與物件 | [lessons/08-classes-and-objects](lessons/08-classes-and-objects/README.md) |
| 9 | 封裝、屬性與建構函式 | [lessons/09-encapsulation](lessons/09-encapsulation/README.md) |
| 10 | 繼承、多型與介面 | [lessons/10-inheritance-and-interfaces](lessons/10-inheritance-and-interfaces/README.md) |
| 11 | Dictionary 與 LINQ 入門 | [lessons/11-dictionary-and-linq](lessons/11-dictionary-and-linq/README.md) |
| 12 | 例外處理 | [lessons/12-exception-handling](lessons/12-exception-handling/README.md) |
| 13 | 非同步 async/await 基礎 | [lessons/13-async-await](lessons/13-async-await/README.md) |
| 14 | 期末小專案（記帳本）與下一步 | [lessons/14-final-project-ledger](lessons/14-final-project-ledger/README.md) |

### 為什麼這樣排

1. **先能跑，再談概念（第 1 課）**：新手最大的挫折是「環境裝不起來」。第一堂只做一件事：讓螢幕印出自己寫的字，建立成就感。
2. **程序式基礎占一半時間（第 2–7 課）**：變數、判斷、迴圈、方法、集合是所有語言共通的地基。新手若跳太快進 OOP，會連「物件裡在跑什麼」都看不懂。
3. **OOP 拆成三堂（第 8–10 課）**：類別與物件 → 封裝 → 繼承與介面，一次只加一個觀念，每一堂都沿用同一個「寵物」或「銀行帳戶」例子往上疊。
4. **集合進階、例外、非同步放最後（第 11–13 課）**：這三個主題都要先懂方法和物件才有意義，也是銜接 Web API 與後端專案最常用到的部分。
5. **期末專案（第 14 課）**：把前面全部串成一個「記帳本」主控台程式，讓學生看見各課觀念如何組合。

### 每堂課的固定結構

- **本課目標**：上完能做到什麼，寫成可檢查的句子。
- **講解重點**：一次一個觀念，先給生活比喻，再給程式碼。
- **示範程式**：就是該課資料夾裡的 `Program.cs`，可以直接執行。
- **常見錯誤與教學提醒**：新手最常卡住的地方，以及你上課時可以怎麼引導。

### 教學原則

- 讓學生**親手打字**，不要複製貼上。打錯字、看到紅線，正是學會的過程。
- 每段新程式碼先問「你猜它會印出什麼？」再按執行。猜錯比直接看答案記得更牢。
- 錯誤訊息要**一起念**。新手常看到紅字就慌，帶他們找出行號和關鍵字，養成讀錯誤的習慣。
- 範例變數名稱用英文，註解用中文，讓學生習慣業界寫法又不被英文卡住。

### 環境需求

- [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet)（長期支援版本 LTS）。Windows 可在終端機執行：

  ```
  winget install Microsoft.DotNet.SDK.10
  ```

- [Visual Studio Code](https://code.visualstudio.com/) 加上擴充功能 [C# Dev Kit](https://marketplace.visualstudio.com/items?itemName=ms-dotnettools.csdevkit)
- 安裝後確認版本（看到 10.0 開頭即可）：

  ```
  dotnet --version
  ```

根目錄的 `global.json` 指定使用 .NET 10 SDK（10.0.100 以上的 10.0 版本），電腦同時裝了較新的 SDK 時也會用 .NET 10 執行範例。詳細安裝步驟見[第 1 課](lessons/01-environment/README.md)。

### 如何執行範例

執行單一課的範例：

```
cd lessons/05-loops
dotnet run
```

或在根目錄指定專案：

```
dotnet run --project lessons/05-loops
```

一次建置全部 14 個範例（方案檔 `ghlearning-csharp101.slnx` 串起所有專案，也可以用 VS Code 的 C# Dev Kit 開啟）：

```
dotnet build ghlearning-csharp101.slnx
```

第 3、4、12、14 課的範例會等你在終端機輸入資料。

### 專案結構

```
ghlearning-csharp101/
├── README.md                  本檔：課程總覽（中英雙語）
├── AGENTS.md                  給 AI 程式助理的協作說明
├── ghlearning-csharp101.slnx  方案檔，包含所有範例專案
├── global.json                指定 .NET 10 SDK
└── lessons/
    ├── 01-environment/
    │   ├── README.md          講義（中英雙語）
    │   ├── Program.cs         示範程式
    │   └── 01-environment.csproj
    ├── 02-variables-and-types/
    └── …（共 14 課，結構相同）
```

### 資料來源

- [.NET 支援政策（版本與支援期限）](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- [.NET 下載頁](https://dotnet.microsoft.com/en-us/download/dotnet)
- [Microsoft Learn：在 Windows 安裝 .NET](https://learn.microsoft.com/dotnet/core/install/windows)

所有範例程式皆已用 .NET SDK 10.0.405 實際編譯執行。

## English

### C# from Zero: 14 Lessons for Complete Beginners

This course has 14 lessons of about 90 minutes each. It takes students who have never written a program from installing the tools all the way to async/await, and finishes with a small project. Each lesson is a folder containing a bilingual handout (`README.md`) and a runnable sample project.

### Contents

| # | Topic | Folder |
| --- | --- | --- |
| 1 | Setting up the development environment and your first program | [lessons/01-environment](lessons/01-environment/README.md) |
| 2 | Variables and data types | [lessons/02-variables-and-types](lessons/02-variables-and-types/README.md) |
| 3 | Input, output, arithmetic and strings | [lessons/03-input-output](lessons/03-input-output/README.md) |
| 4 | Conditions | [lessons/04-conditionals](lessons/04-conditionals/README.md) |
| 5 | Loops | [lessons/05-loops](lessons/05-loops/README.md) |
| 6 | Methods | [lessons/06-methods](lessons/06-methods/README.md) |
| 7 | Arrays and List | [lessons/07-arrays-and-lists](lessons/07-arrays-and-lists/README.md) |
| 8 | Classes and objects | [lessons/08-classes-and-objects](lessons/08-classes-and-objects/README.md) |
| 9 | Encapsulation, properties and constructors | [lessons/09-encapsulation](lessons/09-encapsulation/README.md) |
| 10 | Inheritance, polymorphism and interfaces | [lessons/10-inheritance-and-interfaces](lessons/10-inheritance-and-interfaces/README.md) |
| 11 | Introduction to Dictionary and LINQ | [lessons/11-dictionary-and-linq](lessons/11-dictionary-and-linq/README.md) |
| 12 | Exception handling | [lessons/12-exception-handling](lessons/12-exception-handling/README.md) |
| 13 | async/await basics | [lessons/13-async-await](lessons/13-async-await/README.md) |
| 14 | Final project (ledger) and next steps | [lessons/14-final-project-ledger](lessons/14-final-project-ledger/README.md) |

### Why this order

1. **Make it run first, then talk concepts (Lesson 1)**: a beginner's biggest frustration is "I can't get the environment installed". The first lesson does just one thing: print your own words on the screen, to build a sense of achievement.
2. **Procedural basics take half the time (Lessons 2–7)**: variables, conditions, loops, methods and collections are the foundation shared by every language. Beginners who jump into OOP too fast can't even follow "what's running inside the object".
3. **OOP is split into three lessons (Lessons 8–10)**: classes and objects → encapsulation → inheritance and interfaces, adding one idea at a time and building on the same "pet" or "bank account" example.
4. **Advanced collections, exceptions and async come last (Lessons 11–13)**: all three only make sense once you understand methods and objects, and they are what you use most when moving on to Web APIs and back-end projects.
5. **Final project (Lesson 14)**: everything is combined into a console "ledger" app, so students see how the concepts from each lesson fit together.

### Structure of every lesson

- **Lesson goals**: what you can do afterwards, written as checkable sentences.
- **Key ideas**: one concept at a time, an everyday analogy first, then code.
- **Demo code**: the `Program.cs` in the lesson folder, ready to run.
- **Common mistakes and teaching tips**: where beginners get stuck most often, and how to guide them in class.

### Teaching principles

- Have students **type the code themselves** instead of copying and pasting. Typos and red squiggles are exactly how learning happens.
- Before running each new piece of code, ask "what do you think it will print?" A wrong guess sticks better than seeing the answer.
- **Read error messages together.** Beginners panic at red text; help them find the line number and keywords so reading errors becomes a habit.
- Variable names in the samples are in English and comments are in Chinese, so students get used to industry style without being blocked by English.

### Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet) (Long Term Support). On Windows, run in a terminal:

  ```
  winget install Microsoft.DotNet.SDK.10
  ```

- [Visual Studio Code](https://code.visualstudio.com/) with the [C# Dev Kit](https://marketplace.visualstudio.com/items?itemName=ms-dotnettools.csdevkit) extension
- Check the version after installing (anything starting with 10.0 is fine):

  ```
  dotnet --version
  ```

The `global.json` at the root pins the .NET 10 SDK (any 10.0 version from 10.0.100 up), so the samples run on .NET 10 even when a newer SDK is also installed. See [Lesson 1](lessons/01-environment/README.md) for detailed setup steps.

### Running the samples

Run one lesson's sample:

```
cd lessons/05-loops
dotnet run
```

Or name the project from the root:

```
dotnet run --project lessons/05-loops
```

Build all 14 samples at once (the `ghlearning-csharp101.slnx` solution includes every project and can also be opened with C# Dev Kit in VS Code):

```
dotnet build ghlearning-csharp101.slnx
```

The samples for Lessons 3, 4, 12 and 14 wait for input in the terminal. Comments, prompts and output in the samples are in Traditional Chinese.

### Repository layout

```
ghlearning-csharp101/
├── README.md                  this file: course overview (bilingual)
├── AGENTS.md                  notes for AI coding agents
├── ghlearning-csharp101.slnx  solution containing every sample project
├── global.json                pins the .NET 10 SDK
└── lessons/
    ├── 01-environment/
    │   ├── README.md          handout (bilingual)
    │   ├── Program.cs         demo code
    │   └── 01-environment.csproj
    ├── 02-variables-and-types/
    └── … (14 lessons, same layout)
```

### Sources

- [.NET support policy (versions and support dates)](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- [.NET download page](https://dotnet.microsoft.com/en-us/download/dotnet)
- [Microsoft Learn: Install .NET on Windows](https://learn.microsoft.com/dotnet/core/install/windows)

Every sample has been built and run with .NET SDK 10.0.405.
