# 第 12 章：Clean Architecture

[English](README.md) ｜ 繁體中文

Clean Architecture 把程式分成由內到外的幾層，規定依賴只能由外往內指：商業規則在最裡面，資料庫、畫面、寄信這些技術細節在外面，換掉哪一個都不會動到核心。

### 重點摘要

- 依賴規則：外層可以依賴內層，內層不認得外層
- 四層各自的職責：Domain、Application、Infrastructure、Presentation
- 用介面做依賴反轉：介面放在內層，實作放在外層
- 組合根（composition root）：唯一知道「介面要配哪個實作」的地方
- 用反射檢查各層的依賴方向
- 什麼時候值得用、什麼時候是過度設計

### 觀念講解

**比喻：** 想像一顆洋蔥，或是一家公司的組織。最裡面是公司的核心業務規則（訂單數量不能是 0、折扣怎麼算），往外是負責執行流程的部門，最外面才是跟外界接觸的櫃檯、倉庫、物流廠商。換物流廠商時，公司的業務規則不用改；但如果業務規則改了，櫃檯和倉庫要跟著配合。

[第 10 章](../10-solid-principles/README.zh-TW.md)的依賴反轉原則是在一個類別上做的：`OrderService` 依賴 `INotifier` 介面，不依賴 `EmailSender`。Clean Architecture 把同一個想法放大到整個程式：把類別分組成幾層，每一層都只依賴比自己更內層的東西。它是從[第 11 章](../11-three-tier-architecture/README.zh-TW.md)的三層架構演變來的：三層架構的商業邏輯依賴資料存取，Clean Architecture 把這個依賴反過來。

#### 依賴規則

> 依賴只能朝內指：外層可以依賴內層，內層不能依賴外層。

這裡說的「依賴」是**編譯時期**的依賴：程式碼裡有沒有寫到另一層的型別。執行時呼叫的方向可以相反，Application 執行時確實會呼叫到 Infrastructure 的 `InMemoryOrderRepository`，但它的程式碼裡只寫了 `IOrderRepository`，不知道實作是誰。

#### 四層各自的職責

| 層 | 放什麼 | 依賴誰 | 範例裡的型別 |
| --- | --- | --- | --- |
| Domain | 實體、商業規則，最不容易變的東西 | 誰都不依賴 | `Order`（數量必須大於 0） |
| Application | 使用案例（use case）：一個功能的流程；以及它需要外面提供的介面 | Domain | `CreateOrderHandler`、`CreateOrderCommand`、`IOrderRepository`、`INotifier` |
| Infrastructure | 技術細節：資料庫、檔案、寄信、呼叫外部 API；實作內層定義的介面 | Application、Domain | `InMemoryOrderRepository`、`ConsoleNotifier` |
| Presentation | 程式的入口：把外面的輸入（HTTP 請求、命令列）轉成命令，再把結果轉成回應 | Application | `OrdersController` |

儲存庫介面（`IOrderRepository`）放在 Application 或 Domain 都有人這樣做。Microsoft 的架構指南把 Domain 和 Application 合稱為 Application Core，介面放在核心裡、實作放在 Infrastructure；重點是**介面在內、實作在外**。

#### 用介面做依賴反轉

`CreateOrderHandler` 要存檔、要通知客戶，但它只寫了 `IOrderRepository` 和 `INotifier`。這兩個介面是 Application 依照自己的需要定義的，Infrastructure 反過來實作它們。所以：

- 資料庫從記憶體換成 SQL Server、EF Core，只要寫一個新的 `IOrderRepository` 實作，Domain 和 Application 不用改。
- 測試時把 `FakeNotifier` 傳進去，就能檢查「有沒有通知、通知了什麼」，不用真的寄信。範例為了簡單把它放在 Infrastructure；真實專案會放在測試專案裡。

#### 組合根

總要有一個地方決定「`IOrderRepository` 要用哪個實作」。這個地方叫**組合根**，通常就是 `Program.cs`：在這裡 `new` 出實作，或交給 DI 容器登記（第 10 章的 `ServiceCollection`）。組合根是唯一可以同時認得所有層的地方，其他地方都只認得介面。

#### 檢查依賴方向

範例最後用反射（見[第 24 章](../../07-advanced-topics/24-reflection-and-attributes/README.zh-TW.md)）列出每一層的型別在欄位、屬性、建構函式、方法和實作的介面上用到了哪些層，結果是：

```
Domain         → （無）
Application    → Domain
Infrastructure → Application, Domain
Presentation   → Application
```

所有箭頭都朝內，Domain 什麼都不依賴，這就是依賴規則。真實專案會把各層拆成不同的專案（`.csproj`），編譯器會直接擋下反方向的參考；也可以像這樣寫成「架構測試」，讓違規的程式碼在測試時失敗。這一章為了好讀，全部放在同一個專案，用命名空間（namespace）表示各層。

#### 什麼時候值得用

- **值得**：會活很久、商業規則多而且會一直變的系統；需要對商業規則寫大量單元測試（見[第 37 章](../../07-advanced-topics/37-unit-testing/README.zh-TW.md)）；之後可能換資料庫或外部服務。
- **不值得**：原型、短期專案、幾乎只是把資料存進去再讀出來的 CRUD 程式。多出來的專案和介面帶來的成本，會比換來的獨立性還高。

Clean Architecture 規定的是**依賴方向**，不是資料夾名稱，也不要求一定要用 CQRS 或 MediatR 之類的套件。小程式可以先用單一專案、用資料夾分層，等真的需要再拆。

### 範例程式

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

輸出：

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

### C# 版本小知識

- **命名空間（C# 1.0）**：範例用 `namespace CleanArchitecture.Domain { ... }` 區分各層。有 top-level statements 的檔案不能用檔案範圍命名空間（`namespace X;`，C# 10），所以這裡用大括號的寫法；真實專案一個檔案一個類別時，通常用檔案範圍命名空間。
- **record（C# 9）**：`CreateOrderCommand` 只裝資料，用 record 一行宣告。
- **主要建構函式（C# 12）**：`class CreateOrderHandler(IOrderRepository repository, INotifier notifier)`，接收依賴最精簡的寫法。
- **集合運算式（C# 12）**：`Dictionary<Guid, Order> _orders = [];`。
- **範圍運算子（C# 8）**：`ns[(root.Length + 1)..]` 取字串從某個位置到結尾。

record 與範圍運算子見 [第 18 章](../../03-whats-new/18-csharp-versions-7-to-10/README.zh-TW.md)，主要建構函式與集合運算式見 [第 19 章](../../03-whats-new/19-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **Domain 參考了基礎設施**：在實體上加資料庫專用的標記、在 Domain 裡用 `DbContext`，商業規則就綁死在資料庫上。Domain 只放純 C# 類別。
- **Presentation 直接 `new` Infrastructure 的類別**：控制器裡寫 `new SqlOrderRepository()`，就繞過了 Application，也換不掉。只有組合根可以認得實作。
- **把商業規則寫在控制器或儲存庫裡**：「數量必須大於 0」應該在 Domain，不然換一個入口（例如批次匯入）就會漏掉檢查。
- **每個類別都配一個介面、每層都硬拆一個專案**：介面是為了「需要換掉或隔開的依賴」而存在，不是每個類別都需要。小程式套完整四層，常常是一個功能要改四個地方。
- **以為分成四個資料夾就是 Clean Architecture**：重點是依賴方向。資料夾分好了，但 Application 還是直接參考 Infrastructure，就只是傳統分層換了名字（見[第 15 章](../15-architecture-comparison/README.zh-TW.md)）。

### 資料來源與延伸閱讀

- [Microsoft Learn：常見的 Web 應用程式架構](https://learn.microsoft.com/zh-tw/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)（傳統分層與 Clean Architecture、Application Core 與組合根）
- [Microsoft Learn：架構原則](https://learn.microsoft.com/zh-tw/dotnet/architecture/modern-web-apps-azure/architectural-principles)（關注點分離、依賴反轉、明確相依性）
- [Milan Jovanović：Clean Architecture in .NET: The Complete Guide](https://milanjovanovic.tech/blog/clean-architecture-dotnet)（英文；四層職責、依賴規則、什麼情況不適合）

以上連結皆於 2026-12-21 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 02-fundamentals/12-clean-architecture
dotnet run
```

---

[← 上一章](../11-three-tier-architecture/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../13-ddd-domain-model/README.zh-TW.md)
