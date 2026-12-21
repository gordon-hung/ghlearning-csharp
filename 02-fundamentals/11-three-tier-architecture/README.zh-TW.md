# 第 11 章：三層架構

[English](README.md) ｜ 繁體中文

三層架構把程式分成展示層、商業邏輯層、資料存取層，上層只呼叫下層。這是最早、也最普遍的分層方式，後面幾章的架構都是從它演變出來的。

### 重點摘要

- 三層各自的職責：展示層（UI）、商業邏輯層（BLL）、資料存取層（DAL）
- 依賴方向：上層依賴下層，而且只依賴相鄰的下一層
- 「層」（layer）和「階層」（tier）的差別
- 好處：關注點分離、重複使用、容易上手
- 代價：商業邏輯綁在資料存取上、下層的型別一路往上漏、測試要連資料庫
- 為什麼後來演變成 Clean Architecture

### 觀念講解

**比喻：** 餐廳的外場、廚房、倉庫。客人只跟外場（展示層）點餐；外場把單子交給廚房（商業邏輯層），廚房決定怎麼做、能不能做；需要食材時，廚房去倉庫（資料存取層）拿。外場不會自己跑進倉庫，倉庫也不管菜怎麼煮。

#### 三層各自的職責

| 層 | 放什麼 | 範例裡的型別 |
| --- | --- | --- |
| 展示層（Presentation，UI） | 接收輸入、顯示結果；網頁、桌面視窗或 API 端點 | `OrderPage` |
| 商業邏輯層（Business Logic Layer，BLL） | 商業規則與流程：數量要在 1 到 10 之間、建立訂單的步驟 | `OrderService` |
| 資料存取層（Data Access Layer，DAL） | 和資料庫溝通：新增、查詢 | `SqlOrderDal`、`OrderRow` |

規則是：展示層只呼叫商業邏輯層，商業邏輯層才呼叫資料存取層；展示層不可以跳過商業邏輯層直接存取資料庫。範例裡「數量 0」在商業邏輯層就被擋下來，根本不會碰到資料庫。

#### 「層」與「階層」

**層**（layer）是程式碼的邏輯分組；**階層**（tier）是實際部署的位置，例如網頁伺服器、應用程式伺服器、資料庫伺服器各是一台機器。三層架構的程式可以部署在同一台機器上，這很常見；這一章談的是程式碼的分層，不是機器怎麼擺。

#### 依賴方向：由上往下

範例最後用反射（見[第 23 章](../../07-advanced-topics/23-reflection-and-attributes/README.zh-TW.md)）列出每一層用到了哪些層：

```
Presentation   → BusinessLogic, DataAccess
BusinessLogic  → DataAccess
DataAccess     → （無）
```

依賴由上往下：`OrderService` 直接 `new SqlOrderDal()`。結果有兩個問題：

1. **最重要的商業邏輯，依賴最容易變的資料存取細節。** 資料庫換了、資料表改了，商業邏輯層就得跟著改。
2. **下層的型別往上漏。** `GetOrders()` 直接回傳資料存取層的 `OrderRow`，展示層為了顯示它，也認得了 `OrderRow`，所以檢查結果出現 `Presentation → DataAccess`。原本說好「展示層不碰資料存取層」，實際上已經被打破了。

#### 好處

- **關注點分離**：畫面、規則、資料庫各有固定的位置，程式大了也找得到東西。
- **重複使用**：資料存取集中在 `SqlOrderDal`，建立訂單和訂單列表都用它，不用每個地方各寫一次 SQL。
- **限制誰能跟誰溝通**：每一層只跟相鄰的層打交道，改一層時，受影響的範圍比較小。
- **容易上手**：概念直覺，大部分人第一次接觸的分層就是它，簡單的程式用它就夠了。

#### 代價

- **商業邏輯沒辦法單獨測試。** 範例把資料庫設成連不上，只是想確認「數量 3 是合法的」這條規則，`OrderService` 卻直接失敗，因為它一定會去呼叫真的資料庫。要測規則，就得準備測試用的資料庫。
- **換資料庫很痛。** `OrderService` 認得的是 `SqlOrderDal` 這個具體類別，要換成別的儲存方式，商業邏輯層也要改。
- **規則容易散落。** 規則該放 BLL，但為了方便，常常有人寫在 SQL 預存程序或畫面裡，久了就說不清楚規則到底在哪。

#### 為什麼演變成 Clean Architecture

問題的根源是「商業邏輯依賴資料存取」。套用[第 10 章](../10-solid-principles/README.zh-TW.md)的依賴反轉原則就能解決：

1. 在商業邏輯層定義介面 `IOrderRepository`，說清楚「我需要能新增、查詢訂單的東西」。
2. 資料存取層反過來實作這個介面。
3. 商業邏輯層只認得介面，由程式啟動的地方決定用哪個實作。

這樣依賴方向就從「商業邏輯 → 資料存取」變成「資料存取 → 商業邏輯」：商業邏輯不依賴任何技術細節，可以單獨測試，資料庫也換得掉。把這個想法推到整個程式，讓所有依賴都指向中心的商業規則，就是[第 12 章](../12-clean-architecture/README.zh-TW.md)的 Clean Architecture。Microsoft 的架構指南也是這樣介紹兩者的關係：傳統 N 層的缺點是編譯時期的依賴由上往下，用依賴反轉原則來解決。

### 範例程式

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

輸出：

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

### C# 版本小知識

- **命名空間（C# 1.0）**：範例用 `ThreeTier.Presentation`、`ThreeTier.BusinessLogic`、`ThreeTier.DataAccess` 三個命名空間代表三層。真實專案通常每一層是一個專案（`.csproj`）。
- **record（C# 9）**：`OrderRow` 是一行的 record，代表資料表的一列。
- **關係模式與邏輯模式（C# 9）**：`quantity is < 1 or > 10`。
- **集合運算式與展開（C# 12）**：`return [.. Table];` 複製一份清單再回傳，避免外面改到「資料表」。

record 與模式見 [第 18 章](../../03-whats-new/18-csharp-versions-7-to-10/README.zh-TW.md)，集合運算式見 [第 19 章](../../03-whats-new/19-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **展示層直接存取資料庫**：畫面裡直接寫 SQL，或直接 `new SqlOrderDal()`，就跳過了商業邏輯層，規則可能被繞過。
- **把資料存取層的型別一路往上傳**：BLL 回傳 DAL 的資料列，展示層就和資料表的欄位綁在一起；資料表改一個欄位，畫面也要改。讓 BLL 回傳自己定義的型別。
- **商業邏輯層變成「轉手」層**：BLL 每個方法都只是呼叫 DAL，規則全寫在畫面或預存程序裡，分層就只剩形式。
- **以為分三個專案就夠了**：分層之後，依賴方向還是「商業邏輯依賴資料存取」，測試與替換的問題仍在。需要時改用依賴反轉，見[第 12 章](../12-clean-architecture/README.zh-TW.md)。
- **把「層」當成「機器」**：分三層不代表要部署成三台伺服器，兩者是不同的決定。

### 資料來源與延伸閱讀

- [Microsoft Learn：常見的 Web 應用程式架構](https://learn.microsoft.com/zh-tw/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)（什麼是層、傳統「N 層」架構應用程式、層與階層的差別、依賴由上往下的缺點）
- [Microsoft Learn：架構原則](https://learn.microsoft.com/zh-tw/dotnet/architecture/modern-web-apps-azure/architectural-principles)（關注點分離、封裝、依賴反轉原則）

以上連結皆於 2026-12-21 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 02-fundamentals/11-three-tier-architecture
dotnet run
```

---

[← 上一章](../10-solid-principles/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../12-clean-architecture/README.zh-TW.md)
