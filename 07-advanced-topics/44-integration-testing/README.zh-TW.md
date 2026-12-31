# 第 44 章：整合測試（`WebApplicationFactory`、Testcontainers）

[English](README.md) ｜ 繁體中文

每個零件單獨測都沒問題，裝在一起卻不能用：網址對不上、JSON 欄位名稱不同、資料庫不接受這筆資料。單元測試把外部依賴換成假的，所以看不到這類問題。這一章在測試裡啟動一個完整的 ASP.NET Core 應用程式，用真的 HTTP 請求測它，再用 Testcontainers 開一個真的 PostgreSQL，看看只用 SQLite 測會漏掉什麼。

前置知識：[第 39 章 ASP.NET Core Web API](../39-aspnet-core-web-api/README.zh-TW.md)、[第 43 章單元測試](../43-unit-testing/README.zh-TW.md)、[第 40 章 EF Core](../40-ef-core/README.zh-TW.md)、[第 38 章 Generic Host](../38-generic-host/README.zh-TW.md)（依賴注入與設定）。

### 重點摘要

- 單元測試檢查規則，整合測試檢查零件有沒有接好：路由、JSON、輸入檢查、依賴注入、資料庫
- 兩種都測得到時選單元測試；整合測試較慢，只留給重要的流程
- `WebApplicationFactory<Program>` 在測試的行程裡啟動整個應用程式，`CreateClient()` 給你一個直接連到它的 `HttpClient`
- 只換掉測試控制不了的東西（寄信、付款），其他都用真的；用 `ConfigureTestServices` 替換
- 資料庫要用和正式環境同一種；Testcontainers 用 Docker 開一個用完就丟的資料庫
- 每個測試用自己的資料庫，測試就能同時跑，也不必管順序

### 觀念講解

**比喻：** 單元測試像在工廠裡逐一檢查零件：螺絲夠硬、馬達會轉。整合測試是把車組起來開一圈，才會發現方向盤接反了。試車的場地用封閉道路，不必真的上高速公路，這就是把寄信、付款這種外部服務換成假的；但是輪胎要用出貨時的那一款，換成別款試車，下雨天才打滑的問題就看不出來，這就是資料庫要用同一種的原因。

#### 和單元測試怎麼分工

| | 單元測試 | 整合測試 |
| --- | --- | --- |
| 測什麼 | 一個類別或方法的規則 | 好幾個零件接起來的結果 |
| 外部依賴 | 換成假的 | 盡量用真的 |
| 抓得到的錯 | 算錯、漏掉邊界 | 網址或狀態碼不對、輸入檢查沒生效、資料表對應錯誤 |
| 速度 | 毫秒 | 啟動應用程式與資料庫，慢很多 |
| 數量 | 多 | 少，挑重要的流程 |

折扣的每一種邊界（9、10、20 杯）用單元測試；「送出訂單後讀得回來」用整合測試，一個成功的流程加上幾個失敗的情況就夠了。

#### `WebApplicationFactory`：在測試裡啟動應用程式

套件 `Microsoft.AspNetCore.Mvc.Testing` 提供 `WebApplicationFactory<TEntryPoint>`。它會執行你的 `Program.cs`，但把網頁伺服器換成記憶體裡的 `TestServer`：請求不經過網路，也不占用連接埠，後面的路由、輸入檢查、依賴注入、資料庫存取都是真的。

- `CreateClient()` 傳回連到這個應用程式的 `HttpClient`，用法和平常一樣。
- `Services` 是應用程式的容器。要直接檢查資料庫，先 `CreateAsyncScope()` 再取出 `DbContext`。
- 環境預設是 `Development`，不是 `Production`。
- .NET 10 起，使用 top-level statements 的網站，`Program` 類別會自動是 `public`；更早的版本要在 `Program.cs` 最後加一行 `public partial class Program;`。

#### 替換設定與服務

繼承 `WebApplicationFactory`，覆寫下面的方法：

| 要換的東西 | 做法 | 執行的時機 |
| --- | --- | --- |
| 設定，例如連線字串 | `ConfigureWebApplicationBuilder`（.NET 11 新增） | `CreateBuilder` 之後，`Program.cs` 接下來的程式碼就讀得到 |
| 服務，例如寄信 | `ConfigureWebHost` 裡呼叫 `ConfigureTestServices` | `Program.cs` 登記完之後，所以會蓋掉原本的 |

時機很重要。以前常用的 `ConfigureAppConfiguration` 要到 `Build()` 才生效。範例的 `Program.cs` 在 `Build()` 之前就讀了連線字串，改用這個方法會讀不到，測試就默默改用 SQLite（實際換過，PostgreSQL 的測試因此失敗）。

範例用設定切換資料庫，所以測試不必動 `DbContext` 的登記。如果應用程式寫死了資料庫，要先移除登記的 `IDbContextOptionsConfiguration<TContext>` 再重新 `AddDbContext`，寫法見官方文件。

**假的越少越好。** 換掉的部分就不在測試範圍內。範例把 `IReceiptSender` 換成假的，因此就算從 `Program.cs` 刪掉真正的登記，測試還是全部通過，上線後卻會失敗。換掉的服務要另外測，或在部署後用一個真的請求確認。

#### 資料庫：為什麼不用 SQLite 代替

用記憶體裡的 SQLite 測很快，但它和正式的資料庫不一樣。實測同一段 EF Core 程式：

| 情況 | SQLite | PostgreSQL |
| --- | --- | --- |
| 名稱超過 `HasMaxLength(20)` | 存進去了 | 拒絕（錯誤碼 `22001`） |
| 把 `DateTime.Now` 存進 `DateTime` 欄位 | 存進去了 | 拒絕，要用 UTC 時間（`DateTime.UtcNow`） |

這兩種錯，用 SQLite 測全部通過，上線才爆發。EF Core 官方建議對正式環境使用的資料庫系統測試，也不建議用 InMemory 提供者。範例把同一組測試寫在抽象類別 `OrderApiTests`，再由兩個子類別分別用 SQLite 和 PostgreSQL 執行，方便對照；實際專案通常只需要 PostgreSQL 那一份。

#### Testcontainers：用完就丟的真資料庫

[Testcontainers](https://dotnet.testcontainers.org/) 用程式碼控制 Docker：測試開始時啟動容器，結束時刪除。每次都是乾淨的資料庫，不用先安裝，也不會連到別人正在用的那一個。

- **映像檔固定版本**，而且和正式環境相同，例如 `postgres:19.0-alpine`，不要用 `latest`。
- **不要寫死連接埠與容器名稱**：它會隨機挑沒人用的埠，用 `GetConnectionString()` 取得結果。
- **容器共用，資料庫分開**：啟動容器要好幾秒，所以整個測試類別共用一個（`[ClassInitialize]`）；每個測試在裡面建立自己的資料庫。
- **自動清理**：它會另外啟動一個小容器 Ryuk，測試行程意外中斷時負責刪除剩下的容器。不要停用它。

除了 PostgreSQL，SQL Server、MySQL、Redis、RabbitMQ 等都有現成的模組。

**沒有 Docker 的時候**：範例接住 `DockerUnavailableException`，把 PostgreSQL 的測試標成「略過」（`Assert.Inconclusive`），其他測試照常執行。略過不是通過：CI 上應該要有 Docker，並確認略過的數量是 0，否則重要的測試可能已經很久沒跑了。

#### 隔離：測試之間不能互相影響

| 做法 | 優點 | 缺點 |
| --- | --- | --- |
| 每個測試一個資料庫（範例） | 最單純，可以同時跑 | 每次都要建立資料表，資料表很多時較慢 |
| 每個測試包在交易裡，最後復原 | 快 | 測試和程式要共用同一條連線；程式自己開交易時不適用 |
| 共用資料庫，每次測試後清空 | 資料表只建立一次 | 測試不能同時跑 |

透過 HTTP 測試時，請求使用的 `DbContext` 由應用程式建立，測試不容易把它包進自己的交易，所以範例選第一種。

### 範例程式

這一章有兩個專案：

| 專案 | 內容 |
| --- | --- |
| `07-advanced-topics/44-integration-testing` | 被測的程式，一個小型的訂單 API |
| `tests/44-integration-testing-tests` | MSTest 的整合測試 |

被測的程式（`Program.cs`）使用 Web 專案的 SDK（`Microsoft.NET.Sdk.Web`），多參考 SQLite 與 PostgreSQL 的 EF Core 套件：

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

用 `dotnet run -- --urls http://localhost:5039` 執行（預設的 5000 埠常被其他程式占用，所以另外指定）。伺服器會一直執行，按 Ctrl+C 結束。在另一個終端機送請求（以下是 Bash 與 PowerShell 7.3 以上的寫法）：

```
curl -i http://localhost:5039/orders -H 'Content-Type: application/json' -d '{"customer":"Ming","cups":10}'
curl http://localhost:5039/orders/1
curl http://localhost:5039/orders -H 'Content-Type: application/json' -d '{"customer":"Ming","cups":0}'
```

執行結果（第一個請求省略了部分標頭）：

```
HTTP/1.1 201 Created
Content-Type: application/json; charset=utf-8
Location: /orders/1

{"id":1,"customer":"Ming","cups":10,"total":540.0}

{"id":1,"customer":"Ming","cups":10,"total":540.0}

{"title":"One or more validation errors occurred.","status":400,"errors":{"Cups":["The field Cups must be between 1 and 100."]}}
```

測試（[`tests/44-integration-testing-tests/Tests.cs`](../../tests/44-integration-testing-tests/Tests.cs)）：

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

執行 `dotnet test` 的結果（有 Docker）：

```
已通過! - 失敗:     0，通過:    14，略過:     0，總計:    14
```

沒有 Docker 時，PostgreSQL 的 7 個測試會略過：

```
Passed!  - Failed:     0, Passed:     7, Skipped:     7, Total:    14
```

`PostOrder_Valid_CanBeReadBack` 沒有直接看資料庫，而是用回應裡的 `Location` 再送一個請求，這樣連網址對不對也一起檢查了。失敗的情況則要多檢查一件事：資料庫裡真的什麼都沒存。

### 常見錯誤

- **用整合測試檢查每一種組合**：很慢，失敗時也不容易看出原因。規則的組合放在單元測試。
- **用 InMemory 提供者或 SQLite 代替正式的資料庫**：見上方的比較表，測試通過不代表正式環境會動。
- **測試共用資料，靠執行順序**：單獨跑會過，一起跑就失敗。每個測試準備自己的資料。
- **只檢查狀態碼**：`201` 不代表真的存了。再讀一次，確認內容。
- **測試連到開發用或正式的資料庫**：測試會改掉或刪掉資料。連線字串一律由測試指定，找不到時應該失敗，不要退回應用程式預設的那一個。
- **每個測試都啟動一個容器**：時間都花在啟動資料庫。共用容器，分開資料庫。
- **用 `Thread.Sleep` 等容器就緒**：模組的 `StartAsync` 會等到資料庫可以連線才完成；自訂的容器用 wait strategy 指定條件。
- **忘了釋放 `WebApplicationFactory`**：伺服器和背景服務會留在記憶體裡繼續執行。在 `[TestCleanup]` 或 `[ClassCleanup]` 呼叫 `Dispose`。
- **沒注意到測試被略過**：`dotnet test` 有略過的測試時仍然算成功，見上方「沒有 Docker 的時候」。

### 資料來源與延伸閱讀

- [Microsoft Learn：ASP.NET Core 中的整合測試](https://learn.microsoft.com/zh-tw/aspnet/core/test/integration-tests)（這一章的主要來源：和單元測試的分工、`WebApplicationFactory`、替換設定與服務、模擬登入）
- [Microsoft Learn：WebApplicationFactory&lt;TEntryPoint&gt; 類別](https://learn.microsoft.com/zh-tw/dotnet/api/microsoft.aspnetcore.mvc.testing.webapplicationfactory-1)
- [Microsoft Learn：使用 EF Core 的測試應用程式概述](https://learn.microsoft.com/zh-tw/ef/core/testing/)、[選擇測試策略](https://learn.microsoft.com/zh-tw/ef/core/testing/choosing-a-testing-strategy)（為什麼不建議用別的資料庫代替）
- [Microsoft Learn：針對生產資料庫系統進行測試](https://learn.microsoft.com/zh-tw/ef/core/testing/testing-with-the-database)（隔離的做法）
- [Microsoft Learn：ASP.NET Core 中的驗證](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/validation)（`AddValidation`）
- [Testcontainers for .NET](https://dotnet.testcontainers.org/)、[最佳做法](https://dotnet.testcontainers.org/api/best_practices/)、[PostgreSQL 模組](https://dotnet.testcontainers.org/modules/postgres/)、[Resource Reaper（Ryuk）](https://dotnet.testcontainers.org/api/resource_reaper/)、[Wait strategies](https://dotnet.testcontainers.org/api/wait_strategies/)（英文）
- [Npgsql：日期與時間](https://www.npgsql.org/doc/types/datetime.html)（英文；PostgreSQL 對 UTC 時間的要求）

以上連結皆於 2026-12-31 實際開啟確認。測試在 Windows 上搭配 Docker Desktop（29.10.2）執行，14 個全部通過；另外在沒有 Docker 的 Linux 容器裡執行，確認 7 個通過、7 個略過。也在 repo 外的副本把程式改壞六處（輸入檢查、折扣邊界、儲存、寄收據、回傳的網址、欄位長度），每一處都至少有一個測試失敗。SQLite 與 PostgreSQL 的差異、設定的執行時機與「刪掉真正的登記測試仍通過」都是實際執行的結果。用交易復原、清空資料庫的隔離做法，以及 .NET 10 之前的 `Program` 寫法，依官方文件整理，沒有用這個 API 實測。

### 執行範例

範例程式放在 [`Program.cs`](Program.cs)。第一次建置時會從 NuGet 下載套件；沒有設定連線字串時使用記憶體裡的 SQLite，不需要資料庫，資料在程式結束後消失。

```
cd 07-advanced-topics/44-integration-testing
dotnet run -- --urls http://localhost:5039
```

測試在根目錄執行。有 Docker 時，第一次會下載 `postgres:19.0-alpine`（約 450 MB）和 Ryuk 的映像檔：

```
dotnet test tests/44-integration-testing-tests
```

只跑不需要 Docker 的測試：

```
dotnet test tests/44-integration-testing-tests --filter "FullyQualifiedName~Sqlite"
```

---

[← 上一章](../43-unit-testing/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../../08-roslyn-sdk/45-roslyn-sdk/README.zh-TW.md)
