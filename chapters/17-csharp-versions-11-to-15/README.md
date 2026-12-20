# Chapter 17: How C# Evolved (Part 3): C# 11–15

English ｜ [繁體中文](README.zh-TW.md)

The last stretch: C# 11 to C# 14 (.NET 7 to .NET 10), plus C# 15, released with .NET 11 in November 2026. The focus in these years is easier strings and collections, more concise class declarations, and extension members.

### At a glance

- C# 11: raw string literals, list patterns, `required` members, generic math, UTF-8 string literals, `file` types
- C# 12: primary constructors, collection expressions, default lambda parameters, aliases for any type
- C# 13: `params` collections, the new `Lock` type, the `\e` escape, `^` in object initializers
- C# 14 (.NET 10, the version these notes use): extension members, the `field` keyword, null-conditional assignment, `nameof` with unbound generics, modifiers on lambda parameters
- C# 15 (.NET 11): collection expression arguments, union types, closed hierarchies, extension indexers, labeled `break`/`continue`

### Concepts

**Analogy:** these updates are like moving your most-used tools onto the desk. Things that used to take a few detours (declare a field and then write a constructor, `new List` and then `Add` one by one) now take one symbol or one keyword.

#### C# 11 (November 2022, .NET 7)

| Feature | In one sentence | Related chapters |
| --- | --- | --- |
| Raw string literals | text wrapped in `"""`: no escaping for quotes or new lines | [Chapter 2](../02-variables-and-types/README.md) |
| List patterns | `[1, ..]` matches an array that "starts with 1" | [Chapter 4](../04-conditionals/README.md) |
| `required` members | must be given a value when creating the object, or it won't compile | [Chapter 9](../09-encapsulation/README.md) |
| Generic math | one `Sum<T>` works for `int`, `decimal` and every other numeric type | |
| UTF-8 string literals | `"C#"u8` gives the UTF-8 bytes directly | |
| `file` types | visible only in the file that declares them | |
| Others | new lines inside interpolations, generic attributes, auto-default structs, `ref` fields, extended `nameof` scope | |

#### C# 12 (November 2023, .NET 8)

| Feature | In one sentence | Related chapters |
| --- | --- | --- |
| Primary constructors | `class BankAccount(string owner, decimal initialBalance)` | [Chapter 9](../09-encapsulation/README.md) |
| Collection expressions | `[1, 2, 3]`, with the spread `..` to join other collections | [Chapter 7](../07-arrays-and-lists/README.md) |
| Default lambda parameters | `(string who = "朋友") => ...` | [Chapter 6](../06-methods/README.md) |
| Aliases for any type | `using Point = (int X, int Y);` | |
| Others | inline arrays, `ref readonly` parameters, the experimental attribute, interceptors (experimental preview) | |

#### C# 13 (November 2024, .NET 9)

| Feature | In one sentence | Related chapters |
| --- | --- | --- |
| `params` collections | `params` works with `List<int>`, `Span<T>` and more, not just arrays | [Chapter 7](../07-arrays-and-lists/README.md) |
| New `lock` type | when `lock` targets `System.Threading.Lock`, a more efficient locking path is used | [Advanced 2](../../advanced/02-locking-in-dotnet/README.md) |
| The `\e` escape | stands for the ESC character (U+001B) | |
| `^` in object initializers | `Slots = { [^1] = 1 }` counts from the end | |
| Others | partial properties and indexers, `ref struct` types can implement interfaces, overload resolution priority | |

#### C# 14 (November 2025, .NET 10)

The example projects in these notes all use .NET 10, so C# 14 is the default.

| Feature | In one sentence | Related chapters |
| --- | --- | --- |
| Extension members | `extension` blocks add properties and static members to existing types, not just methods | [Chapter 11](../11-dictionary-and-linq/README.md) |
| The `field` keyword | inside a property accessor, `field` stands for the compiler-generated backing field | [Chapter 9](../09-encapsulation/README.md) |
| Null-conditional assignment | `profile?.Nickname = "小明";` skips the whole statement when the left side is null | [Chapter 3](../03-input-output/README.md) |
| `nameof` with unbound generics | `nameof(List<>)` gives `"List"` | |
| Modifiers on simple lambda parameters | `(text, out result) => ...` adds `out` without writing the types | |
| Others | more implicit `Span<T>` conversions, partial constructors and events, user-defined compound assignment operators | |

How extension members are written: inside a static class, write an `extension(receiver)` block, and its members behave as if they belonged to the receiver type. With only a type and no parameter name, the block holds static extension members:

```csharp
static class CollectionExtensions
{
    extension<T>(ICollection<T> source)
    {
        public bool IsEmpty => source.Count == 0;          // used as: list.IsEmpty
    }

    extension(int)
    {
        public static string TypeLabel => "Int32";         // used as: int.TypeLabel
    }
}
```

### Example code

The example is split by version and covers C# 11 to C# 14. C# 15 needs the .NET 11 SDK, so it isn't in this example project; it's covered in the next section.

```csharp
using System.Numerics;
using Point = (int X, int Y);   // C# 12：任何型別都能取別名，包括元組

// ===== C# 11：原始字串常值、清單模式、required、泛型數學、UTF-8 字串常值、file 型別 =====
Console.WriteLine("== C# 11 ==");
string json = """
    {
      "name": "小明",
      "note": "裡面的 "雙引號" 不用跳脫"
    }
    """;                                                  // 原始字串常值：三個雙引號
Console.WriteLine(json);

int[] nums = [1, 2, 3, 4];
Console.WriteLine(nums switch
{
    [] => "空的",
    [1, ..] => "以 1 開頭",                              // 清單模式：.. 代表「其餘任意個」
    _ => "其他"
});

var member = new Member { Name = "小美" };                // required：沒給 Name 會編譯錯誤
Console.WriteLine($"required：{member.Name}");

Console.WriteLine($"泛型數學：int 加總 {Sum([1, 2, 3])}，decimal 加總 {Sum([1.5m, 2.5m])}");

ReadOnlySpan<byte> utf8 = "C#"u8;                         // UTF-8 字串常值
Console.WriteLine($"\"C#\"u8 的位元組數：{utf8.Length}");

Console.WriteLine(Helper.Version);                        // file 型別：只在這個檔案看得到

// ===== C# 12：主要建構函式、集合運算式、Lambda 預設參數、任何型別別名 =====
Console.WriteLine("\n== C# 12 ==");
var account = new BankAccount("小明", 1000);              // 主要建構函式
account.Deposit(500);
Console.WriteLine($"主要建構函式：{account.Owner} 餘額 {account.Balance}");

int[] first = [1, 2];
int[] second = [3, 4];
List<int> all = [.. first, .. second, 5];                 // 集合運算式 + 展開 ..
Console.WriteLine($"集合運算式：{string.Join(", ", all)}");

var greet = (string who = "朋友") => $"嗨，{who}";        // Lambda 參數預設值
Console.WriteLine($"{greet()}／{greet("小華")}");

Point origin = (0, 0);                                    // 用別名 Point 代表 (int X, int Y)
Console.WriteLine($"型別別名：原點 ({origin.X}, {origin.Y})");

// ===== C# 13：params 集合、新的 Lock 型別、\e 跳脫字元、物件初始設定式裡的 ^ =====
Console.WriteLine("\n== C# 13 ==");
Console.WriteLine($"params 集合：{Total(1, 2, 3)}");     // params 不再限定陣列

var gate = new Lock();                                    // System.Threading.Lock
lock (gate)
{
    Console.WriteLine("lock 使用新的 Lock 型別");
}

Console.WriteLine($"\\e 是 ESC 字元，代碼 {(int)'\e'}");

var countdown = new Countdown { Slots = { [^1] = 1, [^2] = 2, [^3] = 3 } };   // 初始設定式裡用 ^ 從尾端算
Console.WriteLine($"物件初始設定式裡的 ^：{string.Join(", ", countdown.Slots)}");

// ===== C# 14：擴充成員、field 關鍵字、null 條件式指派、nameof 未繫結泛型、Lambda 參數修飾詞 =====
Console.WriteLine("\n== C# 14 ==");
List<int> empty = [];
Console.WriteLine($"擴充屬性：empty.IsEmpty = {empty.IsEmpty}，all.IsEmpty = {all.IsEmpty}");
Console.WriteLine($"靜態擴充成員：int.TypeLabel = {int.TypeLabel}");

var score = new StudentScore();
score.Score = 85;
score.Score = 120;                                         // field 關鍵字讓驗證寫起來更短
Console.WriteLine($"field 關鍵字：分數維持 {score.Score}");

Profile? profile = null;
profile?.Nickname = "不會執行";                            // null 條件式指派：左邊是 null 就整句略過
profile = new Profile();
profile?.Nickname = "小明";
Console.WriteLine($"null 條件式指派：{profile?.Nickname}");

Console.WriteLine($"nameof(List<>) = {nameof(List<>)}");   // 不用再寫 List<int>

TryParse<int> parse = (text, out result) => int.TryParse(text, out result);   // 參數不寫型別也能加 out
Console.WriteLine($"Lambda 參數修飾詞：{(parse("42", out int n) ? n : -1)}");

// ---- 區域函式 ----
T Sum<T>(T[] values) where T : INumber<T>                  // C# 11：泛型數學
{
    T total = T.Zero;
    foreach (T v in values)
    {
        total += v;
    }
    return total;
}

int Total(params List<int> values) => values.Sum();        // C# 13：params 搭配 List<int>

// ---- 型別定義 ----
class Member
{
    public required string Name { get; init; }             // C# 11：required
}

file static class Helper                                   // C# 11：file 型別
{
    public static string Version => "file 型別：Helper 只在 Program.cs 裡可用";
}

class BankAccount(string owner, decimal initialBalance)    // C# 12：主要建構函式
{
    public string Owner { get; } = owner;
    public decimal Balance { get; private set; } = initialBalance;

    public void Deposit(decimal amount) => Balance += amount;
}

class Countdown
{
    public int[] Slots { get; } = new int[3];
}

static class CollectionExtensions
{
    extension<T>(ICollection<T> source)                    // C# 14：擴充區塊
    {
        public bool IsEmpty => source.Count == 0;          // 擴充屬性
    }

    extension(int)                                         // 只寫型別：靜態擴充成員
    {
        public static string TypeLabel => "Int32";
    }
}

class StudentScore
{
    public int Score
    {
        get;
        set
        {
            if (value is < 0 or > 100)
            {
                Console.WriteLine($"分數 {value} 不合理，請輸入 0 到 100");
                return;
            }
            field = value;                                 // C# 14：field 代表編譯器產生的後援欄位
        }
    }
}

class Profile
{
    public string Nickname { get; set; } = "";
}

delegate bool TryParse<T>(string text, out T result);
```

Some outputs worth a look:

- C# 11 section: the raw string literal prints JSON with double quotes as-is; the same `Sum` code adds ints to 6 and decimals to 4.0.
- C# 12 section: `[.. first, .. second, 5]` gives 1, 2, 3, 4, 5.
- C# 13 section: the initializer `[^1] = 1, [^2] = 2, [^3] = 3` fills from the end and prints 3, 2, 1.
- C# 14 section: setting 120 is rejected by `set`, so the score stays 85; while `profile` is null the assignment line doesn't run at all.

### C# 15 (November 2026, .NET 11)

C# 15 is the default language version for .NET 11 SDK projects that target `net11.0`. The example projects in these notes stay on .NET 10 (the Long Term Support release), so the snippets below **are not part of the example projects**; they were compiled and run separately with the .NET 11 SDK.

| Feature | In one sentence | Related chapters |
| --- | --- | --- |
| Collection expression arguments | `with(...)` as the first element of `[...]` passes a capacity or comparer | [Chapter 7](../07-arrays-and-lists/README.md) |
| Union types | `union Pet(Cat, Dog, Bird);`: the value is always one of these | [Chapter 10](../10-inheritance-and-interfaces/README.md) |
| Closed hierarchies | a `closed` class can only be derived in the same assembly, so `switch` can check that every case is covered | [Chapter 10](../10-inheritance-and-interfaces/README.md) |
| Extension indexers | declare indexers inside an `extension` block | [Chapter 11](../11-dictionary-and-linq/README.md) |
| Labeled `break`/`continue` | jump out of, or continue, an outer loop directly | [Chapter 5](../05-loops/README.md) |
| Others | non-virtual static interface members on older runtimes, memory safety (preview) | |

**Collection expression arguments**:

```csharp
string[] values = ["one", "two", "three"];
List<string> names = [with(capacity: values.Length * 2), .. values];
HashSet<string> set = [with(StringComparer.OrdinalIgnoreCase), "Hello", "HELLO", "hello"];
// set has only 1 element: ignoring case, the three strings are equal
```

**Union types**:

```csharp
Pet pet = new Dog("Rex");
string petName = pet switch
{
    Dog d => d.Name,
    Cat c => c.Name,
    Bird b => b.Name,
};

// type declarations go after the top-level statements
public record class Cat(string Name);
public record class Dog(string Name);
public record class Bird(string Name);
public union Pet(Cat, Dog, Bird);
```

Once the `switch` lists all three cases it needs no `_`; leave one out and the compiler warns you.

**Closed hierarchies**:

```csharp
string Describe(GateState state) => state switch
{
    Closed => "關閉",
    Open(var percent) => $"開啟 {percent}%",
};
Console.WriteLine(Describe(new Open(50)));   // 開啟 50%

public closed record class GateState;
public record class Closed : GateState;
public record class Open(float Percent) : GateState;
```

**Extension indexers**:

```csharp
IEnumerable<int> numbers = Enumerable.Range(1, 10);
Console.WriteLine(numbers[2]);   // 3

public static class SequenceIndexer
{
    extension(IEnumerable<int> sequence)
    {
        public int this[int index] => sequence.ElementAt(index);
    }
}
```

**Labeled `break`/`continue`**:

```csharp
outer: for (int i = 1; i <= 9; i++)
{
    for (int j = 1; j <= 9; j++)
    {
        if (i * j > 20)
        {
            Console.WriteLine($"第一個大於 20 的乘積：{i} x {j} = {i * j}");
            break outer;
        }
    }
}
```

This prints "第一個大於 20 的乘積：3 x 7 = 21" (the first product greater than 20: 3 x 7 = 21). Without a label, `break` and `continue` still only affect the innermost loop.

### Common mistakes

- **Using C# 15 syntax in a .NET 10 project**: you get a compile error saying the language version doesn't support it. C# 15 needs the .NET 11 SDK and `net11.0`; the example projects in these notes stay on .NET 10.
- **Misaligned indentation in raw strings**: the column of the closing `"""` decides how much indentation is removed, and every content line must be indented at least that far, or it won't compile.
- **Forgetting a `required` property**: `new Member()` without setting `Name` fails to compile; write `new Member { Name = "小美" }`.
- **Expecting primary constructor parameters to become properties**: in an ordinary class they don't become public properties (only records do that), so write `public string Owner { get; } = owner;` yourself, as in the example.
- **A class that already has a member named `field`**: from C# 14 on, `field` is a keyword inside property accessors, so old code with a field of that name must use `this.field` or `@field`, or rename it.

### Sources and further reading

- [Microsoft Learn: The history of C#](https://learn.microsoft.com/dotnet/csharp/whats-new/csharp-version-history)
- [Microsoft Learn: What's new in C# 13](https://learn.microsoft.com/dotnet/csharp/whats-new/csharp-13)
- [Microsoft Learn: What's new in C# 14](https://learn.microsoft.com/dotnet/csharp/whats-new/csharp-14)
- [Microsoft Learn: What's new in C# 15](https://learn.microsoft.com/dotnet/csharp/whats-new/csharp-15)
- [dotnet/csharplang on GitHub: Language Version History](https://github.com/dotnet/csharplang/blob/main/Language-Version-History.md)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd chapters/17-csharp-versions-11-to-15
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../16-csharp-versions-7-to-10/README.md) ｜ [Contents](../../README.md)
