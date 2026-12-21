# Chapter 2: Variables and Data Types

English ｜ [繁體中文](README.zh-TW.md)

A variable is a "labeled box", and its type decides what the box may hold.

### At a glance

- Five basic types: `string`, `int`, `double`, `bool` and `char`
- Printing variables with string interpolation `$"...{variable}..."`
- What `var` and `const` are for
- Naming rules (checked by the compiler) and conventions (how people usually write names)

### Concepts

**Analogy:** when you move house, every box gets a label (the variable name) and a rule about what kind of things go inside (the type). A box labeled "books" can't take a fridge; an `int` variable can't take text.

| Type | Holds | Example |
| --- | --- | --- |
| `string` | text | `"小明"` |
| `int` | whole numbers | `20` |
| `double` | decimals | `172.5` |
| `bool` | yes or no | `true` / `false` |
| `char` | a single character, in single quotes | `'O'` |

In a program `=` does not mean "equals"; it means "put the value on the right into the box on the left". That is why `age = age + 1` is valid: work out the right side first, then put it back.

**Naming rules and conventions:** the names of variables, methods and classes are called identifiers.

- **Rules** (break them and the code doesn't compile): a name starts with a letter or an underscore `_`, never a digit, and can't be a keyword such as `class` or `int`. If you really need a keyword as a name, prefix it with `@`, as in `@event`.
- **Conventions** (the compiler doesn't care, but everyone follows them): local variables use camelCase, with a lowercase first word and each later word capitalized, such as `bloodType` and `isStudent`; constants use PascalCase, such as `Pi`. Conventions for classes, methods, properties and other names are in [Chapter 8](../../02-fundamentals/08-encapsulation/README.md).
- **The `var` convention**: use `var` only when the type is obvious from the right side, as in `var city = "台北";`; otherwise write the type out.

### Example code

```csharp
string name = "小明";     // 文字
int age = 20;             // 整數
double height = 172.5;    // 小數
bool isStudent = true;    // 是或否
char bloodType = 'O';     // 單一字元

Console.WriteLine($"姓名：{name}");
Console.WriteLine($"年齡：{age}");
Console.WriteLine($"身高：{height} 公分");
Console.WriteLine($"是學生嗎？{isStudent}");
Console.WriteLine($"血型：{bloodType}");

age = age + 1;            // 變數可以改值
Console.WriteLine($"過完生日，{name} {age} 歲了");

var city = "台北";        // var：讓編譯器自己判斷型別
const double Pi = 3.14159; // const：常數，之後不能改
Console.WriteLine($"{city}，圓周率約 {Pi}");
```

The last two lines of output are "過完生日，小明 21 歲了" (after the birthday, 小明 is 21) and "台北，圓周率約 3.14159" (Taipei, pi is about 3.14159).

### C# version notes

| Syntax | Added in | Notes |
| --- | --- | --- |
| `var` | C# 3.0 | the compiler infers the type from the right side |
| String interpolation `$"...{variable}..."` | C# 6.0 | before that: `string.Format("姓名：{0}", name)` |
| Digit separators `1_000_000`, binary `0b1010` | C# 7.0 | long numbers are easier to read |
| Constant interpolated strings `const string Title = $"{App} v1";` | C# 10 | `const` can use interpolation when every part is constant |
| Raw string literals `"""..."""` | C# 11 | multi-line text and text with double quotes need no escaping |

Compare with the style used before string interpolation:

```csharp
Console.WriteLine(string.Format("姓名：{0}，年齡：{1}", name, age));   // before C# 6
Console.WriteLine($"姓名：{name}，年齡：{age}");                        // C# 6 and later
```

Numeric literals are covered in [Chapter 13](../../03-whats-new/13-csharp-versions-7-to-10/README.md), raw string literals in [Chapter 14](../../03-whats-new/14-csharp-versions-11-to-15/README.md).

### Common mistakes

- **Forgetting `$`**: `"姓名：{name}"` prints the braces as-is. The `$` for interpolation goes in front of the quotes.
- **Type mismatch**: `int age = "20";` fails. The error message says "cannot convert string to int"; reading it tells you what went wrong.
- **Double quotes for a `char`**: `'O'` is a character, `"O"` is a string; they are different.
- **Meaningless variable names**: use meaningful English words (`age`, not `a`), starting with a lowercase letter. The earlier this habit forms, the better.
- **Names that start with a digit or clash with a keyword**: `int 2nd = 1;` and `int class = 1;` don't compile (CS1001: identifier expected).

### Sources and further reading

- [Microsoft Learn: The C# type system](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/)
- [Microsoft Learn: Built-in types](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/built-in-types)
- [Microsoft Learn: Declaration statements (local variables, constants and var)](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/declarations)
- [Microsoft Learn: The const keyword](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/const)
- [Microsoft Learn: String interpolation with $](https://learn.microsoft.com/dotnet/csharp/language-reference/tokens/interpolated)
- [Microsoft Learn: Identifier names: rules and conventions](https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/identifier-names)
- [Microsoft Learn: .NET coding conventions](https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/coding-conventions)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 01-get-started/02-variables-and-types
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../01-environment/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../03-input-output/README.md)
