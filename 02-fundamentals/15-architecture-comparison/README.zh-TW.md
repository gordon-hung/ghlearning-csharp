# 第 15 章：架構比較

[English](README.md) ｜ 繁體中文

傳統分層、Clean Architecture、DDD、Vertical Slice 常被放在一起比，但它們回答的不是同一個問題：傳統分層、Clean Architecture、Vertical Slice 管的是「程式碼怎麼切」，DDD 管的是「商業邏輯怎麼建模」，所以 DDD 可以和任何一種切法搭配。

### 重點摘要

- 先分清楚問題：「程式碼怎麼切」和「商業邏輯怎麼建模」
- 傳統分層：依技術分層，依賴由上往下，商業邏輯依賴資料存取
- Clean Architecture：依賴朝內，商業規則不依賴任何技術細節
- Vertical Slice：依功能分組，一個功能的程式放在一起
- DDD：規則寫在物件裡，可以放進任何一種切法
- 依賴方向、好處、代價、適用情境的比較表
- 怎麼選

### 觀念講解

**比喻：** 蓋房子時，「隔間怎麼規劃」（客廳、廚房、臥室怎麼分）和「家具怎麼設計」（櫃子要有幾層、抽屜怎麼開）是兩件事。傳統分層、Clean Architecture、Vertical Slice 是三種不同的隔間方式；DDD 是一種家具的設計方式，放進哪一種隔間都可以。

#### 兩個不同的問題

| 問題 | 方案 | 決定什麼 |
| --- | --- | --- |
| 程式碼怎麼切 | 傳統分層、Clean Architecture、Vertical Slice | 程式碼怎麼分組、誰可以依賴誰 |
| 商業邏輯怎麼建模 | DDD（領域模型） | 規則寫在哪裡、物件怎麼保護自己的狀態 |

切法之間也不是完全互斥：Clean Architecture 管的是**依賴方向**，Vertical Slice 管的是**分組方式**，可以「用切片組織功能，同時讓依賴朝內」。範例的 `Combined` 就是這樣組合的。

#### 傳統分層（三層架構）

UI → 商業邏輯層（BLL）→ 資料存取層（DAL），依賴由上往下（[第 11 章](../11-three-tier-architecture/README.zh-TW.md)）。範例的依賴檢查顯示 `Bll → Dal`：商業規則直接 `new SqlOrderDal()`，要測「數量 1 到 10」這條規則，就得連資料庫一起跑，範例執行時也真的印出了 SQL。好處是簡單、大家都熟；隨著程式變大，商業規則被資料庫細節綁住。

#### Clean Architecture

把依賴反過來：商業規則在最內層，資料存取實作內層定義的介面（[第 12 章](../12-clean-architecture/README.zh-TW.md)）。範例的檢查顯示 `Infrastructure → Domain`、`Domain → （無）`，箭頭都朝內。

#### Vertical Slice

依功能分組，一個功能從請求到資料存取放在一起（[第 14 章](../14-vertical-slice-architecture/README.zh-TW.md)）。範例的 `Combined.Features.CreateOrder` 是一個切片，它用 Domain 的 `Order` 和 `IOrderRepository`，不認得 Infrastructure。

#### DDD

規則寫在物件裡（[第 13 章](../13-ddd-domain-model/README.zh-TW.md)）。範例的 `Combined.Domain.Order` 只能透過 `Order.Create()` 建立，「數量 1 到 10」由它自己檢查；不管從哪個切片、哪個入口建立訂單，都逃不掉這條規則。

#### 比較表

| | 傳統分層 | Clean Architecture | Vertical Slice | DDD |
| --- | --- | --- | --- | --- |
| 回答的問題 | 程式碼怎麼切 | 程式碼怎麼切（依賴方向） | 程式碼怎麼切（分組方式） | 商業邏輯怎麼建模 |
| 依賴方向 | 由上往下，商業邏輯依賴資料存取 | 朝內，核心不依賴任何層 | 切片依賴共用的資料存取與領域模型，切片之間不互相依賴 | 領域模型不依賴基礎設施（通常搭配 Clean 的依賴方向） |
| 好處 | 簡單、熟悉、上手快 | 商業規則好測、好換基礎設施、核心穩定 | 改一個功能只看一個地方，新增功能不動舊程式 | 規則集中、不會被繞過，程式碼和業務用同一套詞 |
| 代價 | 規則綁在資料庫細節上，測試要連資料庫 | 介面和專案變多，一個簡單功能也要穿過好幾層 | 切片間可能重複，需要團隊約定，規則容易散落 | 需要懂業務的人一起討論，設計成本高，簡單資料用不上 |
| 適合 | 小型、短期、以 CRUD 為主的程式 | 會長期維護、規則多、可能換資料庫或外部服務 | 功能多而且各自獨立，常常新增和修改功能 | 規則複雜、會持續變動、出錯有實際後果的領域 |

#### 怎麼選

1. **先看商業規則有多複雜**。只是存取資料的 CRUD，不需要 DDD，簡單的分層或切片就夠了；規則複雜、會一直變，才值得投資領域模型。
2. **再決定程式碼怎麼切**。功能多、常常一個一個加的系統（大部分 Web API 都是），用 Vertical Slice 組織功能很自然；需要嚴格隔開核心與基礎設施、或核心會被多種入口共用時，讓依賴朝內（Clean Architecture）。
3. **兩者可以一起用**。常見的組合是：用切片組織功能，複雜的規則放在不依賴基礎設施的領域模型裡，簡單的功能直接存取資料。也就是範例的 `Combined`。
4. **從簡單開始，依痛點演進**。一開始用單一專案和資料夾，等真的出現「改一處要動很多地方」「規則被繞過」「測試要連資料庫」再調整。過早引入完整的架構，成本往往比好處高。

這些方案都不是非此即彼的規定，而是幫助你在需求改變時少改一點程式的工具；[第 10 章](../10-solid-principles/README.zh-TW.md)的 SOLID 原則是它們共同的基礎。

### 範例程式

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

輸出：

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

### C# 版本小知識

- **命名空間（C# 1.0）**：範例用兩組命名空間 `Layered.*` 和 `Combined.*`，在同一個專案裡並列兩種架構。
- **目標型別 `new`（C# 9）**：`CreateOrder.Endpoint(repository, new("小明", 2))` 從參數型別推出要建立 `Request`。
- **關係模式與邏輯模式（C# 9）**：`quantity is < 1 or > 10`。
- **集合運算式（C# 12）**：`List<Order> _orders = [];`。

目標型別 `new` 與模式見 [第 18 章](../../03-whats-new/18-csharp-versions-7-to-10/README.zh-TW.md)，集合運算式見 [第 19 章](../../03-whats-new/19-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **把 DDD 當成資料夾結構**：建了 `Domain` 資料夾，但實體還是只有 `get; set;`，規則在服務裡，這不是 DDD。DDD 看的是規則寫在哪裡。
- **以為 Clean Architecture 和 Vertical Slice 只能選一個**：一個管依賴方向，一個管分組方式，可以一起用。
- **改了名字但依賴沒變**：把 `Bll` 改名叫 `Application`、`Dal` 改名叫 `Infrastructure`，但 `Application` 還是直接 `new` 資料存取類別，就還是傳統分層。用範例那樣的依賴檢查或架構測試確認方向。
- **一開始就套最完整的架構**：小程式也拆成四個專案、每個類別配介面、每個功能套聚合和領域事件，成本遠高於好處。
- **為了統一而統一**：同一個系統裡，複雜的功能用領域模型、簡單的功能直接存取資料，是正常的；不必每個功能都長得一模一樣。

### 資料來源與延伸閱讀

- [Microsoft Learn：常見的 Web 應用程式架構](https://learn.microsoft.com/zh-tw/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)（傳統 N 層的缺點、Clean Architecture 的依賴方向）
- [Microsoft Learn：使用 .NET 實作微服務領域模型](https://learn.microsoft.com/zh-tw/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/net-core-microservice-domain-model)（領域模型與聚合根）
- [Milan Jovanović：Clean Architecture in .NET: The Complete Guide](https://milanjovanovic.tech/blog/clean-architecture-dotnet)（英文；適用與不適用的情境）
- [Milan Jovanović：Domain-Driven Design in .NET: Getting Started](https://milanjovanovic.tech/blog/domain-driven-design-dotnet-getting-started)（英文；判斷 DDD 是否值得的三個問題）
- [Milan Jovanović：Vertical Slice Architecture in .NET: The Complete Guide](https://milanjovanovic.tech/blog/vertical-slice-architecture-dotnet)（英文；切片負責分組、Clean Architecture 負責依賴方向，兩者可搭配）

比較表與選擇建議是依上述資料整理的，不是任何一份來源的原文。以上連結皆於 2026-12-21 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 02-fundamentals/15-architecture-comparison
dotnet run
```

---

[← 上一章](../14-vertical-slice-architecture/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../16-exception-handling/README.zh-TW.md)
