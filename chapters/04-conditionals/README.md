# Chapter 4: Conditions

English ｜ [繁體中文](README.zh-TW.md)

From this chapter on, the program "makes choices": it takes different paths depending on conditions.

### At a glance

- `if`, `else if` and `else`
- The comparison operators `==`, `!=`, `>`, `>=`, `<`, `<=`
- Combining conditions with `&&` (and), `||` (or) and `!` (not)
- Handling many options with a `switch` expression

### Concepts

**Analogy:** `if` is an MRT fare gate. If the card has money, the gate opens and you go in (the code in the braces runs); if not, you take another path (`else`). `else if` is a row of gates checked from top to bottom, and **the first one that passes wins**; the rest are not checked.

- `=` stores a value; `==` compares whether two things are equal.
- `&&` needs both sides to be true; `||` needs only one.
- When there are many conditions all comparing the same value, a `switch` expression reads better than a long chain of `else if`.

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
```

Try swapping the order of `>= 60` and `>= 90`: 95 becomes "及格" (pass). That is "top to bottom, first match wins".

### C# version notes

The ways of writing conditions in this chapter built up over many versions:

| Syntax | Added in |
| --- | --- |
| `if`/`else`, the `switch` statement | C# 1.0 |
| Type pattern `value is int number` | C# 7.0 |
| `switch` expression, `_` for "everything else", property pattern `{ City: "台北" }` | C# 8 |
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

More pattern-matching examples are in [Chapter 16](../16-csharp-versions-7-to-10/README.md); list patterns are in [Chapter 17](../17-csharp-versions-11-to-15/README.md).

### Common mistakes

- **`if (score = 90)`**: one equals sign is missing. C# refuses to compile, which is a good thing; the error message points at the problem.
- **A semicolon after `if`**: `if (x > 0);` makes the condition empty, and the block below runs no matter what.
- **Conditions in the wrong order**: range checks go from strictest to loosest (90 before 80).

### Sources and further reading

- [Microsoft Learn: if and switch statements](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/selection-statements)
- [Microsoft Learn: Comparison operators](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/comparison-operators)
- [Microsoft Learn: Boolean logical operators](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/boolean-logical-operators)
- [Microsoft Learn: switch expression](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/switch-expression)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd chapters/04-conditionals
dotnet run
```

This example waits for input in the terminal; type what the prompt asks for and press Enter.

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../03-input-output/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../05-loops/README.md)
