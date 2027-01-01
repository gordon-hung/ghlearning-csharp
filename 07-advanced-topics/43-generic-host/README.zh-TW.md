# 第 43 章：Generic Host：依賴注入、設定、日誌與背景服務

[English](README.md) ｜ 繁體中文

Generic Host（泛型主機）是 .NET 程式的「外殼」：它把依賴注入、設定檔、日誌和背景服務組在一起，並負責啟動與正常關閉。ASP.NET Core 的 Web 程式和長時間執行的背景程式都建立在同一套觀念上。這一章用幾個小主機，把最容易出錯的地方實際跑出來：設定被誰蓋掉、`Singleton` 抓住 `Scoped`、改了設定檔卻沒有生效、日誌查不到欄位，以及背景服務默默停掉。

前置知識：[第 14 章 SOLID 五大原則](../../02-fundamentals/14-solid-principles/README.zh-TW.md)（依賴注入與 `ServiceCollection`）、[第 27 章 非同步進階](../../05-asynchronous-programming/27-advanced-async/README.zh-TW.md)（`CancellationToken` 與 `await foreach`）。

### 重點摘要

- `Host.CreateApplicationBuilder(args)` 一行備好依賴注入、設定、日誌；`Build()` 之後 `RunAsync()` 會執行到收到停止通知為止
- 設定來源**後面的蓋掉前面的**：`appsettings.json` → `appsettings.{環境}.json` → 使用者密碼（只有 Development）→ 環境變數 → 命令列參數
- `Singleton` 不能直接依賴 `Scoped`，要注入 `IServiceScopeFactory`，用的時候才開 scope；主機在 Development 會檢查這件事，**Production 預設不檢查**
- `IOptions<T>` 啟動後不變、`IOptionsSnapshot<T>` 每個 scope 一份、`IOptionsMonitor<T>` 隨時拿最新值
- 設定值用 `Validate` 檢查，並加上 `ValidateOnStart()`，有錯就在啟動時停下來
- 日誌寫 `"訂單 {OrderId}"` 加參數，不要用 `$"訂單 {orderId}"`，欄位才留得下來
- `BackgroundService` 要照顧停止通知與例外；.NET 11 起，它出錯時 `RunAsync` 會丟出那個例外

### 觀念講解

**比喻：** 把程式想成一間店。你寫的類別是店員，Generic Host 是店經理：開店前安排人手（依賴注入）、讀總公司和分店的規定（設定）、準備營業日誌（日誌），打烊時通知每個人把手上的事收好再離開（正常關閉）。`Singleton` 是正職店員，`Scoped` 是只為一位客人服務的臨時工。正職店員如果一直抓著第一位客人的臨時工不放，後面每位客人都會拿到第一位客人的資料。

#### 主機做了什麼

`Host.CreateApplicationBuilder(args)` 回傳的 builder 有三個主要屬性：`Services`（登記服務）、`Configuration`（設定）、`Logging`（日誌）。它預設會：

- 以**目前的工作目錄**當內容根目錄（content root），從那裡找 `appsettings.json`
- 加入下一段列出的設定來源
- 加入 Console、Debug、EventSource 的日誌輸出，Windows 上再加 EventLog
- 環境是 `Development` 時，檢查服務的生命週期與依賴是否登記齊全

環境名稱來自環境變數 `DOTNET_ENVIRONMENT`，沒設就是 `Production`。範例為了結果固定，直接在 `HostApplicationBuilderSettings` 指定環境，並用 `ClearProviders()` 拿掉預設的日誌輸出。

Web 程式用的 `WebApplication.CreateBuilder(args)` 有同樣的 `Services`、`Configuration`、`Logging`，這一章的內容都適用（Web 程式見[第 44 章](../44-aspnet-core-web-api/README.zh-TW.md)）。網路上舊文章寫的 `Host.CreateDefaultBuilder(args)` 是以回呼函式設定的舊寫法，還能用，新專案建議用這裡的寫法。

#### 設定來源的順序

同一個鍵出現在好幾個來源時，後加入的優先：

| 順序 | 來源 | 適合放 |
| --- | --- | --- |
| 1 | `appsettings.json` | 所有環境共用的預設值 |
| 2 | `appsettings.{環境}.json` | 某個環境才不同的值 |
| 3 | 使用者密碼（user secrets），只有 Development | 開發機上的密碼，存在專案資料夾外面 |
| 4 | 環境變數 | 部署時才知道的值 |
| 5 | 命令列參數 | 臨時改一次 |

階層用冒號表示，例如 `Shop:PageSize`；環境變數改用兩個底線 `Shop__PageSize`，因為有些平台的環境變數名稱不能有冒號。範例的四個鍵各由不同的來源決定，並印出是誰提供的：`Title` 只有基本檔有，`PageSize` 四個來源都有，最後由命令列參數決定。

密碼和連線字串不要寫進會提交到 Git 的 `appsettings.json`，該放哪裡見[第 45 章](../45-authentication-and-authorization/README.zh-TW.md)。

#### 生命週期陷阱：`Singleton` 抓住 `Scoped`

[第 14 章](../../02-fundamentals/14-solid-principles/README.zh-TW.md)介紹過 `Singleton` 和 `Transient`，第三種 `Scoped` 是「每個 scope 一個」。在 ASP.NET Core 裡，每個 HTTP 請求就是一個 scope；資料庫的 `DbContext` 預設也是 `Scoped`。

`Singleton` 只建立一次，建構函式注入的東西會跟著它活到程式結束。範例的 `CapturingReport` 是 `Singleton`，注入了 `Scoped` 的 `RequestInfo`，結果兩個 scope 都拿到同一個 #2。實務上這會變成「看到別人的資料」，或好幾個請求同時用同一個 `DbContext`。

正確做法是注入 `IServiceScopeFactory`，要用時才 `CreateScope()`，用完就釋放，如範例的 `ScopedReport`。

主機在 Development 會在 `Build()` 時就丟出例外並指出是哪兩個服務；Production 預設不檢查，會照常執行。所以至少要在 Development 環境啟動過一次，不要第一次就在正式環境發現。

#### 三種 `IOptions`

Options 模式把一段設定對應到一個類別，用的人拿到的是有型別的 `CartOptions`，不必到處寫 `"Cart:MaxItems"` 字串。`AddOptions<CartOptions>().BindConfiguration("Cart")` 登記後，有三種拿法：

| | 登記為 | 設定檔改變後 | 用在 |
| --- | --- | --- | --- |
| `IOptions<T>` | `Singleton` | 不變，要重新啟動 | 啟動後不會改的設定（多數情況） |
| `IOptionsSnapshot<T>` | `Scoped` | 新的 scope 才看得到，同一個 scope 內不變 | 一個請求內要前後一致；不能注入 `Singleton` |
| `IOptionsMonitor<T>` | `Singleton` | `CurrentValue` 是最新值，`OnChange` 會通知 | `Singleton` 與背景服務裡要跟著變的設定 |

範例在執行途中把 `MaxItems` 從 10 改成 50：`IOptions` 和舊 scope 還是 10，新 scope 和 `IOptionsMonitor` 是 50。`appsettings.json` 預設會監看檔案變更；環境變數和命令列參數在程式執行中不會重新讀取。

`IOptionsSnapshot<T>` 每個 scope 都會重新繫結與驗證一次。請求量很大、設定又複雜時，官方建議改用 `IOptionsMonitor<T>`。

#### 驗證設定

設定打錯字或漏填時，繫結不會報錯，只會留下預設值。`Validate` 可以檢查，但預設要等到**第一次讀取**才執行，可能是上線幾小時後的某個請求。加上 `ValidateOnStart()`，`StartAsync` 就會丟出 `OptionsValidationException`，程式直接停在啟動階段。範例用 `MaxItems=0` 把兩種情況都跑了一次。

也可以在屬性上標 `[Range(1, 100)]` 這類標記，再呼叫 `ValidateDataAnnotations()`，這需要另外安裝 `Microsoft.Extensions.Options.DataAnnotations` 套件。

#### 結構化日誌

日誌不只給人看，也會送到日誌系統裡搜尋。`ILogger` 的訊息是**範本**，大括號裡是欄位名稱，值依序對應後面的參數。範例用 JSON 格式印出來，差別很明顯：

- `$"訂單 {orderId} ..."`：`State` 裡只有一整串文字，沒辦法查「`OrderId` 是 1001 的所有日誌」；而且就算這個等級沒有開啟，字串還是會先組好
- `"訂單 {OrderId} ...", orderId`：`State` 裡有 `OrderId` 與 `Amount` 欄位

[第 34 章](../34-garbage-collection/README.zh-TW.md)提過短命的小物件也有成本。寫得很頻繁的日誌，可以用 `[LoggerMessage]`：在 `partial` 方法上標記範本，由原始碼產生器（見[第 53 章](../../08-roslyn-sdk/53-roslyn-sdk/README.zh-TW.md)）在編譯時寫好內容，避免數值裝箱（boxing）和執行時解析範本。日誌怎麼和追蹤、指標對起來，見[第 49 章](../49-observability/README.zh-TW.md)。

另外兩個常用功能：

- **類別（category）與等級**：注入 `ILogger<OrderService>` 時，類別就是型別的完整名稱。最低等級沒設定時是 `Information`，用 `Logging:LogLevel:類別名稱` 調整，類別名稱可以只寫前綴
- **日誌範圍**：`BeginScope` 期間的每一行都會帶上同一組欄位，例如請求編號。這個 scope 和依賴注入的 scope 是兩回事；Console 要設定 `IncludeScopes` 才會印出來

#### 背景服務：`BackgroundService`

繼承 `BackgroundService`、覆寫 `ExecuteAsync`，再用 `AddHostedService<T>()` 登記，主機啟動時就會執行它。範例的 `OrderWorker` 從 `Channel<T>`（見[第 39 章](../39-producer-consumer-queues/README.zh-TW.md)）讀訂單，重點有三個：

1. **它是 `Singleton`**，所以同樣不能直接注入 `Scoped` 的服務。每處理一筆就開一個 scope，兩筆訂單才會各自拿到不同的 `RequestInfo`。
2. **正常關閉**：按 Ctrl+C、`docker stop`，或程式呼叫 `IHostApplicationLifetime.StopApplication()` 時，主機先觸發 `ApplicationStopping`，再取消 `stoppingToken`，並等 `ExecuteAsync` 結束，預設最多 30 秒（`HostOptions.ShutdownTimeout`）。所以迴圈裡的每個 `await` 都要把 `stoppingToken` 傳下去。
3. **例外**：`ExecuteAsync` 丟出沒處理的例外時，主機會記錄並停止整個程式。範例的 `FailingWorker` 出錯後，`RunAsync` 丟出同一個例外。

最後一點的行為在不同版本差很多，看舊文章時要注意：

| 版本 | `ExecuteAsync` 丟出例外時 |
| --- | --- |
| .NET 5 以前 | 例外不見了，主機繼續執行，背景工作卻已經停了 |
| .NET 6 起 | 記錄例外並停止主機，但 `RunAsync` 正常結束，程式的結束代碼通常是 0 |
| .NET 11 起 | 停止主機，而且 `RunAsync` 會丟出例外，結束代碼通常不是 0，容器或服務管理員才知道要重新啟動 |

還有一個改變：.NET 10 起，整個 `ExecuteAsync` 都在背景執行緒上執行。以前第一個 `await` 之前的部分會卡住主機啟動，所以舊程式常在開頭寫 `await Task.Yield()`，現在不需要了。

### 範例程式

範例依序建立幾個小主機，每一段示範一件事。設定檔寫在暫存資料夾，結束時會刪掉。

```csharp
using System.Text.Encodings.Web;
using System.Threading.Channels;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

// 設定檔寫在暫存資料夾，執行途中才能改內容，結束時整個刪掉
string root = Directory.CreateTempSubdirectory("generic-host-").FullName;
string settingsFile = Path.Combine(root, "appsettings.json");
File.WriteAllText(settingsFile, """
    {
      "Shop": { "Title": "早安咖啡", "Theme": "light", "Currency": "TWD", "PageSize": 10 },
      "Cart": { "MaxItems": 10 }
    }
    """);
File.WriteAllText(Path.Combine(root, "appsettings.Development.json"), """
    { "Shop": { "Theme": "dark", "Currency": "USD", "PageSize": 20 } }
    """);

try
{
    // ==== 1. 設定來源的順序 ====
    Console.WriteLine("== 1. 設定來源的順序 ==");
    Environment.SetEnvironmentVariable("Shop__Currency", "JPY");   // 環境變數用兩個底線代表冒號
    Environment.SetEnvironmentVariable("Shop__PageSize", "30");
    HostApplicationBuilder shop = CreateBuilder("Development", "--Shop:PageSize=40");
    foreach (string key in new[] { "Title", "Theme", "Currency", "PageSize" })
    {
        // 後加入的來源優先，所以從最後一個往前找
        IConfigurationProvider winner = ((IConfigurationRoot)shop.Configuration).Providers
            .Last(provider => provider.TryGet($"Shop:{key}", out _));
        Console.WriteLine($"{key} = {shop.Configuration[$"Shop:{key}"]}（{winner}）");
    }

    // ==== 2. Singleton 抓住 Scoped ====
    Console.WriteLine();
    Console.WriteLine("== 2. Singleton 抓住 Scoped ==");
    HostApplicationBuilder production = CreateBuilder("Production");
    AddReports(production.Services);
    using (IHost host = production.Build())                        // Production 預設不檢查，建置成功
    {
        for (int i = 1; i <= 2; i++)
        {
            using IServiceScope scope = host.Services.CreateScope();
            int current = scope.ServiceProvider.GetRequiredService<RequestInfo>().Id;
            int captured = scope.ServiceProvider.GetRequiredService<CapturingReport>().RequestId;
            int correct = scope.ServiceProvider.GetRequiredService<ScopedReport>().ReadRequestId();
            Console.WriteLine($"scope {i}：這次的 RequestInfo 是 #{current}，"
                + $"CapturingReport 拿到 #{captured}，ScopedReport 自己開 scope 拿到 #{correct}");
        }
    }

    HostApplicationBuilder development = CreateBuilder("Development");
    AddReports(development.Services);
    try
    {
        development.Build();                                       // Development 預設會檢查
    }
    catch (AggregateException ex)
    {
        Console.WriteLine($"Development 的 Build() 失敗：{ex.GetBaseException().Message}");
    }

    // ==== 3. 三種 IOptions ====
    Console.WriteLine();
    Console.WriteLine("== 3. 執行途中修改設定檔 ==");
    HostApplicationBuilder cart = CreateBuilder("Production");
    cart.Services.AddOptions<CartOptions>().BindConfiguration("Cart");
    using (IHost host = cart.Build())
    using (IServiceScope oldScope = host.Services.CreateScope())
    {
        var options = host.Services.GetRequiredService<IOptions<CartOptions>>();
        var monitor = host.Services.GetRequiredService<IOptionsMonitor<CartOptions>>();
        var oldSnapshot = oldScope.ServiceProvider.GetRequiredService<IOptionsSnapshot<CartOptions>>();
        Console.WriteLine($"修改前：IOptions={options.Value.MaxItems}，"
            + $"IOptionsSnapshot={oldSnapshot.Value.MaxItems}，IOptionsMonitor={monitor.CurrentValue.MaxItems}");

        var changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable? subscription = monitor.OnChange(_ => changed.TrySetResult());
        File.WriteAllText(settingsFile, """{ "Cart": { "MaxItems": 50 } }""");
        await changed.Task.WaitAsync(TimeSpan.FromSeconds(10));    // 等檔案監看通知

        using IServiceScope newScope = host.Services.CreateScope();
        var newSnapshot = newScope.ServiceProvider.GetRequiredService<IOptionsSnapshot<CartOptions>>();
        Console.WriteLine($"修改後：IOptions={options.Value.MaxItems}，"
            + $"IOptionsSnapshot 舊 scope={oldSnapshot.Value.MaxItems}、新 scope={newSnapshot.Value.MaxItems}，"
            + $"IOptionsMonitor={monitor.CurrentValue.MaxItems}");
    }

    // ==== 4. 驗證設定 ====
    Console.WriteLine();
    Console.WriteLine("== 4. 驗證設定 ==");
    foreach (bool validateOnStart in new[] { false, true })
    {
        HostApplicationBuilder invalid = CreateBuilder("Production", "--Cart:MaxItems=0");
        OptionsBuilder<CartOptions> cartOptions = invalid.Services.AddOptions<CartOptions>()
            .BindConfiguration("Cart")
            .Validate(o => o.MaxItems is >= 1 and <= 100, "Cart:MaxItems 必須在 1 到 100 之間");
        if (validateOnStart)
        {
            cartOptions.ValidateOnStart();
        }

        using IHost host = invalid.Build();
        string step = "啟動";
        try
        {
            await host.StartAsync();
            step = "第一次讀取 Value";
            _ = host.Services.GetRequiredService<IOptions<CartOptions>>().Value;
        }
        catch (OptionsValidationException ex)
        {
            Console.WriteLine($"ValidateOnStart={validateOnStart}：{step} 時失敗，{ex.Message}");
        }
        await host.StopAsync();
    }

    // ==== 5. 結構化日誌 ====
    Console.WriteLine();
    Console.WriteLine("== 5. 結構化日誌 ==");
    HostApplicationBuilder logging = CreateBuilder("Production", "--Logging:LogLevel:Shop.Noisy=Warning");
    logging.Logging.AddJsonConsole(o =>
    {
        o.IncludeScopes = true;
        o.JsonWriterOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }; // 中文不轉成 \uXXXX
    });
    using (IHost host = logging.Build())                           // Dispose 時會把還沒印的日誌寫完
    {
        var factory = host.Services.GetRequiredService<ILoggerFactory>();
        ILogger logger = factory.CreateLogger("Shop.Orders");
        int orderId = 1001;
        decimal amount = 250m;
        logger.LogInformation($"訂單 {orderId} 付款 {amount} 元");             // 不建議：只剩一整串文字
        logger.LogInformation("訂單 {OrderId} 付款 {Amount} 元", orderId, amount); // 保留欄位名稱與值
        using (logger.BeginScope("請求 {RequestId}", "R-7"))
        {
            Log.OrderPaid(logger, orderId, amount);                          // 原始碼產生器寫好的版本
        }
        logger.LogDebug("預設最低等級是 Information，這行不會出現");
        factory.CreateLogger("Shop.Noisy").LogInformation("這個類別設成 Warning，這行也不會出現");
    }

    // ==== 6. BackgroundService ====
    Console.WriteLine();
    Console.WriteLine("== 6. BackgroundService ==");
    HostApplicationBuilder worker = CreateBuilder("Development");
    Channel<Order> channel = Channel.CreateBounded<Order>(10);
    worker.Services.AddSingleton(channel.Reader);
    worker.Services.AddScoped<RequestInfo>();
    worker.Services.AddHostedService<OrderWorker>();
    using (IHost host = worker.Build())
    {
        var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
        lifetime.ApplicationStopping.Register(() => Console.WriteLine("ApplicationStopping：準備停止"));
        await host.StartAsync();
        for (int id = 1; id <= 2; id++)
        {
            var order = new Order(id, new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
            await channel.Writer.WriteAsync(order);
            await order.Done.Task;
        }
        await host.StopAsync();                                    // 觸發 stoppingToken，並等 ExecuteAsync 結束
        Console.WriteLine("StopAsync 返回：背景服務已收尾");
    }

    HostApplicationBuilder failing = CreateBuilder("Production");
    failing.Services.AddHostedService<FailingWorker>();
    try
    {
        await failing.Build().RunAsync();                          // 平常的程式寫這一行，會一直等到收到停止通知
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine($"FailingWorker 出錯，主機停止，RunAsync 丟出：{ex.Message}");
    }
}
finally
{
    Directory.Delete(root, recursive: true);
}

HostApplicationBuilder CreateBuilder(string environment, params string[] arguments)
{
    HostApplicationBuilder builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
    {
        EnvironmentName = environment,                             // 平常由 DOTNET_ENVIRONMENT 決定
        ContentRootPath = root,                                    // 去哪裡找 appsettings.json
        Args = arguments,
    });
    builder.Logging.ClearProviders();                              // 拿掉預設的輸出，避免和範例的文字混在一起
    return builder;
}

void AddReports(IServiceCollection services)
{
    services.AddScoped<RequestInfo>();
    services.AddSingleton<CapturingReport>();
    services.AddSingleton<ScopedReport>();
}

class CartOptions
{
    public int MaxItems { get; set; } = 5;
}

// 每個 scope 一個，用編號分辨是不是同一個
class RequestInfo
{
    private static int _created;

    public int Id { get; } = Interlocked.Increment(ref _created);
}

// 錯誤示範：Singleton 直接注入 Scoped，第一次拿到的那個會一直留著
class CapturingReport(RequestInfo info)
{
    public int RequestId => info.Id;
}

// 正確：注入 IServiceScopeFactory，要用時才開 scope，用完就釋放
class ScopedReport(IServiceScopeFactory scopeFactory)
{
    public int ReadRequestId()
    {
        using IServiceScope scope = scopeFactory.CreateScope();
        return scope.ServiceProvider.GetRequiredService<RequestInfo>().Id;
    }
}

static partial class Log
{
    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "訂單 {OrderId} 付款 {Amount} 元")]
    public static partial void OrderPaid(ILogger logger, int orderId, decimal amount);
}

record Order(int Id, TaskCompletionSource Done);

// 背景服務是 Singleton，所以每處理一筆就開一個 scope
class OrderWorker(ChannelReader<Order> orders, IServiceScopeFactory scopeFactory) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (Order order in orders.ReadAllAsync(stoppingToken))
            {
                await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
                RequestInfo info = scope.ServiceProvider.GetRequiredService<RequestInfo>();
                Console.WriteLine($"OrderWorker：處理訂單 {order.Id}，這個 scope 的 RequestInfo 是 #{info.Id}");
                order.Done.SetResult();
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            Console.WriteLine("OrderWorker：收到停止通知，收尾後離開");
        }
    }
}

class FailingWorker : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(50, stoppingToken);
        throw new InvalidOperationException("連不到訂單資料庫");
    }
}
```

執行結果：

```
== 1. 設定來源的順序 ==
Title = 早安咖啡（JsonConfigurationProvider for 'appsettings.json' (Optional)）
Theme = dark（JsonConfigurationProvider for 'appsettings.Development.json' (Optional)）
Currency = JPY（EnvironmentVariablesConfigurationProvider）
PageSize = 40（CommandLineConfigurationProvider）

== 2. Singleton 抓住 Scoped ==
scope 1：這次的 RequestInfo 是 #1，CapturingReport 拿到 #2，ScopedReport 自己開 scope 拿到 #3
scope 2：這次的 RequestInfo 是 #4，CapturingReport 拿到 #2，ScopedReport 自己開 scope 拿到 #5
Development 的 Build() 失敗：Error while validating the service descriptor 'ServiceType: CapturingReport Lifetime: Singleton ImplementationType: CapturingReport': Cannot consume scoped service 'RequestInfo' from singleton 'CapturingReport'.

== 3. 執行途中修改設定檔 ==
修改前：IOptions=10，IOptionsSnapshot=10，IOptionsMonitor=10
修改後：IOptions=10，IOptionsSnapshot 舊 scope=10、新 scope=50，IOptionsMonitor=50

== 4. 驗證設定 ==
ValidateOnStart=False：第一次讀取 Value 時失敗，Cart:MaxItems 必須在 1 到 100 之間
ValidateOnStart=True：啟動 時失敗，Cart:MaxItems 必須在 1 到 100 之間

== 5. 結構化日誌 ==
{"EventId":0,"LogLevel":"Information","Category":"Shop.Orders","Message":"訂單 1001 付款 250 元","State":{"{OriginalFormat}":"訂單 1001 付款 250 元"},"Scopes":[]}
{"EventId":0,"LogLevel":"Information","Category":"Shop.Orders","Message":"訂單 1001 付款 250 元","State":{"OrderId":1001,"Amount":250,"{OriginalFormat}":"訂單 {OrderId} 付款 {Amount} 元"},"Scopes":[]}
{"EventId":1,"LogLevel":"Information","Category":"Shop.Orders","Message":"訂單 1001 付款 250 元","State":{"OrderId":1001,"Amount":250,"{OriginalFormat}":"訂單 {OrderId} 付款 {Amount} 元"},"Scopes":[{"Message":"請求 R-7","RequestId":"R-7","{OriginalFormat}":"請求 {RequestId}"}]}

== 6. BackgroundService ==
OrderWorker：處理訂單 1，這個 scope 的 RequestInfo 是 #6
OrderWorker：處理訂單 2，這個 scope 的 RequestInfo 是 #7
ApplicationStopping：準備停止
OrderWorker：收到停止通知，收尾後離開
StopAsync 返回：背景服務已收尾
FailingWorker 出錯，主機停止，RunAsync 丟出：連不到訂單資料庫
```

`RequestInfo` 的編號依建立順序遞增，所以第 6 段從 #6 開始。

### 常見錯誤

- **`Singleton` 注入 `Scoped` 的服務，例如 `DbContext`**：Production 不會報錯，只會出現「資料怎麼是別人的」這類怪問題。注入 `IServiceScopeFactory`，並在 Development 環境跑過一次；`DbContext` 還可以改用工廠，見[第 46 章](../46-ef-core/README.zh-TW.md)。
- **從 `host.Services` 直接拿 `Scoped` 服務**：沒有開 scope，等於把它變成 `Singleton`，到程式結束才釋放。先 `CreateScope()`，再從 `scope.ServiceProvider` 拿。
- **找不到 `appsettings.json` 卻沒有任何錯誤**：預設的設定檔是選用的（optional），找不到就略過。內容根目錄是目前的工作目錄，從別的資料夾執行時就找不到；主控台專案要讓檔案出現在輸出資料夾，還得在 `.csproj` 設定 `CopyToOutputDirectory`。
- **改了 `appsettings.json` 卻沒有生效**：先看是不是被環境變數或命令列參數蓋掉，再看用的是不是 `IOptions<T>`。
- **環境變數寫成 `Shop:PageSize` 或 `Shop_PageSize`**：要用**兩個**底線 `Shop__PageSize`。
- **把 `IOptionsSnapshot<T>` 注入 `Singleton`**：它是 `Scoped`，會遇到同一個生命週期問題。改用 `IOptionsMonitor<T>`。
- **在建構函式裡把 `monitor.CurrentValue` 存進欄位**：之後就不會更新了。存 `IOptionsMonitor<T>` 本身，每次要用再讀 `CurrentValue`。
- **日誌用字串插值 `$"..."`**：欄位名稱不見了。分析器規則 CA2254 會提示，但預設只是建議，建置時看不到警告。
- **`LogError(ex.Message)`**：呼叫堆疊不見了。例外要當第一個參數傳：`logger.LogError(ex, "處理訂單 {OrderId} 失敗", orderId)`。
- **背景服務的迴圈沒有 `try`／`catch`**：一筆資料出錯就讓整個程式停掉。單筆的錯誤在迴圈裡處理並記錄，真的無法繼續才讓例外丟出去（見[第 20 章](../../02-fundamentals/20-exception-handling/README.zh-TW.md)）。
- **迴圈裡忘了傳 `stoppingToken`**：關閉時會卡到逾時才被強制結束，手上的工作可能只做一半。

### 資料來源與延伸閱讀

- [Microsoft Learn：.NET 泛型主機](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/generic-host)（這一章的主要來源：預設行為、停止流程）
- [Microsoft Learn：.NET 中的設定](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/configuration)（設定來源的順序）
- [Microsoft Learn：.NET 中的選項模式](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/options)（三種 `IOptions`、驗證、`IOptionsSnapshot` 的效能考量）
- [Microsoft Learn：依賴注入的服務生命週期](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/dependency-injection/service-lifetimes)
- [Microsoft Learn：依賴注入指導方針](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/dependency-injection/guidelines)（`Singleton` 抓住 `Scoped` 等反模式）
- [Microsoft Learn：在 BackgroundService 中使用範圍服務](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/scoped-service)
- [Microsoft Learn：C# 與 .NET 的記錄](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/logging/overview)（訊息範本、等級、範圍）
- [Microsoft Learn：編譯時期記錄來源產生](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/logging/source-generation)（`[LoggerMessage]`）
- [Microsoft Learn：CA2254：範本應該是靜態運算式](https://learn.microsoft.com/zh-tw/dotnet/fundamentals/code-analysis/quality-rules/ca2254)
- [Microsoft Learn：BackgroundService 將所有 ExecuteAsync 當成 Task 執行](https://learn.microsoft.com/zh-tw/dotnet/core/compatibility/extensions/10.0/backgroundservice-executeasync-task)（.NET 10 的行為變化）
- [Microsoft Learn：BackgroundService 失敗時 IHost.RunAsync 與 IHost.StopAsync 會丟出例外](https://learn.microsoft.com/zh-tw/dotnet/core/compatibility/extensions/11/ihost-runasync-stopasync-throw-backgroundservice-failure)（.NET 11 的行為變化）
- [Microsoft Learn：開發中應用程式秘密的安全儲存](https://learn.microsoft.com/zh-tw/aspnet/core/security/app-secrets)（使用者密碼）

以上連結皆於 2026-12-31 實際開啟確認。設定順序、生命週期檢查、三種 `IOptions` 的變化、驗證時機、日誌欄位與 `RunAsync` 丟出例外，都用範例程式在 .NET 11 上實際執行確認；.NET 11 以前的行為依官方文件，沒有另外執行舊版。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。第一次建置時會從 NuGet 下載 `Microsoft.Extensions.Hosting` 套件；執行時不需要網路。

```
cd 07-advanced-topics/43-generic-host
dotnet run
```

---

[← 上一章](../42-system-text-json/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../44-aspnet-core-web-api/README.zh-TW.md)
