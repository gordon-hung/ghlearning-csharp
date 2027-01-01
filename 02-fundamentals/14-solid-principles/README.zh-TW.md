# 第 14 章：SOLID 五大原則

[English](README.md) ｜ 繁體中文

SOLID 是五條物件導向設計原則的字首，目的都一樣：需求改變時，要動的程式越少越好、越不容易改壞別的地方。

### 重點摘要

- **S** 單一職責原則（Single Responsibility）：一個類別只該有一個「改變的理由」
- **O** 開放封閉原則（Open/Closed）：對擴充開放、對修改封閉，新功能靠「多寫一個類別」而不是「回頭改舊的 `if`」
- **L** 里氏替換原則（Liskov Substitution）：子類別要能完全代替父類別，呼叫端不會因此出錯
- **I** 介面隔離原則（Interface Segregation）：不要逼類別實作用不到的方法，大介面拆成小介面
- **D** 依賴反轉原則（Dependency Inversion）：依賴抽象（介面），不依賴具體類別；搭配依賴注入（DI）把實作從外面傳進來
- 用 `Microsoft.Extensions.DependencyInjection` 的 `ServiceCollection` 登記服務，並分辨 `Singleton` 與 `Transient` 的生命週期

### 觀念講解

[第 7–9 章](../07-classes-and-objects/README.zh-TW.md)教了類別、封裝、繼承與介面「怎麼寫」；這一章談「怎麼切」：同樣的功能，類別和介面切得好不好，決定了之後改需求時要改幾個地方。下面每一條原則都用「違反的寫法 → 改善後的寫法」對照，程式碼都在本章的範例程式裡。

這五條是原則，不是規定。小程式硬套反而多出一堆只有一行的類別；當你發現「每次改需求都要改同一個地方」「改 A 壞了 B」「寫不出測試」時，再回頭對照是哪一條被違反了。

#### S：單一職責原則

**比喻：** 餐廳裡廚師負責煮、服務生負責送、櫃檯負責收錢。如果一個人全包，換菜單、換送餐方式、換收銀機都要找他，他改一件事就可能影響另外兩件。

**違反 → 改善：** `SalesReportBad.Print()` 同時負責加總、排版和輸出。只要「怎麼算」「長什麼樣子」「印到哪裡」任何一個需求改變，都得改這個類別。改善後拆成 `SalesCalculator`（計算）、`SalesFormatter`（排版）、`ConsoleReportWriter`（輸出），每個類別只有一個改變的理由。

判斷方式：試著用一句話說出這個類別在做什麼。句子裡出現「而且」「還有」，通常就是職責太多了。

#### O：開放封閉原則

**比喻：** 延長線上的插座。要多接一台電器，插上去就好，不用把延長線拆開重新接線。

**違反 → 改善：** `DiscountCalculatorBad.GetPrice()` 用 `if`／`else if` 判斷客戶類型，每多一種折扣就要回頭改這個方法，也就可能改壞原本的折扣。改善後定義 `IDiscount` 介面，每種折扣是一個類別（`NoDiscount`、`VipDiscount`、`EmployeeDiscount`），`PriceCalculator` 只認得 `IDiscount`。之後要加新的折扣，只要多寫一個類別，`PriceCalculator` 一行都不用改：對擴充開放，對修改封閉。

這和[第 9 章](../09-inheritance-and-interfaces/README.zh-TW.md)說的多型是同一件事：迴圈只呼叫 `d.Apply(...)`，不管實際是哪一種折扣。

#### L：里氏替換原則

**比喻：** 你借朋友一支「筆」，他拿到一支只能看不能寫的展示筆。它看起來是筆，但用起來不是筆，借的人就被坑了。

**違反 → 改善：** 數學上「正方形是一種長方形」，所以 `SquareBad : RectangleBad` 看起來很合理。但 `SquareBad` 為了保持正方形，設定寬的時候也會改高。呼叫端 `Resize` 只知道自己拿到長方形，設定寬 5、高 4，預期面積 20，拿到正方形卻得到 16。子類別改變了父類別承諾的行為，這就是違反里氏替換。

改善的方法是不要讓它們互相繼承：`Rectangle` 和 `Square` 都實作 `IShape`，各自算自己的面積。判斷句不只是「A 是一種 B」，而是「任何用 B 的地方換成 A，都還正確嗎？」

另一個常見的違反：子類別把父類別的方法改寫成 `throw new NotSupportedException()`。呼叫端照著父類別的承諾呼叫，卻收到例外。

#### I：介面隔離原則

**比喻：** 只想買一台印表機，店員卻要你簽「印表機 + 掃描器 + 傳真機」的合約，用不到的功能也得負責。

**違反 → 改善：** `IMultiFunctionDevice` 同時要求 `Print` 和 `Scan`，便宜的 `SimplePrinterBad` 不會掃描，只好在 `Scan` 裡丟出 `NotSupportedException`。呼叫端看介面以為可以掃描，執行時才出錯，這同時也違反了里氏替換。改善後拆成 `IPrinter` 和 `IScanner` 兩個小介面，`SimplePrinter` 只實作 `IPrinter`，`OfficeMachine` 兩個都實作。

.NET 自己也有這樣的例子：只要讀取的話，用 `IReadOnlyList<T>` 或 `IEnumerable<T>`，而不是要求一個包含 `Add`、`Remove` 的 `IList<T>`。

#### D：依賴反轉原則與依賴注入

**比喻：** 電器不會直接焊在發電廠的電線上，而是接「插座」這個標準規格。插座背後是台電、太陽能還是發電機，電器都不用管。

**違反 → 改善：** `OrderServiceBad` 在類別裡直接 `new EmailSender()`，訂單服務就和 Email 綁死了：要改成簡訊得改程式，寫測試時也會真的寄出 Email。改善後 `OrderService` 只依賴 `INotifier` 介面，由建構函式從外面傳入實作：

- 傳入 `EmailNotifier` 就寄 Email，傳入 `SmsNotifier` 就發簡訊，`OrderService` 不用改。
- 測試時傳入 `FakeNotifier`，它只把訊息記在清單裡，可以檢查「有沒有通知、通知了什麼」，不會真的寄出（單元測試見[第 49 章](../../07-advanced-topics/49-unit-testing/README.zh-TW.md)）。

「反轉」的意思是：原本高層的 `OrderService` 依賴低層的 `EmailSender`；改善後兩者都依賴中間的 `INotifier`，而且這個介面是照高層的需要定義的，低層反過來配合它。

**依賴注入（DI）** 是實現依賴反轉最常見的做法：類別不自己 `new` 需要的物件，而是在建構函式宣告「我需要一個 `INotifier`」，由外面傳進來。上面手動 `new OrderService(new SmsNotifier())` 就已經是依賴注入。類別一多，手動組裝很麻煩，就交給 **DI 容器**：

1. 建立 `ServiceCollection`，登記「介面 → 實作」：`services.AddSingleton<INotifier, SmsNotifier>();`
2. 呼叫 `BuildServiceProvider()` 建出容器。
3. 用 `GetRequiredService<OrderService>()` 要物件。容器看到 `OrderService` 的建構函式需要 `INotifier`，會自己找出 `SmsNotifier` 傳進去。

登記時要選**生命週期**：

| 方法 | 生命週期 | 範例裡的結果 |
| --- | --- | --- |
| `AddTransient` | 每次要都建一個新的 | 兩次拿到的 `OrderService` 不是同一個（`False`） |
| `AddScoped` | 同一個範圍（例如一個 Web 請求）內共用一個 | 範例沒有用到 |
| `AddSingleton` | 整個程式共用同一個 | 兩個 `OrderService` 裡的 `INotifier` 是同一個（`True`） |

ASP.NET Core、Worker Service 等 .NET 應用程式內建的就是這個容器，在 `Program.cs` 用 `builder.Services.Add...` 登記服務，寫法和這裡相同。

#### 從類別到整個程式

這五條原則都是在談「一個類別、一個介面」怎麼切。把同樣的想法放大到整個程式，就是應用程式架構：[第 15 章](../15-three-tier-architecture/README.zh-TW.md)先看最早的三層架構，以及它少了依賴反轉會遇到的問題；依賴反轉放大成 [第 16 章](../16-clean-architecture/README.zh-TW.md)的 Clean Architecture，單一職責與封裝延伸到 [第 17 章](../17-ddd-domain-model/README.zh-TW.md)的 DDD 領域模型，開放封閉原則對應到 [第 18 章](../18-vertical-slice-architecture/README.zh-TW.md)的 Vertical Slice（新增功能就是多一個切片），[第 19 章](../19-architecture-comparison/README.zh-TW.md)再把它們放在一起比較。

### 範例程式

這一章的專案多參考了一個 NuGet 套件 `Microsoft.Extensions.DependencyInjection`，用來示範 DI 容器，見 [`14-solid-principles.csproj`](14-solid-principles.csproj)。

```csharp
using Microsoft.Extensions.DependencyInjection;

List<decimal> sales = [1200m, 850m, 2300m];

// ---- S：單一職責原則 ----
Console.WriteLine("== S：單一職責 ==");
new SalesReportBad().Print(sales);                      // 違反：一個類別包辦計算、排版、輸出

decimal total = SalesCalculator.Total(sales);           // 改善：三件事交給三個類別
string text = SalesFormatter.Format(total);
new ConsoleReportWriter().Write(text);

// ---- O：開放封閉原則 ----
Console.WriteLine("== O：開放封閉 ==");
Console.WriteLine($"違反：VIP 價 {DiscountCalculatorBad.GetPrice("VIP", 1000m):N0}");

List<IDiscount> discounts = [new NoDiscount(), new VipDiscount(), new EmployeeDiscount()];
foreach (IDiscount d in discounts)                      // 新增折扣只要多寫一個類別
{
    Console.WriteLine($"改善：{d.Name} 價 {new PriceCalculator(d).GetPrice(1000m):N0}");
}

// ---- L：里氏替換原則 ----
Console.WriteLine("== L：里氏替換 ==");
RectangleBad rect = new RectangleBad();
RectangleBad squareAsRect = new SquareBad();            // 子類別當成父類別用
Console.WriteLine($"違反：長方形面積 {Resize(rect)}，正方形面積 {Resize(squareAsRect)}（預期 20）");

List<IShape> shapes = [new Rectangle(5, 4), new Square(4)];
foreach (IShape s in shapes)                            // 改善：兩者都是 IShape，不再互相繼承
{
    Console.WriteLine($"改善：{s.GetType().Name} 面積 {s.Area}");
}

// ---- I：介面隔離原則 ----
Console.WriteLine("== I：介面隔離 ==");
IMultiFunctionDevice cheap = new SimplePrinterBad();
cheap.Print("合約");
try
{
    cheap.Scan("合約");                                  // 違反：介面說會掃描，實際上不會
}
catch (NotSupportedException ex)
{
    Console.WriteLine($"違反：{ex.Message}");
}

IPrinter printer = new SimplePrinter();                 // 改善：只實作自己做得到的介面
printer.Print("合約");
OfficeMachine machine = new OfficeMachine();
machine.Print("報價單");
machine.Scan("報價單");

// ---- D：依賴反轉原則與依賴注入 ----
Console.WriteLine("== D：依賴反轉 ==");
new OrderServiceBad().PlaceOrder("A001");               // 違反：在類別裡直接 new EmailSender

new OrderService(new EmailNotifier()).PlaceOrder("A002"); // 改善：從建構函式傳入 INotifier
new OrderService(new SmsNotifier()).PlaceOrder("A003");   // 換成簡訊，OrderService 一行都不用改

FakeNotifier fake = new FakeNotifier();                  // 測試時傳入假的通知器
new OrderService(fake).PlaceOrder("A004");
Console.WriteLine($"假通知器收到 {fake.Messages.Count} 則：{fake.Messages[0]}");

// 依賴注入容器：登記「介面 → 實作」，由容器負責 new 並傳入建構函式
ServiceCollection services = new ServiceCollection();
services.AddSingleton<INotifier, SmsNotifier>();        // 整個程式共用同一個
services.AddTransient<OrderService>();                  // 每次要都 new 一個新的

using (ServiceProvider provider = services.BuildServiceProvider())
{
    OrderService first = provider.GetRequiredService<OrderService>();
    OrderService second = provider.GetRequiredService<OrderService>();
    first.PlaceOrder("A005");
    Console.WriteLine($"OrderService 是同一個物件？{ReferenceEquals(first, second)}");
    Console.WriteLine($"INotifier 是同一個物件？{ReferenceEquals(first.Notifier, second.Notifier)}");
}

static int Resize(RectangleBad r)
{
    r.Width = 5;
    r.Height = 4;
    return r.Area;
}

// ==== S ====
class SalesReportBad
{
    public void Print(List<decimal> amounts)
    {
        decimal sum = 0;
        foreach (decimal a in amounts)                  // 職責 1：計算
        {
            sum += a;
        }
        string line = $"銷售總計：{sum:N0} 元";          // 職責 2：排版
        Console.WriteLine($"違反：{line}");              // 職責 3：輸出
    }
}

static class SalesCalculator
{
    public static decimal Total(List<decimal> amounts) => amounts.Sum();
}

static class SalesFormatter
{
    public static string Format(decimal total) => $"銷售總計：{total:N0} 元";
}

class ConsoleReportWriter
{
    public void Write(string text) => Console.WriteLine($"改善：{text}");
}

// ==== O ====
static class DiscountCalculatorBad
{
    public static decimal GetPrice(string customerType, decimal price)
    {
        if (customerType == "VIP")                      // 每多一種客戶就要回來改這裡
        {
            return price * 0.8m;
        }
        else if (customerType == "Employee")
        {
            return price * 0.7m;
        }
        return price;
    }
}

interface IDiscount
{
    string Name { get; }
    decimal Apply(decimal price);
}

class NoDiscount : IDiscount
{
    public string Name => "一般";
    public decimal Apply(decimal price) => price;
}

class VipDiscount : IDiscount
{
    public string Name => "VIP";
    public decimal Apply(decimal price) => price * 0.8m;
}

class EmployeeDiscount : IDiscount                      // 後來新增的折扣，不用改 PriceCalculator
{
    public string Name => "員工";
    public decimal Apply(decimal price) => price * 0.7m;
}

class PriceCalculator(IDiscount discount)
{
    public decimal GetPrice(decimal price) => discount.Apply(price);
}

// ==== L ====
class RectangleBad
{
    public virtual int Width { get; set; }
    public virtual int Height { get; set; }
    public int Area => Width * Height;
}

class SquareBad : RectangleBad                          // 「正方形是一種長方形」，但行為不一樣
{
    public override int Width
    {
        get => base.Width;
        set { base.Width = value; base.Height = value; }
    }

    public override int Height
    {
        get => base.Height;
        set { base.Width = value; base.Height = value; }
    }
}

interface IShape
{
    int Area { get; }
}

record Rectangle(int Width, int Height) : IShape
{
    public int Area => Width * Height;
}

record Square(int Side) : IShape
{
    public int Area => Side * Side;
}

// ==== I ====
interface IMultiFunctionDevice
{
    void Print(string document);
    void Scan(string document);
}

class SimplePrinterBad : IMultiFunctionDevice
{
    public void Print(string document) => Console.WriteLine($"違反：列印 {document}");
    public void Scan(string document) => throw new NotSupportedException("這台印表機不會掃描");
}

interface IPrinter
{
    void Print(string document);
}

interface IScanner
{
    void Scan(string document);
}

class SimplePrinter : IPrinter
{
    public void Print(string document) => Console.WriteLine($"改善：列印 {document}");
}

class OfficeMachine : IPrinter, IScanner                // 做得到幾件事，就實作幾個介面
{
    public void Print(string document) => Console.WriteLine($"改善：事務機列印 {document}");
    public void Scan(string document) => Console.WriteLine($"改善：事務機掃描 {document}");
}

// ==== D ====
class EmailSender
{
    public void Send(string message) => Console.WriteLine($"[Email] {message}");
}

class OrderServiceBad
{
    private readonly EmailSender _sender = new EmailSender(); // 綁死在具體類別上

    public void PlaceOrder(string orderId) => _sender.Send($"違反：訂單 {orderId} 成立");
}

interface INotifier
{
    void Notify(string message);
}

class EmailNotifier : INotifier
{
    public void Notify(string message) => Console.WriteLine($"[Email] {message}");
}

class SmsNotifier : INotifier
{
    public void Notify(string message) => Console.WriteLine($"[簡訊] {message}");
}

class FakeNotifier : INotifier
{
    public List<string> Messages { get; } = [];
    public void Notify(string message) => Messages.Add(message);
}

class OrderService(INotifier notifier)                  // 只依賴介面，由外面決定用哪一個實作
{
    public INotifier Notifier => notifier;

    public void PlaceOrder(string orderId) => notifier.Notify($"改善：訂單 {orderId} 成立");
}
```

輸出：

```
== S：單一職責 ==
違反：銷售總計：4,350 元
改善：銷售總計：4,350 元
== O：開放封閉 ==
違反：VIP 價 800
改善：一般 價 1,000
改善：VIP 價 800
改善：員工 價 700
== L：里氏替換 ==
違反：長方形面積 20，正方形面積 16（預期 20）
改善：Rectangle 面積 20
改善：Square 面積 16
== I：介面隔離 ==
違反：列印 合約
違反：這台印表機不會掃描
改善：列印 合約
改善：事務機列印 報價單
改善：事務機掃描 報價單
== D：依賴反轉 ==
[Email] 違反：訂單 A001 成立
[Email] 改善：訂單 A002 成立
[簡訊] 改善：訂單 A003 成立
假通知器收到 1 則：改善：訂單 A004 成立
[簡訊] 改善：訂單 A005 成立
OrderService 是同一個物件？False
INotifier 是同一個物件？True
```

### C# 版本小知識

- **介面、繼承、`virtual`／`override`（C# 1.0）**：五條原則用到的語法最早就有，SOLID 本身和 C# 版本無關。
- **record（C# 9）**：`record Rectangle(int Width, int Height) : IShape` 一行宣告只裝資料的型別，也能實作介面。
- **主要建構函式（C# 12）**：`class OrderService(INotifier notifier)` 把建構函式參數直接寫在類別名稱後面，整個類別都能使用 `notifier`。依賴注入的類別通常只是「收下依賴、存起來」，用主要建構函式最精簡；DI 容器一樣看得懂。
- **集合運算式（C# 12）**：`[new NoDiscount(), new VipDiscount(), ...]` 建立清單。

record 見[第 10 章](../10-records-and-structs/README.zh-TW.md)與 [第 22 章](../../03-whats-new/22-csharp-versions-7-to-10/README.zh-TW.md)，主要建構函式與集合運算式見 [第 23 章](../../03-whats-new/23-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **為了原則而原則**：每個類別只有一行、每個類別都配一個只有一個實作的介面，程式反而更難讀。先寫出能動的程式，等真的出現「改一處要動很多地方」的痛點再拆。
- **把單一職責理解成「只能有一個方法」**：重點是「改變的理由」只有一個，一個類別可以有很多方法，只要都為同一件事服務。
- **用 `is` 或型別名稱判斷子類別**：`if (shape is Square)` 這類判斷散在各處，新增子類別就要到處補，違反開放封閉；通常該把行為放回各個類別裡（多型）。
- **子類別丟出 `NotSupportedException` 或忽略父類別的設定**：違反里氏替換，呼叫端只能靠「記得哪些子類別不能用」來避開。
- **以為用了 DI 容器就符合依賴反轉**：如果類別在方法裡又 `new` 具體類別，或從容器手動拿服務（`provider.GetService` 寫在商業邏輯裡），依賴還是藏在裡面。依賴應該寫在建構函式參數上，一眼就看得出來。
- **生命週期搭配錯誤**：`Singleton` 的服務依賴 `Scoped` 的服務，`Scoped` 會被一直留著，變成整個程式共用。原則是長壽的服務不要依賴短命的服務；實際的錯誤與正確寫法見[第 42 章](../../07-advanced-topics/42-generic-host/README.zh-TW.md)。`HttpClient` 是常見的例子，見[第 46 章](../../07-advanced-topics/46-ihttpclientfactory/README.zh-TW.md)。
- **忘了 `Dispose` 容器**：`ServiceProvider` 會負責釋放它建立、實作了 `IDisposable` 的服務，範例用 `using` 確保結束時釋放（`Dispose` 與 `using` 見[第 20 章](../20-exception-handling/README.zh-TW.md)與[第 34 章](../../07-advanced-topics/34-garbage-collection/README.zh-TW.md)）。

### 資料來源與延伸閱讀

- [MSDN Magazine 2014 年 5 月：C# 最佳作法 - 在 C# 中違反 SOLID 原則的風險](https://learn.microsoft.com/zh-tw/archive/msdn-magazine/2014/may/csharp-best-practices-dangers-of-violating-solid-principles-in-csharp)（Brannon King；中文版為機器翻譯，讀起來不順時可對照英文原文）
- [Visual Studio Live 2017：SOLID – 好軟體的五個命令](https://learn.microsoft.com/zh-tw/shows/visual-studio-live-2017/w19)（Chris Klug；影片為英文）
- [Microsoft Learn：架構原則](https://learn.microsoft.com/zh-tw/dotnet/architecture/modern-web-apps-azure/architectural-principles)（.NET 架構指南，包含依賴反轉、明確相依性、單一責任）
- [Microsoft Learn：.NET 相依性插入](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/dependency-injection)
- [Microsoft Learn：依賴注入基礎快速入門](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/dependency-injection-basics)
- [Microsoft Learn：服務壽命（依賴注入）](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/dependency-injection/service-lifetimes)
- [Microsoft Learn：依賴注入指導方針](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/dependency-injection-guidelines)

以上連結皆於 2026-12-21 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。第一次建置時會從 NuGet 下載 `Microsoft.Extensions.DependencyInjection`。

```
cd 02-fundamentals/14-solid-principles
dotnet run
```

---

[← 上一章](../13-iterators-and-collections/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../15-three-tier-architecture/README.zh-TW.md)
