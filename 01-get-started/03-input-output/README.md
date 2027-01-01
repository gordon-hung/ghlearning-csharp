# Chapter 3: Input, Output, Arithmetic and Strings

English ｜ [繁體中文](README.zh-TW.md)

This chapter is where the program first "understands the user": it reads input, does a calculation, and answers back.

### At a glance

- Reading user input with `Console.ReadLine()`
- Turning text into numbers with `int.Parse` and `double.Parse`
- What `/` and `%` give for integers, and the integer-division trap
- String features: `Length`, `ToUpper`, `Contains` and `Replace`
- Type conversions: automatic implicit conversions, and explicit casts such as `(int)`

### Concepts

**Analogy:** the program is a front-desk clerk. `Console.Write` is asking a question, `Console.ReadLine` is listening to the answer. What the customer says is always "a piece of text"; even if they say "25", it has to go through `int.Parse` before it becomes a number you can add to.

**What is `?? ""`?** In special cases `ReadLine()` may get nothing at all (null). `?? ""` means "if it's empty, use an empty string instead". For now, treat it as a fixed pattern; Chapter 20 comes back to it.

**Integer division:** dividing two integers keeps only the whole part; the fraction is simply dropped (not rounded). To get decimals, one side must be a decimal. `%` gives the remainder, often used to test divisibility or convert time units.

**Type conversions:** C# is strongly typed: every variable has a fixed type, so you can't, for example, add a `bool` to an `int`. Conversions that can't lose data, such as putting an `int` into a `double`, happen automatically; these are implicit conversions. Conversions that might lose data, such as `double` to `int`, need an explicit `(int)`; this is an explicit conversion (a cast), and the fractional part is simply dropped. Converting between text and numbers is not a cast: use `int.Parse`.

### Example code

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

Before running it, guess the result of `7 / 2`. Most people guess 3.5, but it's 3: that's integer division. The type conversion part prints `7 3`: `(int)3.99` is 3, not 4.

### C# version notes

- **`??` and `int?` (C# 2.0)**: `int?` is "an integer that may be null"; `??` uses the right side when the left side is null.
- **`?.` (C# 6.0)**: `text?.Length` gives null when `text` is null instead of crashing.
- **`string?` nullable reference types (C# 8)**: the project enables `Nullable`, so the compiler tracks "could this variable be null?". `Console.ReadLine()` returns `string?`, so writing `string name = Console.ReadLine();` produces warning CS8600 (converting null literal or possible null value to non-nullable type). The `?? ""` in the example code handles exactly that. [Chapter 11](../../02-fundamentals/11-nullable-reference-types/README.md) covers this in full.
- **`??=` (C# 8)**: `nickname ??= "無名氏";` assigns only when `nickname` is null.

Examples of these operators are in [Chapter 21](../../03-whats-new/21-csharp-versions-1-to-6/README.md) and [Chapter 22](../../03-whats-new/22-csharp-versions-7-to-10/README.md).

### Common mistakes

- **Typing something that is not a number**: typing "二十" (twenty, in words) for the age makes the program throw a `FormatException` and stop. This is expected; Chapter 20 shows how to catch it.
- **Adding text directly**: `"3" + "4"` gives `"34"`, not 7.
- **Mixing up `Write` and `WriteLine`**: `Write` does not start a new line, which suits prompts because the cursor stays right after the question.
- **`%` feels unfamiliar**: think of an everyday example: 23 eggs packed 6 to a box fill 3 boxes with 5 left over; `23 / 6` is 3 and `23 % 6` is 5.
- **Casting text with `(int)`**: `(int)"25"` doesn't compile (CS0030); use `int.Parse` for text.
- **Expecting `(int)` to round**: `(int)3.99` is 3. To round, use `Math.Round`.

### Sources and further reading

- [Microsoft Learn: Console.ReadLine method](https://learn.microsoft.com/dotnet/api/system.console.readline)
- [Microsoft Learn: How to convert a string to a number](https://learn.microsoft.com/dotnet/csharp/programming-guide/types/how-to-convert-a-string-to-a-number)
- [Microsoft Learn: Arithmetic operators](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/arithmetic-operators)
- [Microsoft Learn: Strings](https://learn.microsoft.com/dotnet/csharp/programming-guide/strings/)
- [Microsoft Learn: String class](https://learn.microsoft.com/dotnet/api/system.string)
- [Microsoft Learn: The C# type system](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/)
- [Microsoft Learn: Casting and type conversions](https://learn.microsoft.com/dotnet/csharp/programming-guide/types/casting-and-type-conversions)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 01-get-started/03-input-output
dotnet run
```

This example waits for input in the terminal; type what the prompt asks for and press Enter.

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../02-variables-and-types/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../04-conditionals/README.md)
