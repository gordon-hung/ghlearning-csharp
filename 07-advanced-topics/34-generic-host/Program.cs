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
