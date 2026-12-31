# 第 42 章：單元測試（MSTest、xUnit、`TimeProvider` 與測試的品質）

[English](README.md) ｜ 繁體中文

程式改了一行，怎麼知道沒有弄壞別的地方？每次都手動執行、用眼睛看輸出，很快就會漏掉。單元測試把「給這個輸入，應該得到這個結果」寫成程式，按一下就全部檢查一遍。這一章用一個飲料店的結帳程式，說明三件事：測試怎麼寫、程式怎麼設計才好測、怎麼看出一組測試有沒有用；同一組測試分別用 MSTest 和 xUnit 寫一次，最後比較怎麼選。

前置知識：[第 10 章 SOLID 五大原則](../../02-fundamentals/10-solid-principles/README.zh-TW.md)（依賴注入與假物件）、[第 16 章例外處理](../../02-fundamentals/16-exception-handling/README.zh-TW.md)、[第 22 章 async/await](../../05-asynchronous-programming/22-async-await/README.zh-TW.md)、[第 26 章反射與屬性標記](../26-reflection-and-attributes/README.zh-TW.md)（測試框架靠 `[TestMethod]` 、`[Fact]` 這類標記找到測試）。

### 重點摘要

- 一個測試分三段：Arrange（準備）、Act（執行）、Assert（檢查），名稱寫清楚「測什麼、什麼情況、預期結果」
- 測試放在獨立的專案，參考被測的專案，用 `dotnet test` 執行
- 同一個規則的多組資料用 `[DataRow]`，邊界的兩側都要測
- 程式直接讀系統時間、檔案、網路就很難測；把這些依賴從外面傳進來，測試時換成假的
- 時間用內建的 `TimeProvider`，測試時用 `FakeTimeProvider`，不用真的等
- 測試通過不代表測試有用：故意把程式改壞，測試應該要失敗
- MSTest 和 xUnit 觀念相通：已有測試的專案沿用原本的框架，新專案選順手的就好

### 觀念講解

**比喻：** 單元測試像家裡的煙霧偵測器。裝好之後平常沒有聲音，真的有煙才會響。沒接電池的偵測器也很安靜，看起來一切正常，這就是「沒有檢查結果的測試」。所以裝好後要按一下測試鈕，確認它真的會響；對測試來說，就是故意把程式改壞一次，看它會不會失敗。

#### 測試專案

測試不和正式程式放在一起，這樣發佈程式時不會帶著測試和測試框架。這一章有三個專案：

| 專案 | 內容 |
| --- | --- |
| `07-advanced-topics/42-unit-testing` | 被測的程式，也是可以執行的主控台專案 |
| `tests/42-unit-testing-tests` | MSTest 版的測試，用 `ProjectReference` 參考第一個專案 |
| `tests/42-unit-testing-xunit-tests` | xUnit 版的測試，同樣參考第一個專案 |

測試專案可以用 `dotnet new mstest` 建立。.NET 常見的測試框架有 MSTest、xUnit 和 NUnit，觀念相通，主要差在標記和 `Assert` 方法的名稱。下面先用 MSTest 說明，xUnit 的對應寫法見[MSTest 與 xUnit 怎麼選](#mstest-與-xunit-怎麼選)。測試專案只能使用被測專案裡 `public` 的型別，所以範例的類別都標了 `public`。

#### 一個測試的樣子

`[TestClass]` 標記測試類別，`[TestMethod]` 標記測試方法。方法裡分成三段：

- **Arrange**：準備輸入和要測的物件。
- **Act**：只做要測的那一件事。
- **Assert**：檢查結果。`Assert.AreEqual(預期值, 實際值)` 的順序不要顛倒，否則失敗訊息會把兩者說反。

名稱用「方法_情況_預期結果」，例如 `Total_OneCup_ReturnsUnitPrice`。測試失敗時，只看名稱就知道哪條規則壞了。

#### 多組資料與邊界

「10 杯以上打九折」這種規則，最容易寫錯的是邊界：`>=` 寫成 `>`，只差在剛好 10 杯的時候。`[DataRow]` 讓同一個測試方法用不同資料各跑一次，範例測了 9、10、20 杯。9 杯和 10 杯剛好都是 540 元：9 × 60 不打折，600 × 0.9 打折。如果 10 杯沒有打折，會得到 600，測試就會失敗。

錯誤的輸入也是規則的一部分。`Assert.ThrowsExactly<T>` 檢查程式有沒有丟出指定型別的例外，並把例外傳回來，可以再檢查 `ParamName`。

#### 讓程式好測：把依賴傳進來

`HappyHourBad` 直接讀 `DateTime.Now`，測試的結果就跟著執行的時間變：下午通過，晚上失敗。`HappyHour` 改成從建構函式收下 `TimeProvider`，正式執行時傳 `TimeProvider.System`，測試時傳假的時鐘，就能指定「現在是 17:00」。

常見的難測依賴和替換方式：

| 直接呼叫 | 改成 |
| --- | --- |
| `DateTime.Now`、`Task.Delay(時間)` | 傳入 `TimeProvider`，`Task.Delay(時間, clock)` |
| 讀寫資料庫或檔案 | 傳入自己定義的小介面，例如 `IOrderStore` |
| `new HttpClient()` | 傳入 `HttpClient`，測試時給它假的 handler（見[第 40 章](../40-ihttpclientfactory/README.zh-TW.md)） |
| `Guid.NewGuid()`、亂數 | 傳入 `Func<Guid>` 或 `Random` |

只換掉真正妨礙測試的那一個依賴就好，不需要把每個類別都配一個介面。`PriceCalculator` 這種純計算沒有外部依賴，直接測最簡單；把規則盡量寫成純計算，需要假物件的地方就會變少。

#### 假物件：stub 與 mock

測試時用來代替真實依賴的物件統稱 fake。Microsoft Learn 的說明依用途分成兩種：只負責提供資料、讓程式能跑的是 stub；測試最後會檢查它的是 mock。範例的 `FakeTimeProvider` 是 stub，`FakeOrderStore` 記下存了哪些訂單，測試再檢查 `Saved`，所以是 mock。各家文獻對這些名詞的定義不完全一致，看到時要留意上下文。

假物件可以像範例這樣手寫，也有 Moq、NSubstitute 這類套件可以產生。介面很小時，手寫的最容易讀。

#### 測試會等待的程式

`RetryingReceiptSender` 失敗後等 5 秒再試一次。因為等待也由 `TimeProvider` 控制，測試呼叫 `clock.Advance(...)` 就能把時間往前推：推 4 秒，確認還沒重試；再推 1 秒，確認重試了。範例的 15 個測試不到 1 秒就跑完。

不要在測試裡用 `Thread.Sleep` 或真的 `Task.Delay` 等結果。等太短，機器忙的時候會失敗；等太長，測試就變慢。這種「有時通過、有時失敗」的測試（flaky test）會讓人習慣忽略紅燈。

#### 怎麼看測試有沒有用

範例第 4 段把 `PriceCalculator` 改壞三次，用三種檢查去測：

| 版本 | 只呼叫不檢查 | 只測 1 和 20 杯 | 加上邊界與錯誤輸入 |
| --- | --- | --- | --- |
| 正確的版本 | 通過 | 通過 | 通過 |
| `>=` 寫成 `>` | 通過（漏掉） | 通過（漏掉） | 失敗（抓到） |
| 忘了打折 | 通過（漏掉） | 失敗（抓到） | 失敗（抓到） |
| 沒擋 0 杯 | 通過（漏掉） | 通過（漏掉） | 失敗（抓到） |

「只呼叫不檢查」執行到了程式碼，卻什麼都抓不到。所以**程式碼涵蓋率**（測試執行到多少比例的程式碼）只能告訴你哪裡完全沒測到，不能證明測過的地方是對的。

檢查一組測試時，可以問這幾個問題：

- 有沒有 `Assert`？檢查的是具體的值，還是只檢查「不是 null」？
- 預期值是自己算好的，還是用同一段程式算出來的？後者永遠會通過。
- 邊界的兩側、錯誤的輸入有沒有測？
- 會不會受時間、執行順序或其他測試影響？
- 把程式改壞一處，有沒有測試會失敗？

「故意改壞再看測試」的做法叫變異測試（mutation testing），有工具可以自動進行，手動改一行試試也很有用。

#### MSTest 與 xUnit 怎麼選

同一組測試，這一章用兩個框架各寫一次，測的規則和假物件都一樣，可以對照著看。觀念完全相通，差別在寫法和預設行為：

| | MSTest（4.5.3） | xUnit（v3 4.0.4） |
| --- | --- | --- |
| 維護者 | 微軟 | 社群，屬於 .NET Foundation |
| 標記測試類別 | `[TestClass]` | 不用標記 |
| 沒有參數的測試 | `[TestMethod]` | `[Fact]` |
| 多組資料 | `[TestMethod]` 加 `[DataRow(...)]` | `[Theory]` 加 `[InlineData(...)]` |
| 檢查相等 | `Assert.AreEqual(預期, 實際)` | `Assert.Equal(預期, 實際)` |
| 檢查例外（型別要完全相同） | `Assert.ThrowsExactly<T>` | `Assert.Throws<T>` |
| 檢查例外（子類別也算） | `Assert.Throws<T>` | `Assert.ThrowsAny<T>` |
| 每個測試前的準備 | 建構函式或 `[TestInitialize]` | 建構函式 |
| 每個測試後的清理 | `Dispose` 或 `[TestCleanup]` | `Dispose` |
| 整個類別共用一份資料 | `[ClassInitialize]`（`static` 方法） | `IClassFixture<T>` |
| 同時執行 | 預設依序，要自己加 `[assembly: Parallelize]` | 預設不同類別同時執行，同一類別依序 |
| 建立專案 | `dotnet new mstest` | 先安裝 `xunit.v3.templates`，再用 `dotnet new xunit3` |

要特別注意 `Assert.Throws<T>`：兩邊名稱相同，意思卻不同。MSTest 的接受子類別，xUnit 的要求型別完全相同。

兩個框架都會為每個測試建立新的類別物件，所以放在欄位裡的資料不會互相影響。xUnit 版的 `CheckoutServiceTests` 就利用這一點，把準備工作寫在建構函式。

選擇時可以這樣想：

- **專案已經有測試**：沿用原本的框架。兩個框架能做的事差不多，為了換而換不划算。
- **希望由微軟維護、用 SDK 內建的範本就能開始**：選 MSTest。
- **喜歡標記少、用建構函式和介面表達準備與共用**：選 xUnit。Microsoft Learn 的最佳做法文章也用 xUnit 寫範例。
- **測試會共用資料庫、檔案這類資源**：兩個都可以，但 xUnit 預設就會同時執行不同類別，要把共用資源的類別放進同一個 collection；MSTest 打開平行之後，用 `[DoNotParallelize]` 排除。

不必為了選框架花太多時間，測試檢查了什麼，比用哪個框架重要得多。

**xUnit 的版本**：官網主推的是 v3（套件名稱以 `xunit.v3` 開頭）。舊的 v2（套件 `xunit`）只修重大錯誤，NuGet 上也標成已淘汰，但 .NET SDK 11.0.101 內建的 `dotnet new xunit` 範本產生的仍是 v2。新專案請用 v3。

**`dotnet test` 的兩種模式**：`dotnet test` 可以用舊的 VSTest 或新的 Microsoft.Testing.Platform（MTP）執行測試。這個 repo 沒有另外設定，用的是預設的 VSTest。`xunit.v3` 4.0 起預設搭配 MTP，在 VSTest 模式下執行 `dotnet test` 會失敗，所以範例改用官方提供的 `xunit.v3.mtp-off`，再加上 `xunit.runner.visualstudio` 與 `Microsoft.NET.Test.Sdk`。

### 範例程式

被測的程式（`Program.cs`）：

```csharp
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
```

執行結果（第 1 段的答案會隨執行的時間改變）：

```
== 1. 難測的寫法 ==
現在是優惠時段嗎？False（每次執行的答案可能不同）
== 2. 把時間傳進來 ==
14:00 是優惠時段嗎？False
15:00 是優惠時段嗎？True
16:00 是優惠時段嗎？True
17:00 是優惠時段嗎？False
== 3. 正式執行 ==
已儲存訂單 A001：2 杯
== 4. 故意改壞 ==
正確的版本：只呼叫不檢查 → 通過，只測 1 和 20 杯 → 通過，加上邊界與錯誤輸入 → 通過
改壞：>= 寫成 >：只呼叫不檢查 → 通過，只測 1 和 20 杯 → 通過，加上邊界與錯誤輸入 → 失敗
改壞：忘了打折：只呼叫不檢查 → 通過，只測 1 和 20 杯 → 失敗，加上邊界與錯誤輸入 → 失敗
改壞：沒擋 0 杯：只呼叫不檢查 → 通過，只測 1 和 20 杯 → 通過，加上邊界與錯誤輸入 → 失敗
```

MSTest 版的測試（[`tests/42-unit-testing-tests/Tests.cs`](../../tests/42-unit-testing-tests/Tests.cs)）：

```csharp
using Microsoft.Extensions.Time.Testing;

[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)] // 測試彼此獨立，可以同時跑

[TestClass]
public sealed class PriceCalculatorTests
{
    [TestMethod]
    public void Total_OneCup_ReturnsUnitPrice()
    {
        // Arrange：準備輸入
        int cups = 1;
        decimal unitPrice = 60m;

        // Act：執行要測的那一件事
        decimal total = PriceCalculator.Total(cups, unitPrice);

        // Assert：預期值在前，實際值在後
        Assert.AreEqual(60m, total);
    }

    [TestMethod]
    [DataRow(9, 540)]                                   // 差一杯，不打折：9 × 60
    [DataRow(10, 540)]                                  // 剛好 10 杯，打九折：600 × 0.9
    [DataRow(20, 1080)]
    public void Total_AroundDiscountThreshold_ReturnsExpectedTotal(int cups, int expected)
    {
        Assert.AreEqual((decimal)expected, PriceCalculator.Total(cups, 60m));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void Total_LessThanOneCup_Throws(int cups)
    {
        ArgumentOutOfRangeException ex = Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => PriceCalculator.Total(cups, 60m));

        Assert.AreEqual("cups", ex.ParamName);
    }
}

[TestClass]
public sealed class HappyHourTests
{
    [TestMethod]
    [DataRow(14, 59, false)]
    [DataRow(15, 0, true)]
    [DataRow(16, 59, true)]
    [DataRow(17, 0, false)]
    public void IsActive_AroundBoundaries_ReturnsExpected(int hour, int minute, bool expected)
    {
        FakeTimeProvider clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 5, hour, minute, 0, TimeSpan.Zero));

        Assert.AreEqual(expected, new HappyHour(clock).IsActive());
    }
}

[TestClass]
public sealed class CheckoutServiceTests
{
    [TestMethod]
    [DataRow(12, 120)]                                  // 一般時段：2 × 60
    [DataRow(15, 110)]                                  // 優惠時段：再折 10 元
    public void Checkout_TwoCups_ReturnsAndSavesOrder(int hour, int expectedTotal)
    {
        FakeTimeProvider clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 5, hour, 0, 0, TimeSpan.Zero));
        FakeOrderStore store = new FakeOrderStore();
        CheckoutService service = new CheckoutService(new HappyHour(clock), store);

        Order order = service.Checkout("A001", 2);

        Assert.AreEqual(new Order("A001", 2, expectedTotal), order);
        Assert.AreEqual(order, Assert.ContainsSingle(store.Saved)); // 只存一次，而且存的就是這一筆
    }

    [TestMethod]
    public void Checkout_InvalidCups_SavesNothing()
    {
        FakeOrderStore store = new FakeOrderStore();
        CheckoutService service = new CheckoutService(new HappyHour(new FakeTimeProvider()), store);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => service.Checkout("A001", 0));

        Assert.IsEmpty(store.Saved);
    }
}

[TestClass]
public sealed class RetryingReceiptSenderTests
{
    [TestMethod]
    public async Task SendAsync_FirstAttemptFails_RetriesAfterFiveSeconds()
    {
        FakeTimeProvider clock = new FakeTimeProvider();
        FakeReceiptSender inner = new FakeReceiptSender(failures: 1);

        Task sending = new RetryingReceiptSender(inner, clock).SendAsync("A001");
        clock.Advance(TimeSpan.FromSeconds(4));
        Assert.IsFalse(sending.IsCompleted);            // 還差 1 秒，不該重試
        Assert.AreEqual(1, inner.Attempts);

        clock.Advance(TimeSpan.FromSeconds(1));         // 不用真的等 5 秒
        await sending;
        Assert.AreEqual(2, inner.Attempts);
    }

    [TestMethod]
    public async Task SendAsync_BothAttemptsFail_Throws()
    {
        FakeTimeProvider clock = new FakeTimeProvider();
        FakeReceiptSender inner = new FakeReceiptSender(failures: 2);

        Task sending = new RetryingReceiptSender(inner, clock).SendAsync("A001");
        clock.Advance(TimeSpan.FromSeconds(5));

        await Assert.ThrowsExactlyAsync<HttpRequestException>(() => sending);
        Assert.AreEqual(2, inner.Attempts);
    }
}

// ==== 手寫的假物件 ====
sealed class FakeOrderStore : IOrderStore
{
    public List<Order> Saved { get; } = [];
    public void Save(Order order) => Saved.Add(order);
}

sealed class FakeReceiptSender(int failures) : IReceiptSender
{
    public int Attempts { get; private set; }

    public Task SendAsync(string orderId)
    {
        Attempts++;
        return Attempts <= failures
            ? Task.FromException(new HttpRequestException("模擬的連線失敗"))
            : Task.CompletedTask;
    }
}
```

`[assembly: Parallelize(...)]` 讓測試同時執行。前提是測試之間不共用會變動的資料，所以每個測試都自己建立假物件。

xUnit 版的測試（[`tests/42-unit-testing-xunit-tests/Tests.cs`](../../tests/42-unit-testing-xunit-tests/Tests.cs)）：

```csharp
using Microsoft.Extensions.Time.Testing;

public sealed class PriceCalculatorTests                // 類別不用標記
{
    [Fact]                                              // 沒有參數的測試
    public void Total_OneCup_ReturnsUnitPrice()
    {
        Assert.Equal(60m, PriceCalculator.Total(1, 60m));
    }

    [Theory]                                            // 有參數的測試，每個 InlineData 跑一次
    [InlineData(9, 540)]
    [InlineData(10, 540)]
    [InlineData(20, 1080)]
    public void Total_AroundDiscountThreshold_ReturnsExpectedTotal(int cups, int expected)
    {
        Assert.Equal(expected, PriceCalculator.Total(cups, 60m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Total_LessThanOneCup_Throws(int cups)
    {
        Assert.Throws<ArgumentOutOfRangeException>("cups", () => PriceCalculator.Total(cups, 60m)); // 連參數名稱一起檢查
    }
}

public sealed class HappyHourTests
{
    [Theory]
    [InlineData(14, 59, false)]
    [InlineData(15, 0, true)]
    [InlineData(16, 59, true)]
    [InlineData(17, 0, false)]
    public void IsActive_AroundBoundaries_ReturnsExpected(int hour, int minute, bool expected)
    {
        FakeTimeProvider clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 5, hour, minute, 0, TimeSpan.Zero));

        Assert.Equal(expected, new HappyHour(clock).IsActive());
    }
}

public sealed class CheckoutServiceTests
{
    private readonly FakeTimeProvider _clock = new FakeTimeProvider();
    private readonly FakeOrderStore _store = new FakeOrderStore();
    private readonly CheckoutService _service;

    public CheckoutServiceTests()                       // 每個測試都會建立新的物件，所以建構函式就是「測試前的準備」
    {
        _service = new CheckoutService(new HappyHour(_clock), _store);
    }

    [Theory]
    [InlineData(12, 120)]
    [InlineData(15, 110)]
    public void Checkout_TwoCups_ReturnsAndSavesOrder(int hour, int expectedTotal)
    {
        _clock.SetUtcNow(new DateTimeOffset(2026, 1, 5, hour, 0, 0, TimeSpan.Zero));

        Order order = _service.Checkout("A001", 2);

        Assert.Equal(new Order("A001", 2, expectedTotal), order);
        Assert.Equal(order, Assert.Single(_store.Saved));
    }

    [Fact]
    public void Checkout_InvalidCups_SavesNothing()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _service.Checkout("A001", 0));

        Assert.Empty(_store.Saved);
    }
}

public sealed class RetryingReceiptSenderTests
{
    [Fact]
    public async Task SendAsync_FirstAttemptFails_RetriesAfterFiveSeconds()
    {
        FakeTimeProvider clock = new FakeTimeProvider();
        FakeReceiptSender inner = new FakeReceiptSender(failures: 1);

        Task sending = new RetryingReceiptSender(inner, clock).SendAsync("A001");
        clock.Advance(TimeSpan.FromSeconds(4));
        Assert.False(sending.IsCompleted);
        Assert.Equal(1, inner.Attempts);

        clock.Advance(TimeSpan.FromSeconds(1));
        await sending;
        Assert.Equal(2, inner.Attempts);
    }

    [Fact]
    public async Task SendAsync_BothAttemptsFail_Throws()
    {
        FakeTimeProvider clock = new FakeTimeProvider();
        FakeReceiptSender inner = new FakeReceiptSender(failures: 2);

        Task sending = new RetryingReceiptSender(inner, clock).SendAsync("A001");
        clock.Advance(TimeSpan.FromSeconds(5));

        await Assert.ThrowsAsync<HttpRequestException>(() => sending);
        Assert.Equal(2, inner.Attempts);
    }
}

// ==== 手寫的假物件（和 MSTest 版相同） ====
sealed class FakeOrderStore : IOrderStore
{
    public List<Order> Saved { get; } = [];
    public void Save(Order order) => Saved.Add(order);
}

sealed class FakeReceiptSender(int failures) : IReceiptSender
{
    public int Attempts { get; private set; }

    public Task SendAsync(string orderId)
    {
        Attempts++;
        return Attempts <= failures
            ? Task.FromException(new HttpRequestException("模擬的連線失敗"))
            : Task.CompletedTask;
    }
}
```

### 常見錯誤

- **測試沒有 `Assert`**：只要沒丟例外就會通過，結果算錯也不知道。
- **`Assert.AreEqual` 的預期值和實際值寫反**：測試照樣能抓到錯，但失敗訊息會誤導人。
- **用 `try`／`catch` 測例外**：忘了在沒丟例外時讓測試失敗，測試就永遠通過。用 `Assert.ThrowsExactly<T>`（xUnit 是 `Assert.Throws<T>`）。
- **非同步的檢查忘了 `await`**：`Assert.ThrowsExactlyAsync`（xUnit 是 `Assert.ThrowsAsync`）沒有 `await`，測試可能在檢查完成前就結束。測試方法要回傳 `Task`，不要用 `async void`。
- **測試之間共用 `static` 資料**：單獨跑會過、一起跑會失敗，或換個順序就失敗。
- **一個測試檢查很多件事**：第一個 `Assert` 失敗，後面就不會執行，也看不出是哪條規則壞了。拆成幾個測試，或用 `[DataRow]`。
- **測試內部的寫法，而不是結果**：檢查「有沒有呼叫某個私有方法」，重構時行為沒變測試卻壞了。測公開方法的結果。
- **單元測試連真的資料庫或網路**：變慢，而且對方出問題時測試也會失敗。需要驗證真的連線時，另外寫整合測試（見[第 43 章](../43-integration-testing/README.zh-TW.md)）。
- **追求 100% 涵蓋率**：為了數字補上沒有檢查結果的測試，只會得到錯誤的安全感。

### 資料來源與延伸閱讀

- [Microsoft Learn：在 .NET 中測試](https://learn.microsoft.com/zh-tw/dotnet/core/testing/)（測試的種類與工具）
- [Microsoft Learn：撰寫單元測試的最佳做法](https://learn.microsoft.com/zh-tw/dotnet/core/testing/unit-testing-best-practices)（好測試的特性、fake／stub／mock、涵蓋率）
- [Microsoft Learn：開始學習 C# 和 MSTest](https://learn.microsoft.com/zh-tw/dotnet/core/testing/unit-testing-csharp-with-mstest)
- [Microsoft Learn：MSTest 斷言](https://learn.microsoft.com/zh-tw/dotnet/core/testing/unit-testing-mstest-writing-tests-assertions)
- [Microsoft Learn：MSTest 中的數據驅動測試](https://learn.microsoft.com/zh-tw/dotnet/core/testing/unit-testing-mstest-writing-tests-data-driven)（`[DataRow]`）
- [Microsoft Learn：MSTest 測試生命週期](https://learn.microsoft.com/zh-tw/dotnet/core/testing/unit-testing-mstest-writing-tests-lifecycle)、[MSTest 中的測試執行與控制](https://learn.microsoft.com/zh-tw/dotnet/core/testing/unit-testing-mstest-writing-tests-controlling-execution)（準備與清理、平行執行）
- [Microsoft Learn：使用 dotnet test 和 xUnit 進行單元測試](https://learn.microsoft.com/zh-tw/dotnet/core/testing/unit-testing-csharp-with-xunit)（內容使用 v2 的範本）
- [xUnit.net 官網](https://xunit.net/?tabs=cs)、[v3 入門](https://xunit.net/docs/getting-started/v3/getting-started)、[共用測試資料](https://xunit.net/docs/shared-context)、[平行執行](https://xunit.net/docs/running-tests-in-parallel)、[Microsoft Testing Platform 支援](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform)、[版本與維護狀態](https://xunit.net/releases/)（英文）
- [Microsoft Learn：什麼是 TimeProvider 類別](https://learn.microsoft.com/zh-tw/dotnet/standard/datetime/timeprovider-overview)
- [Microsoft Learn：使用 FakeTimeProvider 測試](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/timeprovider-testing)
- [Microsoft Learn：使用 dotnet test 進行測試](https://learn.microsoft.com/zh-tw/dotnet/core/testing/unit-testing-with-dotnet-test)
- [Microsoft Learn：使用程式碼涵蓋範圍進行單元測試](https://learn.microsoft.com/zh-tw/dotnet/core/testing/unit-testing-code-coverage)
- [dotnet/skills：test-authoring](https://github.com/dotnet/skills/blob/main/plugins/dotnet-test/skills/test-authoring/SKILL.md)、[dotnet-testability](https://github.com/dotnet/skills/blob/main/plugins/dotnet-test/skills/dotnet-testability/SKILL.md)、[test-review](https://github.com/dotnet/skills/blob/main/plugins/dotnet-test/skills/test-review/SKILL.md)（英文；.NET Foundation and Contributors，MIT 授權。測試的寫法、依賴的替換方式與檢查測試品質的項目，參考這三份技能說明改寫）

以上連結皆於 2026-12-31 實際開啟確認。範例用的套件版本是 MSTest 4.5.3、`xunit.v3.mtp-off` 4.0.4、`xunit.runner.visualstudio` 4.0.2、`Microsoft.NET.Test.Sdk` 18.13.0 與 `Microsoft.Extensions.TimeProvider.Testing` 11.1.0（同日查詢 NuGet 時的最新正式版）。另外在 repo 外的副本把程式改壞六處（折扣的比較、折扣、輸入檢查、優惠時段的結束時間、儲存訂單、重試的等待時間），兩個版本的測試在每一處都至少有一個失敗。

### 執行範例

範例程式放在 [`Program.cs`](Program.cs)，在這個資料夾執行：

```
cd 07-advanced-topics/42-unit-testing
dotnet run
```

測試在根目錄執行，第一次會從 NuGet 下載套件：

```
dotnet test tests/42-unit-testing-tests
dotnet test tests/42-unit-testing-xunit-tests
```

xUnit v3 的測試專案本身就是可以執行的程式，也能用 `dotnet run --project tests/42-unit-testing-xunit-tests` 執行。

只跑名稱符合的測試：

```
dotnet test tests/42-unit-testing-tests --filter "FullyQualifiedName~HappyHour"
```

---

[← 上一章](../41-observability/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../43-integration-testing/README.zh-TW.md)
