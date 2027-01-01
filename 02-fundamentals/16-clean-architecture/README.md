# Chapter 16: Clean Architecture

English ｜ [繁體中文](README.zh-TW.md)

Clean Architecture splits a program into layers from the inside out and requires every dependency to point inward: the business rules sit at the center, and technical details such as the database, the UI and email sit outside, so any of them can be replaced without touching the core.

### At a glance

- The dependency rule: outer layers may depend on inner layers; inner layers don't know the outer ones exist
- What each of the four layers is for: Domain, Application, Infrastructure, Presentation
- Dependency inversion with interfaces: interfaces in the inner layer, implementations in the outer layer
- The composition root: the one place that knows which implementation goes with which interface
- Checking each layer's dependency direction with reflection
- When it's worth it and when it's over-engineering

### Concepts

**Analogy:** think of an onion, or of how a company is organized. At the center are the core business rules (an order can't have a quantity of 0, how discounts work). Around them are the departments that run the processes, and on the outside are the front desk, the warehouse and the delivery companies that deal with the outside world. Switching delivery companies doesn't change the business rules; but when the business rules change, the front desk and the warehouse have to follow.

The dependency inversion principle in [Chapter 14](../14-solid-principles/README.md) applied to a single class: `OrderService` depends on the `INotifier` interface, not on `EmailSender`. Clean Architecture scales the same idea up to the whole program: classes are grouped into layers, and each layer depends only on layers further in. It grew out of the three-tier architecture in [Chapter 15](../15-three-tier-architecture/README.md): there, the business logic depends on data access, and Clean Architecture reverses that dependency.

#### The dependency rule

> Dependencies can only point inward: outer layers may depend on inner layers, never the other way round.

"Dependency" here means a **compile-time** dependency: whether the code mentions a type from another layer. The run-time call direction can be the opposite. At run time, Application really does call Infrastructure's `InMemoryOrderRepository`, but its code only mentions `IOrderRepository` and doesn't know which implementation it gets.

#### What each layer is for

| Layer | What goes in it | Depends on | Types in the example |
| --- | --- | --- | --- |
| Domain | entities and business rules, the things least likely to change | nothing | `Order` (quantity must be greater than 0) |
| Application | use cases, the flow of one feature, plus the interfaces it needs the outside to provide | Domain | `CreateOrderHandler`, `CreateOrderCommand`, `IOrderRepository`, `INotifier` |
| Infrastructure | technical details: databases, files, email, external APIs; implements the interfaces defined further in | Application, Domain | `InMemoryOrderRepository`, `ConsoleNotifier` |
| Presentation | the entry point: turns outside input (an HTTP request, the command line) into a command, and the result into a response | Application | `OrdersController` |

Some projects put the repository interface (`IOrderRepository`) in Application, others in Domain. Microsoft's architecture guide calls Domain and Application together the Application Core: interfaces live in the core and implementations in Infrastructure. What matters is **interfaces inside, implementations outside**.

#### Dependency inversion with interfaces

`CreateOrderHandler` needs to save the order and notify the customer, but it only mentions `IOrderRepository` and `INotifier`. Application defines those two interfaces to suit its own needs, and Infrastructure implements them. So:

- To move from in-memory storage to SQL Server or EF Core, you write a new `IOrderRepository` implementation; Domain and Application don't change.
- In a test you pass in `FakeNotifier` and check whether a notification was sent and what it said, without sending anything. To keep things simple the example puts it in Infrastructure; a real project would keep it in the test project.

#### The composition root

Something has to decide which implementation `IOrderRepository` gets. That place is the **composition root**, usually `Program.cs`: it `new`s the implementations or registers them with a DI container (the `ServiceCollection` from Chapter 14). The composition root is the only place that knows about every layer; everywhere else only knows the interfaces.

#### Checking the dependency direction

At the end, the example uses reflection (see [Chapter 30](../../07-advanced-topics/30-reflection-and-attributes/README.md)) to list which layers each layer's types use in their fields, properties, constructors, methods and implemented interfaces. The result:

```
Domain         → （無）
Application    → Domain
Infrastructure → Application, Domain
Presentation   → Application
```

（無） means "none". Every arrow points inward and Domain depends on nothing: that's the dependency rule. Real projects put each layer in its own project (`.csproj`), so the compiler rejects a reference in the wrong direction; you can also write a check like this as an "architecture test" so that violations fail the test run. To keep this chapter easy to read, everything is in one project and namespaces stand for the layers.

#### When it's worth it

- **Worth it**: long-lived systems with many business rules that keep changing; when you need lots of unit tests for the business rules (see [Chapter 50](../../07-advanced-topics/50-unit-testing/README.md)); when the database or external services may be replaced later.
- **Not worth it**: prototypes, short-lived projects, and CRUD apps that mostly store data and read it back. The extra projects and interfaces cost more than the independence they buy.

Clean Architecture is about **dependency direction**, not folder names, and it doesn't require CQRS or packages such as MediatR. A small program can start as a single project with folders for the layers, and split later when it needs to.

### Example code

```csharp
using System.Reflection;
using System.Runtime.CompilerServices;
using CleanArchitecture.Application;
using CleanArchitecture.Domain;
using CleanArchitecture.Infrastructure;
using CleanArchitecture.Presentation;

// ===== 組合根（composition root）：整個程式唯一知道「介面要配哪個實作」的地方 =====
IOrderRepository repository = new InMemoryOrderRepository();
INotifier notifier = new ConsoleNotifier();
CreateOrderHandler handler = new CreateOrderHandler(repository, notifier);
OrdersController controller = new OrdersController(handler);

// 模擬外面送進來的請求
Console.WriteLine(controller.Post("小明", "鍵盤", 2, 1500m));
Console.WriteLine(controller.Post("小華", "滑鼠", 0, 500m));   // 數量 0：Domain 的規則擋下來

// 換掉基礎設施：測試時用假的通知器，Application 和 Domain 一行都不用改
FakeNotifier fake = new FakeNotifier();
OrdersController testController = new OrdersController(new CreateOrderHandler(new InMemoryOrderRepository(), fake));
testController.Post("測試", "螢幕", 1, 4200m);
Console.WriteLine($"假通知器收到：{fake.Messages[0]}");

// 依賴方向檢查：用反射列出每一層的型別用到了哪些層
Console.WriteLine("== 各層依賴的其他層 ==");
foreach (string layer in new[] { "Domain", "Application", "Infrastructure", "Presentation" })
{
    IEnumerable<string> uses = DependencyChecker.LayersUsedBy("CleanArchitecture", layer);
    Console.WriteLine($"{layer,-14} → {(uses.Any() ? string.Join(", ", uses) : "（無）")}");
}

// ===== 最內層：Domain，只有商業規則，不認得任何外層 =====
namespace CleanArchitecture.Domain
{
    public class Order
    {
        public Guid Id { get; } = Guid.NewGuid();
        public string CustomerName { get; }
        public string ProductName { get; }
        public int Quantity { get; }
        public decimal UnitPrice { get; }
        public decimal Total => Quantity * UnitPrice;

        public Order(string customerName, string productName, int quantity, decimal unitPrice)
        {
            if (quantity <= 0)
            {
                throw new ArgumentException("數量必須大於 0");   // 規則寫在 Domain，誰建立訂單都逃不掉
            }
            CustomerName = customerName;
            ProductName = productName;
            Quantity = quantity;
            UnitPrice = unitPrice;
        }
    }
}

// ===== Application：使用案例（use case），定義需要外面提供的介面 =====
namespace CleanArchitecture.Application
{
    using CleanArchitecture.Domain;

    public interface IOrderRepository       // 介面放在內層，實作放在外層：依賴反轉
    {
        void Add(Order order);
    }

    public interface INotifier
    {
        void Notify(string message);
    }

    public record CreateOrderCommand(string CustomerName, string ProductName, int Quantity, decimal UnitPrice);

    public class CreateOrderHandler(IOrderRepository repository, INotifier notifier)
    {
        public Guid Handle(CreateOrderCommand command)
        {
            Order order = new Order(command.CustomerName, command.ProductName, command.Quantity, command.UnitPrice);
            repository.Add(order);
            notifier.Notify($"{order.CustomerName} 的訂單成立，金額 {order.Total:N0}");
            return order.Id;
        }
    }
}

// ===== Infrastructure：資料庫、寄信等技術細節，實作 Application 定義的介面 =====
namespace CleanArchitecture.Infrastructure
{
    using CleanArchitecture.Application;
    using CleanArchitecture.Domain;

    public class InMemoryOrderRepository : IOrderRepository
    {
        private readonly Dictionary<Guid, Order> _orders = [];   // 真實專案會換成 EF Core 的 DbContext

        public void Add(Order order) => _orders[order.Id] = order;
    }

    public class ConsoleNotifier : INotifier
    {
        public void Notify(string message) => Console.WriteLine($"[通知] {message}");
    }

    public class FakeNotifier : INotifier
    {
        public List<string> Messages { get; } = [];
        public void Notify(string message) => Messages.Add(message);
    }
}

// ===== Presentation：把外面的輸入轉成命令，再把結果轉成回應 =====
namespace CleanArchitecture.Presentation
{
    using CleanArchitecture.Application;

    public class OrdersController(CreateOrderHandler handler)
    {
        public string Post(string customer, string product, int quantity, decimal unitPrice)
        {
            try
            {
                handler.Handle(new CreateOrderCommand(customer, product, quantity, unitPrice));
                return $"201 Created：{customer} 的訂單已建立";
            }
            catch (ArgumentException ex)
            {
                return $"400 Bad Request：{ex.Message}";
            }
        }
    }
}

// ===== 只是輔助工具，不屬於任何一層 =====
static class DependencyChecker
{
    // 找出某一層的型別在欄位、屬性、建構函式與方法上用到了哪些其他層
    public static IEnumerable<string> LayersUsedBy(string root, string layer)
    {
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
                               | BindingFlags.Static | BindingFlags.DeclaredOnly;

        IEnumerable<Type> types = typeof(DependencyChecker).Assembly.GetTypes()
            .Where(t => t.Namespace == $"{root}.{layer}" && !t.IsDefined(typeof(CompilerGeneratedAttribute)));

        IEnumerable<Type> used = types.SelectMany(t =>
            t.GetInterfaces()                                           // 實作的介面也算依賴
             .Concat(t.GetFields(all).Select(f => f.FieldType))
             .Concat(t.GetProperties(all).Select(p => p.PropertyType))
             .Concat(t.GetConstructors(all).SelectMany(c => c.GetParameters()).Select(p => p.ParameterType))
             .Concat(t.GetMethods(all).SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType))));

        return used.SelectMany(Expand)
            .Select(t => t.Namespace ?? "")
            .Where(ns => ns.StartsWith(root + ".") && ns != $"{root}.{layer}")
            .Select(ns => ns[(root.Length + 1)..])
            .Distinct()
            .Order();
    }

    // List<Order> 這種泛型型別，也要算進 Order
    private static IEnumerable<Type> Expand(Type type)
    {
        yield return type;
        foreach (Type arg in type.GetGenericArguments())
        {
            foreach (Type inner in Expand(arg))
            {
                yield return inner;
            }
        }
    }
}
```

Output:

```
[通知] 小明 的訂單成立，金額 3,000
201 Created：小明 的訂單已建立
400 Bad Request：數量必須大於 0
假通知器收到：測試 的訂單成立，金額 4,200
== 各層依賴的其他層 ==
Domain         → （無）
Application    → Domain
Infrastructure → Application, Domain
Presentation   → Application
```

The output is in Traditional Chinese. The first four lines are the notification, a successful order, an order rejected by the Domain rule "quantity must be greater than 0", and the message captured by the fake notifier; the rest lists the layers each layer depends on.

### C# version notes

- **Namespaces (C# 1.0)**: the example separates the layers with `namespace CleanArchitecture.Domain { ... }`. A file with top-level statements can't use a file-scoped namespace (`namespace X;`, C# 10), so the braces form is used here; in a real project with one class per file, file-scoped namespaces are the usual choice.
- **Records (C# 9)**: `CreateOrderCommand` only carries data, so it's a one-line record.
- **Primary constructors (C# 12)**: `class CreateOrderHandler(IOrderRepository repository, INotifier notifier)` is the shortest way to receive dependencies.
- **Collection expressions (C# 12)**: `Dictionary<Guid, Order> _orders = [];`.
- **The range operator (C# 8)**: `ns[(root.Length + 1)..]` takes a string from a position to the end.

For records and ranges see [Chapter 22](../../03-whats-new/22-csharp-versions-7-to-10/README.md); for primary constructors and collection expressions see [Chapter 23](../../03-whats-new/23-csharp-versions-11-to-15/README.md).

### Common mistakes

- **Domain referencing infrastructure**: database-specific attributes on entities, or a `DbContext` inside Domain, tie the business rules to the database. Domain should contain plain C# classes only.
- **Presentation `new`ing Infrastructure classes**: writing `new SqlOrderRepository()` in a controller bypasses Application and can't be swapped out. Only the composition root should know the implementations.
- **Business rules in controllers or repositories**: "quantity must be greater than 0" belongs in Domain; otherwise a different entry point (a batch import, say) skips the check.
- **An interface for every class and a project for every layer, no matter what**: interfaces exist for dependencies you need to replace or isolate; not every class needs one. A small program forced into four full layers often means touching four places for one feature.
- **Thinking four folders make it Clean Architecture**: what matters is dependency direction. If the folders are in place but Application still references Infrastructure directly, it's just traditional layering under a new name (see [Chapter 19](../19-architecture-comparison/README.md)).

### Sources and further reading

- [Microsoft Learn: Common web application architectures](https://learn.microsoft.com/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) (traditional layers and Clean Architecture, the Application Core and the composition root)
- [Microsoft Learn: Architectural principles](https://learn.microsoft.com/dotnet/architecture/modern-web-apps-azure/architectural-principles) (separation of concerns, dependency inversion, explicit dependencies)
- [Milan Jovanović: Clean Architecture in .NET: The Complete Guide](https://milanjovanovic.tech/blog/clean-architecture-dotnet) (the four layers, the dependency rule, when it's a poor fit)

All links were opened and checked on 2026-12-21.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 02-fundamentals/16-clean-architecture
dotnet run
```

---

[← Previous](../15-three-tier-architecture/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../17-ddd-domain-model/README.md)
