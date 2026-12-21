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
