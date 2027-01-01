# Chapter 14: The SOLID principles

English ｜ [繁體中文](README.zh-TW.md)

SOLID is an acronym for five object-oriented design principles. They share one goal: when requirements change, you should have to touch as little code as possible, with as little risk of breaking something else.

### At a glance

- **S**, Single Responsibility: a class should have only one reason to change
- **O**, Open/Closed: open for extension, closed for modification; new features come from adding a class, not from editing an old `if`
- **L**, Liskov Substitution: a subclass must be able to stand in for its base class without breaking the caller
- **I**, Interface Segregation: don't force a class to implement methods it can't use; split large interfaces into small ones
- **D**, Dependency Inversion: depend on abstractions (interfaces), not concrete classes; combine it with dependency injection (DI) so implementations are passed in from outside
- Registering services with `ServiceCollection` from `Microsoft.Extensions.DependencyInjection`, and the difference between the `Singleton` and `Transient` lifetimes

### Concepts

[Chapters 7–9](../07-classes-and-objects/README.md) covered how to write classes, encapsulation, inheritance and interfaces. This chapter is about how to divide them: for the same feature, how well you split classes and interfaces decides how many places you have to change when the requirements change. Each principle below compares a version that violates it with an improved version; all the code is in this chapter's example.

These five are principles, not rules. Forcing them onto a small program just produces a pile of one-line classes. When you notice "every change touches the same place", "changing A broke B" or "I can't write a test for this", come back and check which principle is being broken.

#### S: the single responsibility principle

**Analogy:** in a restaurant the cook cooks, the waiter serves and the cashier takes the money. If one person did all three, a new menu, a new way of serving and a new till would all land on them, and changing one thing could affect the other two.

**Violation → improvement:** `SalesReportBad.Print()` adds up the totals, formats the text and prints it. If any of "how to calculate", "what it looks like" or "where it goes" changes, this class has to change. The improved version splits it into `SalesCalculator` (calculation), `SalesFormatter` (formatting) and `ConsoleReportWriter` (output), so each class has a single reason to change.

A quick test: describe what the class does in one sentence. If the sentence needs "and" or "also", it probably has too many responsibilities.

#### O: the open/closed principle

**Analogy:** a power strip. To plug in another appliance you just plug it in; you don't take the strip apart and rewire it.

**Violation → improvement:** `DiscountCalculatorBad.GetPrice()` checks the customer type with `if`/`else if`, so every new discount means editing this method, with the risk of breaking the existing discounts. The improved version defines an `IDiscount` interface with one class per discount (`NoDiscount`, `VipDiscount`, `EmployeeDiscount`), and `PriceCalculator` only knows about `IDiscount`. To add a discount you write one more class and leave `PriceCalculator` untouched: open for extension, closed for modification.

This is the polymorphism from [Chapter 9](../09-inheritance-and-interfaces/README.md): the loop just calls `d.Apply(...)` and doesn't care which discount it actually is.

#### L: the Liskov substitution principle

**Analogy:** you lend a friend a "pen" and they get a display pen that looks like one but can't write. It looks like a pen, it doesn't behave like one, and whoever borrowed it is let down.

**Violation → improvement:** mathematically, "a square is a kind of rectangle", so `SquareBad : RectangleBad` looks reasonable. But to stay square, `SquareBad` also changes the height whenever you set the width. The caller `Resize` only knows it has a rectangle; it sets width 5 and height 4 and expects an area of 20, but with a square it gets 16. The subclass changed the behavior its base class promised, and that breaks Liskov substitution.

The fix is not to make one inherit from the other: `Rectangle` and `Square` both implement `IShape` and each calculates its own area. The test isn't only "is A a kind of B?" but "is everything that uses B still correct if it gets an A?"

Another common violation: a subclass overrides a base-class method with `throw new NotSupportedException()`. The caller relies on the base class's promise and gets an exception instead.

#### I: the interface segregation principle

**Analogy:** you only want to buy a printer, but the shop makes you sign a "printer + scanner + fax" contract and take responsibility for features you'll never use.

**Violation → improvement:** `IMultiFunctionDevice` requires both `Print` and `Scan`. The cheap `SimplePrinterBad` can't scan, so its `Scan` throws `NotSupportedException`. The caller reads the interface, thinks it can scan, and only finds out at run time; this breaks Liskov substitution too. The improved version splits it into two small interfaces, `IPrinter` and `IScanner`. `SimplePrinter` implements only `IPrinter`, and `OfficeMachine` implements both.

.NET has examples of this too: if you only need to read, ask for an `IReadOnlyList<T>` or `IEnumerable<T>` rather than an `IList<T>` that includes `Add` and `Remove`.

#### D: the dependency inversion principle and dependency injection

**Analogy:** appliances aren't soldered onto the power station's cables; they plug into a standard socket. Whether the grid, solar panels or a generator is behind the socket, the appliance doesn't care.

**Violation → improvement:** `OrderServiceBad` does `new EmailSender()` inside the class, so the order service is welded to email: switching to text messages means changing the code, and a test would really send an email. The improved `OrderService` depends only on an `INotifier` interface, and the implementation is passed in through the constructor:

- Pass an `EmailNotifier` and it sends email; pass an `SmsNotifier` and it sends a text message. `OrderService` doesn't change.
- In a test, pass a `FakeNotifier`, which just records the messages in a list, so you can check whether a notification was sent and what it said, without sending anything (for unit testing, see [Chapter 49](../../07-advanced-topics/49-unit-testing/README.md)).

"Inversion" means this: originally the high-level `OrderService` depended on the low-level `EmailSender`. Now both depend on `INotifier` in between, and that interface is defined by what the high-level code needs, with the low-level code adapting to it.

**Dependency injection (DI)** is the most common way to apply dependency inversion: a class doesn't `new` the objects it needs; its constructor declares "I need an `INotifier`" and someone else passes it in. Writing `new OrderService(new SmsNotifier())` by hand is already dependency injection. Once there are many classes, wiring them up by hand gets tedious, so you hand the job to a **DI container**:

1. Create a `ServiceCollection` and register "interface → implementation": `services.AddSingleton<INotifier, SmsNotifier>();`
2. Call `BuildServiceProvider()` to build the container.
3. Ask for an object with `GetRequiredService<OrderService>()`. The container sees that `OrderService`'s constructor needs an `INotifier`, finds `SmsNotifier` and passes it in.

When registering, you choose a **lifetime**:

| Method | Lifetime | Result in the example |
| --- | --- | --- |
| `AddTransient` | a new one every time it's requested | the two `OrderService` objects are different (`False`) |
| `AddScoped` | one shared within a scope (for example one web request) | not used in the example |
| `AddSingleton` | one shared by the whole program | the `INotifier` inside both `OrderService` objects is the same (`True`) |

ASP.NET Core, Worker Service and other .NET apps have this container built in: you register services with `builder.Services.Add...` in `Program.cs`, the same way as here.

#### From classes to whole programs

All five principles are about how to divide a class or an interface. Scale the same ideas up to a whole program and you get application architecture: [Chapter 15](../15-three-tier-architecture/README.md) starts with the original three-tier architecture and the problems it runs into without dependency inversion; dependency inversion grows into Clean Architecture in [Chapter 16](../16-clean-architecture/README.md), single responsibility and encapsulation extend into the DDD domain model in [Chapter 17](../17-ddd-domain-model/README.md), the open/closed principle maps onto Vertical Slice in [Chapter 18](../18-vertical-slice-architecture/README.md) (a new feature is just another slice), and [Chapter 19](../19-architecture-comparison/README.md) compares them side by side.

### Example code

This chapter's project references one NuGet package, `Microsoft.Extensions.DependencyInjection`, to demonstrate the DI container; see [`14-solid-principles.csproj`](14-solid-principles.csproj).

```csharp
using Microsoft.Extensions.DependencyInjection;

List<decimal> sales = [1200m, 850m, 2300m];

// ---- S：單一職責原則 ----
Console.WriteLine("== S：單一職責 ==");
new SalesReportBad().Print(sales);                      // 違反：一個類別包辦計算、排版、輸出

decimal total = SalesCalculator.Total(sales);           // 改善：三件事交給三個類別
string text = SalesFormatter.Format(total);
new ConsoleReportWriter().Write(text);

// ---- O：開放封閉原則 ----
Console.WriteLine("== O：開放封閉 ==");
Console.WriteLine($"違反：VIP 價 {DiscountCalculatorBad.GetPrice("VIP", 1000m):N0}");

List<IDiscount> discounts = [new NoDiscount(), new VipDiscount(), new EmployeeDiscount()];
foreach (IDiscount d in discounts)                      // 新增折扣只要多寫一個類別
{
    Console.WriteLine($"改善：{d.Name} 價 {new PriceCalculator(d).GetPrice(1000m):N0}");
}

// ---- L：里氏替換原則 ----
Console.WriteLine("== L：里氏替換 ==");
RectangleBad rect = new RectangleBad();
RectangleBad squareAsRect = new SquareBad();            // 子類別當成父類別用
Console.WriteLine($"違反：長方形面積 {Resize(rect)}，正方形面積 {Resize(squareAsRect)}（預期 20）");

List<IShape> shapes = [new Rectangle(5, 4), new Square(4)];
foreach (IShape s in shapes)                            // 改善：兩者都是 IShape，不再互相繼承
{
    Console.WriteLine($"改善：{s.GetType().Name} 面積 {s.Area}");
}

// ---- I：介面隔離原則 ----
Console.WriteLine("== I：介面隔離 ==");
IMultiFunctionDevice cheap = new SimplePrinterBad();
cheap.Print("合約");
try
{
    cheap.Scan("合約");                                  // 違反：介面說會掃描，實際上不會
}
catch (NotSupportedException ex)
{
    Console.WriteLine($"違反：{ex.Message}");
}

IPrinter printer = new SimplePrinter();                 // 改善：只實作自己做得到的介面
printer.Print("合約");
OfficeMachine machine = new OfficeMachine();
machine.Print("報價單");
machine.Scan("報價單");

// ---- D：依賴反轉原則與依賴注入 ----
Console.WriteLine("== D：依賴反轉 ==");
new OrderServiceBad().PlaceOrder("A001");               // 違反：在類別裡直接 new EmailSender

new OrderService(new EmailNotifier()).PlaceOrder("A002"); // 改善：從建構函式傳入 INotifier
new OrderService(new SmsNotifier()).PlaceOrder("A003");   // 換成簡訊，OrderService 一行都不用改

FakeNotifier fake = new FakeNotifier();                  // 測試時傳入假的通知器
new OrderService(fake).PlaceOrder("A004");
Console.WriteLine($"假通知器收到 {fake.Messages.Count} 則：{fake.Messages[0]}");

// 依賴注入容器：登記「介面 → 實作」，由容器負責 new 並傳入建構函式
ServiceCollection services = new ServiceCollection();
services.AddSingleton<INotifier, SmsNotifier>();        // 整個程式共用同一個
services.AddTransient<OrderService>();                  // 每次要都 new 一個新的

using (ServiceProvider provider = services.BuildServiceProvider())
{
    OrderService first = provider.GetRequiredService<OrderService>();
    OrderService second = provider.GetRequiredService<OrderService>();
    first.PlaceOrder("A005");
    Console.WriteLine($"OrderService 是同一個物件？{ReferenceEquals(first, second)}");
    Console.WriteLine($"INotifier 是同一個物件？{ReferenceEquals(first.Notifier, second.Notifier)}");
}

static int Resize(RectangleBad r)
{
    r.Width = 5;
    r.Height = 4;
    return r.Area;
}

// ==== S ====
class SalesReportBad
{
    public void Print(List<decimal> amounts)
    {
        decimal sum = 0;
        foreach (decimal a in amounts)                  // 職責 1：計算
        {
            sum += a;
        }
        string line = $"銷售總計：{sum:N0} 元";          // 職責 2：排版
        Console.WriteLine($"違反：{line}");              // 職責 3：輸出
    }
}

static class SalesCalculator
{
    public static decimal Total(List<decimal> amounts) => amounts.Sum();
}

static class SalesFormatter
{
    public static string Format(decimal total) => $"銷售總計：{total:N0} 元";
}

class ConsoleReportWriter
{
    public void Write(string text) => Console.WriteLine($"改善：{text}");
}

// ==== O ====
static class DiscountCalculatorBad
{
    public static decimal GetPrice(string customerType, decimal price)
    {
        if (customerType == "VIP")                      // 每多一種客戶就要回來改這裡
        {
            return price * 0.8m;
        }
        else if (customerType == "Employee")
        {
            return price * 0.7m;
        }
        return price;
    }
}

interface IDiscount
{
    string Name { get; }
    decimal Apply(decimal price);
}

class NoDiscount : IDiscount
{
    public string Name => "一般";
    public decimal Apply(decimal price) => price;
}

class VipDiscount : IDiscount
{
    public string Name => "VIP";
    public decimal Apply(decimal price) => price * 0.8m;
}

class EmployeeDiscount : IDiscount                      // 後來新增的折扣，不用改 PriceCalculator
{
    public string Name => "員工";
    public decimal Apply(decimal price) => price * 0.7m;
}

class PriceCalculator(IDiscount discount)
{
    public decimal GetPrice(decimal price) => discount.Apply(price);
}

// ==== L ====
class RectangleBad
{
    public virtual int Width { get; set; }
    public virtual int Height { get; set; }
    public int Area => Width * Height;
}

class SquareBad : RectangleBad                          // 「正方形是一種長方形」，但行為不一樣
{
    public override int Width
    {
        get => base.Width;
        set { base.Width = value; base.Height = value; }
    }

    public override int Height
    {
        get => base.Height;
        set { base.Width = value; base.Height = value; }
    }
}

interface IShape
{
    int Area { get; }
}

record Rectangle(int Width, int Height) : IShape
{
    public int Area => Width * Height;
}

record Square(int Side) : IShape
{
    public int Area => Side * Side;
}

// ==== I ====
interface IMultiFunctionDevice
{
    void Print(string document);
    void Scan(string document);
}

class SimplePrinterBad : IMultiFunctionDevice
{
    public void Print(string document) => Console.WriteLine($"違反：列印 {document}");
    public void Scan(string document) => throw new NotSupportedException("這台印表機不會掃描");
}

interface IPrinter
{
    void Print(string document);
}

interface IScanner
{
    void Scan(string document);
}

class SimplePrinter : IPrinter
{
    public void Print(string document) => Console.WriteLine($"改善：列印 {document}");
}

class OfficeMachine : IPrinter, IScanner                // 做得到幾件事，就實作幾個介面
{
    public void Print(string document) => Console.WriteLine($"改善：事務機列印 {document}");
    public void Scan(string document) => Console.WriteLine($"改善：事務機掃描 {document}");
}

// ==== D ====
class EmailSender
{
    public void Send(string message) => Console.WriteLine($"[Email] {message}");
}

class OrderServiceBad
{
    private readonly EmailSender _sender = new EmailSender(); // 綁死在具體類別上

    public void PlaceOrder(string orderId) => _sender.Send($"違反：訂單 {orderId} 成立");
}

interface INotifier
{
    void Notify(string message);
}

class EmailNotifier : INotifier
{
    public void Notify(string message) => Console.WriteLine($"[Email] {message}");
}

class SmsNotifier : INotifier
{
    public void Notify(string message) => Console.WriteLine($"[簡訊] {message}");
}

class FakeNotifier : INotifier
{
    public List<string> Messages { get; } = [];
    public void Notify(string message) => Messages.Add(message);
}

class OrderService(INotifier notifier)                  // 只依賴介面，由外面決定用哪一個實作
{
    public INotifier Notifier => notifier;

    public void PlaceOrder(string orderId) => notifier.Notify($"改善：訂單 {orderId} 成立");
}
```

Output:

```
== S：單一職責 ==
違反：銷售總計：4,350 元
改善：銷售總計：4,350 元
== O：開放封閉 ==
違反：VIP 價 800
改善：一般 價 1,000
改善：VIP 價 800
改善：員工 價 700
== L：里氏替換 ==
違反：長方形面積 20，正方形面積 16（預期 20）
改善：Rectangle 面積 20
改善：Square 面積 16
== I：介面隔離 ==
違反：列印 合約
違反：這台印表機不會掃描
改善：列印 合約
改善：事務機列印 報價單
改善：事務機掃描 報價單
== D：依賴反轉 ==
[Email] 違反：訂單 A001 成立
[Email] 改善：訂單 A002 成立
[簡訊] 改善：訂單 A003 成立
假通知器收到 1 則：改善：訂單 A004 成立
[簡訊] 改善：訂單 A005 成立
OrderService 是同一個物件？False
INotifier 是同一個物件？True
```

The output is in Traditional Chinese: 違反 means "violation" and 改善 means "improved". In the D section, the last two lines ask whether the two `OrderService` objects are the same object (`False`) and whether their `INotifier` is the same object (`True`).

### C# version notes

- **Interfaces, inheritance, `virtual`/`override` (C# 1.0)**: the syntax the five principles rely on has been there from the start; SOLID itself doesn't depend on a C# version.
- **Records (C# 9)**: `record Rectangle(int Width, int Height) : IShape` declares a data-only type in one line, and it can implement interfaces too.
- **Primary constructors (C# 12)**: `class OrderService(INotifier notifier)` puts the constructor parameters right after the class name, and `notifier` can be used throughout the class. A class that receives dependencies usually just stores them, so a primary constructor is the shortest way to write it, and the DI container understands it too.
- **Collection expressions (C# 12)**: `[new NoDiscount(), new VipDiscount(), ...]` creates the list.

For records see [Chapter 10](../10-records-and-structs/README.md) and [Chapter 22](../../03-whats-new/22-csharp-versions-7-to-10/README.md); for primary constructors and collection expressions see [Chapter 23](../../03-whats-new/23-csharp-versions-11-to-15/README.md).

### Common mistakes

- **Applying the principles for their own sake**: one-line classes everywhere, each with an interface that has a single implementation, make the code harder to read. Write code that works first, and split it when the pain of "one change touches many places" actually appears.
- **Reading single responsibility as "only one method"**: what matters is having one reason to change. A class can have many methods as long as they all serve the same purpose.
- **Checking for subclasses with `is` or type names**: checks like `if (shape is Square)` scattered around the code have to be updated everywhere when a subclass is added, which breaks open/closed. Usually the behavior belongs back in each class (polymorphism).
- **A subclass that throws `NotSupportedException` or ignores the base class's settings**: this breaks Liskov substitution, and callers can only avoid it by remembering which subclasses not to use.
- **Thinking that using a DI container means you follow dependency inversion**: if a class still `new`s concrete classes inside its methods, or pulls services from the container by hand (`provider.GetService` inside business logic), the dependencies are still hidden. Dependencies should be constructor parameters, visible at a glance.
- **Mismatched lifetimes**: if a `Singleton` service depends on a `Scoped` service, the scoped one is held forever and ends up shared by the whole program. The rule: a long-lived service shouldn't depend on a short-lived one; [Chapter 42](../../07-advanced-topics/42-generic-host/README.md) shows the bug and the fix. `HttpClient` is a common example; see [Chapter 46](../../07-advanced-topics/46-ihttpclientfactory/README.md).
- **Forgetting to dispose the container**: `ServiceProvider` disposes the services it created that implement `IDisposable`. The example uses `using` so they're released at the end (for `Dispose` and `using`, see [Chapter 20](../20-exception-handling/README.md) and [Chapter 34](../../07-advanced-topics/34-garbage-collection/README.md)).

### Sources and further reading

- [MSDN Magazine, May 2014: C# Best Practices - Dangers of Violating SOLID Principles in C#](https://learn.microsoft.com/archive/msdn-magazine/2014/may/csharp-best-practices-dangers-of-violating-solid-principles-in-csharp) (Brannon King)
- [Visual Studio Live 2017: SOLID – The Five Commandments of Good Software](https://learn.microsoft.com/shows/visual-studio-live-2017/w19) (Chris Klug, video)
- [Microsoft Learn: Architectural principles](https://learn.microsoft.com/dotnet/architecture/modern-web-apps-azure/architectural-principles) (the .NET architecture guide, covering dependency inversion, explicit dependencies and single responsibility)
- [Microsoft Learn: Dependency injection in .NET](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection)
- [Microsoft Learn: Dependency injection basics quickstart](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection-basics)
- [Microsoft Learn: Service lifetimes (dependency injection)](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection/service-lifetimes)
- [Microsoft Learn: Dependency injection guidelines](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection-guidelines)

All links were opened and checked on 2026-12-21.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs). The first build downloads `Microsoft.Extensions.DependencyInjection` from NuGet.

```
cd 02-fundamentals/14-solid-principles
dotnet run
```

---

[← Previous](../13-iterators-and-collections/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../15-three-tier-architecture/README.md)
