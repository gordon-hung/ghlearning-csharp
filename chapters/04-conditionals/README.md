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

### Common mistakes

- **`if (score = 90)`**: one equals sign is missing. C# refuses to compile, which is a good thing; the error message points at the problem.
- **A semicolon after `if`**: `if (x > 0);` makes the condition empty, and the block below runs no matter what.
- **Conditions in the wrong order**: range checks go from strictest to loosest (90 before 80).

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
