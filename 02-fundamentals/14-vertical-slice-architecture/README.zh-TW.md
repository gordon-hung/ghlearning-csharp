# 第 14 章：Vertical Slice Architecture

[English](README.md) ｜ 繁體中文

Vertical Slice Architecture（垂直切片架構）依「功能」切程式，而不是依「技術層」切：一個功能的請求、驗證、處理和資料存取全部放在一起，改一個功能只要看一個地方。

### 重點摘要

- 依功能切片：每個切片就是一個功能（建立訂單、查詢訂單、取消訂單）
- 一個切片裡放什麼：請求、驗證、處理、資料存取、回應
- 新增功能是「多一個切片」，不是「每一層各改一點」
- 切片之間盡量不互相依賴；共用的只有資料存取和橫切關注點
- 橫切關注點放在管線，不要做成共用的服務層
- 和 Clean Architecture、DDD 的關係

### 觀念講解

**比喻：** 傳統分層像是依「工種」分部門的工廠：所有的切割在一區、所有的焊接在一區、所有的上漆在一區。要改一個產品，每一區都要跑一趟。垂直切片像是依「產品」分的工作站：一個工作站從頭到尾負責一種產品，要改哪個產品就去那個工作站。

#### 依功能切片

傳統分層的專案，資料夾通常長這樣：

```
Controllers/OrdersController.cs
Services/OrderService.cs
Repositories/OrderRepository.cs
Models/OrderDto.cs
```

加一個「取消訂單」，四個資料夾都要改；`OrderService` 也會越長越大，裝滿各種不相干的功能。垂直切片改成依功能分：

```
Features/Orders/CreateOrder.cs   請求、驗證、處理、資料存取
Features/Orders/GetOrder.cs
Features/Orders/CancelOrder.cs
```

範例裡每個功能是一個靜態類別，裡面包含：

| 部分 | `CreateOrder` 裡的成員 | 做什麼 |
| --- | --- | --- |
| 請求 | `record Request` | 這個功能需要的輸入 |
| 驗證 | `Validate()` | 檢查輸入，回傳錯誤清單 |
| 處理與資料存取 | `Handle()` | 執行功能，直接使用 `AppDb` |
| 入口 | `Endpoint()` | 先驗證，失敗回 400，成功交給 `Handle()` |

`GetOrder` 只做查詢，有自己的 `Response`，只挑這個畫面需要的欄位；它不需要驗證，也不需要經過一個通用的 `OrderService`。每個切片可以用最適合自己的寫法，簡單的功能就寫得簡單。

#### 新增功能只是多一個切片

`CancelOrder` 是後來才加的功能：多寫一個類別，`CreateOrder` 和 `GetOrder` 一行都沒改。這和[第 10 章](../10-solid-principles/README.zh-TW.md)的開放封閉原則是同一個方向：新功能靠「新增」，不是「修改」。功能之間不共用流程，改一個功能也不怕影響另一個。

#### 共用的東西

切片之間盡量不互相呼叫，但總有共用的部分：

- **資料存取**：範例的 `AppDb` 模擬 EF Core 的 `DbContext`，切片直接用它，不再包一層通用的 repository。EF Core 的用法見[第 41 章](../../07-advanced-topics/41-ef-core/README.zh-TW.md)。
- **橫切關注點**：記錄、計時、交易、授權這類「每個功能都要」的事，放在管線裡（範例的 `Pipeline.Run`，真實專案是 ASP.NET Core 的中介軟體、端點篩選器（見[第 39 章](../../07-advanced-topics/39-aspnet-core-web-api/README.zh-TW.md)），或 MediatR 之類的管線行為），切片完全不用知道。
- **商業規則**：真的複雜、多個切片都要遵守的規則，抽到領域模型（[第 13 章](../13-ddd-domain-model/README.zh-TW.md)）裡；不要為了「共用」做出一個什麼都裝的 `OrderService`，它會變成新的耦合點。

#### 和 Clean Architecture、DDD 的關係

垂直切片決定的是**程式碼怎麼分組**；Clean Architecture（[第 12 章](../12-clean-architecture/README.zh-TW.md)）決定的是**依賴方向**；DDD 決定的是**商業規則怎麼建模**。三者可以一起用：用切片組織功能，商業規則放在不依賴基礎設施的領域模型裡。重點是不要逼每個簡單的切片都穿過同樣的層和介面。完整比較見[第 15 章](../15-architecture-comparison/README.zh-TW.md)。

#### 代價

- 切片之間可能有重複的程式碼。重複一點通常比錯誤的共用好，但同一條商業規則重複了，就該抽出來。
- 每個切片寫法可以不同，團隊需要約定（命名、資料夾、驗證方式），不然會變得很亂。
- 切片直接使用資料存取，商業規則多的時候，要注意別讓規則散落在各個 `Handle()` 裡。

### 範例程式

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

輸出：

```
[CreateOrder] 201 訂單 #1 已建立，金額 3,000
[CreateOrder] 400 客戶名稱必填；數量要在 1 到 10 之間
[GetOrder] 200 Response { Id = 1, Customer = 小明, Summary = 鍵盤 x2, Status = Created }
[CancelOrder] 200 訂單 #1 已取消
[GetOrder] 200 Response { Id = 1, Customer = 小明, Summary = 鍵盤 x2, Status = Cancelled }
[GetOrder] 404 找不到訂單 #99
```

### C# 版本小知識

- **物件初始設定式（C# 3）**：`new OrderRecord { Id = ..., Customer = ... }` 建立物件同時設定屬性。
- **record（C# 9）**：每個切片的 `Request`、`Response` 都是一行的 record，`Response` 的 `ToString()` 會自動列出所有屬性，範例的輸出就是它。
- **關係模式與邏輯模式（C# 9）**：`request.Quantity is < 1 or > 10` 一次檢查範圍。
- **集合運算式（C# 12）**：`List<string> errors = [];`。

record 與模式見 [第 18 章](../../03-whats-new/18-csharp-versions-7-to-10/README.zh-TW.md)，集合運算式見 [第 19 章](../../03-whats-new/19-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **切片互相呼叫**：`CancelOrder` 去呼叫 `CreateOrder.Handle()`，切片之間就綁在一起了。需要共用的規則抽到領域模型，需要共用的流程放進管線。
- **又做出一個共用服務層**：為了消除重複，把所有切片的邏輯集中到 `OrderService`，就回到了傳統分層的老問題。
- **把橫切關注點複製到每個切片**：每個 `Handle()` 開頭都寫一遍記錄和交易，應該交給管線。
- **以為每個切片都要套完整的分層**：每個切片都硬拆成 controller、service、repository、interface，就失去了垂直切片的好處。
- **只照功能分資料夾，但檔案還是依技術分**：`Features/Orders/Services/`、`Features/Orders/Repositories/` 只是把分層搬進功能資料夾，改一個功能仍要跳好幾個檔案。

### 資料來源與延伸閱讀

- [Milan Jovanović：Vertical Slice Architecture in .NET: The Complete Guide](https://milanjovanovic.tech/blog/vertical-slice-architecture-dotnet)（英文；依功能組織、切片的內容、橫切關注點放在管線、和 Clean Architecture 搭配）
- [Microsoft Learn：常見的 Web 應用程式架構](https://learn.microsoft.com/zh-tw/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)（單一專案依資料夾分責任時遇到的問題，和傳統分層的比較基準）

在 Microsoft Learn 上沒有找到專門介紹 Vertical Slice Architecture 的頁面，這一章的切片寫法主要依據上面 Milan Jovanović（微軟 MVP）的文章。以上連結皆於 2026-12-21 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 02-fundamentals/14-vertical-slice-architecture
dotnet run
```

---

[← 上一章](../13-ddd-domain-model/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../15-architecture-comparison/README.zh-TW.md)
