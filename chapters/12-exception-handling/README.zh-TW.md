# 第 12 章：例外處理

[English](README.md) ｜ 繁體中文

例外是程式執行到一半遇到的意外。學會接住它，程式就不會在使用者面前當掉。

### 重點摘要

- 用 `try`、`catch`、`finally` 接住例外
- 常見例外：`FormatException`、`DivideByZeroException`
- 用 `int.TryParse` 事先檢查輸入，減少例外發生
- 用 `throw` 在自己的方法裡回報錯誤

### 觀念講解

**比喻：** 走鋼索的表演者下面有安全網。`try` 是走鋼索，`catch` 是安全網，摔下來時接住你，不至於整場表演結束。`finally` 是表演結束後一定要做的收拾，不論有沒有摔。

- 第 3 章看過的「輸入文字就當掉」，就是沒被接住的 `FormatException`。這一章回來收尾。
- `catch` 可以寫好幾個，依例外的種類分別處理。
- **能事先檢查就不要等它出錯**：`int.TryParse` 成功回傳 `true` 並把結果放進 `out` 變數，失敗回傳 `false`，完全不會丟例外。使用者輸入幾乎都該用它。
- `throw` 是反過來的方向：你的方法發現別人給的資料不對，就丟出例外通知呼叫的人。

### 範例程式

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

執行時試著輸入三種值：`abc`、`0`、`4`，看三條路線各自走到哪裡。這三種輸入剛好對應「格式錯誤、除以零、正常」三個測試案例。

### C# 版本小知識

- **`try`／`catch`／`finally`、`throw`（C# 1.0）**：最早就有。
- **例外篩選 `when`（C# 6.0）**：條件成立才接住，不成立就繼續往外丟：

  ```csharp
  catch (ArgumentException ex) when (ex.ParamName == "age")
  ```

- **`nameof`（C# 6.0）**：`nameof(age)` 得到字串 `"age"`，改名時不會漏改。
- **`catch`／`finally` 裡可以 `await`（C# 6.0）**。
- **throw 運算式（C# 7.0）**：`string name = input ?? throw new ArgumentNullException(nameof(input));`，一行完成檢查。
- **`using` 宣告（C# 8）**：`using var writer = new StringWriter();` 離開範圍時自動釋放資源，常常可以取代「在 `finally` 裡收拾」。

例外篩選與 `nameof` 見 [第 15 章](../15-csharp-versions-1-to-6/README.zh-TW.md)，throw 運算式與 `using` 宣告見 [第 16 章](../16-csharp-versions-7-to-10/README.zh-TW.md)。

### 常見錯誤

- **用一個空的 `catch` 吞掉所有錯誤**：`catch { }` 讓程式不當掉，但問題也被藏起來了，之後很難找。至少要印出訊息。
- **把 `try` 包得太大**：整個程式包在一個 `try` 裡，出錯時不知道是哪一行。只包可能出錯的那幾行。
- **用例外控制一般流程**：使用者打錯字是「預期中的狀況」，用 `TryParse` 判斷就好；例外留給真正的意外。
- **補充：** 第 9 章用「印訊息後 return」處理錯誤，這一章改成「丟例外」。差別在於：丟例外讓呼叫的人決定怎麼處理，類別本身不用負責印東西。

### 資料來源與延伸閱讀

- [Microsoft Learn：例外狀況與例外狀況處理](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/exceptions/)
- [Microsoft Learn：例外狀況處理陳述式：throw 與 try、catch、finally](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/statements/exception-handling-statements)
- [Microsoft Learn：例外狀況的最佳做法](https://learn.microsoft.com/zh-tw/dotnet/standard/exceptions/best-practices-for-exceptions)
- [Microsoft Learn：Int32.TryParse 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.int32.tryparse)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd chapters/12-exception-handling
dotnet run
```

這個範例會等你在終端機輸入資料，照提示輸入後按 Enter。

---

[← 上一章](../11-dictionary-and-linq/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../13-async-await/README.zh-TW.md)
