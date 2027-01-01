# 第 17 章：DDD 領域模型

[English](README.md) ｜ 繁體中文

領域驅動設計（Domain-Driven Design，DDD）主張用程式碼直接表達商業概念和規則：規則寫在物件自己身上，而不是散在各個服務裡，讓物件不可能進入不合法的狀態。

### 重點摘要

- 通用語言（ubiquitous language）：程式碼用和業務人員相同的詞
- 貧血模型與豐富模型：只有資料的物件，和自己守住規則的物件
- 值物件（value object）：沒有身分，用值比較，不可變
- 實體（entity）：有身分（Id），內容會變但還是同一個
- 聚合（aggregate）與聚合根（aggregate root）：一起維持一致的一群物件，所有修改都經過根
- 領域事件（domain event）：記下「發生了什麼事」，交給其他部分處理
- 儲存庫（repository）：以聚合為單位存取
- 什麼時候值得用 DDD

### 觀念講解

**比喻：** 銀行的存摺不是一張誰都能塗改的白紙。你不能直接把餘額改成一百萬，只能「存款」「提款」；提款時銀行會檢查餘額夠不夠。規則跟著存摺走，不管你在哪個分行、用 ATM 還是臨櫃，都一樣要遵守。DDD 想讓程式裡的物件也像這樣：只開放有意義的操作，每個操作自己檢查規則。

DDD 分成兩部分。**策略設計**處理大問題：業務可以切成哪些範圍（限界上下文，bounded context），每個範圍裡的詞是什麼意思。同一個「商品」，在訂單系統裡是名稱和價格，在倉庫系統裡是庫存和儲位，各自用自己的模型。**戰術設計**處理範圍內的程式怎麼寫，就是這一章的實體、值物件、聚合與領域事件。戰術設計只是工具，先把範圍和用詞搞清楚，價值更高。

#### 通用語言

和業務人員討論時說「下單」「取消訂單」，程式碼裡就叫 `Place()`、`Cancel()`，而不是 `SetStatus(2)`。用詞一致，業務人員看得懂程式在做什麼，開發人員也能直接把需求翻成程式碼。

#### 違反 → 改善：貧血模型與豐富模型

`AnemicOrder` 只有一堆 `get; set;` 的屬性，規則要靠外面的服務檢查。只要有一個地方忘了檢查，就能做出「沒有商品卻已下單」「金額是負數」的訂單，範例第一段就是這樣。這種只有資料、沒有行為的物件叫**貧血模型**。

改善後的 `Order` 是**豐富模型**：

- 屬性都是唯讀或 `private set`，外面不能直接改狀態。
- 商品清單用 `IReadOnlyList<OrderLine>` 公開，外面拿不到 `Add`，只能呼叫 `AddLine()`。
- 每個操作自己檢查規則：已送出的訂單不能再改、單項最多 10 個、沒有商品不能送出、只有已送出的訂單可以取消。規則違反時丟出 `DomainException`。
- 建構函式是 `private`，只能透過 `Order.Create()` 建立。

#### 值物件

`Money` 是值物件：

- **沒有身分**：兩個「100 TWD」就是相等的，不必分是哪一個。範例用 record，`==` 比較的是所有值。
- **不可變**：屬性只有 `get`，「加錢」是產生一個新的 `Money`，不是改掉原本的。
- **建立時就驗證**：負數金額建立不出來；不同幣別相加會被擋下。只要拿到一個 `Money`，就保證它是合法的，用的人不必再檢查。

地址、日期區間、電子郵件這類「只看內容」的概念，都很適合寫成值物件，而不是到處傳 `decimal`、`string`。

#### 實體

`Order` 和 `OrderLine` 是實體：有自己的 `Id`，內容（狀態、數量）會變，但還是同一個。所以 `Entity` 基底類別改寫 `Equals`，用 `Id` 比較：從儲存庫拿回來的是同一筆訂單；同一位客戶再建一筆新訂單，內容一樣也是不同的訂單。

#### 聚合與聚合根

**聚合**是一群必須一起維持一致的物件，例如一張訂單和它的明細。**聚合根**是這群物件唯一的入口：

- 外面只能拿到 `Order`，`OrderLine` 的建構函式是 `internal`，不能自己 `new` 一個塞進去。
- 新增同一個商品時，`AddLine()` 會合併數量，並檢查合併後有沒有超過上限。如果外面能直接改 `Lines`，這條規則就守不住。
- 一次交易只修改一個聚合；儲存庫也以聚合為單位，只有 `IOrderRepository`，沒有 `IOrderLineRepository`。

聚合的邊界要依「哪些規則必須一起成立」來畫，不是照資料庫的外鍵。聚合太大，每次讀取和併發衝突的成本都會變高。

#### 領域事件

`Place()` 成功時，訂單在自己的清單裡記下一筆 `OrderPlaced` 事件，但不自己去寄信。應用層的 `PlaceOrderService` 存檔之後，再把事件交給處理器（寄確認信、通知倉庫）。這樣：

- 領域模型不用認得寄信、倉庫這些外部系統。
- 新增「下單後要做的事」只要多一個處理器，不用改 `Order`。

要注意：事件只存在記憶體裡，如果存檔後、送出事件前程式當掉，事件就遺失了。真實系統常用 outbox 模式，把事件和資料在同一個交易裡寫進資料庫，再由背景程序送出。

#### 儲存庫

`IOrderRepository` 定義在領域層，實作 `InMemoryOrderRepository` 放在基礎設施層，這就是[第 16 章](../16-clean-architecture/README.zh-TW.md)的依賴反轉。領域模型只是純 C# 類別，不依賴 Entity Framework Core 等任何資料存取框架；EF Core 可以把資料對應到私有欄位，所以不必為了存檔把屬性改成公開的 `set`。

#### 什麼時候值得用 DDD

DDD 很花工夫，適合商業規則複雜的領域。可以問三個問題：規則複雜到出錯會有實際後果嗎？有懂這些規則的業務人員可以討論嗎？這個領域會持續大幅變動嗎？三個都是「是」，才值得投資。只是把資料存進去、讀出來的 CRUD 程式，用 DDD 是過度設計。

### 範例程式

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

輸出：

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

### C# 版本小知識

- **運算子多載（C# 1.0）**：`Money` 定義了 `+` 和 `*`，寫起來像數字一樣自然。
- **record（C# 9）**：`Money` 用 record 自動得到「用值比較」的 `Equals` 和 `==`；領域事件 `OrderPlaced` 也用 record。
- **主要建構函式（C# 12）**：`class DomainException(string message) : Exception(message)` 把參數直接傳給父類別。
- **`switch` 運算式與型別模式（C# 8、C# 9）**：`DomainEventDispatcher` 用 `domainEvent switch { OrderPlaced e => ..., OrderCancelled => ... }` 依事件型別分派。

record 見[第 10 章](../10-records-and-structs/README.zh-TW.md)，模式比對見[第 12 章](../12-pattern-matching/README.zh-TW.md)，兩者的版本見 [第 22 章](../../03-whats-new/22-csharp-versions-7-to-10/README.zh-TW.md)，主要建構函式見 [第 23 章](../../03-whats-new/23-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **貧血模型加上一堆服務**：實體只有 `get; set;`，規則全在 `OrderService` 裡。這其實是把程序式的程式包上物件的外衣，規則很容易被繞過。
- **公開可修改的集合**：`public List<OrderLine> Lines { get; set; }` 讓外面可以直接 `Add`，聚合根就守不住規則。公開 `IReadOnlyList<T>`，修改只能透過方法。
- **值物件可以修改**：`money.Amount = 50` 會讓所有共用這個值的地方一起變。值物件要不可變，修改就產生新的。
- **聚合畫得太大**：把客戶、訂單、商品全放進同一個聚合，每次改一點東西都要載入一大堆資料，也容易和別人的修改衝突。聚合之間用 Id 互相參考。
- **以為記下領域事件就等於送出**：事件只在記憶體裡，存檔後才發出；要可靠送達需要 outbox 之類的機制。
- **在不同的限界上下文共用同一個實體類別**：訂單系統和倉庫系統的「商品」需要的資料不同，硬用同一個類別，兩邊都會被對方的需求拖著改。
- **每個專案都套 DDD**：簡單的 CRUD 套上聚合、值物件、領域事件，只會讓程式變長，比較見[第 19 章](../19-architecture-comparison/README.zh-TW.md)。

### 資料來源與延伸閱讀

- [Microsoft Learn：使用 .NET 實作微服務領域模型](https://learn.microsoft.com/zh-tw/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/net-core-microservice-domain-model)（聚合根、POCO 實體、唯讀集合與私有 setter）
- [Microsoft Learn：常見的 Web 應用程式架構](https://learn.microsoft.com/zh-tw/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)（Application Core 裡的實體、聚合、領域事件）
- [Milan Jovanović：Domain-Driven Design in .NET: Getting Started](https://milanjovanovic.tech/blog/domain-driven-design-dotnet-getting-started)（英文；策略與戰術設計、實體與值物件、聚合邊界、領域事件、何時值得用）

以上連結皆於 2026-12-21 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 02-fundamentals/17-ddd-domain-model
dotnet run
```

---

[← 上一章](../16-clean-architecture/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../18-vertical-slice-architecture/README.zh-TW.md)
