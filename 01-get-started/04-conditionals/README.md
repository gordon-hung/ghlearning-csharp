# Chapter 4: Conditions

English ｜ [繁體中文](README.zh-TW.md)

From this chapter on, the program "makes choices": it takes different paths depending on conditions.

### At a glance

- `if`, `else if` and `else`
- The comparison operators `==`, `!=`, `>`, `>=`, `<`, `<=`
- Combining conditions with `&&` (and), `||` (or) and `!` (not)
- Handling many options with a `switch` expression
- Pattern matching: matching several values at once, sorting by type, checking `is null`
- Enums: a fixed set of named options

### Concepts

**Analogy:** `if` is an MRT fare gate. If the card has money, the gate opens and you go in (the code in the braces runs); if not, you take another path (`else`). `else if` is a row of gates checked from top to bottom, and **the first one that passes wins**; the rest are not checked.

- `=` stores a value; `==` compares whether two things are equal.
- `&&` needs both sides to be true; `||` needs only one.
- When there are many conditions all comparing the same value, a `switch` expression reads better than a long chain of `else if`.

**Pattern matching:** the left side of each `switch` arm can be more than a number range; it can be a pattern that describes what the value looks like:

- **Several values at once**: wrap the values in parentheses, `(age, hasLicense)`, and write a condition for each position; `_` means "don't care about this one".
- **Sorting by type**: `int points` means "if it's an `int`, take the value and put it in `points`", and `and >= 60` can add another condition. `string note` and `null` are patterns too.
- **`is`**: when you only need one check, write `if (x is null)` or `if (x is int n)` instead of a whole `switch`. To check for null, prefer `is null` and `is not null`.

**Enums:** a fixed set of named options, such as seasons or order states. `Season.Summer` reads better than using 1 for summer, and the compiler catches misspelled names. Underneath, an `enum` is an integer and can hold values without a name (such as `(Season)4`), so a `switch` still needs `_` after listing every name; otherwise you get warning CS8524.

### Example code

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

Try swapping the order of `>= 60` and `>= 90`: 95 becomes "及格" (pass). That is "top to bottom, first match wins".

With 95 as input, the second half prints "可以上路" (good to drive), "95 分，及格" (95, pass), "備註：缺考" (note: absent), "沒有資料" (no data), "還沒有暱稱" (no nickname yet) and "Summer：穿短袖" (Summer: short sleeves).

### C# version notes

The ways of writing conditions in this chapter built up over many versions:

| Syntax | Added in |
| --- | --- |
| `if`/`else`, the `switch` statement, enums | C# 1.0 |
| Type pattern `value is int number`, constant pattern `is null` | C# 7.0 |
| `switch` expression, `_` for "everything else", property pattern `{ City: "台北" }`, tuple pattern `(age, hasLicense) switch` | C# 8 |
| Relational patterns `>= 90`, logical patterns `and`/`or`/`not`, `is not null` | C# 9 |
| Extended property pattern `{ Address.City: "台中" }` | C# 10 |
| List pattern `[1, ..]` | C# 11 |

The `>= 90 => "A"` in the example code is a C# 9 relational pattern. A range check can also be written on one line with `and`:

```csharp
string Temperature(int degrees) => degrees switch
{
    < 15 => "冷",
    >= 15 and < 26 => "舒適",
    _ => "熱"
};
```

[Chapter 12](../../02-fundamentals/12-pattern-matching/README.md) covers combining all the patterns and checking for missing cases. More examples are in [Chapter 22](../../03-whats-new/22-csharp-versions-7-to-10/README.md); list patterns are in [Chapter 23](../../03-whats-new/23-csharp-versions-11-to-15/README.md).

### Common mistakes

- **`if (score = 90)`**: one equals sign is missing. C# refuses to compile, which is a good thing; the error message points at the problem.
- **A semicolon after `if`**: `if (x > 0);` makes the condition empty, and the block below runs no matter what.
- **Conditions in the wrong order**: range checks go from strictest to loosest (90 before 80).
- **A `switch` on an enum without `_`**: even with every name listed, the compiler warns CS8524, because an enum can hold numbers that have no name.
- **Patterns in the wrong order**: with `int points` above `int points and >= 60`, the second arm can never be reached and the compiler reports an error (CS8510). Put the narrower pattern first.

### Sources and further reading

- [Microsoft Learn: if and switch statements](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/selection-statements)
- [Microsoft Learn: Comparison operators](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/comparison-operators)
- [Microsoft Learn: Boolean logical operators](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/boolean-logical-operators)
- [Microsoft Learn: switch expression](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/switch-expression)
- [Microsoft Learn: Pattern matching overview](https://learn.microsoft.com/dotnet/csharp/fundamentals/patterns/pattern-matching)
- [Microsoft Learn: Patterns (is and switch expressions)](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/patterns)
- [Microsoft Learn: Discards and the discard pattern](https://learn.microsoft.com/dotnet/csharp/fundamentals/patterns/discards)
- [Microsoft Learn: C# enumerations](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/enums)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 01-get-started/04-conditionals
dotnet run
```

This example waits for input in the terminal; type what the prompt asks for and press Enter.

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../03-input-output/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../05-loops/README.md)
