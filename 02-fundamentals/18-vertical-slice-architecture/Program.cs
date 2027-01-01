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
