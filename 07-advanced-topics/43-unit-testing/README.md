# Chapter 43: Unit testing (MSTest, xUnit, `TimeProvider` and test quality)

English ｜ [繁體中文](README.zh-TW.md)

You changed one line. How do you know nothing else broke? Running the program and checking the output by eye soon misses things. Unit tests turn "given this input, expect this result" into code, so everything is checked at the press of a button. This chapter uses the checkout code of a drinks shop to cover three things: how to write tests, how to design code that is easy to test, and how to tell whether a set of tests is any good. The same tests are written once with MSTest and once with xUnit, followed by a comparison to help you choose.

Background: [Chapter 10: The SOLID principles](../../02-fundamentals/10-solid-principles/README.md) (dependency injection and fakes), [Chapter 16: Exception handling](../../02-fundamentals/16-exception-handling/README.md), [Chapter 22: async/await](../../05-asynchronous-programming/22-async-await/README.md), [Chapter 26: Reflection and attributes](../26-reflection-and-attributes/README.md) (test frameworks find tests through attributes such as `[TestMethod]` and `[Fact]`).

### At a glance

- A test has three parts: Arrange, Act and Assert. Its name says what is tested, in which situation, and what is expected
- Tests live in their own project, which references the project under test, and run with `dotnet test`
- Use `[DataRow]` for several sets of data for one rule, and test both sides of every boundary
- Code that reads the system clock, files or the network directly is hard to test; pass those dependencies in, and replace them with fakes in tests
- For time, use the built-in `TimeProvider`, with `FakeTimeProvider` in tests, so nothing really waits
- A passing test isn't necessarily a useful one: break the code on purpose, and a test should fail
- MSTest and xUnit share the same ideas: keep the framework a project already uses, and pick whichever you prefer for a new one

### Concepts

**Analogy:** a unit test is like a smoke detector. Once installed it stays silent, and sounds only when there is smoke. A detector with no battery is silent too, and everything looks fine: that is a test that never checks the result. So after installing one you press the test button to make sure it really sounds. For tests, that means breaking the code once on purpose to see whether they fail.

#### The test project

Tests are kept apart from production code, so the published program doesn't carry the tests and the test framework with it. This chapter has three projects:

| Project | Contents |
| --- | --- |
| `07-advanced-topics/43-unit-testing` | The code under test, which is also a runnable console project |
| `tests/43-unit-testing-tests` | The MSTest version of the tests, referencing the first project with a `ProjectReference` |
| `tests/43-unit-testing-xunit-tests` | The xUnit version of the tests, also referencing the first project |

You can create a test project with `dotnet new mstest`. The common .NET test frameworks are MSTest, xUnit and NUnit. The ideas are the same; mostly the names of the attributes and `Assert` methods differ. The explanations below use MSTest first; for the xUnit equivalents, see [Choosing between MSTest and xUnit](#choosing-between-mstest-and-xunit). A test project can only use the `public` types of the project under test, so the example's classes are marked `public`.

#### What a test looks like

`[TestClass]` marks a test class and `[TestMethod]` marks a test method. The method has three parts:

- **Arrange**: prepare the input and the object to test.
- **Act**: do only the one thing being tested.
- **Assert**: check the result. Keep the order `Assert.AreEqual(expected, actual)`; if you swap them, the failure message has them backwards.

Names follow "method_situation_expected result", such as `Total_OneCup_ReturnsUnitPrice`. When a test fails, the name alone tells you which rule broke.

#### Several sets of data, and boundaries

With a rule like "10% off for 10 cups or more", the boundary is the easiest part to get wrong: writing `>` instead of `>=` only matters at exactly 10 cups. `[DataRow]` runs the same test method once per set of data, and the example tests 9, 10 and 20 cups. 9 and 10 cups happen to cost the same, 540: 9 × 60 with no discount, and 600 × 0.9 with one. Without the discount, 10 cups would come to 600 and the test would fail.

Invalid input is part of the rules too. `Assert.ThrowsExactly<T>` checks that the code throws exactly that exception type, and returns the exception so you can go on to check its `ParamName`.

#### Making code testable: pass dependencies in

`HappyHourBad` reads `DateTime.Now` directly, so a test's result depends on when it runs: it passes in the afternoon and fails in the evening. `HappyHour` takes a `TimeProvider` through its constructor instead. The real program passes `TimeProvider.System`, and a test passes a fake clock that can say "it's 17:00 now".

Common dependencies that are hard to test, and what to replace them with:

| Direct call | Replace with |
| --- | --- |
| `DateTime.Now`, `Task.Delay(time)` | Pass in a `TimeProvider`, and use `Task.Delay(time, clock)` |
| Reading or writing a database or file | Pass in a small interface of your own, such as `IOrderStore` |
| `new HttpClient()` | Pass in an `HttpClient`, and give it a fake handler in tests (see [Chapter 41](../41-ihttpclientfactory/README.md)) |
| `Guid.NewGuid()`, random numbers | Pass in a `Func<Guid>` or a `Random` |

Replace only the dependency that actually gets in the way of testing; there's no need to give every class an interface. A pure calculation such as `PriceCalculator` has no outside dependencies and is the easiest thing to test. The more rules you write as pure calculations, the fewer fakes you need.

#### Fakes: stubs and mocks

An object that stands in for a real dependency in a test is generally called a fake. The Microsoft Learn article divides fakes by how they are used: one that only supplies data so the code can run is a stub, and one that the test checks at the end is a mock. In the example, `FakeTimeProvider` is a stub. `FakeOrderStore` records the saved orders and the test then checks `Saved`, so it is a mock. Not every source defines these words the same way, so pay attention to the context.

You can write fakes by hand as in the example, or generate them with packages such as Moq and NSubstitute. For a small interface, a handwritten fake is the easiest to read.

#### Testing code that waits

`RetryingReceiptSender` waits 5 seconds after a failure and tries once more. Because the wait is also controlled by `TimeProvider`, a test can move time forward with `clock.Advance(...)`: advance 4 seconds and check that it hasn't retried yet, then advance 1 more and check that it has. The example's 15 tests finish in under a second.

Don't wait for results in a test with `Thread.Sleep` or a real `Task.Delay`. Too short a wait fails on a busy machine, and too long a wait makes the tests slow. Tests that pass sometimes and fail sometimes (flaky tests) teach people to ignore failures.

#### Telling whether tests are any good

Part 4 of the example breaks `PriceCalculator` in three ways and runs three kinds of check against each version:

| Version | Call it, check nothing | Only 1 and 20 cups | Plus boundaries and invalid input |
| --- | --- | --- | --- |
| Correct | passes | passes | passes |
| `>` instead of `>=` | passes (missed) | passes (missed) | fails (caught) |
| Discount forgotten | passes (missed) | fails (caught) | fails (caught) |
| 0 cups not rejected | passes (missed) | passes (missed) | fails (caught) |

"Call it, check nothing" executes the code but catches nothing. So **code coverage** (the share of the code that tests execute) can only tell you what isn't tested at all. It can't prove that the covered code is right.

Questions to ask about a set of tests:

- Is there an `Assert`? Does it check a specific value, or only "not null"?
- Was the expected value worked out independently, or computed by the same code? The latter always passes.
- Are both sides of each boundary, and invalid input, tested?
- Can time, execution order or other tests affect the result?
- If you break the code in one place, does a test fail?

Breaking the code on purpose and watching the tests is called mutation testing. Tools can automate it, but changing one line by hand is useful too.

#### Choosing between MSTest and xUnit

This chapter writes the same set of tests once in each framework, with the same rules and the same fakes, so you can compare them side by side. The ideas are identical; the syntax and the defaults differ:

| | MSTest (4.5.3) | xUnit (v3 4.0.4) |
| --- | --- | --- |
| Maintained by | Microsoft | The community, as part of the .NET Foundation |
| Marking a test class | `[TestClass]` | Not needed |
| Test without parameters | `[TestMethod]` | `[Fact]` |
| Several sets of data | `[TestMethod]` with `[DataRow(...)]` | `[Theory]` with `[InlineData(...)]` |
| Checking equality | `Assert.AreEqual(expected, actual)` | `Assert.Equal(expected, actual)` |
| Checking an exception (exact type) | `Assert.ThrowsExactly<T>` | `Assert.Throws<T>` |
| Checking an exception (derived types count) | `Assert.Throws<T>` | `Assert.ThrowsAny<T>` |
| Setup before each test | Constructor or `[TestInitialize]` | Constructor |
| Cleanup after each test | `Dispose` or `[TestCleanup]` | `Dispose` |
| Sharing one set of data across a class | `[ClassInitialize]` (a `static` method) | `IClassFixture<T>` |
| Running in parallel | Sequential by default; add `[assembly: Parallelize]` yourself | By default different classes run in parallel, and tests in one class run in order |
| Creating a project | `dotnet new mstest` | Install `xunit.v3.templates`, then `dotnet new xunit3` |

Watch out for `Assert.Throws<T>`: the name is the same in both, but the meaning isn't. MSTest's accepts derived types, while xUnit's requires the exact type.

Both frameworks create a new instance of the class for every test, so data in fields doesn't leak from one test to another. The xUnit version of `CheckoutServiceTests` relies on this and does its setup in the constructor.

A way to choose:

- **The project already has tests**: keep its framework. Both can do much the same things, so switching for its own sake isn't worth it.
- **You want Microsoft to maintain it, and to start from a template built into the SDK**: choose MSTest.
- **You like fewer attributes, with setup and sharing expressed through constructors and interfaces**: choose xUnit. The Microsoft Learn best practices article also uses xUnit in its examples.
- **Tests share a resource such as a database or file**: either works, but xUnit runs different classes in parallel by default, so put the classes that share a resource in the same collection. In MSTest, once you turn parallelism on, exclude tests with `[DoNotParallelize]`.

Don't spend too long choosing. What the tests check matters far more than which framework they use.

**xUnit versions**: the xUnit site promotes v3 (packages starting with `xunit.v3`). The older v2 (the `xunit` package) only gets critical fixes and is marked deprecated on NuGet, yet the `dotnet new xunit` template built into .NET SDK 11.0.101 still generates v2. Use v3 for new projects.

**The two modes of `dotnet test`**: `dotnet test` can run tests with the older VSTest or the newer Microsoft.Testing.Platform (MTP). This repository doesn't configure it, so it uses the default, VSTest. Since 4.0, `xunit.v3` works with MTP by default, and `dotnet test` fails with it in VSTest mode. The example therefore uses the official `xunit.v3.mtp-off` package, together with `xunit.runner.visualstudio` and `Microsoft.NET.Test.Sdk`.

### Example code

The code under test (`Program.cs`). Comments and output are in Traditional Chinese:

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

Output (the answer in part 1 depends on when you run it):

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

In order, the output shows: whether it is happy hour right now; the same question asked with the clock fixed at 14:00, 15:00, 16:00 and 17:00; an order saved with the real clock; and the correct version and the three broken ones (`>` instead of `>=`, discount forgotten, 0 cups not rejected) against the three kinds of check, where 通過 means passed and 失敗 means failed.

The MSTest version of the tests ([`tests/43-unit-testing-tests/Tests.cs`](../../tests/43-unit-testing-tests/Tests.cs)):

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

`[assembly: Parallelize(...)]` runs the tests at the same time. That only works if tests share no changing data, so each test creates its own fakes.

The xUnit version of the tests ([`tests/43-unit-testing-xunit-tests/Tests.cs`](../../tests/43-unit-testing-xunit-tests/Tests.cs)):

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

### Common mistakes

- **A test with no `Assert`**: it passes as long as nothing throws, even when the result is wrong.
- **Swapping expected and actual in `Assert.AreEqual`**: the test still catches the error, but the failure message is misleading.
- **Testing exceptions with `try`/`catch`**: if you forget to fail the test when nothing is thrown, it always passes. Use `Assert.ThrowsExactly<T>` (`Assert.Throws<T>` in xUnit).
- **Forgetting to `await` an asynchronous check**: without `await`, `Assert.ThrowsExactlyAsync` (`Assert.ThrowsAsync` in xUnit) may not finish before the test ends. Test methods should return `Task`, not be `async void`.
- **Sharing `static` data between tests**: tests pass alone but fail together, or fail when the order changes.
- **Checking many things in one test**: once the first `Assert` fails the rest don't run, and it isn't clear which rule broke. Split the test, or use `[DataRow]`.
- **Testing how the code works instead of its result**: a test that checks whether a private method was called breaks when you refactor, even though the behavior is the same. Test the results of public methods.
- **Connecting to a real database or network in a unit test**: it is slow, and fails whenever the other side has a problem. When you need to verify the real connection, write a separate integration test (see [Chapter 44](../44-integration-testing/README.md)).
- **Chasing 100% coverage**: adding tests that check nothing just to raise the number only gives a false sense of safety.

### Sources and further reading

- [Microsoft Learn: Testing in .NET](https://learn.microsoft.com/dotnet/core/testing/) (kinds of tests, and tools)
- [Microsoft Learn: Best practices for writing unit tests](https://learn.microsoft.com/dotnet/core/testing/unit-testing-best-practices) (characteristics of good tests, fakes/stubs/mocks, coverage)
- [Microsoft Learn: Get started with C# and MSTest](https://learn.microsoft.com/dotnet/core/testing/unit-testing-csharp-with-mstest)
- [Microsoft Learn: MSTest assertions](https://learn.microsoft.com/dotnet/core/testing/unit-testing-mstest-writing-tests-assertions)
- [Microsoft Learn: Data-driven testing in MSTest](https://learn.microsoft.com/dotnet/core/testing/unit-testing-mstest-writing-tests-data-driven) (`[DataRow]`)
- [Microsoft Learn: MSTest lifecycle](https://learn.microsoft.com/dotnet/core/testing/unit-testing-mstest-writing-tests-lifecycle), [Test execution and control in MSTest](https://learn.microsoft.com/dotnet/core/testing/unit-testing-mstest-writing-tests-controlling-execution) (setup and cleanup, running in parallel)
- [Microsoft Learn: Unit testing C# using dotnet test and xUnit](https://learn.microsoft.com/dotnet/core/testing/unit-testing-csharp-with-xunit) (uses the v2 template)
- [xUnit.net](https://xunit.net/?tabs=cs), [Getting started with v3](https://xunit.net/docs/getting-started/v3/getting-started), [Sharing context between tests](https://xunit.net/docs/shared-context), [Running tests in parallel](https://xunit.net/docs/running-tests-in-parallel), [Microsoft Testing Platform support](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform), [Releases and maintenance status](https://xunit.net/releases/)
- [Microsoft Learn: What is the TimeProvider class](https://learn.microsoft.com/dotnet/standard/datetime/timeprovider-overview)
- [Microsoft Learn: Testing with FakeTimeProvider](https://learn.microsoft.com/dotnet/core/extensions/timeprovider-testing)
- [Microsoft Learn: Testing with dotnet test](https://learn.microsoft.com/dotnet/core/testing/unit-testing-with-dotnet-test)
- [Microsoft Learn: Use code coverage for unit testing](https://learn.microsoft.com/dotnet/core/testing/unit-testing-code-coverage)
- [dotnet/skills: test-authoring](https://github.com/dotnet/skills/blob/main/plugins/dotnet-test/skills/test-authoring/SKILL.md), [dotnet-testability](https://github.com/dotnet/skills/blob/main/plugins/dotnet-test/skills/dotnet-testability/SKILL.md), [test-review](https://github.com/dotnet/skills/blob/main/plugins/dotnet-test/skills/test-review/SKILL.md) (.NET Foundation and Contributors, MIT license; the advice here on writing tests, replacing dependencies and checking test quality is adapted from these three skills)

All links were opened and checked on 2026-12-31. The example uses MSTest 4.5.3, `xunit.v3.mtp-off` 4.0.4, `xunit.runner.visualstudio` 4.0.2, `Microsoft.NET.Test.Sdk` 18.13.0 and `Microsoft.Extensions.TimeProvider.Testing` 11.1.0 (the latest stable versions on NuGet that day). In copies outside the repository, the code was also broken in six places (the discount comparison, the discount, the input check, the end of happy hour, saving the order, and the retry delay), and in both versions at least one test failed for each.

### Run the example

The example code is in [`Program.cs`](Program.cs). Run it from this folder:

```
cd 07-advanced-topics/43-unit-testing
dotnet run
```

Run the tests from the repository root. The first run downloads the packages from NuGet:

```
dotnet test tests/43-unit-testing-tests
dotnet test tests/43-unit-testing-xunit-tests
```

An xUnit v3 test project is itself an executable program, so `dotnet run --project tests/43-unit-testing-xunit-tests` works too.

Run only the tests whose names match:

```
dotnet test tests/43-unit-testing-tests --filter "FullyQualifiedName~HappyHour"
```

---

[← Previous](../42-observability/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../44-integration-testing/README.md)
