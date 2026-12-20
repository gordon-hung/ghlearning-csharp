# 第 3 課：輸入輸出、運算與字串

**Lesson 3: Input, Output, Arithmetic and Strings**

[繁體中文](#繁體中文) ｜ [English](#english)

## 繁體中文

這堂課讓程式第一次「聽得懂使用者」：讀進輸入、做計算、再把結果說回去。

### 本課目標

- 用 `Console.ReadLine()` 讀取使用者輸入
- 用 `int.Parse`、`double.Parse` 把文字轉成數字
- 說出 `/` 和 `%` 在整數上的結果，避開整數除法陷阱
- 使用 `Length`、`ToUpper`、`Contains`、`Replace` 等字串功能

### 講解重點

**比喻：** 程式像櫃台人員。`Console.Write` 是開口問問題，`Console.ReadLine` 是聽客人回答。客人說的永遠是「一串文字」，就算他說「25」，也要經過 `int.Parse` 才會變成能做加減的數字。

**`?? ""` 是什麼？** `ReadLine()` 在特殊情況下可能拿不到任何東西（null）。`?? ""` 的意思是「如果是空的，就用空字串代替」。新手階段可以把它當成固定寫法，第 12 課再細談。

**整數除法：** 兩個整數相除，結果只留整數部分，小數直接丟掉（不是四捨五入）。想要小數，其中一邊要是小數。`%` 取餘數，常用來判斷整除或做時間換算。

### 示範程式

```csharp
Console.Write("請輸入你的名字：");
string name = Console.ReadLine() ?? "";

Console.Write("請輸入你的年齡：");
int age = int.Parse(Console.ReadLine() ?? "0");

Console.WriteLine($"{name}，十年後你 {age + 10} 歲。");

// 整數除法的陷阱
Console.WriteLine(7 / 2);     // 3
Console.WriteLine(7 / 2.0);   // 3.5
Console.WriteLine(7 % 2);     // 1（餘數）

// 字串常用功能
string s = "Hello C#";
Console.WriteLine(s.Length);            // 8
Console.WriteLine(s.ToUpper());         // HELLO C#
Console.WriteLine(s.Contains("C#"));    // True
Console.WriteLine(s.Replace("Hello", "Hi")); // Hi C#
```

示範時先讓學生猜 `7 / 2` 的結果，大多數人會猜 3.5，正好帶出整數除法。

### 常見錯誤與教學提醒

- **輸入了非數字**：在年齡打「二十」，程式會丟出 `FormatException` 並停止。先告訴學生「這是正常的，第 12 課會教怎麼接住它」。
- **直接把文字相加**：`"3" + "4"` 得到 `"34"`，不是 7。這是很好的猜謎題。
- **`Write` 與 `WriteLine` 搞混**：`Write` 不換行，適合用在提問，讓游標停在問題後面。
- `%` 對新手很陌生，多舉生活例子：23 顆蛋每盒裝 6 顆，裝滿 3 盒，剩 5 顆，`23 / 6` 是 3、`23 % 6` 是 5。

### 執行本課範例

本資料夾就是一個可執行的主控台專案，示範程式放在 [`Program.cs`](Program.cs)。

```
cd lessons/03-input-output
dotnet run
```

這個範例會等你在終端機輸入資料，照提示輸入後按 Enter。

## English

In this lesson the program "understands the user" for the first time: it reads input, does a calculation, and answers back.

### Lesson goals

- Read user input with `Console.ReadLine()`
- Turn text into numbers with `int.Parse` and `double.Parse`
- Say what `/` and `%` give for integers, and avoid the integer-division trap
- Use string features such as `Length`, `ToUpper`, `Contains` and `Replace`

### Key ideas

**Analogy:** the program is a front-desk clerk. `Console.Write` is asking a question, `Console.ReadLine` is listening to the answer. What the customer says is always "a piece of text"; even if they say "25", it has to go through `int.Parse` before it becomes a number you can add to.

**What is `?? ""`?** In special cases `ReadLine()` may get nothing at all (null). `?? ""` means "if it's empty, use an empty string instead". At this stage students can treat it as a fixed pattern; Lesson 12 comes back to it.

**Integer division:** dividing two integers keeps only the whole part; the fraction is simply dropped (not rounded). To get decimals, one side must be a decimal. `%` gives the remainder, often used to test divisibility or convert time units.

### Demo code

```csharp
Console.Write("請輸入你的名字：");
string name = Console.ReadLine() ?? "";

Console.Write("請輸入你的年齡：");
int age = int.Parse(Console.ReadLine() ?? "0");

Console.WriteLine($"{name}，十年後你 {age + 10} 歲。");

// 整數除法的陷阱
Console.WriteLine(7 / 2);     // 3
Console.WriteLine(7 / 2.0);   // 3.5
Console.WriteLine(7 % 2);     // 1（餘數）

// 字串常用功能
string s = "Hello C#";
Console.WriteLine(s.Length);            // 8
Console.WriteLine(s.ToUpper());         // HELLO C#
Console.WriteLine(s.Contains("C#"));    // True
Console.WriteLine(s.Replace("Hello", "Hi")); // Hi C#
```

When demonstrating, let students guess the result of `7 / 2` first. Most will guess 3.5, which leads straight into integer division.

### Common mistakes and teaching tips

- **Typing something that is not a number**: typing "二十" (twenty, in words) for the age makes the program throw a `FormatException` and stop. Tell students first that "this is normal; Lesson 12 shows how to catch it".
- **Adding text directly**: `"3" + "4"` gives `"34"`, not 7. A great guessing question.
- **Mixing up `Write` and `WriteLine`**: `Write` does not start a new line, which suits prompts because the cursor stays right after the question.
- `%` is unfamiliar to beginners, so use everyday examples: 23 eggs packed 6 to a box fill 3 boxes with 5 left over; `23 / 6` is 3 and `23 % 6` is 5.

### Run this lesson's sample

This folder is a runnable console project; the demo code is in [`Program.cs`](Program.cs).

```
cd lessons/03-input-output
dotnet run
```

This sample waits for input in the terminal; type what the prompt asks for and press Enter.

Comments, prompts and output in the sample code are in Traditional Chinese.

---

[← 第 2 課 / Lesson 2](../02-variables-and-types/README.md) ｜ [課程目錄 / Contents](../../README.md) ｜ [第 4 課 / Lesson 4 →](../04-conditionals/README.md)
