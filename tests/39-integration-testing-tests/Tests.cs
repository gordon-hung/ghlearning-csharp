using System.Net;
using System.Net.Http.Json;
using DotNet.Testcontainers.Builders;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using Testcontainers.PostgreSql;

[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)] // 每個測試有自己的伺服器和資料庫，可以同時跑

// ==== 在測試裡啟動整個應用程式，只換掉資料庫和寄收據 ====
sealed class ShopFactory(string? postgres) : WebApplicationFactory<Program>
{
    public FakeReceiptSender Receipts { get; } = new();

    // .NET 11 新增：在 CreateBuilder 之後、其他程式碼之前執行，所以 Program.cs 讀得到這裡的設定
    protected override void ConfigureWebApplicationBuilder(IHostApplicationBuilder builder) =>
        builder.Configuration.AddInMemoryCollection([new("ConnectionStrings:Postgres", postgres)]);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureLogging(logging => logging.ClearProviders());
        // 在 Program.cs 的登記之後執行，所以會蓋掉真的實作
        builder.ConfigureTestServices(services => services.AddSingleton<IReceiptSender>(Receipts));
    }
}

sealed class FakeReceiptSender : IReceiptSender
{
    public List<Order> Sent { get; } = [];

    public Task SendAsync(Order order)
    {
        Sent.Add(order);
        return Task.CompletedTask;
    }
}

// ==== 測試內容只寫一次，由下面兩個類別各用一種資料庫執行 ====
public abstract class OrderApiTests
{
    private ShopFactory _factory = null!;
    private HttpClient _client = null!;

    protected abstract string? CreateConnectionString();

    [TestInitialize]
    public void Start()
    {
        _factory = new ShopFactory(CreateConnectionString());
        _client = _factory.CreateClient();
    }

    [TestCleanup]
    public void Stop() => _factory?.Dispose();

    [TestMethod]
    public async Task PostOrder_Valid_CanBeReadBack()
    {
        HttpResponseMessage created = await _client.PostAsJsonAsync("/orders", new { customer = "小明", cups = 10 });

        Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);
        Order? order = await _client.GetFromJsonAsync<Order>(created.Headers.Location); // 用另一個請求讀回來，確認真的存了
        Assert.AreEqual("小明", order!.Customer);
        Assert.AreEqual(540m, order.Total);
        Assert.AreEqual(order.Id, Assert.ContainsSingle(_factory.Receipts.Sent).Id);
    }

    [TestMethod]
    [DataRow("小明", 0)]
    [DataRow("小明", 101)]
    [DataRow("", 1)]
    [DataRow("名字超過二十個字的客人名字超過二十個字的客人", 1)]
    public async Task PostOrder_Invalid_ReturnsBadRequestAndSavesNothing(string customer, int cups)
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync("/orders", new { customer, cups });

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.IsEmpty(_factory.Receipts.Sent);
        await using AsyncServiceScope scope = _factory.Services.CreateAsyncScope();
        Assert.AreEqual(0, await scope.ServiceProvider.GetRequiredService<ShopDb>().Orders.CountAsync());
    }

    [TestMethod]
    public async Task GetOrder_NotExisting_ReturnsNotFound()
    {
        HttpResponseMessage response = await _client.GetAsync("/orders/999");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    // 略過 API 的檢查，直接存進資料庫
    protected async Task SaveLongNameAsync()
    {
        await using AsyncServiceScope scope = _factory.Services.CreateAsyncScope();
        ShopDb db = scope.ServiceProvider.GetRequiredService<ShopDb>();
        db.Orders.Add(new Order { Customer = new string('長', 21), Cups = 1, Total = 60m });
        await db.SaveChangesAsync();
    }
}

[TestClass]
public sealed class SqliteOrderApiTests : OrderApiTests
{
    protected override string? CreateConnectionString() => null;

    [TestMethod]
    public async Task Save_NameTooLong_IsAcceptedBySqlite() => await SaveLongNameAsync(); // SQLite 不管長度上限，問題被藏起來
}

[TestClass]
public sealed class PostgresOrderApiTests : OrderApiTests
{
    private static PostgreSqlContainer? s_container;

    [ClassInitialize]
    public static async Task StartContainer(TestContext context)
    {
        try
        {
            PostgreSqlContainer container = new PostgreSqlBuilder("postgres:19.0-alpine").Build();
            await container.StartAsync(context.CancellationToken);
            s_container = container;
        }
        catch (DockerUnavailableException)
        {
            // 沒有 Docker：留著 null，每個測試會標成略過
        }
    }

    [ClassCleanup]
    public static async Task StopContainer()
    {
        if (s_container is not null)
        {
            await s_container.DisposeAsync();           // 停止並刪除容器
        }
    }

    protected override string? CreateConnectionString()
    {
        if (s_container is null)
        {
            Assert.Inconclusive("找不到 Docker，略過 PostgreSQL 的測試");
        }
        // 容器共用一個，資料庫每個測試一個，資料就不會互相影響
        return new NpgsqlConnectionStringBuilder(s_container.GetConnectionString()) { Database = $"test_{Guid.NewGuid():N}" }.ConnectionString;
    }

    [TestMethod]
    public async Task Save_NameTooLong_IsRejectedByPostgres()
    {
        DbUpdateException ex = await Assert.ThrowsExactlyAsync<DbUpdateException>(SaveLongNameAsync);

        Assert.AreEqual(PostgresErrorCodes.StringDataRightTruncation, ((PostgresException)ex.InnerException!).SqlState);
    }
}
