# 第 4 課：條件判斷

**Lesson 4: Conditions**

[繁體中文](#繁體中文) ｜ [English](#english)

## 繁體中文

程式從這堂課開始會「做選擇」：依照條件走不同的路。

### 本課目標

- 寫出 `if`、`else if`、`else` 的判斷
- 使用比較運算子 `==`、`!=`、`>`、`>=`、`<`、`<=`
- 用 `&&`（而且）、`||`（或者）、`!`（不是）組合條件
- 用 `switch` 運算式處理多個選項

### 講解重點

**比喻：** `if` 像捷運閘門。卡片有錢就開門讓你進（執行大括號裡的程式），沒錢就走另一條路（`else`）。`else if` 是一連串的閘門，從上往下檢查，**第一個通過就停**，後面的不再看。

- `=` 是放值，`==` 才是比較「是否相等」。
- `&&` 兩邊都要成立；`||` 只要一邊成立。
- 條件多又都在比同一個值時，`switch` 運算式比一長串 `else if` 好讀。

### 示範程式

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

示範時故意把 `>= 60` 和 `>= 90` 的順序對調，讓學生看到 95 分變成「及格」，理解「由上往下、先中先停」。

### 常見錯誤與教學提醒

- **`if (score = 90)`**：少一個等號。C# 會直接編譯失敗，這是好事，帶學生看錯誤訊息。
- **`if` 後面多了分號**：`if (x > 0);` 會讓判斷變成空的，下面的大括號無論如何都會執行。
- **條件順序錯**：範圍判斷要從嚴到寬（先 90 再 80）。

### 執行本課範例

本資料夾就是一個可執行的主控台專案，示範程式放在 [`Program.cs`](Program.cs)。

```
cd lessons/04-conditionals
dotnet run
```

這個範例會等你在終端機輸入資料，照提示輸入後按 Enter。

## English

From this lesson on, the program "makes choices": it takes different paths depending on conditions.

### Lesson goals

- Write `if`, `else if` and `else`
- Use the comparison operators `==`, `!=`, `>`, `>=`, `<`, `<=`
- Combine conditions with `&&` (and), `||` (or) and `!` (not)
- Handle many options with a `switch` expression

### Key ideas

**Analogy:** `if` is an MRT fare gate. If the card has money, the gate opens and you go in (the code in the braces runs); if not, you take another path (`else`). `else if` is a row of gates checked from top to bottom, and **the first one that passes wins**; the rest are not checked.

- `=` stores a value; `==` compares whether two things are equal.
- `&&` needs both sides to be true; `||` needs only one.
- When there are many conditions all comparing the same value, a `switch` expression reads better than a long chain of `else if`.

### Demo code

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

While demonstrating, swap the order of `>= 60` and `>= 90` on purpose so students see 95 become "及格" (pass), and understand "top to bottom, first match wins".

### Common mistakes and teaching tips

- **`if (score = 90)`**: one equals sign is missing. C# refuses to compile, which is a good thing; read the error message with the students.
- **A semicolon after `if`**: `if (x > 0);` makes the condition empty, and the block below runs no matter what.
- **Conditions in the wrong order**: range checks go from strictest to loosest (90 before 80).

### Run this lesson's sample

This folder is a runnable console project; the demo code is in [`Program.cs`](Program.cs).

```
cd lessons/04-conditionals
dotnet run
```

This sample waits for input in the terminal; type what the prompt asks for and press Enter.

Comments, prompts and output in the sample code are in Traditional Chinese.

---

[← 第 3 課 / Lesson 3](../03-input-output/README.md) ｜ [課程目錄 / Contents](../../README.md) ｜ [第 5 課 / Lesson 5 →](../05-loops/README.md)
