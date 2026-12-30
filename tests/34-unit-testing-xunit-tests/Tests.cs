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
