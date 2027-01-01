# Chapter 18: Vertical Slice Architecture

English ｜ [繁體中文](README.zh-TW.md)

Vertical Slice Architecture organizes code by feature instead of by technical layer: a feature's request, validation, handling and data access all live together, so changing a feature means looking in one place.

### At a glance

- Slicing by feature: each slice is one feature (create an order, get an order, cancel an order)
- What goes in a slice: the request, validation, handling, data access and response
- Adding a feature means adding a slice, not changing a little in every layer
- Slices avoid depending on each other; only data access and cross-cutting concerns are shared
- Cross-cutting concerns belong in a pipeline, not in a shared service layer
- How it relates to Clean Architecture and DDD

### Concepts

**Analogy:** traditional layering is like a factory organized by trade: all the cutting in one area, all the welding in another, all the painting in a third. Changing one product means visiting every area. Vertical slices are like workstations organized by product: one station builds one product from start to finish, and to change a product you go to its station.

#### Slicing by feature

In a traditionally layered project, the folders usually look like this:

```
Controllers/OrdersController.cs
Services/OrderService.cs
Repositories/OrderRepository.cs
Models/OrderDto.cs
```

Adding "cancel an order" touches all four folders, and `OrderService` keeps growing with unrelated features. Vertical slices organize by feature instead:

```
Features/Orders/CreateOrder.cs   request, validation, handling, data access
Features/Orders/GetOrder.cs
Features/Orders/CancelOrder.cs
```

In the example, each feature is a static class containing:

| Part | Member in `CreateOrder` | What it does |
| --- | --- | --- |
| Request | `record Request` | the input this feature needs |
| Validation | `Validate()` | checks the input and returns a list of errors |
| Handling and data access | `Handle()` | carries out the feature, using `AppDb` directly |
| Entry point | `Endpoint()` | validates first, returns 400 on failure, otherwise calls `Handle()` |

`GetOrder` only reads, and has its own `Response` with just the fields this screen needs; it doesn't need validation or a general-purpose `OrderService`. Each slice can use whatever approach suits it best, so simple features stay simple.

#### A new feature is just another slice

`CancelOrder` was added later: one more class, and not a single line of `CreateOrder` or `GetOrder` changed. This points the same way as the open/closed principle in [Chapter 14](../14-solid-principles/README.md): new features come from adding, not modifying. Features don't share a flow, so changing one won't break another.

#### What's shared

Slices try not to call each other, but some things are always shared:

- **Data access**: the example's `AppDb` stands in for an EF Core `DbContext`. Slices use it directly, without wrapping it in a generic repository. For EF Core itself, see [Chapter 45](../../07-advanced-topics/45-ef-core/README.md).
- **Cross-cutting concerns**: things every feature needs, such as logging, timing, transactions and authorization, go in a pipeline (`Pipeline.Run` in the example; in a real project, ASP.NET Core middleware, endpoint filters (see [Chapter 43](../../07-advanced-topics/43-aspnet-core-web-api/README.md)), or pipeline behaviors from a library such as MediatR). The slices don't need to know about them.
- **Business rules**: rules that are genuinely complex and that several slices must follow go into a domain model ([Chapter 17](../17-ddd-domain-model/README.md)). Don't build a catch-all `OrderService` just to "share" things; it becomes the new coupling point.

#### How it relates to Clean Architecture and DDD

Vertical slices decide **how code is grouped**; Clean Architecture ([Chapter 16](../16-clean-architecture/README.md)) decides **which way dependencies point**; DDD decides **how business rules are modeled**. You can use all three together: organize features as slices, and keep the business rules in a domain model that doesn't depend on infrastructure. Just don't force every simple slice through the same layers and interfaces. The full comparison is in [Chapter 19](../19-architecture-comparison/README.md).

#### The costs

- Slices can end up with duplicated code. A little duplication is usually better than the wrong shared abstraction, but when the same business rule is duplicated, extract it.
- Each slice can be written differently, so the team needs conventions (naming, folders, how validation works) or it gets messy.
- Slices use data access directly, so when there are many business rules, make sure they don't end up scattered across every `Handle()`.

### Example code

```csharp
using VerticalSlice.Features.Orders;
using VerticalSlice.Shared;

// 共用的只有「資料庫」和橫切的管線，每個功能自己是一個切片
AppDb db = new AppDb();

// 模擬外面送進來的請求，每個請求直接對應到一個切片
Console.WriteLine(Pipeline.Run("CreateOrder", () => CreateOrder.Endpoint(db, new CreateOrder.Request("小明", "鍵盤", 2, 1500m))));
Console.WriteLine(Pipeline.Run("CreateOrder", () => CreateOrder.Endpoint(db, new CreateOrder.Request("", "滑鼠", 0, 500m))));
Console.WriteLine(Pipeline.Run("GetOrder", () => GetOrder.Endpoint(db, new GetOrder.Request(1))));
Console.WriteLine(Pipeline.Run("CancelOrder", () => CancelOrder.Endpoint(db, new CancelOrder.Request(1))));
Console.WriteLine(Pipeline.Run("GetOrder", () => GetOrder.Endpoint(db, new GetOrder.Request(1))));
Console.WriteLine(Pipeline.Run("GetOrder", () => GetOrder.Endpoint(db, new GetOrder.Request(99))));

// ===== 共用：資料存取與橫切關注點（每個切片都會用到，但不放商業邏輯）=====
namespace VerticalSlice.Shared
{
    public class OrderRecord
    {
        public int Id { get; set; }
        public string Customer { get; set; } = "";
        public string Product { get; set; } = "";
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public string Status { get; set; } = "Created";
    }

    // 真實專案通常是 EF Core 的 DbContext，切片直接使用，不再包一層 repository
    public class AppDb
    {
        public List<OrderRecord> Orders { get; } = [];
        public int NextId => Orders.Count + 1;
    }

    public record Result(int StatusCode, string Body)
    {
        public override string ToString() => $"{StatusCode} {Body}";
    }

    // 橫切關注點（記錄、計時、交易）放在管線，不要做成每個切片都要呼叫的共用服務
    public static class Pipeline
    {
        public static Result Run(string feature, Func<Result> handler)
        {
            Console.Write($"[{feature}] ");
            return handler();
        }
    }
}

// ===== 功能：建立訂單。請求、驗證、處理、資料存取全部放在這裡 =====
namespace VerticalSlice.Features.Orders
{
    using VerticalSlice.Shared;

    public static class CreateOrder
    {
        public record Request(string Customer, string Product, int Quantity, decimal UnitPrice);

        public static List<string> Validate(Request request)
        {
            List<string> errors = [];
            if (string.IsNullOrWhiteSpace(request.Customer)) errors.Add("客戶名稱必填");
            if (request.Quantity is < 1 or > 10) errors.Add("數量要在 1 到 10 之間");
            return errors;
        }

        public static Result Handle(AppDb db, Request request)
        {
            OrderRecord order = new OrderRecord
            {
                Id = db.NextId,
                Customer = request.Customer,
                Product = request.Product,
                Quantity = request.Quantity,
                UnitPrice = request.UnitPrice
            };
            db.Orders.Add(order);
            return new Result(201, $"訂單 #{order.Id} 已建立，金額 {order.Quantity * order.UnitPrice:N0}");
        }

        public static Result Endpoint(AppDb db, Request request)
        {
            List<string> errors = Validate(request);
            return errors.Count > 0 ? new Result(400, string.Join("；", errors)) : Handle(db, request);
        }
    }
}

// ===== 功能：查詢訂單。只拿這個畫面需要的欄位 =====
namespace VerticalSlice.Features.Orders
{
    using VerticalSlice.Shared;

    public static class GetOrder
    {
        public record Request(int Id);
        public record Response(int Id, string Customer, string Summary, string Status);

        public static Result Endpoint(AppDb db, Request request)
        {
            Response? response = db.Orders
                .Where(o => o.Id == request.Id)
                .Select(o => new Response(o.Id, o.Customer, $"{o.Product} x{o.Quantity}", o.Status))
                .FirstOrDefault();
            return response is null ? new Result(404, $"找不到訂單 #{request.Id}") : new Result(200, response.ToString());
        }
    }
}

// ===== 功能：取消訂單。後來才加的功能，只是多一個切片，其他切片一行都沒改 =====
namespace VerticalSlice.Features.Orders
{
    using VerticalSlice.Shared;

    public static class CancelOrder
    {
        public record Request(int Id);

        public static Result Endpoint(AppDb db, Request request)
        {
            OrderRecord? order = db.Orders.FirstOrDefault(o => o.Id == request.Id);
            if (order is null)
            {
                return new Result(404, $"找不到訂單 #{request.Id}");
            }
            if (order.Status == "Cancelled")
            {
                return new Result(409, "訂單已經取消過了");
            }
            order.Status = "Cancelled";
            return new Result(200, $"訂單 #{order.Id} 已取消");
        }
    }
}
```

Output:

```
[CreateOrder] 201 訂單 #1 已建立，金額 3,000
[CreateOrder] 400 客戶名稱必填；數量要在 1 到 10 之間
[GetOrder] 200 Response { Id = 1, Customer = 小明, Summary = 鍵盤 x2, Status = Created }
[CancelOrder] 200 訂單 #1 已取消
[GetOrder] 200 Response { Id = 1, Customer = 小明, Summary = 鍵盤 x2, Status = Cancelled }
[GetOrder] 404 找不到訂單 #99
```

The output is in Traditional Chinese. In order: order #1 is created, a request is rejected with 400 (customer name required; quantity must be 1 to 10), order #1 is read, cancelled and read again, and order #99 is not found (404).

### C# version notes

- **Object initializers (C# 3)**: `new OrderRecord { Id = ..., Customer = ... }` creates the object and sets its properties in one go.
- **Records (C# 9)**: each slice's `Request` and `Response` is a one-line record; `Response`'s generated `ToString()` lists every property, which is what the output shows.
- **Relational and logical patterns (C# 9)**: `request.Quantity is < 1 or > 10` checks a range in one expression.
- **Collection expressions (C# 12)**: `List<string> errors = [];`.

For records and patterns see [Chapter 22](../../03-whats-new/22-csharp-versions-7-to-10/README.md); for collection expressions see [Chapter 23](../../03-whats-new/23-csharp-versions-11-to-15/README.md).

### Common mistakes

- **Slices calling each other**: if `CancelOrder` calls `CreateOrder.Handle()`, the slices are tied together. Shared rules go into the domain model; shared flow goes into the pipeline.
- **Building a shared service layer again**: gathering every slice's logic into `OrderService` to remove duplication brings back the old problems of traditional layering.
- **Copying cross-cutting concerns into every slice**: writing logging and transaction code at the top of every `Handle()`; that's the pipeline's job.
- **Thinking every slice needs full layering**: forcing every slice into a controller, a service, a repository and an interface throws away the benefit of vertical slices.
- **Feature folders with technical files inside**: `Features/Orders/Services/` and `Features/Orders/Repositories/` just move the layers into a feature folder; changing one feature still means jumping across several files.

### Sources and further reading

- [Milan Jovanović: Vertical Slice Architecture in .NET: The Complete Guide](https://milanjovanovic.tech/blog/vertical-slice-architecture-dotnet) (organizing by feature, what a slice contains, cross-cutting concerns in a pipeline, combining it with Clean Architecture)
- [Microsoft Learn: Common web application architectures](https://learn.microsoft.com/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) (the problems of a single project organized by folders, and the traditional layering it's compared with)

No Microsoft Learn page dedicated to Vertical Slice Architecture turned up, so this chapter's slice layout is mainly based on the article above by Milan Jovanović (a Microsoft MVP). All links were opened and checked on 2026-12-21.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 02-fundamentals/18-vertical-slice-architecture
dotnet run
```

---

[← Previous](../17-ddd-domain-model/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../19-architecture-comparison/README.md)
