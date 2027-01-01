using System.Runtime.CompilerServices;

// ===== 1. 委派：把方法存進變數，之後再呼叫 =====
Console.WriteLine("== 1. 委派 ==");
PriceRule rule = MemberPrice;                    // 沒有括號：存的是方法本身，不是呼叫的結果
Console.WriteLine($"會員價：{rule(100)}");
rule = HappyHourPrice;                           // 換一個參數與回傳型別相同的方法
Console.WriteLine($"優惠時段：{rule(100)}");

// ===== 2. Func、Action 與 Lambda：不必自己宣告委派型別 =====
Console.WriteLine("== 2. Func、Action 與 Lambda ==");
Func<decimal, decimal> staffPrice = price => price * 0.5m;   // 最後一個型別是回傳值
Action<string> print = text => Console.WriteLine($"  {text}");   // Action 沒有回傳值
decimal[] prices = [50, 65, 80];
print($"會員價：{string.Join("、", Apply(prices, MemberPrice))}");
print($"員工價：{string.Join("、", Apply(prices, staffPrice))}");
print($"加 5 元：{string.Join("、", Apply(prices, price => price + 5))}");

// ===== 3. 閉包：Lambda 捕捉的是變數，不是當時的值 =====
Console.WriteLine("== 3. 閉包 ==");
decimal discount = 0.9m;
Func<decimal, decimal> discounted = price => price * discount;
discount = 0.5m;                                 // 建立 Lambda 之後才改
Console.WriteLine($"100 元打折後：{discounted(100)}");   // 用的是呼叫當下的 0.5

Func<int> nextNumber = CreateCounter();
Console.WriteLine($"取號：{nextNumber()}、{nextNumber()}、{nextNumber()}");

List<Func<int>> shared = [];
for (int i = 0; i < 3; i++)
{
    shared.Add(() => i);                         // 三個 Lambda 共用同一個 i
}
Console.WriteLine($"for 直接捕捉 i：{string.Join("、", shared.Select(f => f()))}");

List<Func<int>> copied = [];
for (int i = 0; i < 3; i++)
{
    int copy = i;                                // 每一圈都是新的變數
    copied.Add(() => copy);
}
Console.WriteLine($"for 先複製再捕捉：{string.Join("、", copied.Select(f => f()))}");

List<Func<int>> each = [];
foreach (int n in new[] { 0, 1, 2 })
{
    each.Add(() => n);                           // foreach 的變數每一圈都是新的
}
Console.WriteLine($"foreach 直接捕捉：{string.Join("、", each.Select(f => f()))}");

// ===== 4. 多播委派：一個變數裡放好幾個方法 =====
Console.WriteLine("== 4. 多播委派 ==");
Action<string> notify = name => Console.WriteLine($"  螢幕：{name} 好了");
notify += name => Console.WriteLine($"  廣播：{name} 好了");
notify("紅茶");

PriceRule combined = MemberPrice;
combined += HappyHourPrice;
Console.WriteLine($"有回傳值時只拿到最後一個：{combined(100)}");
foreach (PriceRule one in combined.GetInvocationList().Cast<PriceRule>())
{
    Console.WriteLine($"  逐一呼叫：{one(100)}");
}

Action steps = () => Console.WriteLine("  第一個：完成");
steps += () => throw new InvalidOperationException("第二個壞了");
steps += () => Console.WriteLine("  第三個：完成");
try
{
    steps();
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"  例外：{ex.Message}（第三個沒有執行）");
}

// ===== 5. 事件：只讓外面訂閱與取消，不讓外面觸發 =====
Console.WriteLine("== 5. 事件 ==");
var shop = new DrinkShop();
shop.Finish(1, "紅茶");                          // 還沒有人訂閱，什麼事都不會發生
shop.DrinkReady += ShowOnScreen;
shop.DrinkReady += (sender, e) => Console.WriteLine($"  廣播：{e.Number} 號請取餐");
shop.Finish(2, "綠茶");
// shop.DrinkReady(shop, new DrinkReadyEventArgs(3, "奶茶"));   // 編譯錯誤 CS0070：外面不能觸發
// shop.DrinkReady = null;                                      // 編譯錯誤 CS0070：外面不能清空

// ===== 6. 取消訂閱：要交回同一個方法 =====
Console.WriteLine("== 6. 取消訂閱 ==");
var kiosk = new DrinkShop();
kiosk.DrinkReady += (sender, e) => Console.WriteLine($"  Lambda 收到 {e.Name}");
kiosk.DrinkReady -= (sender, e) => Console.WriteLine($"  Lambda 收到 {e.Name}");   // 長得一樣，但不是同一個
Console.WriteLine($"用另一個 Lambda 取消後，訂閱數：{kiosk.SubscriberCount}");

EventHandler<DrinkReadyEventArgs> handler = (sender, e) => Console.WriteLine($"  handler 收到 {e.Name}");
kiosk.DrinkReady += handler;
Console.WriteLine($"加入 handler 後，訂閱數：{kiosk.SubscriberCount}");
kiosk.DrinkReady -= handler;                     // 存成變數，就能交回同一個
Console.WriteLine($"用 handler 取消後，訂閱數：{kiosk.SubscriberCount}");

// ===== 7. 忘記取消訂閱：發布者會讓訂閱者一直留在記憶體 =====
Console.WriteLine("== 7. 忘記取消訂閱 ==");
var longLived = new DrinkShop();
WeakReference forgotten = VisitWithoutLeaving(longLived);
WeakReference polite = VisitAndLeave(longLived);
GC.Collect();
GC.WaitForPendingFinalizers();
GC.Collect();
Console.WriteLine($"沒有取消訂閱的顧客還在記憶體：{forgotten.IsAlive}");
Console.WriteLine($"有取消訂閱的顧客還在記憶體：{polite.IsAlive}");
Console.WriteLine($"店裡還記著的訂閱數：{longLived.SubscriberCount}");

// ---- 方法定義區 ----

decimal MemberPrice(decimal price) => price * 0.9m;

decimal HappyHourPrice(decimal price) => price - 20;

// 做法由呼叫的人決定：rule 是參數，但它是一個方法
IEnumerable<decimal> Apply(IEnumerable<decimal> source, Func<decimal, decimal> rule)
{
    foreach (decimal price in source)
    {
        yield return rule(price);
    }
}

// count 是區域變數，但被 Lambda 捕捉，方法結束後還活著
Func<int> CreateCounter()
{
    int count = 0;
    return () => ++count;
}

void ShowOnScreen(object? sender, DrinkReadyEventArgs e) =>
    Console.WriteLine($"  螢幕：{e.Number} 號 {e.Name}");

// 用獨立的方法建立顧客，方法結束後這裡就沒有變數指著他（NoInlining 避免被併進主程式）
[MethodImpl(MethodImplOptions.NoInlining)]
static WeakReference VisitWithoutLeaving(DrinkShop shop)
{
    var customer = new Customer("小明");
    shop.DrinkReady += customer.OnDrinkReady;
    return new WeakReference(customer);          // 弱參考：看得到物件還在不在，但不會留住它
}

[MethodImpl(MethodImplOptions.NoInlining)]
static WeakReference VisitAndLeave(DrinkShop shop)
{
    var customer = new Customer("小華");
    shop.DrinkReady += customer.OnDrinkReady;
    shop.DrinkReady -= customer.OnDrinkReady;    // 同一個物件的同一個方法，可以取消
    return new WeakReference(customer);
}

// ---- 型別定義區 ----

// 委派型別：規定方法要收什麼、回傳什麼
delegate decimal PriceRule(decimal price);

// 事件要附帶的資料
class DrinkReadyEventArgs(int number, string name) : EventArgs
{
    public int Number { get; } = number;
    public string Name { get; } = name;
}

// 發布者：不知道有誰訂閱，只負責說「飲料好了」
class DrinkShop
{
    public event EventHandler<DrinkReadyEventArgs>? DrinkReady;

    public int SubscriberCount => DrinkReady?.GetInvocationList().Length ?? 0;

    public void Finish(int number, string name) =>
        OnDrinkReady(new DrinkReadyEventArgs(number, name));

    // ?. ：沒有人訂閱時 DrinkReady 是 null，就不呼叫
    protected virtual void OnDrinkReady(DrinkReadyEventArgs e) => DrinkReady?.Invoke(this, e);
}

// 訂閱者
class Customer(string name)
{
    public void OnDrinkReady(object? sender, DrinkReadyEventArgs e) =>
        Console.WriteLine($"  {name} 聽到 {e.Number} 號");
}
