# Chapter 28: Interface implementation, default interface methods, covariance and contravariance

English ｜ [繁體中文](README.zh-TW.md)

[Chapter 9](../../02-fundamentals/09-inheritance-and-interfaces/README.md) treats an interface as "a contract that different types follow". This note looks at more advanced interface techniques: implementing two interfaces whose members share a name, adding methods to an interface after it has shipped (default interface methods), requiring members on the type itself (static abstract members), and when generic interfaces and delegates can be converted to each other (covariance and contravariance).

Background: [Chapter 27 Generics in depth (constraints)](../27-generics-in-depth/README.md), [Chapter 9 Inheritance and interfaces](../../02-fundamentals/09-inheritance-and-interfaces/README.md), [Chapter 25 Delegates and events (`Func`, `Action`)](../../06-csharp-concepts/25-delegates-and-events/README.md).

### At a glance

- Explicit interface implementation: `string ISpeaker.Greet()` can only be called through a variable of the interface type. Use it when two interfaces clash on a name, or to keep interface members off the class's public surface
- Default interface methods (C# 8): write a method body directly in the interface, and classes that already implement it don't have to change; a default method can only be called through the interface type
- Static abstract members (C# 11): the interface requires the implementing type to have a static member, so generic methods can call `T.Zero` or `TShape.Name` directly; generic math with `INumber<T>` is built on this
- Covariance, `out`: an `IEnumerable<Apple>` can be used as an `IEnumerable<Fruit>`. Contravariance, `in`: an `Action<Fruit>` can be used as an `Action<Apple>`
- Variance only applies to interfaces and delegates with reference-type arguments; `List<T>` is invariant; array covariance is unsafe and its errors only show up at run time

### Concepts

**Analogy:** an interface is like a job description. Explicit interface implementation is like one person who is both receptionist and security guard: both job descriptions say "greet people", and he greets you differently depending on which role you approach him in. A default interface method is like the company later adding "report errors" to the job description, along with a default way to do it. Existing staff just follow the default without retraining, and anyone who wants to do it better can replace it with their own way.

#### Explicit interface implementation

`Android` implements both `ISpeaker` and `IRobot`, and both have `string Greet()`. Writing `string ISpeaker.Greet()` and `string IRobot.Greet()` (without `public`) gives each its own behavior. The cost is that neither method is a public member of `Android`: `android.Greet()` doesn't compile (CS1061); you must first convert to a variable of type `ISpeaker` or `IRobot`.

#### Default interface methods (C# 8)

Once an interface is public for others to implement, adding a method breaks every class that implements it. Default interface methods let you write the body right in the interface: the example's `ILogger` later gained `LogError`, whose default calls `Log` with "[錯誤]" (error) in front. `ConsoleLogger` still compiles unchanged, while `AlertLogger` writes its own `LogError` and uses that instead.

A default method belongs to the interface, not the class: calling `LogError` through a `ConsoleLogger` variable doesn't compile (CS1061); use an `ILogger` variable.

#### Static abstract members (C# 11)

Ordinary interface members belong to an object; static abstract members are members the type itself must have, such as `static abstract string Name { get; }`. With `where TShape : IShapeInfo`, a generic method can write `TShape.Name` directly, without any object.

That's how .NET generic math works: `int`, `decimal` and `double` all implement `INumber<T>`, which requires `T.Zero` and the `+` operator, so a single `Sum<T>` can add up any numeric type. [Chapter 19](../../03-whats-new/19-csharp-versions-11-to-15/README.md) has a `Sum<T>` example too; for converting between types, division, and joining in with your own types, see [Chapter 27](../27-generics-in-depth/README.md).

#### Covariance and contravariance

Start with a question: an `Apple` is a `Fruit`, so can "a basket of apples" be used as "a basket of fruit"?

- **If you only take things out, yes (covariance, `out`)**: `IEnumerable<T>` only hands elements to you, and anything taken from a basket of apples is certainly a fruit, so an `IEnumerable<Apple>` can be assigned to an `IEnumerable<Fruit>`. A `Func<Apple>` can also be used as a `Func<Fruit>`.
- **If you only put things in, the direction flips (contravariance, `in`)**: an `Action<Fruit>` can handle any fruit, so it can certainly handle apples, and it can be assigned to an `Action<Apple>`. An `IComparer<Fruit>` can likewise be used as an `IComparer<Apple>`; the example sorts apples with a fruit comparer.
- **If you both take out and put in, no (invariance)**: `List<T>` can `Add` and be read. If a `List<Apple>` could be used as a `List<Fruit>`, you could add a banana to it. So a `List<Apple>` can't be assigned to a `List<Fruit>` (CS0029).

When you declare your own generic interface, mark `T` with `out` if it only appears in return values (the example's `IBasket<out T>`), and with `in` if it only appears in parameters. Marking it `out` and then using `T` as a parameter doesn't compile (CS1961).

Variance only works for interfaces and delegates, and only with reference-type arguments: an `IEnumerable<int>` can't be used as an `IEnumerable<object>` (CS0266), because `int` is a value type.

**Arrays are the exception**: arrays support covariance, but the official documentation states that this conversion isn't type safe: `Fruit[] fruits = new Apple[1];` compiles, but putting a `Banana` into it throws `ArrayTypeMismatchException` at run time. That's the "take out and put in" case being unsafe in practice.

### Example code

```csharp
using System.Numerics;

// 1. 明確介面實作：兩個介面有同名的方法，各自給不同的做法
Android android = new Android();
ISpeaker speaker = android;
IRobot robot = android;
Console.WriteLine($"當成 ISpeaker：{speaker.Greet()}");
Console.WriteLine($"當成 IRobot：{robot.Greet()}");
// android.Greet();   // 編譯錯誤 CS1061：明確實作的成員只能透過介面型別呼叫

// 2. 預設介面方法（C# 8）：介面後來加了 LogError，舊的實作類別不用改
ILogger plain = new ConsoleLogger();
plain.Log("系統啟動");
plain.LogError("找不到設定檔");        // ConsoleLogger 沒寫 LogError，用介面的預設做法
ILogger alert = new AlertLogger();
alert.LogError("磁碟空間不足");         // AlertLogger 自己實作，取代預設做法

// 3. 靜態抽象成員（C# 11）：介面規定「型別本身」要有的成員，泛型數學就建立在它上面
Console.WriteLine($"int 加總：{Sum([1, 2, 3])}，decimal 加總：{Sum([1.5m, 2.25m])}");
Console.WriteLine($"{Describe<Circle>()}；{Describe<Square>()}");

// 4. 共變數 out：「產出 Apple 的東西」可以當成「產出 Fruit 的東西」
IEnumerable<Apple> apples = [new Apple("青蘋果"), new Apple("富士")];
IEnumerable<Fruit> fruits = apples;              // IEnumerable<out T>
Func<Apple> pickApple = () => new Apple("蜜蘋果");
Func<Fruit> pickFruit = pickApple;               // Func<out TResult>
Console.WriteLine($"共變數：{string.Join("、", fruits.Select(f => f.Name))}，再拿一顆 {pickFruit().Name}");

// 5. 反變數 in：「能處理任何 Fruit 的東西」可以拿來處理 Apple
Action<Fruit> weigh = f => Console.WriteLine($"反變數：秤一下 {f.Name}");
Action<Apple> weighApple = weigh;                // Action<in T>
weighApple(new Apple("富士"));
IComparer<Fruit> byName = Comparer<Fruit>.Create((a, b) => string.CompareOrdinal(a.Name, b.Name));
IComparer<Apple> appleComparer = byName;          // IComparer<in T>
IEnumerable<Apple> sorted = apples.Order(appleComparer);
Console.WriteLine($"用 Fruit 的比較器排 Apple：{string.Join("、", sorted.Select(a => a.Name))}");

// 6. 自己宣告共變的泛型介面
IBasket<Apple> appleBasket = new Basket<Apple>(new Apple("富士"));
IBasket<Fruit> fruitBasket = appleBasket;        // IBasket<out T>
Console.WriteLine($"自訂共變介面：籃子裡是 {fruitBasket.Take().Name}");

// 7. 陣列的共變數不安全：編譯會過，執行時才出錯
Fruit[] fruitArray = new Apple[1];
try
{
    fruitArray[0] = new Banana();
}
catch (ArrayTypeMismatchException)
{
    Console.WriteLine("陣列共變數：Apple 陣列放不進 Banana，執行時丟出 ArrayTypeMismatchException");
}

static T Sum<T>(T[] values) where T : INumber<T>
{
    T total = T.Zero;
    foreach (T value in values)
    {
        total += value;
    }
    return total;
}

static string Describe<TShape>() where TShape : IShapeInfo => $"{TShape.Name} 有 {TShape.Corners} 個角";

interface ISpeaker
{
    string Greet();
}

interface IRobot
{
    string Greet();
}

class Android : ISpeaker, IRobot
{
    string ISpeaker.Greet() => "你好，很高興見到你";
    string IRobot.Greet() => "嗶嗶，系統就緒";
}

interface ILogger
{
    void Log(string message);

    // 預設介面方法：實作的類別沒寫，就用這個做法
    void LogError(string message) => Log($"[錯誤] {message}");
}

class ConsoleLogger : ILogger
{
    public void Log(string message) => Console.WriteLine($"記錄：{message}");
}

class AlertLogger : ILogger
{
    public void Log(string message) => Console.WriteLine($"通知：{message}");
    public void LogError(string message) => Console.WriteLine($"警報！{message}");
}

interface IShapeInfo
{
    static abstract string Name { get; }
    static abstract int Corners { get; }
}

class Circle : IShapeInfo
{
    public static string Name => "圓形";
    public static int Corners => 0;
}

class Square : IShapeInfo
{
    public static string Name => "正方形";
    public static int Corners => 4;
}

class Fruit(string name)
{
    public string Name { get; } = name;
}

class Apple(string name) : Fruit(name);

class Banana() : Fruit("香蕉");

// out：T 只出現在回傳值，所以可以共變
interface IBasket<out T>
{
    T Take();
}

class Basket<T>(T item) : IBasket<T>
{
    public T Take() => item;
}
```

The output, in order:

- **Parts 1 and 2**: the same `Android` gives two different greetings through the two interfaces; `ConsoleLogger` prints "記錄：系統啟動" (log: system started) and the default "記錄：[錯誤] 找不到設定檔" (log: [error] config file not found), while `AlertLogger` uses its own "警報！磁碟空間不足" (alert! low disk space).
- **Part 3**: the `int` sum is 6 and the `decimal` sum is 3.75; a circle has 0 corners and a square 4.
- **Parts 4, 5 and 6**: the apple list is walked as a fruit list; the `Action<Fruit>` weighs a 富士 (Fuji); the fruit comparer sorts the apples by name as "富士、青蘋果" (by character code); the custom `IBasket<Apple>` is used as an `IBasket<Fruit>`.
- **Part 7**: putting a `Banana` into the `Apple` array throws `ArrayTypeMismatchException` at run time.

### Common mistakes

- **Calling an explicit implementation or a default interface method through a class-typed variable**: `android.Greet()` and `new ConsoleLogger().LogError(...)` don't compile (CS1061). Convert to the interface type first.
- **Expecting a `List<Apple>` to work as a `List<Fruit>`**: `List<T>` is invariant (CS0029). If you only need to read, use `IEnumerable<Fruit>` or `IReadOnlyList<Fruit>`, which are covariant.
- **Expecting variance to work for value types**: an `IEnumerable<int>` can't be used as an `IEnumerable<object>` (CS0266).
- **Using `T` as a parameter in an `out T` interface**: doesn't compile (CS1961).
- **Writing to an array through its covariant type**: it compiles, then throws `ArrayTypeMismatchException` at run time. When you need covariance, use a read-only interface.
- **Treating default interface methods as multiple inheritance**: interfaces can't have instance fields (CS0525), so a default method can only do its work through the interface's other members. Shared state still belongs in a class.
- **Letting an interface keep growing**: default interface methods make it easy to add members, but interfaces should be cut small to fit what callers need, rather than forcing implementers to carry methods they can't use; see interface segregation in [Chapter 10](../../02-fundamentals/10-solid-principles/README.md).

### Sources and further reading

- [Microsoft Learn: Explicit interface implementation](https://learn.microsoft.com/dotnet/csharp/programming-guide/interfaces/explicit-interface-implementation)
- [Microsoft Learn: interface keyword](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/interface)
- [Microsoft Learn: Safely update interfaces using default interface methods](https://learn.microsoft.com/dotnet/csharp/advanced-topics/interface-implementation/default-interface-methods-versions)
- [Microsoft Learn: Create mixin types using default interface methods](https://learn.microsoft.com/dotnet/csharp/advanced-topics/interface-implementation/mixins-with-default-interface-methods)
- [Microsoft Learn: Explore static virtual members in C# interfaces](https://learn.microsoft.com/dotnet/csharp/advanced-topics/interface-implementation/static-virtual-interface-members)
- [Microsoft Learn: Generic math](https://learn.microsoft.com/dotnet/standard/generics/math)
- [Microsoft Learn: Covariance and contravariance (C#)](https://learn.microsoft.com/dotnet/csharp/programming-guide/concepts/covariance-contravariance/)
- [Microsoft Learn: Creating variant generic interfaces](https://learn.microsoft.com/dotnet/csharp/programming-guide/concepts/covariance-contravariance/creating-variant-generic-interfaces)
- [Microsoft Learn: Covariance and contravariance in generics](https://learn.microsoft.com/dotnet/standard/generics/covariance-and-contravariance) (variance applies only to reference types)
- [Microsoft Learn: out (generic modifier)](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/out-generic-modifier)
- [Microsoft Learn: in (generic modifier)](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/in-generic-modifier)
- [Microsoft Learn: ArrayTypeMismatchException class](https://learn.microsoft.com/dotnet/api/system.arraytypemismatchexception)

All links were opened and checked on 2026-12-21. Compile errors CS1061, CS0029, CS0266, CS1961 and CS0525 were confirmed by compiling a scratch project outside the repository. This note has no performance comparison, so it has no benchmark project.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 07-advanced-topics/28-interfaces-and-variance
dotnet run
```

---

[← Previous](../27-generics-in-depth/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../29-expression-trees/README.md)
