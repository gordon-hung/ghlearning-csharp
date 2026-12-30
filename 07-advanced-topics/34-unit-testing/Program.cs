// ---- 1. 難測的寫法：結果跟著執行的時間變 ----
Console.WriteLine("== 1. 難測的寫法 ==");
Console.WriteLine($"現在是優惠時段嗎？{new HappyHourBad().IsActive()}（每次執行的答案可能不同）");

// ---- 2. 好測的寫法：時間從外面傳進來 ----
Console.WriteLine("== 2. 把時間傳進來 ==");
foreach (int hour in new[] { 14, 15, 16, 17 })
{
    FixedClock clock = new FixedClock(new DateTimeOffset(2026, 1, 5, hour, 0, 0, TimeSpan.Zero));
    Console.WriteLine($"{hour}:00 是優惠時段嗎？{new HappyHour(clock).IsActive()}");
}

// ---- 3. 正式執行時傳入真的實作 ----
Console.WriteLine("== 3. 正式執行 ==");
CheckoutService checkout = new CheckoutService(new HappyHour(TimeProvider.System), new ConsoleOrderStore());
checkout.Checkout("A001", 2);

// ---- 4. 測試的品質：故意把程式改壞，看檢查抓不抓得到 ----
Console.WriteLine("== 4. 故意改壞 ==");
(string Name, Func<int, decimal, decimal> Total)[] versions =
[
    ("正確的版本", PriceCalculator.Total),
    ("改壞：>= 寫成 >", (cups, price) => cups < 1 ? throw new ArgumentOutOfRangeException(nameof(cups)) : cups > 10 ? cups * price * 0.9m : cups * price),
    ("改壞：忘了打折", (cups, price) => cups < 1 ? throw new ArgumentOutOfRangeException(nameof(cups)) : cups * price),
    ("改壞：沒擋 0 杯", (cups, price) => cups >= 10 ? cups * price * 0.9m : cups * price),
];

foreach ((string name, Func<int, decimal, decimal> total) in versions)
{
    Console.WriteLine($"{name}：只呼叫不檢查 → {Report(CallOnly(total))}，只測 1 和 20 杯 → {Report(TypicalOnly(total))}，加上邊界與錯誤輸入 → {Report(WithBoundaries(total))}");
}

static string Report(bool passed) => passed ? "通過" : "失敗";

static bool CallOnly(Func<int, decimal, decimal> total)
{
    total(20, 60m);                                     // 跑過了，但沒有看結果對不對
    return true;
}

static bool TypicalOnly(Func<int, decimal, decimal> total) =>
    total(1, 60m) == 60m && total(20, 60m) == 1080m;

static bool WithBoundaries(Func<int, decimal, decimal> total)
{
    if (!TypicalOnly(total) || total(9, 60m) != 540m || total(10, 60m) != 540m)
    {
        return false;
    }
    try
    {
        total(0, 60m);
        return false;                                   // 應該丟出例外卻沒有
    }
    catch (ArgumentOutOfRangeException)
    {
        return true;
    }
}

// ==== 純計算：最容易測，給輸入、看輸出 ====
public static class PriceCalculator
{
    public static decimal Total(int cups, decimal unitPrice)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(cups, 1);
        decimal total = cups * unitPrice;
        return cups >= 10 ? total * 0.9m : total;       // 10 杯以上打九折
    }
}

// ==== 時間 ====
public class HappyHourBad
{
    public bool IsActive() => DateTime.Now.Hour is >= 15 and < 17; // 直接讀系統時間，測試無法控制
}

public class HappyHour(TimeProvider clock)
{
    public bool IsActive() => clock.GetLocalNow().Hour is >= 15 and < 17; // 15:00（含）到 17:00（不含）
}

public class FixedClock(DateTimeOffset now) : TimeProvider // 自己寫的假時鐘，永遠停在同一刻
{
    public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

// ==== 有依賴的服務 ====
public record Order(string Id, int Cups, decimal Total);

public interface IOrderStore
{
    void Save(Order order);
}

public class ConsoleOrderStore : IOrderStore
{
    public void Save(Order order) => Console.WriteLine($"已儲存訂單 {order.Id}：{order.Cups} 杯");
}

public class CheckoutService(HappyHour happyHour, IOrderStore store)
{
    public Order Checkout(string id, int cups)
    {
        decimal total = PriceCalculator.Total(cups, 60m);
        if (happyHour.IsActive())
        {
            total -= 10m;                               // 優惠時段每張訂單折 10 元
        }
        Order order = new Order(id, cups, total);
        store.Save(order);
        return order;
    }
}

// ==== 會等待的非同步程式 ====
public interface IReceiptSender
{
    Task SendAsync(string orderId);
}

public class RetryingReceiptSender(IReceiptSender inner, TimeProvider clock)
{
    public async Task SendAsync(string orderId)
    {
        try
        {
            await inner.SendAsync(orderId);
        }
        catch (HttpRequestException)
        {
            await Task.Delay(TimeSpan.FromSeconds(5), clock); // 等 5 秒再試一次，等待也由 clock 控制
            await inner.SendAsync(orderId);
        }
    }
}
