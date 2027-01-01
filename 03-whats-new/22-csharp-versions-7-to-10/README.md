# Chapter 22: How C# Evolved (Part 2): C# 7.0–10

English ｜ [繁體中文](README.zh-TW.md)

From C# 7 on there were point releases (7.1, 7.2, 7.3), and from C# 8 on a new version ships with .NET every November. This chapter covers C# 7.0 to C# 10: tuples, pattern matching, nullable reference types, records and top-level statements all arrived in this period.

### At a glance

- C# 7.0–7.3: `out` variables, tuples and deconstruction, type patterns, local functions, discards, numeric literals, throw expressions
- C# 8: `switch` expressions, property and tuple patterns, nullable reference types, indices and ranges, `??=`, `using` declarations, default interface members, async streams
- C# 9: records, `init`, `with`, top-level statements, relational and logical patterns, target-typed `new`
- C# 10: record structs, `global using`, file-scoped namespaces, extended property patterns, lambda improvements

### Concepts

**Analogy:** if the first six versions built the house, these four are the renovation: the structure stays the same, but every corner gets more convenient, and the same idea takes less code to express.

#### C# 7.0 (March 2017, Visual Studio 2017)

| Feature | In one sentence | Related chapters |
| --- | --- | --- |
| `out` variables | `int.TryParse("123", out int parsed)` declares it at the call | [Chapter 24](../../04-linq/24-dictionary-and-linq/README.md), [Chapter 20](../../02-fundamentals/20-exception-handling/README.md) |
| Tuples and deconstruction | `(int min, int max) = MinMax(data);` gets two values back at once | [Chapter 28](../../06-csharp-concepts/28-methods/README.md) |
| Pattern matching | `value is int number`: check the type and extract the value together; `x is null` checks for null | [Chapter 4](../../01-get-started/04-conditionals/README.md), [Chapter 9](../../02-fundamentals/09-inheritance-and-interfaces/README.md), [Chapter 12](../../02-fundamentals/12-pattern-matching/README.md) |
| Local functions | methods written inside a method (or the main program) | [Chapter 28](../../06-csharp-concepts/28-methods/README.md) |
| More expression-bodied members | constructors and accessors can use `=>` too | |
| Discards `_` | throw away values you don't need, e.g. `out _` | [Chapter 4](../../01-get-started/04-conditionals/README.md) |
| Binary literals, digit separators | `0b1010_1010`, `1_000_000` | [Chapter 2](../../01-get-started/02-variables-and-types/README.md) |
| Throw expressions | `input ?? throw new ArgumentNullException(...)` | [Chapter 20](../../02-fundamentals/20-exception-handling/README.md) |
| Generalized async return types | `async` methods can return types other than `Task`, such as `ValueTask<T>` | [Chapter 27](../../05-asynchronous-programming/27-advanced-async/README.md) |
| Others | `ref` locals, `ref` returns | |

#### C# 7.1, 7.2, 7.3 (August 2017–May 2018)

- **7.1**: `async Main` (the entry point can be asynchronous), the `default` literal (`int zero = default;`), inferred tuple element names (after `var pair = (min, max);` you can write `pair.max`).
- **7.2**: non-trailing named arguments (`Describe(name: "小明", 20)`), leading underscores in numeric literals (`0x_FF`), `private protected`, `in` parameters, `readonly struct`, `ref struct`.
- **7.3**: tuples can be compared with `==` and `!=`, plus more improvements that let safe code run as fast as unsafe code; generic constraints can name `Enum`, `Delegate` and `unmanaged` (see [Chapter 31](../../07-advanced-topics/31-generics-in-depth/README.md)).

Features like `in` and `ref struct` are mainly about performance; at the start, knowing the names is enough. For how to use `Span<T>`, `ref struct` and `stackalloc`, with measurements, see [Chapter 36](../../07-advanced-topics/36-span-and-stackalloc/README.md).

#### C# 8 (September 2019, .NET Core 3.0)

The first major version aimed specifically at .NET Core; some features need newer runtime support.

| Feature | In one sentence | Related chapters |
| --- | --- | --- |
| `switch` expressions | `score switch { >= 90 => "A", _ => "C" }` | [Chapter 4](../../01-get-started/04-conditionals/README.md) |
| Property, tuple and positional patterns | `{ City: "台北", Total: >= 1000 }`, `(first, second) switch { ... }` | [Chapter 4](../../01-get-started/04-conditionals/README.md), [Chapter 12](../../02-fundamentals/12-pattern-matching/README.md) |
| Nullable reference types | `string?` means "may be null", and the compiler keeps track | [Chapter 3](../../01-get-started/03-input-output/README.md), [Chapter 11](../../02-fundamentals/11-nullable-reference-types/README.md) |
| Indices and ranges | `week[^1]` is the last element, `week[0..5]` the first five | [Chapter 6](../../01-get-started/06-arrays-and-lists/README.md) |
| Null-coalescing assignment `??=` | assign only when null | [Chapter 3](../../01-get-started/03-input-output/README.md) |
| `using` declarations | `using var sw = ...;` releases automatically at the end of the scope | [Chapter 20](../../02-fundamentals/20-exception-handling/README.md) |
| Default interface members | interfaces can contain a default implementation | [Chapter 9](../../02-fundamentals/09-inheritance-and-interfaces/README.md), [Chapter 32](../../07-advanced-topics/32-interfaces-and-variance/README.md) |
| Async streams | `IAsyncEnumerable<T>` with `await foreach` | [Chapter 26](../../05-asynchronous-programming/26-async-await/README.md), [Chapter 27](../../05-asynchronous-programming/27-advanced-async/README.md) |
| Others | readonly members, static local functions, disposable `ref struct`, the `notnull` constraint | [Chapter 36](../../07-advanced-topics/36-span-and-stackalloc/README.md), [Chapter 31](../../07-advanced-topics/31-generics-in-depth/README.md) (`notnull`) |

#### C# 9 (November 2020, .NET 5)

Three themes: remove unnecessary boilerplate, separate data from algorithms, and use patterns in more places.

| Feature | In one sentence | Related chapters |
| --- | --- | --- |
| Records | `record Person(string Name, int Age);` declares a data type in one line, compared by value | [Chapter 7](../../02-fundamentals/07-classes-and-objects/README.md), [Chapter 9](../../02-fundamentals/09-inheritance-and-interfaces/README.md), [Chapter 10](../../02-fundamentals/10-records-and-structs/README.md), [Chapter 14](../../02-fundamentals/14-solid-principles/README.md), [Chapter 17](../../02-fundamentals/17-ddd-domain-model/README.md), [Chapter 24](../../04-linq/24-dictionary-and-linq/README.md) |
| `init` accessors | settable only while creating the object | [Chapter 8](../../02-fundamentals/08-encapsulation/README.md) |
| `with` expressions | `a with { Age = 21 }` copies an object and changes one value | [Chapter 9](../../02-fundamentals/09-inheritance-and-interfaces/README.md) |
| Top-level statements | no `namespace`, `class Program` or `static void Main` needed | [Chapter 1](../../01-get-started/01-environment/README.md) |
| Relational and logical patterns | `>= 15 and < 26`, `is not null` | [Chapter 4](../../01-get-started/04-conditionals/README.md), [Chapter 12](../../02-fundamentals/12-pattern-matching/README.md), [Chapter 15](../../02-fundamentals/15-three-tier-architecture/README.md), [Chapter 18](../../02-fundamentals/18-vertical-slice-architecture/README.md) |
| Target-typed `new` | `Person a = new("小明", 20);` | [Chapter 7](../../02-fundamentals/07-classes-and-objects/README.md), [Chapter 19](../../02-fundamentals/19-architecture-comparison/README.md) |
| Others | native-sized integers, function pointers, module initializers, covariant return types, `static` anonymous functions, lambda discard parameters, unconstrained `T?` | [Chapter 35](../../07-advanced-topics/35-native-interop/README.md) (function pointers), [Chapter 29](../../06-csharp-concepts/29-delegates-and-events/README.md) (`static` and discards), [Chapter 31](../../07-advanced-topics/31-generics-in-depth/README.md) (`T?`) |

#### C# 10 (November 2021, .NET 6)

| Feature | In one sentence | Related chapters |
| --- | --- | --- |
| Record structs | `record struct Money(decimal Amount, string Currency);` | [Chapter 10](../../02-fundamentals/10-records-and-structs/README.md), [Chapter 41](../../07-advanced-topics/41-system-text-json/README.md) |
| `global using` | a `using` shared by the whole project; `ImplicitUsings` relies on it | [Chapter 1](../../01-get-started/01-environment/README.md) |
| File-scoped namespaces | `namespace Ledger.Models;` saves one level of braces | |
| Extended property patterns | `{ Address.City: "台中" }` | [Chapter 4](../../01-get-started/04-conditionals/README.md) |
| Lambda improvements | natural types (assignable to `var`), explicit return types, attributes on lambdas | [Chapter 29](../../06-csharp-concepts/29-delegates-and-events/README.md), [Chapter 43](../../07-advanced-topics/43-aspnet-core-web-api/README.md) |
| Constant interpolated strings | `const` can use `$"..."` when every part is constant | [Chapter 2](../../01-get-started/02-variables-and-types/README.md) |
| Others | struct improvements, interpolated string handlers, `CallerArgumentExpression`, assignment and declaration in the same deconstruction | |

`global using` and file-scoped namespaces usually live in separate files. The examples in these notes are a single `Program.cs` each, so here is a snippet instead:

```csharp
// GlobalUsings.cs
global using System.Text;

// Models.cs
namespace Ledger.Models;   // file-scoped namespace: the whole file is in this namespace, one less level of braces

public record Entry(string Note, decimal Amount);
```

### Example code

The example is split by version; `Program.cs` itself uses C# 9 top-level statements.

```csharp
// ===== C# 7.0：out 變數、元組與解構、模式比對、區域函式、捨棄、數字常值、throw 運算式 =====
Console.WriteLine("== C# 7.0 ==");
if (int.TryParse("123", out int parsed))           // out 變數：直接在呼叫處宣告
{
    Console.WriteLine($"out 變數：{parsed}");
}

int[] data = { 3, 9, 1 };
(int min, int max) = MinMax(data);                  // 元組 + 解構：一次拿回兩個值
Console.WriteLine($"最小 {min}，最大 {max}");

object value = 42;
if (value is int number && number > 40)             // 型別模式：判斷型別並同時取出值
{
    Console.WriteLine($"value 是大於 40 的整數：{number}");
}

int Square(int x) => x * x;                         // 區域函式 + 運算式主體
Console.WriteLine($"區域函式：Square(5) = {Square(5)}");

int million = 1_000_000;                            // 數字分隔符號
int flags = 0b1010_1010;                            // 二進位常值
Console.WriteLine($"數字常值：{million}、{flags}");

_ = int.TryParse("abc", out _);                     // 捨棄：不需要的值用 _ 丟掉

string? input = "小明";
string name = input ?? throw new ArgumentNullException(nameof(input));   // throw 運算式
Console.WriteLine($"throw 運算式：{name}");

// ===== C# 7.1：default 常值、推斷元組名稱 =====
Console.WriteLine("\n== C# 7.1 ==");
int zero = default;                                 // 目標型別推斷出 default(int)
var pair = (min, max);                              // 元素名稱自動推斷為 min、max
Console.WriteLine($"default = {zero}，pair.max = {pair.max}");

// ===== C# 7.2：非尾端具名引數、數字常值前導底線 =====
Console.WriteLine("\n== C# 7.2 ==");
Console.WriteLine(Describe(name: "小明", 20));      // 具名引數後面還能接位置引數
int hex = 0x_FF;                                    // 0x 後面可以接底線
Console.WriteLine($"0x_FF = {hex}");

// ===== C# 7.3：元組比較 =====
Console.WriteLine("\n== C# 7.3 ==");
Console.WriteLine($"(1, 2) == (1, 2)：{(1, 2) == (1, 2)}");

// ===== C# 8.0：switch 運算式、屬性模式、元組模式、using 宣告、可為 null 的參考型別、索引與範圍、??=、預設介面成員、非同步串流 =====
Console.WriteLine("\n== C# 8.0 ==");
Console.WriteLine(Grade(85));                                        // switch 運算式
Console.WriteLine(Shipping(new Order("台北", 1200)));               // 屬性模式
Console.WriteLine(RockPaperScissors("剪刀", "布"));                  // 元組模式

string? nickname = null;                                             // ? 表示「可能是 null」
nickname ??= "無名氏";                                               // null 時才指派
Console.WriteLine($"??= ：{nickname}");

int[] week = { 1, 2, 3, 4, 5, 6, 7 };
Console.WriteLine($"最後一天 week[^1] = {week[^1]}");               // 索引：^1 是倒數第一個
Console.WriteLine($"週間 week[0..5] = {string.Join(",", week[0..5])}");   // 範圍：0 到 5（不含 5）

IGreeter greeter = new EnglishGreeter();
Console.WriteLine(greeter.Greet("Amy"));                            // 預設介面成員

using (var writer = new StringWriter())                             // 傳統 using 區塊
{
    writer.Write("using 區塊");
    Console.WriteLine(writer);
}
using var sw = new StringWriter();                                   // C# 8：using 宣告，離開範圍自動 Dispose
sw.Write("using 宣告");
Console.WriteLine(sw);

await foreach (int tick in TicksAsync(3))                           // 非同步串流
{
    Console.Write($"tick{tick} ");
}
Console.WriteLine();

// ===== C# 9：record、init、with、頂層陳述式、關聯與邏輯模式、目標型別 new =====
Console.WriteLine("\n== C# 9 ==");
Person a = new("小明", 20);                                          // 目標型別 new：右邊省略型別
Person b = new("小明", 20);
Console.WriteLine($"record 用值比較：a == b 是 {a == b}");
Person older = a with { Age = 21 };                                  // with：複製一份並改一個屬性
Console.WriteLine($"with：{older}");

var product = new Product { Name = "筆記本" };                       // init：只能在建立時設定
// product.Name = "鉛筆";   // 打開這行會編譯錯誤：init 屬性建立後不能改
Console.WriteLine($"init：{product.Name}");

Console.WriteLine(Temperature(28));                                  // 關聯模式 + and
object? maybe = null;
if (maybe is not null)                                               // not 模式
    Console.WriteLine("有值");
else
    Console.WriteLine("is not null 檢查：沒有值");

// ===== C# 10：record struct、擴充屬性模式、Lambda 自然型別、常數插值字串 =====
Console.WriteLine("\n== C# 10 ==");
Money price = new(100, "TWD");                                       // record struct
Console.WriteLine($"record struct：{price}，打九折 {price with { Amount = 90 }}");

var customer = new Customer("小華", new Address("台中"));
if (customer is { Address.City: "台中" })                             // 擴充屬性模式：直接用 . 往下比
    Console.WriteLine("擴充屬性模式：住在台中");

var greet = (string who) => $"嗨，{who}";                            // Lambda 自然型別：可以用 var
Console.WriteLine(greet("小美"));

const string App = "記帳本";
const string Title = $"{App} v1";                                     // 常數也能用插值（內容都是常數時）
Console.WriteLine(Title);

// ---- 區域函式 ----
(int Min, int Max) MinMax(int[] values)
{
    int lo = values[0], hi = values[0];
    foreach (int v in values)
    {
        if (v < lo) lo = v;
        if (v > hi) hi = v;
    }
    return (lo, hi);
}

string Describe(string name, int age) => $"{name} {age} 歲";

string Grade(int score) => score switch
{
    >= 90 => "A",
    >= 80 => "B",
    _ => "C"
};

string Shipping(Order order) => order switch
{
    { City: "台北", Total: >= 1000 } => "台北滿千免運",
    { City: "台北" } => "台北運費 60",
    _ => "其他地區運費 100"
};

string RockPaperScissors(string first, string second) => (first, second) switch
{
    ("剪刀", "布") or ("石頭", "剪刀") or ("布", "石頭") => "前者贏",
    var (x, y) when x == y => "平手",
    _ => "後者贏"
};

string Temperature(int degrees) => degrees switch
{
    < 15 => "冷",
    >= 15 and < 26 => "舒適",
    _ => "熱"
};

async IAsyncEnumerable<int> TicksAsync(int count)
{
    for (int i = 1; i <= count; i++)
    {
        await Task.Delay(100);
        yield return i;
    }
}

// ---- 型別定義 ----
record Order(string City, decimal Total);

record Person(string Name, int Age);                    // C# 9：record

class Product
{
    public string Name { get; init; } = "";             // C# 9：init
}

record struct Money(decimal Amount, string Currency);   // C# 10：record struct

record Address(string City);
record Customer(string Name, Address Address);

interface IGreeter
{
    string Name { get; }
    string Greet(string who) => $"Hello, {who}! I'm {Name}.";   // C# 8：預設介面成員
}

class EnglishGreeter : IGreeter
{
    public string Name => "Bot";
}
```

Some outputs worth a look:

- C# 7.0 section: `MinMax` returns a tuple with minimum 1 and maximum 9 in one go.
- C# 8 section: `week[^1]` is 7 and `week[0..5]` is 1 to 5; `await foreach` gets a tick every 0.1 seconds.
- C# 9 section: two records with the same content compare as True with `==`; `with` prints `Person { Name = 小明, Age = 21 }`, because records generate a readable `ToString` automatically.
- C# 10 section: `customer is { Address.City: "台中" }` matches a nested property directly.

### Common mistakes

- **Assuming records compare by reference like classes**: two records with the same content are `==`; two class objects with the same content are not (unless you override equality yourself).
- **Thinking the end of a range is included**: `week[0..5]` takes indexes 0 to 4; the end, 5, is excluded. `^1` is the last element, not `^0`.
- **Reassigning an `init` property**: `product.Name = "鉛筆";` after creation is a compile error; `init` can only be set during `new`.
- **Expecting `string?` to block null at run time**: nullable reference types only produce compile-time warnings; nothing is checked automatically at run time. Take the warnings seriously.
- **Missing the "draw" case in a tuple pattern**: `switch` matches from top to bottom, so `var (x, y) when x == y` must come before `_` to take effect.

### Sources and further reading

- [Microsoft Learn: The history of C#](https://learn.microsoft.com/dotnet/csharp/whats-new/csharp-version-history)
- [Microsoft Learn: Tuple types](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/value-tuples)
- [Microsoft Learn: Deconstructing tuples and other types](https://learn.microsoft.com/dotnet/csharp/fundamentals/patterns/deconstruct)
- [Microsoft Learn: Patterns](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/patterns)
- [Microsoft Learn: Nullable reference types](https://learn.microsoft.com/dotnet/csharp/fundamentals/null-safety/nullable-reference-types)
- [Microsoft Learn: Records](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/record)
- [dotnet/csharplang on GitHub: Language Version History](https://github.com/dotnet/csharplang/blob/main/Language-Version-History.md)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 03-whats-new/22-csharp-versions-7-to-10
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../21-csharp-versions-1-to-6/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../23-csharp-versions-11-to-15/README.md)
