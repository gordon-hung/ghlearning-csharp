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
