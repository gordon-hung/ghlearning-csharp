# 第 12 課：例外處理

**Lesson 12: Exception Handling**

[繁體中文](#繁體中文) ｜ [English](#english)

## 繁體中文

例外是程式執行到一半遇到的意外。學會接住它，程式就不會在使用者面前當掉。

### 本課目標

- 用 `try`、`catch`、`finally` 接住例外
- 認得 `FormatException`、`DivideByZeroException` 等常見例外
- 用 `int.TryParse` 事先檢查輸入，減少例外發生
- 用 `throw` 在自己的方法裡回報錯誤

### 講解重點

**比喻：** 走鋼索的表演者下面有安全網。`try` 是走鋼索，`catch` 是安全網，摔下來時接住你，不至於整場表演結束。`finally` 是表演結束後一定要做的收拾，不論有沒有摔。

- 第 3 課學生看過的「輸入文字就當掉」，就是沒被接住的 `FormatException`。這堂課回來收尾。
- `catch` 可以寫好幾個，依例外的種類分別處理。
- **能事先檢查就不要等它出錯**：`int.TryParse` 成功回傳 `true` 並把結果放進 `out` 變數，失敗回傳 `false`，完全不會丟例外。使用者輸入幾乎都該用它。
- `throw` 是反過來的方向：你的方法發現別人給的資料不對，就丟出例外通知呼叫的人。

### 示範程式

```csharp
// 1. try / catch：把可能出錯的程式包起來
Console.Write("請輸入一個數字：");
try
{
    int n = int.Parse(Console.ReadLine() ?? "");
    Console.WriteLine($"100 除以 {n} = {100 / n}");
}
catch (FormatException)
{
    Console.WriteLine("輸入的不是數字");
}
catch (DivideByZeroException)
{
    Console.WriteLine("不能除以 0");
}
finally
{
    Console.WriteLine("（不論成功或失敗，finally 都會執行）");
}

// 2. 更好的做法：能事先檢查的，就別等它出錯
Console.Write("請再輸入一個數字：");
if (int.TryParse(Console.ReadLine(), out int value))
    Console.WriteLine($"你輸入了 {value}");
else
    Console.WriteLine("格式不對，但程式沒有當掉");

// 3. 自己丟出例外：告訴呼叫的人「你給的東西不對」
try
{
    SetAge(-5);
}
catch (ArgumentException ex)
{
    Console.WriteLine($"錯誤：{ex.Message}");
}

void SetAge(int age)
{
    if (age < 0)
        throw new ArgumentException("年齡不能是負數");
    Console.WriteLine($"年齡設定為 {age}");
}
```

示範時讓學生輪流輸入三種值：`abc`、`0`、`4`，看三條路線各自走到哪裡。這三種輸入剛好對應「格式錯誤、除以零、正常」三個測試案例。

### 常見錯誤與教學提醒

- **用一個空的 `catch` 吞掉所有錯誤**：`catch { }` 讓程式不當掉，但問題也被藏起來了，之後很難找。至少要印出訊息。
- **把 `try` 包得太大**：整個程式包在一個 `try` 裡，出錯時不知道是哪一行。只包可能出錯的那幾行。
- **用例外控制一般流程**：使用者打錯字是「預期中的狀況」，用 `TryParse` 判斷就好；例外留給真正的意外。
- 第 9 課用「印訊息後 return」處理錯誤，這課改成「丟例外」。可以讓學生討論兩者差別：丟例外讓呼叫的人決定怎麼處理，類別本身不用負責印東西。

### 執行本課範例

本資料夾就是一個可執行的主控台專案，示範程式放在 [`Program.cs`](Program.cs)。

```
cd lessons/12-exception-handling
dotnet run
```

這個範例會等你在終端機輸入資料，照提示輸入後按 Enter。

## English

An exception is something unexpected that happens while the program runs. Learn to catch it and the program won't crash in front of the user.

### Lesson goals

- Catch exceptions with `try`, `catch` and `finally`
- Recognize common exceptions such as `FormatException` and `DivideByZeroException`
- Check input ahead of time with `int.TryParse` to avoid exceptions
- Report errors from your own methods with `throw`

### Key ideas

**Analogy:** a tightrope walker has a safety net underneath. `try` is walking the rope; `catch` is the net that catches you when you fall, so the whole show doesn't end. `finally` is the cleanup that always happens after the show, fall or no fall.

- The "type text and it crashes" that students saw in Lesson 3 is an uncaught `FormatException`. This lesson closes that loop.
- You can write several `catch` blocks and handle each kind of exception separately.
- **If you can check in advance, don't wait for it to fail**: `int.TryParse` returns `true` and puts the result in the `out` variable on success, or returns `false` on failure, without ever throwing. User input should almost always use it.
- `throw` goes the other direction: when your method finds that the data it was given is wrong, it throws an exception to notify the caller.

### Demo code

```csharp
// 1. try / catch：把可能出錯的程式包起來
Console.Write("請輸入一個數字：");
try
{
    int n = int.Parse(Console.ReadLine() ?? "");
    Console.WriteLine($"100 除以 {n} = {100 / n}");
}
catch (FormatException)
{
    Console.WriteLine("輸入的不是數字");
}
catch (DivideByZeroException)
{
    Console.WriteLine("不能除以 0");
}
finally
{
    Console.WriteLine("（不論成功或失敗，finally 都會執行）");
}

// 2. 更好的做法：能事先檢查的，就別等它出錯
Console.Write("請再輸入一個數字：");
if (int.TryParse(Console.ReadLine(), out int value))
    Console.WriteLine($"你輸入了 {value}");
else
    Console.WriteLine("格式不對，但程式沒有當掉");

// 3. 自己丟出例外：告訴呼叫的人「你給的東西不對」
try
{
    SetAge(-5);
}
catch (ArgumentException ex)
{
    Console.WriteLine($"錯誤：{ex.Message}");
}

void SetAge(int age)
{
    if (age < 0)
        throw new ArgumentException("年齡不能是負數");
    Console.WriteLine($"年齡設定為 {age}");
}
```

While demonstrating, have students take turns typing three values: `abc`, `0` and `4`, and watch where each of the three paths goes. These three inputs correspond exactly to three test cases: "bad format, divide by zero, normal".

### Common mistakes and teaching tips

- **Swallowing every error with an empty `catch`**: `catch { }` keeps the program from crashing, but it also hides the problem, which is then hard to find. At least print a message.
- **Wrapping too much in `try`**: wrap the whole program in one `try` and you can't tell which line failed. Wrap only the few lines that might fail.
- **Using exceptions for normal flow**: a user typo is an "expected situation"; check it with `TryParse`. Keep exceptions for real surprises.
- Lesson 9 handled errors by "print a message, then return"; this lesson "throws an exception" instead. Let students discuss the difference: throwing lets the caller decide how to handle it, so the class itself doesn't have to print anything.

### Run this lesson's sample

This folder is a runnable console project; the demo code is in [`Program.cs`](Program.cs).

```
cd lessons/12-exception-handling
dotnet run
```

This sample waits for input in the terminal; type what the prompt asks for and press Enter.

Comments, prompts and output in the sample code are in Traditional Chinese.

---

[← 第 11 課 / Lesson 11](../11-dictionary-and-linq/README.md) ｜ [課程目錄 / Contents](../../README.md) ｜ [第 13 課 / Lesson 13 →](../13-async-await/README.md)
