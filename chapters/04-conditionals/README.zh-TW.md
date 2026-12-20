# 第 4 章：條件判斷

[English](README.md) ｜ 繁體中文

程式從這一章開始會「做選擇」：依照條件走不同的路。

### 重點摘要

- `if`、`else if`、`else` 的判斷
- 比較運算子 `==`、`!=`、`>`、`>=`、`<`、`<=`
- 用 `&&`（而且）、`||`（或者）、`!`（不是）組合條件
- 用 `switch` 運算式處理多個選項

### 觀念講解

**比喻：** `if` 像捷運閘門。卡片有錢就開門讓你進（執行大括號裡的程式），沒錢就走另一條路（`else`）。`else if` 是一連串的閘門，從上往下檢查，**第一個通過就停**，後面的不再看。

- `=` 是放值，`==` 才是比較「是否相等」。
- `&&` 兩邊都要成立；`||` 只要一邊成立。
- 條件多又都在比同一個值時，`switch` 運算式比一長串 `else if` 好讀。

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
```

可以試著把 `>= 60` 和 `>= 90` 的順序對調，會看到 95 分變成「及格」，這就是「由上往下、先中先停」。

### C# 版本小知識

這一章的判斷寫法是一路累積出來的：

| 寫法 | 加入版本 |
| --- | --- |
| `if`／`else`、`switch` 陳述式 | C# 1.0 |
| 型別模式 `value is int number` | C# 7.0 |
| `switch` 運算式、`_` 代表其他全部、屬性模式 `{ City: "台北" }` | C# 8 |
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

更多模式比對的例子見 [第 16 章](../16-csharp-versions-7-to-10/README.zh-TW.md)，清單模式見 [第 17 章](../17-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **`if (score = 90)`**：少一個等號。C# 會直接編譯失敗，這是好事，讀錯誤訊息就能找到問題。
- **`if` 後面多了分號**：`if (x > 0);` 會讓判斷變成空的，下面的大括號無論如何都會執行。
- **條件順序錯**：範圍判斷要從嚴到寬（先 90 再 80）。

### 資料來源與延伸閱讀

- [Microsoft Learn：if 與 switch 陳述式](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/statements/selection-statements)
- [Microsoft Learn：比較運算子](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/comparison-operators)
- [Microsoft Learn：布林邏輯運算子](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/boolean-logical-operators)
- [Microsoft Learn：switch 運算式](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/switch-expression)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd chapters/04-conditionals
dotnet run
```

這個範例會等你在終端機輸入資料，照提示輸入後按 Enter。

---

[← 上一章](../03-input-output/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../05-loops/README.zh-TW.md)
