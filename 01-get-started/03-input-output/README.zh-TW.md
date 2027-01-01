# 第 3 章：輸入輸出、運算與字串

[English](README.md) ｜ 繁體中文

這一章讓程式第一次「聽得懂使用者」：讀進輸入、做計算、再把結果說回去。

### 重點摘要

- 用 `Console.ReadLine()` 讀取使用者輸入
- 用 `int.Parse`、`double.Parse` 把文字轉成數字
- `/` 和 `%` 在整數上的結果，以及整數除法陷阱
- 字串功能：`Length`、`ToUpper`、`Contains`、`Replace`
- 型別轉換：自動的隱含轉換，以及要自己寫 `(int)` 的明確轉型

### 觀念講解

**比喻：** 程式像櫃台人員。`Console.Write` 是開口問問題，`Console.ReadLine` 是聽客人回答。客人說的永遠是「一串文字」，就算他說「25」，也要經過 `int.Parse` 才會變成能做加減的數字。

**`?? ""` 是什麼？** `ReadLine()` 在特殊情況下可能拿不到任何東西（null）。`?? ""` 的意思是「如果是空的，就用空字串代替」。現階段可以把它當成固定寫法，第 20 章再細談。

**整數除法：** 兩個整數相除，結果只留整數部分，小數直接丟掉（不是四捨五入）。想要小數，其中一邊要是小數。`%` 取餘數，常用來判斷整除或做時間換算。

**型別轉換：** C# 是強型別語言，每個變數都有固定的型別，例如不能把 `bool` 拿去和 `int` 相加。不會遺失資料的轉換，例如把 `int` 放進 `double`，編譯器會自動做，叫隱含轉換；可能遺失資料的轉換，例如 `double` 變 `int`，要自己寫 `(int)`，叫明確轉換（轉型），小數部分會直接捨去。文字和數字之間不是轉型，要用 `int.Parse`。

### 範例程式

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

// 型別轉換：不會遺失資料的自動轉，可能遺失資料的要明確轉型
int apples = 7;
double average = apples;               // 隱含轉換：int 放進 double 不會遺失資料
int rounded = (int)3.99;               // 明確轉型：小數部分直接捨去，不是四捨五入
Console.WriteLine($"{average} {rounded}");   // 7 3

// 字串常用功能
string s = "Hello C#";
Console.WriteLine(s.Length);            // 8
Console.WriteLine(s.ToUpper());         // HELLO C#
Console.WriteLine(s.Contains("C#"));    // True
Console.WriteLine(s.Replace("Hello", "Hi")); // Hi C#
```

執行前先猜猜 `7 / 2` 的結果。大多數人會猜 3.5，實際是 3，這就是整數除法。型別轉換那一段印出 `7 3`：`(int)3.99` 是 3，不是 4。

### C# 版本小知識

- **`??` 與 `int?`（C# 2.0）**：`int?` 是「可以是 null 的整數」，`??` 在左邊是 null 時改用右邊的值。
- **`?.`（C# 6.0）**：`text?.Length` 在 `text` 是 null 時直接得到 null，不會當掉。
- **`string?` 可為 null 的參考型別（C# 8）**：專案開啟了 `Nullable`，編譯器會追蹤「這個變數可能是 null 嗎？」。`Console.ReadLine()` 的回傳型別是 `string?`，所以直接寫 `string name = Console.ReadLine();` 會出現警告 CS8600（正在將 Null 常值或可能的 Null 值轉換為不可為 Null 的型別）。範例程式裡的 `?? ""` 就是用來處理它。完整的用法見[第 11 章](../../02-fundamentals/11-nullable-reference-types/README.zh-TW.md)。
- **`??=`（C# 8）**：`nickname ??= "無名氏";` 只在 `nickname` 是 null 時才指派。

這幾個運算子的範例見 [第 21 章](../../03-whats-new/21-csharp-versions-1-to-6/README.zh-TW.md) 和 [第 22 章](../../03-whats-new/22-csharp-versions-7-to-10/README.zh-TW.md)。

### 常見錯誤

- **輸入了非數字**：在年齡打「二十」，程式會丟出 `FormatException` 並停止。這是正常的，第 20 章會說明怎麼接住它。
- **直接把文字相加**：`"3" + "4"` 得到 `"34"`，不是 7。
- **`Write` 與 `WriteLine` 搞混**：`Write` 不換行，適合用在提問，讓游標停在問題後面。
- **不熟悉 `%`**：用生活例子想：23 顆蛋每盒裝 6 顆，裝滿 3 盒，剩 5 顆，`23 / 6` 是 3、`23 % 6` 是 5。
- **用 `(int)` 轉換文字**：`(int)"25"` 會編譯失敗（CS0030），文字要用 `int.Parse`。
- **以為 `(int)` 會四捨五入**：`(int)3.99` 是 3。要四捨五入用 `Math.Round`。

### 資料來源與延伸閱讀

- [Microsoft Learn：Console.ReadLine 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.console.readline)
- [Microsoft Learn：如何將字串轉換為數字](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/types/how-to-convert-a-string-to-a-number)
- [Microsoft Learn：算術運算子](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/arithmetic-operators)
- [Microsoft Learn：字串](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/strings/)
- [Microsoft Learn：String 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.string)
- [Microsoft Learn：C# 型別系統](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/types/)
- [Microsoft Learn：型別轉換](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/types/casting-and-type-conversions)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 01-get-started/03-input-output
dotnet run
```

這個範例會等你在終端機輸入資料，照提示輸入後按 Enter。

---

[← 上一章](../02-variables-and-types/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../04-conditionals/README.zh-TW.md)
