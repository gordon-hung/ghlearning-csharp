# Chapter 11: Three-tier architecture

English ｜ [繁體中文](README.zh-TW.md)

Three-tier architecture splits a program into a presentation layer, a business logic layer and a data access layer, and each layer only calls the one below it. It's the earliest and most widespread way to layer a program, and the architectures in the following chapters grew out of it.

### At a glance

- What each of the three layers is for: presentation (UI), business logic (BLL), data access (DAL)
- Dependency direction: upper layers depend on lower layers, and only on the next one down
- The difference between a layer and a tier
- Benefits: separation of concerns, reuse, easy to pick up
- Costs: business logic tied to data access, lower-layer types leaking upward, tests that need a database
- Why it evolved into Clean Architecture

### Concepts

**Analogy:** a restaurant's dining room, kitchen and storeroom. Customers only order from the dining room (presentation); the dining room passes the order to the kitchen (business logic), which decides how to make it and whether it can; when it needs ingredients, the kitchen goes to the storeroom (data access). The dining room staff never walk into the storeroom themselves, and the storeroom doesn't care how the food is cooked.

#### What each layer is for

| Layer | What goes in it | Types in the example |
| --- | --- | --- |
| Presentation (UI) | takes input and shows results: web pages, desktop windows or API endpoints | `OrderPage` |
| Business Logic Layer (BLL) | business rules and flow: the quantity must be 1 to 10, the steps for creating an order | `OrderService` |
| Data Access Layer (DAL) | talks to the database: inserts and queries | `SqlOrderDal`, `OrderRow` |

The rule: the presentation layer only calls the business logic layer, and only the business logic layer calls the data access layer; presentation may not skip the business logic and go straight to the database. In the example, "quantity 0" is rejected in the business logic layer and never reaches the database.

#### Layers and tiers

A **layer** is a logical grouping of code; a **tier** is where things are physically deployed, such as a web server, an application server and a database server on separate machines. A three-layer program can run on a single machine, and often does. This chapter is about how the code is layered, not how the machines are arranged.

#### Dependency direction: top-down

At the end, the example uses reflection (see [Chapter 23](../../07-advanced-topics/23-reflection-and-attributes/README.md)) to list which layers each layer uses:

```
Presentation   → BusinessLogic, DataAccess
BusinessLogic  → DataAccess
DataAccess     → （無）
```

（無） means "none". Dependencies point downward: `OrderService` does `new SqlOrderDal()` directly. That causes two problems:

1. **The most important code, the business logic, depends on the data-access details that change most often.** When the database or a table changes, the business logic layer has to change too.
2. **Lower-layer types leak upward.** `GetOrders()` returns the data access layer's `OrderRow` directly, and to display it the presentation layer has to know `OrderRow` as well, which is why the check shows `Presentation → DataAccess`. The promise that "presentation never touches data access" is already broken.

#### Benefits

- **Separation of concerns**: screens, rules and the database each have a fixed place, so things are easy to find even as the program grows.
- **Reuse**: data access is concentrated in `SqlOrderDal`, which both order creation and the order list use, instead of writing SQL in several places.
- **Limiting who talks to whom**: each layer only deals with its neighbor, so a change to one layer affects less.
- **Easy to pick up**: the idea is intuitive, it's the first kind of layering most people meet, and it's enough for simple programs.

#### Costs

- **The business logic can't be tested on its own.** The example takes the database offline: all we want to confirm is the rule "a quantity of 3 is valid", yet `OrderService` fails because it always calls the real database. Testing the rule means setting up a test database.
- **Switching databases hurts.** `OrderService` knows the concrete class `SqlOrderDal`, so moving to another kind of storage means changing the business logic layer too.
- **Rules drift.** Rules belong in the BLL, but for convenience people often put them in SQL stored procedures or in the UI, and eventually nobody can say where a rule actually lives.

#### Why it evolved into Clean Architecture

The root of the problem is "business logic depends on data access". Applying the dependency inversion principle from [Chapter 10](../10-solid-principles/README.md) fixes it:

1. Define an interface, `IOrderRepository`, in the business logic layer, stating "I need something that can add and query orders".
2. The data access layer implements that interface.
3. The business logic layer only knows the interface, and the program's startup code decides which implementation to use.

The dependency direction flips from "business logic → data access" to "data access → business logic": the business logic depends on no technical details, can be tested on its own, and the database can be replaced. Push that idea across the whole program, so that every dependency points at the business rules in the center, and you get Clean Architecture in [Chapter 12](../12-clean-architecture/README.md). Microsoft's architecture guide describes the relationship the same way: the drawback of traditional N-layer is that compile-time dependencies run from top to bottom, and the dependency inversion principle addresses it.

### Example code

```csharp
using System.Reflection;
using System.Runtime.CompilerServices;
using ThreeTier.BusinessLogic;
using ThreeTier.DataAccess;
using ThreeTier.Presentation;

// ---- 正常流程：展示層 → 商業邏輯層 → 資料存取層 ----
Console.WriteLine("== 建立訂單 ==");
OrderPage page = new OrderPage();
Console.WriteLine(page.Submit("小明", "鍵盤", 2, 1500m));
Console.WriteLine(page.Submit("小華", "滑鼠", 0, 500m));   // 商業規則擋下來，不會碰到資料庫

// ---- 好處：資料存取集中在一個地方，其他功能可以重複使用 ----
Console.WriteLine("== 訂單列表 ==");
page.ShowOrders();

// ---- 代價：商業邏輯直接依賴資料存取 ----
Console.WriteLine("== 資料庫連不上時 ==");
SqlOrderDal.Online = false;
try
{
    // 只是想確認「數量 3 是合法的」這條規則，卻因為資料庫掛了而失敗
    new OrderService().Create("小美", "螢幕", 3, 4200m);
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"商業邏輯層沒辦法單獨執行：{ex.Message}");
}

// ---- 依賴方向：上層依賴下層，而且資料存取層的型別一路漏到展示層 ----
Console.WriteLine("== 各層依賴的其他層 ==");
foreach (string layer in new[] { "Presentation", "BusinessLogic", "DataAccess" })
{
    IEnumerable<string> uses = DependencyChecker.LayersUsedBy("ThreeTier", layer);
    Console.WriteLine($"{layer,-14} → {(uses.Any() ? string.Join(", ", uses) : "（無）")}");
}

// ===== 最下層：資料存取層（DAL），負責和資料庫溝通 =====
namespace ThreeTier.DataAccess
{
    public record OrderRow(int Id, string Customer, string Product, int Quantity, decimal UnitPrice);

    public class SqlOrderDal
    {
        private static readonly List<OrderRow> Table = [];   // 模擬資料庫的 Orders 資料表
        public static bool Online { get; set; } = true;

        public int Insert(string customer, string product, int quantity, decimal unitPrice)
        {
            EnsureConnected();
            int id = Table.Count + 1;
            Table.Add(new OrderRow(id, customer, product, quantity, unitPrice));
            Console.WriteLine($"  [SQL] INSERT INTO Orders VALUES ({id}, '{customer}', '{product}', {quantity}, {unitPrice})");
            return id;
        }

        public List<OrderRow> SelectAll()
        {
            EnsureConnected();
            Console.WriteLine("  [SQL] SELECT * FROM Orders");
            return [.. Table];
        }

        private static void EnsureConnected()
        {
            if (!Online)
            {
                throw new InvalidOperationException("無法連線資料庫");
            }
        }
    }
}

// ===== 中間層：商業邏輯層（BLL），放規則與流程 =====
namespace ThreeTier.BusinessLogic
{
    using ThreeTier.DataAccess;

    public class OrderService
    {
        private readonly SqlOrderDal _dal = new SqlOrderDal();   // 直接 new 下層的具體類別

        public int Create(string customer, string product, int quantity, decimal unitPrice)
        {
            if (quantity is < 1 or > 10)
            {
                throw new ArgumentException("數量要在 1 到 10 之間");
            }
            return _dal.Insert(customer, product, quantity, unitPrice);
        }

        public List<OrderRow> GetOrders() => _dal.SelectAll();   // 直接把 DAL 的型別往上丟
    }
}

// ===== 最上層：展示層（UI），負責輸入和輸出 =====
namespace ThreeTier.Presentation
{
    using ThreeTier.BusinessLogic;
    using ThreeTier.DataAccess;

    public class OrderPage
    {
        private readonly OrderService _service = new OrderService();

        public string Submit(string customer, string product, int quantity, decimal unitPrice)
        {
            try
            {
                int id = _service.Create(customer, product, quantity, unitPrice);
                return $"訂單 #{id} 建立成功";
            }
            catch (ArgumentException ex)
            {
                return $"建立失敗：{ex.Message}";
            }
        }

        public void ShowOrders()
        {
            foreach (OrderRow row in _service.GetOrders())
            {
                Console.WriteLine(Format(row));
            }
        }

        private static string Format(OrderRow row) =>                 // 展示層也認得了 DAL 的 OrderRow
            $"#{row.Id} {row.Customer}：{row.Product} x{row.Quantity}";
    }
}

// ===== 只是輔助工具，不屬於任何一層（和第 12 章相同的依賴檢查）=====
static class DependencyChecker
{
    public static IEnumerable<string> LayersUsedBy(string root, string layer)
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
== 建立訂單 ==
  [SQL] INSERT INTO Orders VALUES (1, '小明', '鍵盤', 2, 1500)
訂單 #1 建立成功
建立失敗：數量要在 1 到 10 之間
== 訂單列表 ==
  [SQL] SELECT * FROM Orders
#1 小明：鍵盤 x2
== 資料庫連不上時 ==
商業邏輯層沒辦法單獨執行：無法連線資料庫
== 各層依賴的其他層 ==
Presentation   → BusinessLogic, DataAccess
BusinessLogic  → DataAccess
DataAccess     → （無）
```

The output is in Traditional Chinese. In order: order #1 is created with an SQL INSERT, an order with quantity 0 is rejected by the business rule (quantity must be 1 to 10), the order list runs an SQL SELECT, then with the database offline the business logic layer can't run on its own ("cannot connect to the database"), and finally each layer's dependencies are listed.

### C# version notes

- **Namespaces (C# 1.0)**: the example uses three namespaces, `ThreeTier.Presentation`, `ThreeTier.BusinessLogic` and `ThreeTier.DataAccess`, for the three layers. Real projects usually make each layer its own project (`.csproj`).
- **Records (C# 9)**: `OrderRow` is a one-line record representing a table row.
- **Relational and logical patterns (C# 9)**: `quantity is < 1 or > 10`.
- **Collection expressions and spread (C# 12)**: `return [.. Table];` returns a copy of the list, so callers can't modify the "table".

For records and patterns see [Chapter 18](../../03-whats-new/18-csharp-versions-7-to-10/README.md); for collection expressions see [Chapter 19](../../03-whats-new/19-csharp-versions-11-to-15/README.md).

### Common mistakes

- **Presentation accessing the database directly**: writing SQL in a screen, or `new SqlOrderDal()` there, skips the business logic layer, so rules can be bypassed.
- **Passing data-access types all the way up**: when the BLL returns DAL rows, the UI is tied to the table's columns, and changing a column means changing the screen. Have the BLL return types it defines itself.
- **A business logic layer that only passes things along**: if every BLL method just calls the DAL and the rules live in the UI or stored procedures, the layering is only for show.
- **Thinking three projects are enough**: after splitting into layers, the dependency is still "business logic depends on data access", so the testing and replacement problems remain. When that hurts, switch to dependency inversion; see [Chapter 12](../12-clean-architecture/README.md).
- **Confusing layers with machines**: three layers don't mean three servers; those are separate decisions.

### Sources and further reading

- [Microsoft Learn: Common web application architectures](https://learn.microsoft.com/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) (what layers are, traditional "N-layer" architecture applications, layers versus tiers, the drawback of top-down dependencies)
- [Microsoft Learn: Architectural principles](https://learn.microsoft.com/dotnet/architecture/modern-web-apps-azure/architectural-principles) (separation of concerns, encapsulation, the dependency inversion principle)

All links were opened and checked on 2026-12-21.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 02-fundamentals/11-three-tier-architecture
dotnet run
```

---

[← Previous](../10-solid-principles/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../12-clean-architecture/README.md)
