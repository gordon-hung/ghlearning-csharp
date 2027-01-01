# 第 20 章：例外處理

[English](README.md) ｜ 繁體中文

例外是程式執行到一半遇到的意外。學會接住它，程式就不會在使用者面前當掉。

### 重點摘要

- 用 `try`、`catch`、`finally` 接住例外
- 常見例外：`FormatException`、`DivideByZeroException`
- 用 `int.TryParse` 事先檢查輸入，減少例外發生
- 用 `throw` 在自己的方法裡回報錯誤
- 自訂例外類別，以及用 `throw;` 把同一個例外原封不動往外丟
- `using` 與 `IDisposable`：離開範圍時一定會釋放資源
- 執行階段自動丟出的常見例外

### 觀念講解

**比喻：** 走鋼索的表演者下面有安全網。`try` 是走鋼索，`catch` 是安全網，摔下來時接住你，不至於整場表演結束。`finally` 是表演結束後一定要做的收拾，不論有沒有摔。

- 第 3 章看過的「輸入文字就當掉」，就是沒被接住的 `FormatException`。這一章回來收尾。
- `catch` 可以寫好幾個，依例外的種類分別處理。
- **能事先檢查就不要等它出錯**：`int.TryParse` 成功回傳 `true` 並把結果放進 `out` 變數，失敗回傳 `false`，完全不會丟例外。使用者輸入幾乎都該用它。
- `throw` 是反過來的方向：你的方法發現別人給的資料不對，就丟出例外通知呼叫的人。

**自訂例外：** 內建的例外（`ArgumentException`、`InvalidOperationException`……）不夠貼切時，可以繼承 `Exception` 自己定義一種，名字以 `Exception` 結尾，還能帶額外的資料，例如範例裡的 `Shortage`（還差多少錢）。先找找內建的有沒有合適的，真的沒有再自訂。官方建議自訂例外提供三個常見的建構函式（沒有參數、只有訊息、訊息加內部例外），範例為了簡短只寫一個。

**重新丟出 `throw;`：** 有時候 `catch` 只想記錄一下，並不打算處理，就寫 `throw;` 把同一個例外繼續往外丟。例外物件裡有堆疊追蹤（`StackTrace`），記錄它是從哪一行、經過哪些方法丟出來的；`throw;` 會保留這份紀錄。

**`using` 與 `IDisposable`：** 檔案、網路連線這類資源，用完要歸還。類別實作 `IDisposable` 介面，在 `Dispose` 方法裡歸還；`using` 保證離開範圍時一定會呼叫 `Dispose`，就算中途丟出例外也一樣，等於幫你寫好 `try`／`finally`。比喻：借會議室，不論會開得順不順利，離開時都要還鑰匙。

**執行階段自動丟出的例外：** 有些例外不是你寫 `throw` 丟的，而是基本操作失敗時由 .NET 執行階段丟出：

| 例外 | 什麼時候 |
| --- | --- |
| `DivideByZeroException` | 整數除以 0（這一章的範例） |
| `IndexOutOfRangeException` | 陣列索引小於 0 或超出範圍（[第 6 章](../../01-get-started/06-arrays-and-lists/README.zh-TW.md)） |
| `NullReferenceException` | 對 `null` 使用成員，例如 `name.Length` 而 `name` 是 `null`；怎麼預防見[第 11 章](../11-nullable-reference-types/README.zh-TW.md) |
| `InvalidCastException` | 執行時轉型失敗 |
| `OverflowException` | 在 `checked` 裡計算溢位 |
| `StackOverflowException` | 方法無止境地呼叫自己，呼叫堆疊用完；這個例外無法用 `catch` 接住，程式會直接結束 |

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

// 4. 自訂例外與重新丟出：內建的例外不夠貼切時，自己定義一種
Wallet wallet = new Wallet(100);
try
{
    Pay(wallet, 300);
}
catch (InsufficientBalanceException ex)
{
    Console.WriteLine($"付款失敗：{ex.Message}，還差 {ex.Shortage} 元");
}

// 5. using：離開範圍時一定會呼叫 Dispose，就算中途出錯也一樣
try
{
    using MeetingRoom room = new MeetingRoom("A 會議室");
    throw new InvalidOperationException("投影機壞了");
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"會議中斷：{ex.Message}");
}

void SetAge(int age)
{
    if (age < 0)
        throw new ArgumentException("年齡不能是負數");
    Console.WriteLine($"年齡設定為 {age}");
}

void Pay(Wallet w, int amount)
{
    try
    {
        w.Withdraw(amount);
    }
    catch (InsufficientBalanceException)
    {
        Console.WriteLine("（Pay 記下這次失敗，再把同一個例外往外丟）");
        throw;   // 不要寫 throw ex;，會弄丟原本出錯的位置
    }
}

class Wallet
{
    public int Balance { get; private set; }

    public Wallet(int balance)
    {
        Balance = balance;
    }

    public void Withdraw(int amount)
    {
        if (amount > Balance)
            throw new InsufficientBalanceException(amount - Balance);
        Balance -= amount;
    }
}

// 自訂例外：繼承 Exception，名稱以 Exception 結尾
class InsufficientBalanceException : Exception
{
    public int Shortage { get; }

    public InsufficientBalanceException(int shortage)
        : base("餘額不足")
    {
        Shortage = shortage;
    }
}

// 實作 IDisposable 的類別，可以放進 using
class MeetingRoom : IDisposable
{
    private readonly string _name;

    public MeetingRoom(string name)
    {
        _name = name;
        Console.WriteLine($"借用 {_name}");
    }

    public void Dispose()
    {
        Console.WriteLine($"歸還 {_name}");
    }
}
```

執行時試著輸入三種值：`abc`、`0`、`4`，看三條路線各自走到哪裡。這三種輸入剛好對應「格式錯誤、除以零、正常」三個測試案例。

後兩段不需要輸入，每次都印出：「（Pay 記下這次失敗，再把同一個例外往外丟）」「付款失敗：餘額不足，還差 200 元」，接著是「借用 A 會議室」「歸還 A 會議室」「會議中斷：投影機壞了」。「歸還」出現在「會議中斷」之前，表示 `Dispose` 在進入 `catch` 之前就執行了。

### C# 版本小知識

- **`try`／`catch`／`finally`、`throw`、`using` 陳述式（C# 1.0）**：最早就有。
- **例外篩選 `when`（C# 6.0）**：條件成立才接住，不成立就繼續往外丟：

  ```csharp
  catch (ArgumentException ex) when (ex.ParamName == "age")
  ```

- **`nameof`（C# 6.0）**：`nameof(age)` 得到字串 `"age"`，改名時不會漏改。
- **`catch`／`finally` 裡可以 `await`（C# 6.0）**。
- **throw 運算式（C# 7.0）**：`string name = input ?? throw new ArgumentNullException(nameof(input));`，一行完成檢查。
- **`using` 宣告（C# 8）**：`using var writer = new StringWriter();` 離開範圍時自動釋放資源，常常可以取代「在 `finally` 裡收拾」。範例第 5 段的 `using MeetingRoom room = ...` 就是 `using` 宣告。

例外篩選與 `nameof` 見 [第 21 章](../../03-whats-new/21-csharp-versions-1-to-6/README.zh-TW.md)，throw 運算式與 `using` 宣告見 [第 22 章](../../03-whats-new/22-csharp-versions-7-to-10/README.zh-TW.md)。

### 常見錯誤

- **用一個空的 `catch` 吞掉所有錯誤**：`catch { }` 讓程式不當掉，但問題也被藏起來了，之後很難找。至少要印出訊息。
- **把 `try` 包得太大**：整個程式包在一個 `try` 裡，出錯時不知道是哪一行。只包可能出錯的那幾行。
- **用例外控制一般流程**：使用者打錯字是「預期中的狀況」，用 `TryParse` 判斷就好；例外留給真正的意外。
- **補充：** 第 8 章用「印訊息後 return」處理錯誤，這一章改成「丟例外」。差別在於：丟例外讓呼叫的人決定怎麼處理，類別本身不用負責印東西。
- **用 `throw ex;` 重新丟出**：堆疊追蹤會從這一行重新開始，原本出錯的位置就不見了，編譯器會給 CA2200 警告。改用 `throw;`。
- **一律丟 `Exception`**：`throw new Exception("...")` 讓呼叫的人分不出是哪種錯誤。選最貼切的內建例外，或自訂一種。
- **用完資源沒有釋放**：實作 `IDisposable` 的物件（例如寫檔用的 `StreamWriter`）沒有放進 `using`，資料可能還沒寫進檔案，檔案也可能一直被占用。記憶體回收器不會幫你呼叫 `Dispose`；GC 怎麼運作、Dispose 模式與 `SafeHandle` 見[第 34 章](../../07-advanced-topics/34-garbage-collection/README.zh-TW.md)。

### 資料來源與延伸閱讀

- [Microsoft Learn：例外狀況與例外狀況處理](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/exceptions/)
- [Microsoft Learn：例外狀況處理陳述式：throw 與 try、catch、finally](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/statements/exception-handling-statements)
- [Microsoft Learn：例外狀況的最佳做法](https://learn.microsoft.com/zh-tw/dotnet/standard/exceptions/best-practices-for-exceptions)
- [Microsoft Learn：Int32.TryParse 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.int32.tryparse)
- [Microsoft Learn：建立和擲回例外狀況](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/exceptions/creating-and-throwing-exceptions)
- [Microsoft Learn：編譯器產生的例外狀況](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/exceptions/compiler-generated-exceptions)
- [Microsoft Learn：如何建立使用者定義的例外狀況](https://learn.microsoft.com/zh-tw/dotnet/standard/exceptions/how-to-create-user-defined-exceptions)
- [Microsoft Learn：using 陳述式](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/statements/using)
- [Microsoft Learn：使用實作 IDisposable 的物件](https://learn.microsoft.com/zh-tw/dotnet/standard/garbage-collection/using-objects)
- [Microsoft Learn：CA2200：重新擲回以保留堆疊詳細資料](https://learn.microsoft.com/zh-tw/dotnet/fundamentals/code-analysis/quality-rules/ca2200)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 02-fundamentals/20-exception-handling
dotnet run
```

這個範例會等你在終端機輸入資料，照提示輸入後按 Enter。

---

[← 上一章](../19-architecture-comparison/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../../03-whats-new/21-csharp-versions-1-to-6/README.zh-TW.md)
