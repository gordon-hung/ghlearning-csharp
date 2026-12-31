# Chapter 44: Integration testing (`WebApplicationFactory`, Testcontainers)

English ｜ [繁體中文](README.zh-TW.md)

Every part works on its own, yet the assembled program doesn't: a URL doesn't match, a JSON field has a different name, the database rejects the data. Unit tests replace external dependencies with fakes, so they can't see this kind of problem. This chapter starts a complete ASP.NET Core application inside a test and sends it real HTTP requests, then uses Testcontainers to run a real PostgreSQL and shows what testing only with SQLite would miss.

Background: [Chapter 39 ASP.NET Core web APIs](../39-aspnet-core-web-api/README.md), [Chapter 43 Unit testing](../43-unit-testing/README.md), [Chapter 40 EF Core](../40-ef-core/README.md), [Chapter 38 The Generic Host](../38-generic-host/README.md) (dependency injection and configuration).

### At a glance

- Unit tests check rules; integration tests check that the parts are connected properly: routing, JSON, input validation, dependency injection, the database
- When either would do, choose a unit test. Integration tests are slower, so keep them for the important flows
- `WebApplicationFactory<Program>` starts the whole application inside the test process, and `CreateClient()` gives you an `HttpClient` connected to it
- Replace only what a test can't control (sending email, taking payments) with `ConfigureTestServices`, and use the real thing for everything else
- Test against the same kind of database you run in production; Testcontainers uses Docker to start a throwaway one
- Give each test its own database, so tests can run in parallel and in any order

### Concepts

**Analogy:** unit tests are like inspecting parts at the factory: the bolts are hard enough, the motor turns. An integration test assembles the car and drives it around, which is when you find out the steering is connected backwards. The test drive uses a closed track instead of a real highway, just as email and payment services are replaced with fakes. But the tires must be the ones the car ships with: test with a different set and you won't notice that it skids in the rain. That is why the database should be the same kind.

#### Dividing the work with unit tests

| | Unit tests | Integration tests |
| --- | --- | --- |
| What they test | The rules in one class or method | The result of several parts working together |
| External dependencies | Replaced with fakes | Real wherever possible |
| Mistakes they catch | Wrong calculations, missed boundaries | Wrong URLs or status codes, validation that isn't active, wrong table mappings |
| Speed | Milliseconds | Much slower: the application and database have to start |
| How many | Many | Few, for the important flows |

Use unit tests for every boundary of the discount (9, 10 and 20 cups). Use an integration test for "an order can be read back after it is placed"; one successful flow and a few failures are enough.

#### `WebApplicationFactory`: starting the application in a test

The `Microsoft.AspNetCore.Mvc.Testing` package provides `WebApplicationFactory<TEntryPoint>`. It runs your `Program.cs` but replaces the web server with an in-memory `TestServer`: requests don't go over the network or use a port, while the routing, validation, dependency injection and database access behind it are all real.

- `CreateClient()` returns an `HttpClient` connected to the application, used like any other.
- `Services` is the application's container. To look at the database directly, call `CreateAsyncScope()` and get the `DbContext` from it.
- The environment defaults to `Development`, not `Production`.
- Since .NET 10, the `Program` class of a web app that uses top-level statements is `public` automatically. In earlier versions, add `public partial class Program;` at the end of `Program.cs`.

#### Replacing configuration and services

Derive from `WebApplicationFactory` and override these methods:

| What to replace | How | When it runs |
| --- | --- | --- |
| Configuration, such as a connection string | `ConfigureWebApplicationBuilder` (new in .NET 11) | Right after `CreateBuilder`, so the rest of `Program.cs` can read it |
| Services, such as sending email | `ConfigureTestServices`, called in `ConfigureWebHost` | After the registrations in `Program.cs`, so it overrides them |

The timing matters. `ConfigureAppConfiguration`, the usual choice before, only takes effect at `Build()`. The example's `Program.cs` reads the connection string before `Build()`, so with that method it would find nothing and the tests would silently use SQLite instead. (Making that swap did cause the PostgreSQL test to fail.)

The example chooses its database through configuration, so the tests don't have to touch the `DbContext` registration. If your application hard-codes the database, remove the registered `IDbContextOptionsConfiguration<TContext>` first and then call `AddDbContext` again; the official documentation shows how.

**The fewer fakes, the better.** Whatever you replace is no longer tested. The example replaces `IReceiptSender`, so if you delete the real registration from `Program.cs`, every test still passes, and the application fails in production. Test replaced services separately, or confirm them with a real request after deployment.

#### The database: why not use SQLite instead

Testing with in-memory SQLite is fast, but it isn't the same as the production database. The same EF Core code gave these results:

| Situation | SQLite | PostgreSQL |
| --- | --- | --- |
| A name longer than `HasMaxLength(20)` | Saved | Rejected (error code `22001`) |
| Saving `DateTime.Now` in a `DateTime` column | Saved | Rejected; it needs a UTC time (`DateTime.UtcNow`) |

With SQLite, tests for both mistakes pass, and the errors only appear in production. The EF Core documentation recommends testing against the database system you use in production, and advises against the InMemory provider. To make the comparison easy, the example writes its tests once in the abstract class `OrderApiTests`, and two derived classes run them with SQLite and with PostgreSQL. A real project usually needs only the PostgreSQL one.

#### Testcontainers: a real database you can throw away

[Testcontainers](https://dotnet.testcontainers.org/) controls Docker from code: it starts a container when the tests begin and deletes it when they end. The database is clean every time, nothing has to be installed first, and you never connect to one somebody else is using.

- **Pin the image version** to the one you run in production, such as `postgres:19.0-alpine`; don't use `latest`.
- **Don't hard-code ports or container names**: Testcontainers picks a free port at random. Get the result from `GetConnectionString()`.
- **Share the container, separate the databases**: starting a container takes seconds, so the whole test class shares one (`[ClassInitialize]`), and each test creates its own database in it.
- **Automatic cleanup**: Testcontainers also starts a small container called Ryuk, which deletes any leftover containers if the test process is interrupted. Don't disable it.

There are ready-made modules for SQL Server, MySQL, Redis, RabbitMQ and others besides PostgreSQL.

**When Docker isn't available**: the example catches `DockerUnavailableException` and marks the PostgreSQL tests as skipped (`Assert.Inconclusive`), while the others run as usual. Skipped doesn't mean passed: CI should have Docker, and you should check that the number of skipped tests is 0. Otherwise your most important tests may not have run for a long time.

#### Isolation: tests must not affect each other

| Approach | Advantage | Drawback |
| --- | --- | --- |
| One database per test (the example) | Simplest; tests can run in parallel | Creates the tables every time, which is slower with many tables |
| Wrap each test in a transaction and roll it back | Fast | The test and the code must share a connection; doesn't work when the code manages its own transactions |
| Share a database and clear it after each test | Tables are created only once | Tests can't run in parallel |

When you test over HTTP, the application creates the `DbContext` for each request, so a test can't easily wrap it in its own transaction. That is why the example uses the first approach.

### Example code

This chapter has two projects:

| Project | Contents |
| --- | --- |
| `07-advanced-topics/44-integration-testing` | The code under test, a small order API |
| `tests/44-integration-testing-tests` | Integration tests with MSTest |

The code under test (`Program.cs`) uses the web project SDK (`Microsoft.NET.Sdk.Web`) and references the EF Core packages for SQLite and PostgreSQL. The comments are in Traditional Chinese; the API stores an order (10% off for 10 cups or more), then sends a receipt:

```csharp
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Services.AddValidation();                       // 依 NewOrder 上的標記檢查輸入，不合格就回 400
builder.Services.AddSingleton<IReceiptSender, LogReceiptSender>();

// 有設定連線字串就用 PostgreSQL；沒有就用記憶體裡的 SQLite，方便直接執行
string? postgres = builder.Configuration.GetConnectionString("Postgres");
string sqlite = $"Data Source=shop-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
builder.Services.AddDbContext<ShopDb>(options =>
{
    if (postgres is null)
    {
        options.UseSqlite(sqlite);
    }
    else
    {
        options.UseNpgsql(postgres);
    }
});

await using WebApplication app = builder.Build();

await using SqliteConnection keepAlive = new(sqlite);   // 記憶體資料庫在最後一條連線關閉時消失，所以留一條
await keepAlive.OpenAsync();
await using (AsyncServiceScope scope = app.Services.CreateAsyncScope())
{
    // 示範用：正式環境請改用 migrations 建立資料表
    await scope.ServiceProvider.GetRequiredService<ShopDb>().Database.EnsureCreatedAsync();
}

app.MapPost("/orders", async Task<Created<Order>> (NewOrder request, ShopDb db, IReceiptSender receipts) =>
{
    decimal total = request.Cups * 60m;
    Order order = new Order
    {
        Customer = request.Customer,
        Cups = request.Cups,
        Total = request.Cups >= 10 ? total * 0.9m : total, // 10 杯以上打九折
    };
    db.Orders.Add(order);
    await db.SaveChangesAsync();
    await receipts.SendAsync(order);
    return TypedResults.Created($"/orders/{order.Id}", order);
});

app.MapGet("/orders/{id:int}", async Task<Results<Ok<Order>, NotFound>> (int id, ShopDb db) =>
    await db.Orders.FindAsync(id) is { } order ? TypedResults.Ok(order) : TypedResults.NotFound());

await app.RunAsync();

public record NewOrder(
    [Required, StringLength(20)] string Customer,
    [Range(1, 100)] int Cups);

public class Order
{
    public int Id { get; set; }
    public required string Customer { get; set; }
    public int Cups { get; set; }
    public decimal Total { get; set; }
}

public class ShopDb(DbContextOptions<ShopDb> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<Order>(order =>
        {
            order.Property(o => o.Customer).HasMaxLength(20);
            order.Property(o => o.Total).HasPrecision(10, 2);
        });
}

// 寄收據會連到外部服務，測試時換成假的
public interface IReceiptSender
{
    Task SendAsync(Order order);
}

public class LogReceiptSender(ILogger<LogReceiptSender> logger) : IReceiptSender
{
    public Task SendAsync(Order order)
    {
        logger.LogInformation("寄出訂單 {OrderId} 的收據", order.Id);
        return Task.CompletedTask;
    }
}
```

Start it with `dotnet run -- --urls http://localhost:5039` (the default port, 5000, is often taken by another program). The server keeps running until you press Ctrl+C. Send requests from another terminal (this syntax is for Bash and PowerShell 7.3 or later):

```
curl -i http://localhost:5039/orders -H 'Content-Type: application/json' -d '{"customer":"Ming","cups":10}'
curl http://localhost:5039/orders/1
curl http://localhost:5039/orders -H 'Content-Type: application/json' -d '{"customer":"Ming","cups":0}'
```

Output (some headers of the first response are omitted):

```
HTTP/1.1 201 Created
Content-Type: application/json; charset=utf-8
Location: /orders/1

{"id":1,"customer":"Ming","cups":10,"total":540.0}

{"id":1,"customer":"Ming","cups":10,"total":540.0}

{"title":"One or more validation errors occurred.","status":400,"errors":{"Cups":["The field Cups must be between 1 and 100."]}}
```

The tests ([`tests/44-integration-testing-tests/Tests.cs`](../../tests/44-integration-testing-tests/Tests.cs)):

```csharp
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
```

The result of `dotnet test` with Docker (this machine shows it in Traditional Chinese: 0 failed, 14 passed, 0 skipped, 14 in total):

```
已通過! - 失敗:     0，通過:    14，略過:     0，總計:    14
```

Without Docker, the 7 PostgreSQL tests are skipped:

```
Passed!  - Failed:     0, Passed:     7, Skipped:     7, Total:    14
```

`PostOrder_Valid_CanBeReadBack` doesn't look in the database. It sends another request to the `Location` in the response, which checks the URL as well. For the failures there is one more thing to check: that nothing was saved to the database.

### Common mistakes

- **Checking every combination with integration tests**: they are slow, and a failure doesn't tell you much about the cause. Put combinations of rules in unit tests.
- **Using the InMemory provider or SQLite in place of the production database**: see the comparison above. Passing tests don't mean production will work.
- **Sharing data between tests and relying on their order**: tests pass alone but fail together. Have each test prepare its own data.
- **Checking only the status code**: `201` doesn't prove anything was saved. Read it back and check the content.
- **Tests connecting to a development or production database**: they will change or delete its data. Always set the connection string in the tests, and fail when it is missing instead of falling back to the application's default.
- **Starting a container for every test**: all the time goes into starting databases. Share the container and separate the databases.
- **Waiting for a container with `Thread.Sleep`**: a module's `StartAsync` completes only once the database accepts connections. For your own containers, set the condition with a wait strategy.
- **Not disposing the `WebApplicationFactory`**: the server and its background services stay in memory and keep running. Call `Dispose` in `[TestCleanup]` or `[ClassCleanup]`.
- **Not noticing skipped tests**: `dotnet test` still succeeds when tests are skipped; see "When Docker isn't available" above.

### Sources and further reading

- [Microsoft Learn: Integration tests in ASP.NET Core](https://learn.microsoft.com/aspnet/core/test/integration-tests) (the main source for this note: how to divide work with unit tests, `WebApplicationFactory`, replacing configuration and services, mocking sign-in)
- [Microsoft Learn: WebApplicationFactory&lt;TEntryPoint&gt; class](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.mvc.testing.webapplicationfactory-1)
- [Microsoft Learn: Overview of testing applications that use EF Core](https://learn.microsoft.com/ef/core/testing/), [Choosing a testing strategy](https://learn.microsoft.com/ef/core/testing/choosing-a-testing-strategy) (why substituting another database isn't recommended)
- [Microsoft Learn: Testing against your production database system](https://learn.microsoft.com/ef/core/testing/testing-with-the-database) (approaches to isolation)
- [Microsoft Learn: Validation in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/validation) (`AddValidation`)
- [Testcontainers for .NET](https://dotnet.testcontainers.org/), [Best practices](https://dotnet.testcontainers.org/api/best_practices/), [PostgreSQL module](https://dotnet.testcontainers.org/modules/postgres/), [Resource Reaper (Ryuk)](https://dotnet.testcontainers.org/api/resource_reaper/), [Wait strategies](https://dotnet.testcontainers.org/api/wait_strategies/)
- [Npgsql: Date and time handling](https://www.npgsql.org/doc/types/datetime.html) (PostgreSQL's requirement for UTC times)

All links were opened and checked on 2026-12-31. The tests were run on Windows with Docker Desktop (29.10.2), and all 14 passed. They were also run in a Linux container without Docker, where 7 passed and 7 were skipped. In copies outside the repository, the code was broken in six places (input validation, the discount boundary, saving, sending the receipt, the returned URL, and the column length), and at least one test failed for each. The differences between SQLite and PostgreSQL, the timing of configuration, and tests still passing after the real registration was deleted were all confirmed by running them. Isolation by rolling back a transaction or clearing the database, and the `Program` declaration before .NET 10, follow the official documentation and were not tested with this API.

### Run the example

The example code is in [`Program.cs`](Program.cs). The first build downloads the packages from NuGet. Without a connection string it uses in-memory SQLite, so it needs no database, and the data disappears when the program ends.

```
cd 07-advanced-topics/44-integration-testing
dotnet run -- --urls http://localhost:5039
```

Run the tests from the repository root. With Docker, the first run downloads the `postgres:19.0-alpine` image (about 450 MB) and the Ryuk image:

```
dotnet test tests/44-integration-testing-tests
```

Run only the tests that don't need Docker:

```
dotnet test tests/44-integration-testing-tests --filter "FullyQualifiedName~Sqlite"
```

---

[← Previous](../43-unit-testing/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../../08-roslyn-sdk/45-roslyn-sdk/README.md)
