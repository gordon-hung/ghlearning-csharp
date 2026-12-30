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
