# Chapter 15: Comparing the architectures

English ｜ [繁體中文](README.zh-TW.md)

Traditional layering, Clean Architecture, DDD and Vertical Slice are often compared side by side, but they don't answer the same question: traditional layering, Clean Architecture and Vertical Slice are about how to divide the code, while DDD is about how to model the business logic, so DDD can be combined with any of them.

### At a glance

- Separating the two questions: how to divide the code, and how to model the business logic
- Traditional layering: layers by technology, dependencies pointing downward, business logic depending on data access
- Clean Architecture: dependencies point inward, and the business rules depend on no technical details
- Vertical Slice: grouping by feature, with each feature's code kept together
- DDD: rules live on the objects, and fit into any way of dividing the code
- A comparison of dependency direction, benefits, costs and where each fits
- How to choose

### Concepts

**Analogy:** when you build a house, "how to lay out the rooms" (where the living room, kitchen and bedrooms go) and "how to design the furniture" (how many shelves a cabinet has, how the drawers open) are two separate decisions. Traditional layering, Clean Architecture and Vertical Slice are three ways to lay out the rooms; DDD is a way to design the furniture, and it fits in any layout.

#### Two different questions

| Question | Approaches | What it decides |
| --- | --- | --- |
| How to divide the code | traditional layering, Clean Architecture, Vertical Slice | how code is grouped and who may depend on whom |
| How to model the business logic | DDD (the domain model) | where the rules live and how objects protect their own state |

Even the ways of dividing code aren't fully exclusive: Clean Architecture governs **dependency direction** and Vertical Slice governs **grouping**, so you can organize features as slices while keeping dependencies pointing inward. The example's `Combined` namespace does exactly that.

#### Traditional layering (three-tier architecture)

UI → business logic layer (BLL) → data access layer (DAL), with dependencies pointing downward ([Chapter 11](../11-three-tier-architecture/README.md)). The example's dependency check shows `Bll → Dal`: the business logic does `new SqlOrderDal()` directly, so testing the "quantity 1 to 10" rule means running the database too, and the example really prints the SQL. It's simple and familiar, but as the program grows the business rules get tied to database details.

#### Clean Architecture

It reverses the dependencies: the business rules sit in the innermost layer, and data access implements interfaces defined further in ([Chapter 12](../12-clean-architecture/README.md)). The example's check shows `Infrastructure → Domain` and `Domain → （無）` ("none"): every arrow points inward.

#### Vertical Slice

Grouping by feature, with one feature's code kept together from request to data access ([Chapter 14](../14-vertical-slice-architecture/README.md)). In the example, `Combined.Features.CreateOrder` is a slice: it uses Domain's `Order` and `IOrderRepository`, and doesn't know about Infrastructure.

#### DDD

The rules live on the objects ([Chapter 13](../13-ddd-domain-model/README.md)). The example's `Combined.Domain.Order` can only be created through `Order.Create()`, which checks "quantity 1 to 10" itself; whichever slice or entry point creates an order, it can't skip that rule.

#### Comparison table

| | Traditional layering | Clean Architecture | Vertical Slice | DDD |
| --- | --- | --- | --- | --- |
| Question it answers | how to divide the code | how to divide the code (dependency direction) | how to divide the code (grouping) | how to model the business logic |
| Dependency direction | top-down; business logic depends on data access | inward; the core depends on no other layer | slices depend on shared data access and the domain model, not on each other | the domain model doesn't depend on infrastructure (usually combined with Clean's dependency direction) |
| Benefits | simple, familiar, quick to start | business rules are easy to test, infrastructure is easy to swap, the core stays stable | changing a feature means looking in one place; new features don't touch old code | rules are in one place and can't be bypassed; code and business share one vocabulary |
| Costs | rules tied to database details; tests need the database | more interfaces and projects; even a simple feature passes through several layers | possible duplication between slices; needs team conventions; rules can get scattered | needs business experts to work with; high design cost; no payoff for simple data |
| Fits | small, short-lived, CRUD-heavy programs | long-lived systems with many rules, where the database or external services may change | many independent features that are added and changed often | complex domains that keep changing and where mistakes have real consequences |

#### How to choose

1. **Start with how complex the business rules are.** A CRUD app that just stores data doesn't need DDD; simple layering or slices are enough. Only rules that are complex and keep changing justify investing in a domain model.
2. **Then decide how to divide the code.** For systems with many features added one at a time (most web APIs), organizing features as vertical slices comes naturally. When the core must be strictly separated from infrastructure, or is shared by several entry points, make dependencies point inward (Clean Architecture).
3. **You can use both.** A common combination: organize features as slices, keep complex rules in a domain model that doesn't depend on infrastructure, and let simple features access data directly. That's the example's `Combined`.
4. **Start simple and evolve as pain appears.** Begin with one project and folders, and adjust when you actually hit "one change touches many places", "rules get bypassed" or "tests need the database". Bringing in a full architecture too early usually costs more than it gives.

None of these are all-or-nothing rules; they're tools for changing less code when requirements change, and the SOLID principles in [Chapter 10](../10-solid-principles/README.md) are their common foundation.

### Example code

```csharp
using System.Reflection;
using System.Runtime.CompilerServices;

// 同一個需求「建立訂單（數量 1 到 10）」，用兩種切法各寫一次

// ---- 傳統分層：UI → 商業邏輯層（BLL）→ 資料存取層（DAL）----
Console.WriteLine("== 傳統分層 ==");
Layered.Ui.OrderPage page = new Layered.Ui.OrderPage();
Console.WriteLine(page.Submit("小明", 2));
Console.WriteLine(page.Submit("小華", 0));

// ---- 組合：Vertical Slice 切功能 + Clean Architecture 的依賴方向 + DDD 的聚合 ----
Console.WriteLine("== Vertical Slice + Clean + DDD ==");
Combined.Infrastructure.InMemoryOrderRepository repository = new Combined.Infrastructure.InMemoryOrderRepository();
Console.WriteLine(Combined.Features.CreateOrder.Endpoint(repository, new("小明", 2)));
Console.WriteLine(Combined.Features.CreateOrder.Endpoint(repository, new("小華", 0)));

// ---- 依賴方向：用反射列出每一層用到了哪些層 ----
Console.WriteLine("== 依賴方向 ==");
foreach (string layer in new[] { "Ui", "Bll", "Dal" })
{
    DependencyChecker.Print("Layered", layer);
}
foreach (string layer in new[] { "Domain", "Features", "Infrastructure" })
{
    DependencyChecker.Print("Combined", layer);
}

// ===== 傳統分層：依賴由上往下，商業邏輯依賴資料存取 =====
namespace Layered.Dal
{
    public record OrderRow(string Customer, int Quantity);

    public class SqlOrderDal
    {
        public void Insert(OrderRow row) => Console.WriteLine($"  [SQL] INSERT 訂單：{row.Customer} x{row.Quantity}");
    }
}

namespace Layered.Bll
{
    using Layered.Dal;

    public class OrderBll
    {
        private readonly SqlOrderDal _dal = new SqlOrderDal();   // 直接依賴具體的資料存取類別

        public bool Create(string customer, int quantity)
        {
            if (quantity is < 1 or > 10)
            {
                return false;
            }
            _dal.Insert(new OrderRow(customer, quantity));        // 要測這段規則，就得連資料庫一起測
            return true;
        }
    }
}

namespace Layered.Ui
{
    using Layered.Bll;

    public class OrderPage
    {
        private readonly OrderBll _bll = new OrderBll();

        public string Submit(string customer, int quantity) =>
            _bll.Create(customer, quantity) ? $"{customer} 下單成功" : $"{customer} 下單失敗：數量不對";
    }
}

// ===== 組合：Domain 在最內層，什麼都不依賴 =====
namespace Combined.Domain
{
    public class Order
    {
        public string Customer { get; }
        public int Quantity { get; }

        private Order(string customer, int quantity)
        {
            Customer = customer;
            Quantity = quantity;
        }

        public static Order Create(string customer, int quantity)   // DDD：規則寫在物件裡
        {
            if (quantity is < 1 or > 10)
            {
                throw new ArgumentException("數量要在 1 到 10 之間");
            }
            return new Order(customer, quantity);
        }
    }

    public interface IOrderRepository                              // Clean：介面在內層
    {
        void Add(Order order);
    }
}

// 功能切片：一個功能的請求、驗證、處理放在一起，只依賴 Domain
namespace Combined.Features
{
    using Combined.Domain;

    public static class CreateOrder
    {
        public record Request(string Customer, int Quantity);

        public static string Endpoint(IOrderRepository repository, Request request)
        {
            try
            {
                Order order = Order.Create(request.Customer, request.Quantity);
                repository.Add(order);
                return $"{order.Customer} 下單成功";
            }
            catch (ArgumentException ex)
            {
                return $"{request.Customer} 下單失敗：{ex.Message}";
            }
        }
    }
}

// 基礎設施：實作內層的介面，可以隨時換掉
namespace Combined.Infrastructure
{
    using Combined.Domain;

    public class InMemoryOrderRepository : IOrderRepository
    {
        private readonly List<Order> _orders = [];

        public void Add(Order order)
        {
            _orders.Add(order);
            Console.WriteLine($"  [儲存庫] 新增訂單：{order.Customer} x{order.Quantity}");
        }
    }
}

// ===== 輔助工具：和第 12 章相同的依賴檢查 =====
static class DependencyChecker
{
    public static void Print(string root, string layer)
    {
        IEnumerable<string> uses = LayersUsedBy(root, layer);
        Console.WriteLine($"{root + "." + layer,-24} → {(uses.Any() ? string.Join(", ", uses) : "（無）")}");
    }

    private static IEnumerable<string> LayersUsedBy(string root, string layer)
    {
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
                               | BindingFlags.Static | BindingFlags.DeclaredOnly;

        IEnumerable<Type> types = typeof(DependencyChecker).Assembly.GetTypes()
            .Where(t => t.Namespace == $"{root}.{layer}" && !t.IsDefined(typeof(CompilerGeneratedAttribute)));

        IEnumerable<Type> used = types.SelectMany(t =>
            t.GetInterfaces()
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
== 傳統分層 ==
  [SQL] INSERT 訂單：小明 x2
小明 下單成功
小華 下單失敗：數量不對
== Vertical Slice + Clean + DDD ==
  [儲存庫] 新增訂單：小明 x2
小明 下單成功
小華 下單失敗：數量要在 1 到 10 之間
== 依賴方向 ==
Layered.Ui               → Bll
Layered.Bll              → Dal
Layered.Dal              → （無）
Combined.Domain          → （無）
Combined.Features        → Domain
Combined.Infrastructure  → Domain
```

The output is in Traditional Chinese. Both versions accept 小明's order of 2 and reject 小華's order of 0; the traditional version goes through SQL, the combined version through the repository. The last section lists each layer's dependencies, where （無） means "none".

### C# version notes

- **Namespaces (C# 1.0)**: the example uses two groups of namespaces, `Layered.*` and `Combined.*`, to put two architectures side by side in one project.
- **Target-typed `new` (C# 9)**: in `CreateOrder.Endpoint(repository, new("小明", 2))`, the compiler infers from the parameter type that a `Request` is being created.
- **Relational and logical patterns (C# 9)**: `quantity is < 1 or > 10`.
- **Collection expressions (C# 12)**: `List<Order> _orders = [];`.

For target-typed `new` and patterns see [Chapter 18](../../03-whats-new/18-csharp-versions-7-to-10/README.md); for collection expressions see [Chapter 19](../../03-whats-new/19-csharp-versions-11-to-15/README.md).

### Common mistakes

- **Treating DDD as a folder structure**: a `Domain` folder whose entities are still only `get; set;`, with the rules in services, isn't DDD. DDD is about where the rules live.
- **Thinking you must pick either Clean Architecture or Vertical Slice**: one governs dependency direction and the other grouping, so they can be used together.
- **Renaming without changing the dependencies**: renaming `Bll` to `Application` and `Dal` to `Infrastructure` while `Application` still `new`s data-access classes is still traditional layering. Check the direction with a dependency check like the example's, or with architecture tests.
- **Starting with the most complete architecture**: splitting a small program into four projects, giving every class an interface and wrapping every feature in aggregates and domain events costs far more than it gives.
- **Uniformity for its own sake**: in one system it's normal for complex features to use a domain model while simple features access data directly; not every feature has to look the same.

### Sources and further reading

- [Microsoft Learn: Common web application architectures](https://learn.microsoft.com/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) (the drawbacks of traditional N-layer, Clean Architecture's dependency direction)
- [Microsoft Learn: Implement a microservice domain model with .NET](https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/net-core-microservice-domain-model) (domain models and aggregate roots)
- [Milan Jovanović: Clean Architecture in .NET: The Complete Guide](https://milanjovanovic.tech/blog/clean-architecture-dotnet) (when it fits and when it doesn't)
- [Milan Jovanović: Domain-Driven Design in .NET: Getting Started](https://milanjovanovic.tech/blog/domain-driven-design-dotnet-getting-started) (three questions for deciding whether DDD is worth it)
- [Milan Jovanović: Vertical Slice Architecture in .NET: The Complete Guide](https://milanjovanovic.tech/blog/vertical-slice-architecture-dotnet) (slices handle grouping, Clean Architecture handles dependency direction, and the two combine)

The comparison table and the recommendations are a summary drawn from the sources above, not quoted from any one of them. All links were opened and checked on 2026-12-21.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 02-fundamentals/15-architecture-comparison
dotnet run
```

---

[← Previous](../14-vertical-slice-architecture/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../16-exception-handling/README.md)
