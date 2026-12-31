# Chapter 17: How C# Evolved (Part 1): C# 1.0–6.0

English ｜ [繁體中文](README.zh-TW.md)

C# has grown from version 1.0 in 2002 into what it is today. This chapter covers the first six major versions: what each one added, what hassle it removed, and which version today's syntax comes from.

### At a glance

- C# 1.0: object-oriented basics such as classes, structs, interfaces, properties, delegates and events
- C# 2.0: generics, nullable value types, iterators, anonymous methods
- C# 3.0: `var`, auto-properties, object initializers, anonymous types, lambdas, extension methods, LINQ
- C# 4.0: named arguments, optional parameters, `dynamic`
- C# 5.0: `async`/`await`, caller info attributes
- C# 6.0: syntax shortcuts such as string interpolation, `nameof`, `?.`, expression-bodied members and exception filters
- How C# decides what to add: the official language strategy and the open design process

### Concepts

**Analogy:** language versions are like phone system updates. Old features almost always stay, and each update adds a few "easier ways to do it". Code you find online often looks different simply because it was written in a different year.

#### C# 1.0 (January 2002, Visual Studio .NET)

The goal was "a simple, modern, general-purpose object-oriented language", and back then it looked a lot like Java. Main features: classes, structs, interfaces, events, properties, delegates, operators and expressions, statements, and attributes (see [Chapter 26](../../07-advanced-topics/26-reflection-and-attributes/README.md)). There were no generics, no LINQ, and no built-in asynchronous syntax yet.

- **`struct`**: much like a class, but a "value"; good for small, lightweight data such as a coordinate point. The difference between value types and reference types is in [Chapter 7](../../02-fundamentals/07-classes-and-objects/README.md).
- **Enums, `abstract` classes and `sealed`**: also there from the first version; see [Chapter 4](../../01-get-started/04-conditionals/README.md) (enums) and [Chapter 9](../../02-fundamentals/09-inheritance-and-interfaces/README.md) (abstract classes and `sealed`).
- **`try`/`catch`/`finally` and the `using` statement**: exception handling and "release the resource automatically when done" were also there from the first version; see [Chapter 16](../../02-fundamentals/16-exception-handling/README.md).
- **Delegates and events**: a delegate is "a method you can store and call later"; events build on delegates to announce "something happened"; see [Chapter 25](../../06-csharp-concepts/25-delegates-and-events/README.md).

C# 1.2 (April 2003) was a small update: when a `foreach` loop finishes, it calls `Dispose` on the enumerator if it implements `IDisposable`.

#### C# 2.0 (November 2005, Visual Studio 2005)

| Feature | In one sentence | Related chapters |
| --- | --- | --- |
| Generics | `List<int>` only holds `int`: type-safe with no casting | [Chapter 6](../../01-get-started/06-arrays-and-lists/README.md), [Chapter 20](../../04-linq/20-dictionary-and-linq/README.md), [Chapter 27](../../07-advanced-topics/27-generics-in-depth/README.md) |
| Nullable value types | `int?` can be null; pair it with `??` for a default | [Chapter 3](../../01-get-started/03-input-output/README.md) |
| Iterators | write a sequence `foreach` can walk through with `yield return` | [Chapter 5](../../01-get-started/05-loops/README.md), [Chapter 21](../../04-linq/21-linq-in-depth/README.md) |
| Anonymous methods | `delegate (int x) { return x * 2; }`, the forerunner of lambdas | [Chapter 25](../../06-csharp-concepts/25-delegates-and-events/README.md) |
| Partial types | `partial` spreads one class across several files | |
| Separate access for `get`/`set` | the basis of `{ get; private set; }` | [Chapter 8](../../02-fundamentals/08-encapsulation/README.md) |
| Others | static classes, method group conversions, covariance and contravariance | [Chapter 28](../../07-advanced-topics/28-interfaces-and-variance/README.md) |

Generics are the highlight of this version. Earlier collections (such as `ArrayList`) accepted anything, you had to cast what you took out, and putting in the wrong type only failed at run time.

#### C# 3.0 (November 2007, Visual Studio 2008)

The star of this version is **LINQ**; lambdas, extension methods, anonymous types and expression trees were all added together to make LINQ possible.

| Feature | In one sentence | Related chapters |
| --- | --- | --- |
| Implicitly typed locals `var` | the compiler infers the type from the right side | [Chapter 2](../../01-get-started/02-variables-and-types/README.md) |
| Auto-implemented properties | `{ get; set; }` without writing your own field | [Chapter 8](../../02-fundamentals/08-encapsulation/README.md) |
| Object and collection initializers | `new Book { Title = "C# 入門" }` | [Chapter 7](../../02-fundamentals/07-classes-and-objects/README.md) |
| Anonymous types | `new { book.Title, Discounted = ... }`, a throwaway object | this chapter's example |
| Lambda expressions | `s => s >= 60` | [Chapter 20](../../04-linq/20-dictionary-and-linq/README.md), [Chapter 25](../../06-csharp-concepts/25-delegates-and-events/README.md) |
| Extension methods | "add" methods to existing types, e.g. `"hello".Shout()` | [Chapter 20](../../04-linq/20-dictionary-and-linq/README.md), [Chapter 21](../../04-linq/21-linq-in-depth/README.md) |
| Query expressions | `from s in scores where s >= 60 select s` | [Chapter 20](../../04-linq/20-dictionary-and-linq/README.md), [Chapter 21](../../04-linq/21-linq-in-depth/README.md) |
| Others | expression trees, partial methods | [Chapter 29](../../07-advanced-topics/29-expression-trees/README.md) |

With LINQ, computing an average no longer needs a `for` loop: `list.Average()` does it in one line.

#### C# 4.0 (April 2010, Visual Studio 2010)

| Feature | In one sentence | Related chapters |
| --- | --- | --- |
| Named and optional arguments | parameters can have defaults, and calls can name the parameters | [Chapter 24](../../06-csharp-concepts/24-methods/README.md) |
| `dynamic` | the type is decided at run time | |
| Others | generic covariance and contravariance, embedded interop types | [Chapter 28](../../07-advanced-topics/28-interfaces-and-variance/README.md) |

`dynamic` lets C# behave like JavaScript: after `dynamic x = "a string";` you can put a number in it. It's flexible, but typos only show up at run time, so everyday code rarely uses it.

#### C# 5.0 (August 2012, Visual Studio 2012)

| Feature | In one sentence | Related chapters |
| --- | --- | --- |
| `async`/`await` | asynchronous code that doesn't hold up the program while waiting | [Chapter 22](../../05-asynchronous-programming/22-async-await/README.md) |
| A new `foreach` variable on every iteration | lambdas that capture it no longer share one variable | [Chapter 25](../../06-csharp-concepts/25-delegates-and-events/README.md) |
| Caller info attributes | `[CallerMemberName]` finds out "who called me" automatically | |

Almost all the effort in this version went into `async`/`await`, making asynchrony part of the language.

#### C# 6.0 (July 2015, Visual Studio 2015)

This version added many small features with a shared direction: "write less boilerplate". In the same year the C# compiler, Roslyn, was open-sourced, and it is itself written in C#. Roslyn exposes every step of compilation as an API, and analyzers and source generators are built on it; see [Chapter 46](../../08-roslyn-sdk/46-roslyn-sdk/README.md).

| Feature | In one sentence | Related chapters |
| --- | --- | --- |
| String interpolation | `$"姓名：{name}"` | [Chapter 2](../../01-get-started/02-variables-and-types/README.md) |
| `nameof` | `nameof(age)` gives `"age"` | [Chapter 16](../../02-fundamentals/16-exception-handling/README.md) |
| Null-conditional operator `?.` | gives null instead of crashing when it meets null | [Chapter 3](../../01-get-started/03-input-output/README.md), [Chapter 25](../../06-csharp-concepts/25-delegates-and-events/README.md) (`?.Invoke`) |
| Expression-bodied members | `public string Label => ...;` | [Chapter 24](../../06-csharp-concepts/24-methods/README.md) |
| Auto-property initializers, read-only auto-properties | `public string Title { get; set; } = "（未命名）";` | [Chapter 8](../../02-fundamentals/08-encapsulation/README.md) |
| Exception filters | `catch (...) when (condition)` | [Chapter 16](../../02-fundamentals/16-exception-handling/README.md), [Chapter 23](../../05-asynchronous-programming/23-advanced-async/README.md) |
| Index initializers | `new Dictionary<string, int> { ["蘋果"] = 10 }` | [Chapter 20](../../04-linq/20-dictionary-and-linq/README.md) |
| Static imports | after `using static System.Math;` you can write `Sqrt(16)` | |
| Others | `await` inside `catch`/`finally` | [Chapter 22](../../05-asynchronous-programming/22-async-await/README.md) |

#### How C# decides what to add (language strategy)

After this many versions, a natural question is how new features get chosen. Microsoft publishes the C# language strategy, which comes down to four points:

- **Innovate eagerly and broadly, while staying within the spirit of the language**: new features should make sense to most existing C# developers.
- **Prefer improvements that benefit all or most developers**: C# is used for web, cloud, desktop and more, so the features with the widest impact come first.
- **A high commitment to backwards compatibility**: there is a huge amount of C# code in use, so any change that might break it is weighed carefully. That is why old syntax almost always still works and old and new styles often live side by side.
- **Design in the open, with the team making the final call**: language design happens in the open in the dotnet/csharplang repository on GitHub; anyone can propose a feature, and the Language Design Team decides after weighing community input.

### Example code

The example is split by version, with a comment marking each section. The small helpers at the bottom are local functions (a C# 7 feature), used only to keep the whole example in one file.

```csharp
using System.Runtime.CompilerServices;
using static System.Math;   // C# 6：靜態匯入，之後可以直接寫 Sqrt(...)

// ===== C# 1.0：類別、結構、介面、屬性、委派、事件 =====
Console.WriteLine("== C# 1.0 ==");
Point p = new Point(3, 4);                 // struct：小而輕的值
Console.WriteLine($"點 ({p.X}, {p.Y}) 距離原點 {p.Length()}");

Counter counter = new Counter(3);
counter.Reached += OnReached;              // 事件：訂閱「達標」通知
for (int i = 0; i < 3; i++)
{
    counter.Add();
}

// ===== C# 2.0：泛型、可為 null 的實值型別、迭代器、匿名方法 =====
Console.WriteLine("\n== C# 2.0 ==");
List<int> numbers = new List<int>();       // 泛型：List<int> 只能放 int
numbers.Add(10);
numbers.Add(20);
Console.WriteLine($"numbers 共 {numbers.Count} 個");

int? maybe = null;                         // int? 可以是 null
Console.WriteLine($"maybe 有值嗎？{maybe.HasValue}，用 ?? 給預設值：{maybe ?? 0}");

foreach (int n in CountTo(3))              // 迭代器：yield return 一次給一個
{
    Console.Write($"{n} ");
}
Console.WriteLine();

Func<int, int> doubleIt = delegate (int x) { return x * 2; };   // 匿名方法
Console.WriteLine($"匿名方法：{doubleIt(21)}");

// ===== C# 3.0：var、自動屬性、物件初始設定式、匿名型別、Lambda、擴充方法、LINQ =====
Console.WriteLine("\n== C# 3.0 ==");
var book = new Book { Title = "C# 入門", Price = 450 };          // var + 物件初始設定式
var summary = new { book.Title, Discounted = book.Price * 0.9m }; // 匿名型別
Console.WriteLine($"{summary.Title}：折扣價 {summary.Discounted}");

int[] scores = { 85, 42, 92, 58 };
var passedQuery = from s in scores
                  where s >= 60
                  orderby s descending
                  select s;                                        // 查詢運算式
var passedMethod = scores.Where(s => s >= 60).OrderByDescending(s => s);   // Lambda + 擴充方法
Console.WriteLine($"及格（查詢語法）：{string.Join(", ", passedQuery)}");
Console.WriteLine($"及格（方法語法）：{string.Join(", ", passedMethod)}");
Console.WriteLine($"自訂擴充方法：{"hello".Shout()}");

// ===== C# 4.0：具名引數、選擇性參數、dynamic =====
Console.WriteLine("\n== C# 4.0 ==");
Console.WriteLine($"只給原價：{GetDiscountPrice(1000)}");                       // 選擇性參數
Console.WriteLine($"具名引數：{GetDiscountPrice(discount: 0.8, original: 1000)}"); // 順序可以換
dynamic anything = "a string";
Console.WriteLine($"dynamic 是字串時：Length = {anything.Length}");
anything = 6;
Console.WriteLine($"dynamic 換成數字：{anything + 1}");

// ===== C# 5.0：async/await、呼叫端資訊屬性 =====
Console.WriteLine("\n== C# 5.0 ==");
string weather = await GetWeatherAsync("台北");
Console.WriteLine(weather);
new OrderService().Submit();               // Logger 會自動知道是誰呼叫它

// ===== C# 6.0：字串插值、nameof、?.、運算式主體、自動屬性初始設定式、例外篩選、索引初始設定式 =====
Console.WriteLine("\n== C# 6.0 ==");
Book? nothing = null;
Console.WriteLine($"?. 遇到 null 不會當掉：{nothing?.Title.Length ?? 0}");
Console.WriteLine($"nameof：{nameof(book.Price)}");
Console.WriteLine($"運算式主體屬性：{book.Label}");
Console.WriteLine($"自動屬性初始設定式：{new Book().Title}");

var stock = new Dictionary<string, int>
{
    ["蘋果"] = 10,                         // 索引初始設定式
    ["香蕉"] = 5
};
Console.WriteLine($"蘋果庫存 {stock["蘋果"]}");
Console.WriteLine($"靜態匯入：Sqrt(16) = {Sqrt(16)}");

try
{
    SetAge(-5);
}
catch (ArgumentException ex) when (ex.ParamName == "age")   // 例外篩選：條件成立才接
{
    Console.WriteLine($"接到 age 參數錯誤：{ex.Message}");
}

// ---- 區域函式（C# 7 才有，這裡用來收納範例用的小工具） ----
void OnReached(object? sender, EventArgs e) => Console.WriteLine("事件觸發：達到目標次數！");

IEnumerable<int> CountTo(int max)
{
    for (int i = 1; i <= max; i++)
    {
        yield return i;
    }
}

double GetDiscountPrice(double original, double discount = 0.9) => original * discount;

async Task<string> GetWeatherAsync(string city)
{
    await Task.Delay(500);
    return $"{city}：晴，24 度";
}

void SetAge(int age)
{
    if (age < 0)
        throw new ArgumentException("年齡不能是負數", nameof(age));
}

// ---- 型別定義 ----
struct Point
{
    public int X;
    public int Y;

    public Point(int x, int y)
    {
        X = x;
        Y = y;
    }

    public double Length()
    {
        return Math.Sqrt(X * X + Y * Y);
    }
}

class Counter
{
    private int _count;
    private readonly int _target;

    public event EventHandler? Reached;    // 事件

    public Counter(int target)
    {
        _target = target;
    }

    public void Add()
    {
        _count++;
        if (_count == _target)
            Reached?.Invoke(this, EventArgs.Empty);
    }
}

class Book
{
    public string Title { get; set; } = "（未命名）";           // C# 6：自動屬性初始設定式
    public decimal Price { get; set; }                          // C# 3：自動實作屬性
    public string Label => $"{Title}（{Price} 元）";            // C# 6：運算式主體成員
}

static class StringExtensions
{
    public static string Shout(this string text)              // C# 3：擴充方法
    {
        return text.ToUpper() + "!";
    }
}

class OrderService
{
    public void Submit() => Logger.Log("送出訂單");
}

static class Logger
{
    public static void Log(string message, [CallerMemberName] string caller = "")   // C# 5：呼叫端資訊
    {
        Console.WriteLine($"[{caller}] {message}");
    }
}
```

Some outputs worth a look:

- C# 1.0 section: point (3, 4) is 5 away from the origin; the event fires when the counter reaches 3.
- C# 3.0 section: query syntax and method syntax both give "92, 85": the two styles produce the same result.
- C# 4.0 section: the named arguments put `discount` first and still compute 800.
- C# 5.0 section: `Logger.Log` prints `[Submit] 送出訂單`; the caller's name is filled in automatically.
- C# 6.0 section: the exception filter only catches errors whose `ParamName` is `age`.

### Common mistakes

- **Thinking older syntax is wrong**: older forms such as `string.Format("{0}", name)` and `new List<int>()` still work; there's just a shorter way now. Don't doubt yourself when reading older material.
- **Using `dynamic` everywhere**: `dynamic` turns off the compiler's type checks, so a misspelled property name only crashes at run time. Use ordinary types whenever you can.
- **Treating `var` as "no type"**: `var` only lets the compiler infer the type; the type is fixed at compile time and can't change later.
- **Using `?.` and forgetting the result may be null**: `nothing?.Title.Length` is an `int?`; pair it with `?? 0` to use it as an ordinary integer.
- **Thinking a new version means rewriting old code**: thanks to backwards compatibility, old syntax almost always still compiles. New syntax is usually an easier option, not a requirement.

### Sources and further reading

- [Microsoft Learn: The history of C#](https://learn.microsoft.com/dotnet/csharp/whats-new/csharp-version-history)
- [dotnet/csharplang on GitHub: Language Version History](https://github.com/dotnet/csharplang/blob/main/Language-Version-History.md)
- [Microsoft Learn: Language strategy](https://learn.microsoft.com/dotnet/csharp/tour-of-csharp/strategy)
- [dotnet/csharplang on GitHub: the C# language design repository](https://github.com/dotnet/csharplang)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 03-whats-new/17-csharp-versions-1-to-6
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../../02-fundamentals/16-exception-handling/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../18-csharp-versions-7-to-10/README.md)
