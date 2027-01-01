# Chapter 17: The DDD domain model

English ｜ [繁體中文](README.zh-TW.md)

Domain-Driven Design (DDD) says the code should express business concepts and rules directly: the rules live on the objects themselves, not scattered across services, so an object can never get into an invalid state.

### At a glance

- The ubiquitous language: code uses the same words as the business people
- Anemic and rich models: objects that only hold data, and objects that protect their own rules
- Value objects: no identity, compared by value, immutable
- Entities: have an identity (an Id); their contents change but they stay the same entity
- Aggregates and aggregate roots: a group of objects that must stay consistent together, with every change going through the root
- Domain events: recording "what happened" so other parts can react
- Repositories: loading and saving one aggregate at a time
- When DDD is worth it

### Concepts

**Analogy:** a bank passbook isn't a blank sheet anyone can write on. You can't just change the balance to a million; you can only "deposit" and "withdraw", and the bank checks the balance before a withdrawal. The rules travel with the passbook: whichever branch you visit, ATM or counter, they apply the same way. DDD wants objects in a program to work like this: offer only meaningful operations, and have each operation check its own rules.

DDD has two parts. **Strategic design** handles the big questions: which areas the business divides into (bounded contexts) and what words mean inside each one. The same "product" is a name and a price in the ordering system, but stock levels and shelf locations in the warehouse system, and each keeps its own model. **Tactical design** handles how to write the code inside one area: the entities, value objects, aggregates and domain events of this chapter. The tactical patterns are just tools; getting the areas and the vocabulary right is worth more.

#### The ubiquitous language

If the business people say "place an order" and "cancel an order", the code says `Place()` and `Cancel()`, not `SetStatus(2)`. With the same words on both sides, business people can follow what the code does, and developers can turn requirements straight into code.

#### Violation → improvement: anemic and rich models

`AnemicOrder` is a bag of `get; set;` properties, and the rules depend on services outside checking them. Forget the check in one place and you get an order that's "placed with no items" or has a negative total, as the first part of the example shows. An object with data but no behavior is an **anemic model**.

The improved `Order` is a **rich model**:

- Properties are read-only or `private set`, so outside code can't change the state directly.
- The items are exposed as `IReadOnlyList<OrderLine>`, so outside code has no `Add`; it has to call `AddLine()`.
- Every operation checks its own rules: a placed order can't be changed, at most 10 of one item, an order with no items can't be placed, only a placed order can be cancelled. A broken rule throws a `DomainException`.
- The constructor is `private`; the only way to create one is `Order.Create()`.

#### Value objects

`Money` is a value object:

- **No identity**: two "100 TWD" values are equal, and it doesn't matter which one you have. The example uses a record, so `==` compares all the values.
- **Immutable**: the properties only have `get`; "adding money" creates a new `Money` instead of changing the old one.
- **Validated on creation**: a negative amount can't be created, and adding different currencies is rejected. Any `Money` you're holding is guaranteed valid, so callers don't need to check it again.

Concepts defined only by their contents, such as addresses, date ranges and email addresses, make good value objects, instead of passing raw `decimal` and `string` values around.

#### Entities

`Order` and `OrderLine` are entities: they have their own `Id`, and their contents (status, quantity) change while they stay the same entity. That's why the `Entity` base class overrides `Equals` to compare by `Id`: the order loaded from the repository is the same order, while a new order for the same customer is a different order even if the contents match.

#### Aggregates and aggregate roots

An **aggregate** is a group of objects that must stay consistent together, such as an order and its lines. The **aggregate root** is the group's only entry point:

- Outside code only gets an `Order`. `OrderLine`'s constructor is `internal`, so nobody else can `new` one and slip it in.
- When the same product is added again, `AddLine()` merges the quantities and checks the merged total against the limit. If outside code could change `Lines` directly, that rule couldn't hold.
- One transaction changes one aggregate, and repositories work per aggregate: there's an `IOrderRepository`, but no `IOrderLineRepository`.

Draw aggregate boundaries around the rules that must hold together, not around the database's foreign keys. A large aggregate makes every load and every concurrency conflict more expensive.

#### Domain events

When `Place()` succeeds, the order records an `OrderPlaced` event in its own list, but doesn't send any email itself. After the application layer's `PlaceOrderService` saves the order, it hands the events to handlers (send a confirmation email, notify the warehouse). This way:

- The domain model doesn't need to know about email or the warehouse.
- Adding "something to do after an order is placed" means adding a handler, without changing `Order`.

A warning: the events only exist in memory. If the program crashes after saving but before the events are sent, they're lost. Real systems often use the outbox pattern: write the events to the database in the same transaction as the data, and let a background process send them.

#### Repositories

`IOrderRepository` is defined in the domain layer and its implementation, `InMemoryOrderRepository`, lives in the infrastructure layer: the dependency inversion from [Chapter 16](../16-clean-architecture/README.md). The domain model is plain C# with no dependency on Entity Framework Core or any other data-access framework. EF Core can map data to private fields, so you don't need public setters just to save an object.

#### When DDD is worth it

DDD takes real effort and suits domains with complex business rules. Ask three questions: are the rules complex enough that mistakes have real consequences? Are there business experts who can explain them? Will the domain keep changing significantly? Only if all three answers are yes is it worth the investment. For a CRUD app that just stores data and reads it back, DDD is over-engineering.

### Example code

```csharp
using Ordering.Application;
using Ordering.Domain;
using Ordering.Infrastructure;

// ---- 違反：貧血模型（anemic model），規則散在外面，誰都能繞過 ----
Console.WriteLine("== 貧血模型 ==");
AnemicOrder anemic = new AnemicOrder();
anemic.Status = "Placed";                                  // 沒有任何商品就直接下單，沒人擋
anemic.Total = -100m;                                      // 金額也能隨便改
Console.WriteLine($"狀態 {anemic.Status}，商品 {anemic.Lines.Count} 項，金額 {anemic.Total}");

// ---- 值物件：用「值」比較，建立時就驗證 ----
Console.WriteLine("== 值物件 ==");
Money a = new Money(100m, "TWD");
Money b = new Money(100m, "TWD");
Console.WriteLine($"兩個 100 TWD 相等？{a == b}");
Console.WriteLine($"相加：{a + b}");
TryRun(() => new Money(-1m, "TWD"));
TryRun(() => _ = a + new Money(5m, "USD"));

// ---- 聚合根：所有修改都要經過 Order 的方法 ----
Console.WriteLine("== 聚合根 ==");
Order order = Order.Create("小明");
order.AddLine("鍵盤", new Money(1500m, "TWD"), 1);
order.AddLine("鍵盤", new Money(1500m, "TWD"), 1);         // 同一個商品：合併成數量 2
order.AddLine("滑鼠", new Money(500m, "TWD"), 3);
foreach (OrderLine line in order.Lines)
{
    Console.WriteLine($"  {line.ProductName} x{line.Quantity} = {line.Subtotal}");
}
Console.WriteLine($"總計 {order.Total}");

TryRun(() => order.AddLine("螢幕", new Money(4200m, "TWD"), 11));   // 規則：單項最多 10 個
TryRun(() => Order.Create("小華").Place());                            // 規則：沒有商品不能下單

// ---- 領域事件：記下「發生了什麼事」，存檔後再交給處理器 ----
Console.WriteLine("== 領域事件 ==");
InMemoryOrderRepository repository = new InMemoryOrderRepository();
DomainEventDispatcher dispatcher = new DomainEventDispatcher();
PlaceOrderService service = new PlaceOrderService(repository, dispatcher);
service.Place(order);
TryRun(() => order.AddLine("耳機", new Money(900m, "TWD"), 1));       // 規則：下單後不能再改
order.Cancel();
service.Save(order);

// ---- 實體：用 Id 比較，不是用內容 ----
Console.WriteLine("== 實體 ==");
Order same = repository.Get(order.Id);
Order other = Order.Create("小明");
Console.WriteLine($"從儲存庫拿回來的是同一筆訂單？{same.Equals(order)}；同一位客戶的新訂單？{other.Equals(order)}");

static void TryRun(Action action)
{
    try
    {
        action();
    }
    catch (DomainException ex)
    {
        Console.WriteLine($"  規則擋下：{ex.Message}");
    }
}

// ===== 領域層：規則都寫在物件裡 =====
namespace Ordering.Domain
{
    public class DomainException(string message) : Exception(message);

    // 值物件：沒有身分，用全部的值比較；不可變，建立時就保證合法
    public record Money
    {
        public decimal Amount { get; }
        public string Currency { get; }

        public Money(decimal amount, string currency)
        {
            if (amount < 0)
            {
                throw new DomainException("金額不能是負數");
            }
            Amount = amount;
            Currency = currency;
        }

        public static Money operator +(Money left, Money right)
        {
            if (left.Currency != right.Currency)
            {
                throw new DomainException($"不同幣別不能相加：{left.Currency} 與 {right.Currency}");
            }
            return new Money(left.Amount + right.Amount, left.Currency);
        }

        public static Money operator *(Money money, int times) => new Money(money.Amount * times, money.Currency);

        public override string ToString() => $"{Amount:N0} {Currency}";
    }

    // 實體：有身分（Id），內容會變，但還是同一個
    public abstract class Entity
    {
        public Guid Id { get; } = Guid.NewGuid();

        public override bool Equals(object? obj) => obj is Entity other && other.GetType() == GetType() && other.Id == Id;
        public override int GetHashCode() => Id.GetHashCode();
    }

    public interface IDomainEvent;

    public record OrderPlaced(Guid OrderId, string CustomerName, Money Total) : IDomainEvent;
    public record OrderCancelled(Guid OrderId) : IDomainEvent;

    public enum OrderStatus { Draft, Placed, Cancelled }

    // 子實體：只能透過聚合根建立與修改
    public class OrderLine : Entity
    {
        public string ProductName { get; }
        public Money UnitPrice { get; }
        public int Quantity { get; private set; }
        public Money Subtotal => UnitPrice * Quantity;

        internal OrderLine(string productName, Money unitPrice, int quantity)
        {
            ProductName = productName;
            UnitPrice = unitPrice;
            Quantity = quantity;
        }

        internal void Increase(int quantity) => Quantity += quantity;
    }

    // 聚合根：外面只能拿到 Order，所有規則由它守住
    public class Order : Entity
    {
        private const int MaxQuantityPerLine = 10;
        private readonly List<OrderLine> _lines = [];
        private readonly List<IDomainEvent> _events = [];

        public string CustomerName { get; }
        public OrderStatus Status { get; private set; } = OrderStatus.Draft;
        public IReadOnlyList<OrderLine> Lines => _lines;              // 唯讀：不能從外面 Add
        public IReadOnlyList<IDomainEvent> DomainEvents => _events;
        public Money Total => _lines.Select(l => l.Subtotal).Aggregate(new Money(0m, "TWD"), (sum, m) => sum + m);

        private Order(string customerName)
        {
            CustomerName = customerName;
        }

        public static Order Create(string customerName) => new Order(customerName);

        public void AddLine(string productName, Money unitPrice, int quantity)
        {
            if (Status != OrderStatus.Draft)
            {
                throw new DomainException("訂單已送出，不能再修改");
            }
            OrderLine? existing = _lines.FirstOrDefault(l => l.ProductName == productName);
            int newQuantity = (existing?.Quantity ?? 0) + quantity;
            if (quantity <= 0 || newQuantity > MaxQuantityPerLine)
            {
                throw new DomainException($"{productName} 的數量要在 1 到 {MaxQuantityPerLine} 之間");
            }

            if (existing is null)
            {
                _lines.Add(new OrderLine(productName, unitPrice, quantity));
            }
            else
            {
                existing.Increase(quantity);
            }
        }

        public void Place()
        {
            if (_lines.Count == 0)
            {
                throw new DomainException("沒有商品的訂單不能送出");
            }
            Status = OrderStatus.Placed;
            _events.Add(new OrderPlaced(Id, CustomerName, Total));   // 只記下來，還沒送出去
        }

        public void Cancel()
        {
            if (Status != OrderStatus.Placed)
            {
                throw new DomainException("只有已送出的訂單可以取消");
            }
            Status = OrderStatus.Cancelled;
            _events.Add(new OrderCancelled(Id));
        }

        public void ClearDomainEvents() => _events.Clear();
    }

    public interface IOrderRepository
    {
        void Save(Order order);
        Order Get(Guid id);
    }

    // 對照組：貧血模型，只有資料，沒有行為
    public class AnemicOrder
    {
        public string Status { get; set; } = "Draft";
        public List<string> Lines { get; set; } = [];
        public decimal Total { get; set; }
    }
}

// ===== 應用層：協調流程，不寫商業規則 =====
namespace Ordering.Application
{
    using Ordering.Domain;

    public class DomainEventDispatcher
    {
        public void Dispatch(IDomainEvent domainEvent)
        {
            string message = domainEvent switch
            {
                OrderPlaced e => $"寄確認信給 {e.CustomerName}，金額 {e.Total}",
                OrderCancelled => "通知倉庫停止出貨",
                _ => "沒有處理器"
            };
            Console.WriteLine($"  [事件 {domainEvent.GetType().Name}] {message}");
        }
    }

    public class PlaceOrderService(IOrderRepository repository, DomainEventDispatcher dispatcher)
    {
        public void Place(Order order)
        {
            order.Place();          // 規則交給聚合根
            Save(order);
        }

        public void Save(Order order)
        {
            repository.Save(order); // 先存檔，再發出事件
            foreach (IDomainEvent domainEvent in order.DomainEvents)
            {
                dispatcher.Dispatch(domainEvent);
            }
            order.ClearDomainEvents();
        }
    }
}

// ===== 基礎設施層：實作領域層定義的儲存庫介面 =====
namespace Ordering.Infrastructure
{
    using Ordering.Domain;

    public class InMemoryOrderRepository : IOrderRepository
    {
        private readonly Dictionary<Guid, Order> _orders = [];

        public void Save(Order order) => _orders[order.Id] = order;
        public Order Get(Guid id) => _orders[id];
    }
}
```

Output:

```
== 貧血模型 ==
狀態 Placed，商品 0 項，金額 -100
== 值物件 ==
兩個 100 TWD 相等？True
相加：200 TWD
  規則擋下：金額不能是負數
  規則擋下：不同幣別不能相加：TWD 與 USD
== 聚合根 ==
  鍵盤 x2 = 3,000 TWD
  滑鼠 x3 = 1,500 TWD
總計 4,500 TWD
  規則擋下：螢幕 的數量要在 1 到 10 之間
  規則擋下：沒有商品的訂單不能送出
== 領域事件 ==
  [事件 OrderPlaced] 寄確認信給 小明，金額 4,500 TWD
  規則擋下：訂單已送出，不能再修改
  [事件 OrderCancelled] 通知倉庫停止出貨
== 實體 ==
從儲存庫拿回來的是同一筆訂單？True；同一位客戶的新訂單？False
```

The output is in Traditional Chinese. The sections are: the anemic model (status Placed with 0 items and a total of -100), value objects, the aggregate root, domain events and entities. Each 規則擋下 line ("blocked by a rule") is a `DomainException` raised by the rule that was broken: negative amount, mixed currencies, more than 10 of one item, placing an empty order, and changing an order after it was placed.

### C# version notes

- **Operator overloading (C# 1.0)**: `Money` defines `+` and `*`, so it reads as naturally as a number.
- **Records (C# 9)**: as a record, `Money` gets value-based `Equals` and `==` for free; the domain event `OrderPlaced` is a record too.
- **Primary constructors (C# 12)**: `class DomainException(string message) : Exception(message)` passes the parameter straight to the base class.
- **`switch` expressions and type patterns (C# 8, C# 9)**: `DomainEventDispatcher` dispatches on the event type with `domainEvent switch { OrderPlaced e => ..., OrderCancelled => ... }`.

For records see [Chapter 10](../10-records-and-structs/README.md), for pattern matching [Chapter 12](../12-pattern-matching/README.md), and for their versions [Chapter 22](../../03-whats-new/22-csharp-versions-7-to-10/README.md); for primary constructors see [Chapter 23](../../03-whats-new/23-csharp-versions-11-to-15/README.md).

### Common mistakes

- **An anemic model plus a pile of services**: entities with only `get; set;`, and every rule in `OrderService`. This is procedural code dressed up as objects, and the rules are easy to bypass.
- **Exposing a mutable collection**: `public List<OrderLine> Lines { get; set; }` lets outside code call `Add` directly, so the aggregate root can't protect its rules. Expose an `IReadOnlyList<T>` and allow changes only through methods.
- **Mutable value objects**: `money.Amount = 50` changes every place that shares the value. Value objects must be immutable; a change creates a new one.
- **Aggregates that are too big**: putting the customer, orders and products into one aggregate means loading lots of data for every small change, and clashing with other people's changes. Aggregates should refer to each other by Id.
- **Thinking that recording a domain event means it's delivered**: the events are only in memory and go out after saving; reliable delivery needs something like an outbox.
- **Sharing one entity class across bounded contexts**: the ordering system's "product" needs different data from the warehouse's, and forcing one class on both drags each side into the other's changes.
- **Using DDD in every project**: aggregates, value objects and domain events on top of a simple CRUD app just make the code longer; see the comparison in [Chapter 19](../19-architecture-comparison/README.md).

### Sources and further reading

- [Microsoft Learn: Implement a microservice domain model with .NET](https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/net-core-microservice-domain-model) (aggregate roots, POCO entities, read-only collections and private setters)
- [Microsoft Learn: Common web application architectures](https://learn.microsoft.com/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) (entities, aggregates and domain events in the Application Core)
- [Milan Jovanović: Domain-Driven Design in .NET: Getting Started](https://milanjovanovic.tech/blog/domain-driven-design-dotnet-getting-started) (strategic and tactical design, entities and value objects, aggregate boundaries, domain events, when it's worth it)

All links were opened and checked on 2026-12-21.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 02-fundamentals/17-ddd-domain-model
dotnet run
```

---

[← Previous](../16-clean-architecture/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../18-vertical-slice-architecture/README.md)
