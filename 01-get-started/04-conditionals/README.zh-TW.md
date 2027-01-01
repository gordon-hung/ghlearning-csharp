# 第 4 章：條件判斷

[English](README.md) ｜ 繁體中文

程式從這一章開始會「做選擇」：依照條件走不同的路。

### 重點摘要

- `if`、`else if`、`else` 的判斷
- 比較運算子 `==`、`!=`、`>`、`>=`、`<`、`<=`
- 用 `&&`（而且）、`||`（或者）、`!`（不是）組合條件
- 用 `switch` 運算式處理多個選項
- 模式比對：一次比對多個值、依型別分類、用 `is null` 檢查
- 列舉 `enum`：一組有名字的固定選項

### 觀念講解

**比喻：** `if` 像捷運閘門。卡片有錢就開門讓你進（執行大括號裡的程式），沒錢就走另一條路（`else`）。`else if` 是一連串的閘門，從上往下檢查，**第一個通過就停**，後面的不再看。

- `=` 是放值，`==` 才是比較「是否相等」。
- `&&` 兩邊都要成立；`||` 只要一邊成立。
- 條件多又都在比同一個值時，`switch` 運算式比一長串 `else if` 好讀。

**模式比對：** `switch` 每一行的左邊不只能寫數字範圍，還能寫描述「值長什麼樣子」的模式：

- **一次比對多個值**：把要比的值用括號包成 `(age, hasLicense)`，每個位置各自寫條件，`_` 代表「這一個不管」。
- **依型別分類**：`int points` 的意思是「如果是 `int`，就把值取出來放進 `points`」，後面還能接 `and >= 60` 再加條件。`string note`、`null` 也都是模式。
- **`is`**：只需要判斷一次時，寫 `if (x is null)`、`if (x is int n)`，不必寫整個 `switch`。檢查 null 建議用 `is null`、`is not null`。

**列舉 `enum`：** 一組有名字的固定選項，例如季節、訂單狀態。`Season.Summer` 比用數字 1 代表夏天好讀，名字打錯時編譯器也會抓到。`enum` 背後其實是整數，可能出現沒有名字的值（例如 `(Season)4`），所以 `switch` 列完所有名字之後仍要加 `_`，否則會出現 CS8524 警告。

### 範例程式

```csharp
Console.Write("請輸入分數：");
int score = int.Parse(Console.ReadLine() ?? "0");

if (score >= 90)
{
    Console.WriteLine("A，太棒了！");
}
else if (score >= 60)
{
    Console.WriteLine("及格");
}
else
{
    Console.WriteLine("不及格，再加油");
}

// 用 && （而且）、|| （或者）組合條件
int age = 20;
bool hasLicense = true;
if (age >= 18 && hasLicense)
{
    Console.WriteLine("可以開車");
}

// switch 運算式：很多選項時更清楚
string grade = score switch
{
    >= 90 => "A",
    >= 80 => "B",
    >= 70 => "C",
    >= 60 => "D",
    _ => "F"     // _ 代表「其他全部」
};
Console.WriteLine($"等第：{grade}");

// 模式比對：一次比對兩個值，_ 代表「這一個不管」
string driving = (age, hasLicense) switch
{
    (< 18, _) => "未滿 18 歲，還不能開車",
    (_, false) => "先去考駕照",
    _ => "可以上路"
};
Console.WriteLine(driving);

// 模式比對：依照型別和值分類，順便取出值
object?[] records = [score, "缺考", null];
foreach (object? record in records)
{
    string text = record switch
    {
        int points and >= 60 => $"{points} 分，及格",
        int points => $"{points} 分，不及格",
        string note => $"備註：{note}",
        null => "沒有資料",
        _ => "看不懂的資料"
    };
    Console.WriteLine(text);
}

string? nickname = null;
if (nickname is null)                  // 檢查 null 用 is null
{
    Console.WriteLine("還沒有暱稱");
}

// 列舉 enum：一組有名字的固定選項
Season season = Season.Summer;
string clothes = season switch
{
    Season.Spring or Season.Autumn => "薄外套",
    Season.Summer => "短袖",
    Season.Winter => "大衣",
    _ => "看天氣"                       // enum 也可能是沒有名字的數字，所以仍要有 _
};
Console.WriteLine($"{season}：穿{clothes}");

enum Season { Spring, Summer, Autumn, Winter }
```

可以試著把 `>= 60` 和 `>= 90` 的順序對調，會看到 95 分變成「及格」，這就是「由上往下、先中先停」。

輸入 95 時，後半段依序印出「可以上路」「95 分，及格」「備註：缺考」「沒有資料」「還沒有暱稱」「Summer：穿短袖」。

### C# 版本小知識

這一章的判斷寫法是一路累積出來的：

| 寫法 | 加入版本 |
| --- | --- |
| `if`／`else`、`switch` 陳述式、列舉 `enum` | C# 1.0 |
| 型別模式 `value is int number`、常數模式 `is null` | C# 7.0 |
| `switch` 運算式、`_` 代表其他全部、屬性模式 `{ City: "台北" }`、元組模式 `(age, hasLicense) switch` | C# 8 |
| 關聯模式 `>= 90`、邏輯模式 `and`／`or`／`not`、`is not null` | C# 9 |
| 擴充屬性模式 `{ Address.City: "台中" }` | C# 10 |
| 清單模式 `[1, ..]` | C# 11 |

範例程式裡的 `>= 90 => "A"` 用到的是 C# 9 的關聯模式。範圍判斷也可以用 `and` 寫成一行：

```csharp
string Temperature(int degrees) => degrees switch
{
    < 15 => "冷",
    >= 15 and < 26 => "舒適",
    _ => "熱"
};
```

所有模式的組合與完整性檢查見[第 12 章](../../02-fundamentals/12-pattern-matching/README.zh-TW.md)；更多例子見 [第 22 章](../../03-whats-new/22-csharp-versions-7-to-10/README.zh-TW.md)，清單模式見 [第 23 章](../../03-whats-new/23-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **`if (score = 90)`**：少一個等號。C# 會直接編譯失敗，這是好事，讀錯誤訊息就能找到問題。
- **`if` 後面多了分號**：`if (x > 0);` 會讓判斷變成空的，下面的大括號無論如何都會執行。
- **條件順序錯**：範圍判斷要從嚴到寬（先 90 再 80）。
- **列舉的 `switch` 少了 `_`**：就算每個名字都列了，編譯器仍會警告 CS8524，因為 enum 可能是沒有名字的數字。
- **模式的順序放錯**：`int points` 寫在 `int points and >= 60` 前面，後面那行永遠輪不到，編譯器會報錯（CS8510）。範圍窄的模式要放在前面。

### 資料來源與延伸閱讀

- [Microsoft Learn：if 與 switch 陳述式](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/statements/selection-statements)
- [Microsoft Learn：比較運算子](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/comparison-operators)
- [Microsoft Learn：布林邏輯運算子](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/boolean-logical-operators)
- [Microsoft Learn：switch 運算式](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/switch-expression)
- [Microsoft Learn：模式比對概觀](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/patterns/pattern-matching)
- [Microsoft Learn：模式（is 與 switch 運算式）](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/patterns)
- [Microsoft Learn：捨棄與捨棄模式](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/patterns/discards)
- [Microsoft Learn：C# 列舉](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/types/enums)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 01-get-started/04-conditionals
dotnet run
```

這個範例會等你在終端機輸入資料，照提示輸入後按 Enter。

---

[← 上一章](../03-input-output/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../05-loops/README.zh-TW.md)
