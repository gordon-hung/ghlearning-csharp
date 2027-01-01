# Chapter 43: The Generic Host: dependency injection, configuration, logging and background services

English ｜ [繁體中文](README.zh-TW.md)

The Generic Host is the shell around a .NET program: it brings dependency injection, configuration, logging and background services together, and handles startup and graceful shutdown. ASP.NET Core web apps and long-running worker programs are built on the same ideas. This chapter uses several small hosts to reproduce the places where things most often go wrong: which source overrode a setting, a `Singleton` capturing a `Scoped` service, an edited settings file that has no effect, log fields you can't search, and background services that quietly stop.

Background: [Chapter 14 The SOLID principles](../../02-fundamentals/14-solid-principles/README.md) (dependency injection and `ServiceCollection`), [Chapter 27 Advanced async](../../05-asynchronous-programming/27-advanced-async/README.md) (`CancellationToken` and `await foreach`).

### At a glance

- `Host.CreateApplicationBuilder(args)` sets up dependency injection, configuration and logging in one line; after `Build()`, `RunAsync()` runs until it's told to stop
- **Later configuration sources override earlier ones**: `appsettings.json` → `appsettings.{Environment}.json` → user secrets (Development only) → environment variables → command-line arguments
- A `Singleton` must not depend directly on a `Scoped` service; inject `IServiceScopeFactory` and open a scope when you need one. The host checks this in Development, but **not in Production by default**
- `IOptions<T>` never changes after startup, `IOptionsSnapshot<T>` is one copy per scope, `IOptionsMonitor<T>` always gives the latest value
- Check settings with `Validate`, and add `ValidateOnStart()` so that mistakes stop the program at startup
- Log with `"Order {OrderId}"` plus arguments, not `$"Order {orderId}"`, so the fields are kept
- A `BackgroundService` has to handle the stop signal and exceptions; since .NET 11, `RunAsync` throws the exception when one fails

### Concepts

**Analogy:** think of the program as a shop. Your classes are the staff and the Generic Host is the manager: before opening, the manager arranges the staff (dependency injection), reads the rules from head office and from the branch (configuration) and prepares the logbook (logging); at closing time, the manager tells everyone to finish what they're doing before leaving (graceful shutdown). A `Singleton` is a permanent employee, and a `Scoped` service is a temp who serves a single customer. If a permanent employee keeps hold of the first customer's temp, every later customer gets the first customer's data.

#### What the host does

The builder returned by `Host.CreateApplicationBuilder(args)` has three main properties: `Services` (register services), `Configuration` (settings) and `Logging`. By default it:

- uses the **current working directory** as the content root, and looks for `appsettings.json` there
- adds the configuration sources listed in the next section
- adds the Console, Debug and EventSource logging providers, plus EventLog on Windows
- checks service lifetimes and missing dependencies when the environment is `Development`

The environment name comes from the `DOTNET_ENVIRONMENT` environment variable, and is `Production` if that isn't set. To keep its results fixed, the example names the environment directly in `HostApplicationBuilderSettings`, and removes the default logging output with `ClearProviders()`.

`WebApplication.CreateBuilder(args)`, used by web apps, has the same `Services`, `Configuration` and `Logging`, so everything in this chapter applies there too. For web apps, see [Chapter 44](../44-aspnet-core-web-api/README.md). `Host.CreateDefaultBuilder(args)`, which you'll see in older articles, is the earlier callback-based style. It still works, but the style shown here is recommended for new projects.

#### The order of configuration sources

When the same key appears in several sources, the one added last wins:

| Order | Source | Good for |
| --- | --- | --- |
| 1 | `appsettings.json` | defaults shared by every environment |
| 2 | `appsettings.{Environment}.json` | values that differ in one environment |
| 3 | user secrets, Development only | passwords on a development machine, stored outside the project folder |
| 4 | environment variables | values known only at deployment |
| 5 | command-line arguments | a one-off change |

Levels are separated by colons, as in `Shop:PageSize`. Environment variables use two underscores instead, `Shop__PageSize`, because some platforms don't allow colons in their names. In the example, each of the four keys is decided by a different source, and the program prints which one supplied it: only the base file has `Title`, while all four sources have `PageSize`, which the command-line argument decides.

Don't put passwords or connection strings in an `appsettings.json` that gets committed to Git; [Chapter 45](../45-authentication-and-authorization/README.md) covers where to keep them.

#### The lifetime trap: a `Singleton` capturing a `Scoped` service

[Chapter 14](../../02-fundamentals/14-solid-principles/README.md) introduced `Singleton` and `Transient`. The third lifetime, `Scoped`, means one instance per scope. In ASP.NET Core every HTTP request is a scope, and a database `DbContext` is `Scoped` by default.

A `Singleton` is created once, and whatever its constructor receives lives as long as it does, until the program ends. In the example, `CapturingReport` is a `Singleton` that takes the `Scoped` `RequestInfo`, so both scopes get the same #2. In a real program this shows up as "I can see someone else's data", or as several requests using one `DbContext` at the same time.

The fix is to inject `IServiceScopeFactory`, call `CreateScope()` when you need it and dispose the scope afterwards, as `ScopedReport` does.

In Development, `Build()` throws an exception that names the two services. Production doesn't check by default and simply runs. So start the program in the Development environment at least once, rather than finding out in production.

#### The three `IOptions` interfaces

The options pattern maps a section of the configuration onto a class, so code receives a typed `CartOptions` instead of repeating the string `"Cart:MaxItems"` everywhere. After registering it with `AddOptions<CartOptions>().BindConfiguration("Cart")`, there are three ways to get it:

| | Registered as | After the file changes | Use it for |
| --- | --- | --- | --- |
| `IOptions<T>` | `Singleton` | unchanged until a restart | settings that don't change after startup (most cases) |
| `IOptionsSnapshot<T>` | `Scoped` | visible in new scopes, constant within a scope | staying consistent within one request; can't be injected into a `Singleton` |
| `IOptionsMonitor<T>` | `Singleton` | `CurrentValue` is the latest, and `OnChange` notifies you | settings that must follow changes in a `Singleton` or background service |

The example changes `MaxItems` from 10 to 50 while running: `IOptions` and the old scope still say 10, while the new scope and `IOptionsMonitor` say 50. `appsettings.json` is watched for changes by default; environment variables and command-line arguments aren't read again while the program runs.

`IOptionsSnapshot<T>` binds and validates again for every scope. For heavy traffic with complex settings, the official guidance is to use `IOptionsMonitor<T>` instead.

#### Validating settings

When a setting is misspelled or missing, binding doesn't complain; you're just left with the default value. `Validate` can check it, but by default it only runs on the **first read**, which may be some request hours after deployment. With `ValidateOnStart()`, `StartAsync` throws `OptionsValidationException` and the program stops during startup. The example runs both cases with `MaxItems=0`.

You can also put attributes such as `[Range(1, 100)]` on the properties and call `ValidateDataAnnotations()`, which needs the separate `Microsoft.Extensions.Options.DataAnnotations` package.

#### Structured logging

Logs aren't only read by people; they're also sent to log systems and searched. An `ILogger` message is a **template**: the names in braces are field names, filled in order by the arguments that follow. The example prints JSON, which makes the difference easy to see:

- `$"Order {orderId} ..."`: `State` holds a single piece of text, so you can't search for "every log where `OrderId` is 1001"; the string is also built even when that level is turned off
- `"Order {OrderId} ...", orderId`: `State` has `OrderId` and `Amount` fields

[Chapter 34](../34-garbage-collection/README.md) explained that short-lived small objects have a cost too. For logs written very often, use `[LoggerMessage]`: put the template on a `partial` method, and a source generator (see [Chapter 55](../../08-roslyn-sdk/55-roslyn-sdk/README.md)) writes the body at compile time, which avoids boxing values and parsing the template at run time. For linking logs to traces and metrics, see [Chapter 49](../49-observability/README.md).

Two more features you'll use often:

- **Categories and levels**: when you inject `ILogger<OrderService>`, the category is the type's full name. The minimum level is `Information` unless configured; adjust it with `Logging:LogLevel:<category>`, where the category can be just a prefix
- **Log scopes**: every line written during a `BeginScope` carries the same set of fields, such as a request ID. This scope has nothing to do with dependency injection scopes, and the console only prints it when `IncludeScopes` is set

#### Background services: `BackgroundService`

Inherit from `BackgroundService`, override `ExecuteAsync` and register it with `AddHostedService<T>()`, and the host runs it at startup. The example's `OrderWorker` reads orders from a `Channel<T>` (see [Chapter 39](../39-producer-consumer-queues/README.md)). Three things matter:

1. **It's a `Singleton`**, so it can't take `Scoped` services directly either. It opens a scope for each order, which is why the two orders get different `RequestInfo` objects.
2. **Graceful shutdown**: on Ctrl+C, on `docker stop`, or when the program calls `IHostApplicationLifetime.StopApplication()`, the host first raises `ApplicationStopping`, then cancels `stoppingToken` and waits for `ExecuteAsync` to finish, for up to 30 seconds by default (`HostOptions.ShutdownTimeout`). So pass `stoppingToken` to every `await` in the loop.
3. **Exceptions**: when `ExecuteAsync` throws an unhandled exception, the host logs it and stops the whole program. After the example's `FailingWorker` fails, `RunAsync` throws that same exception.

The last point has changed a lot between versions, so be careful with older articles:

| Version | When `ExecuteAsync` throws |
| --- | --- |
| .NET 5 and earlier | the exception is lost; the host keeps running although the background work has stopped |
| .NET 6 and later | the exception is logged and the host stops, but `RunAsync` completes normally and the exit code is usually 0 |
| .NET 11 and later | the host stops and `RunAsync` throws, so the exit code is usually not 0 and a container or service manager knows to restart the program |

One more change: since .NET 10, all of `ExecuteAsync` runs on a background thread. Before that, the part before the first `await` blocked host startup, which is why older code often begins with `await Task.Yield()`. That's no longer needed.

### Example code

The example builds several small hosts in turn, each showing one thing. The settings files are written to a temporary folder and deleted at the end.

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

Output:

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

In order, the output shows: the value of each key and the source that supplied it; the two scopes, where `CapturingReport` keeps returning #2, followed by the error from `Build()` in Development; the three `IOptions` before (修改前) and after (修改後) the file changes, with the old scope (舊 scope) and the new scope (新 scope) listed separately; validation failing on the first read of `Value` (第一次讀取 Value) versus at startup (啟動); the same message logged by string interpolation, by a template, and by `[LoggerMessage]` inside a log scope; and finally the worker handling two orders, shutting down gracefully, and `RunAsync` throwing after `FailingWorker` fails.

`RequestInfo` numbers increase in creation order, which is why part 6 starts at #6.

### Common mistakes

- **Injecting a `Scoped` service such as `DbContext` into a `Singleton`**: Production reports no error, only odd problems like "why is this someone else's data". Inject `IServiceScopeFactory`, and run in the Development environment at least once; for a `DbContext` you can also use a factory, see [Chapter 46](../46-ef-core/README.md).
- **Getting a `Scoped` service straight from `host.Services`**: without a scope it effectively becomes a `Singleton`, released only when the program ends. Call `CreateScope()` first and use `scope.ServiceProvider`.
- **`appsettings.json` isn't found, and nothing tells you**: the default settings files are optional and skipped when missing. The content root is the current working directory, so running from another folder misses the file; in a console project you also need `CopyToOutputDirectory` in the `.csproj` for the file to appear in the output folder.
- **Editing `appsettings.json` has no effect**: first check whether an environment variable or command-line argument overrides it, then whether the code uses `IOptions<T>`.
- **Naming an environment variable `Shop:PageSize` or `Shop_PageSize`**: use **two** underscores, `Shop__PageSize`.
- **Injecting `IOptionsSnapshot<T>` into a `Singleton`**: it's `Scoped`, so this is the same lifetime problem. Use `IOptionsMonitor<T>`.
- **Saving `monitor.CurrentValue` to a field in the constructor**: it never updates after that. Keep the `IOptionsMonitor<T>` itself and read `CurrentValue` each time.
- **Logging with string interpolation, `$"..."`**: the field names are lost. Analyzer rule CA2254 points this out, but only as a suggestion by default, so the build shows no warning.
- **`LogError(ex.Message)`**: the call stack is lost. Pass the exception as the first argument: `logger.LogError(ex, "Failed to process order {OrderId}", orderId)`.
- **No `try`/`catch` in a background service's loop**: one bad item stops the whole program. Handle and log errors for a single item inside the loop, and let an exception escape only when the service really can't continue (see [Chapter 20](../../02-fundamentals/20-exception-handling/README.md)).
- **Forgetting to pass `stoppingToken` in the loop**: shutdown hangs until the timeout and then ends by force, possibly leaving work half done.

### Sources and further reading

- [Microsoft Learn: .NET Generic Host](https://learn.microsoft.com/dotnet/core/extensions/generic-host) (the main source for this note: default behavior and the shutdown process)
- [Microsoft Learn: Configuration in .NET](https://learn.microsoft.com/dotnet/core/extensions/configuration) (the order of configuration sources)
- [Microsoft Learn: Options pattern in .NET](https://learn.microsoft.com/dotnet/core/extensions/options) (the three `IOptions` interfaces, validation, and the performance of `IOptionsSnapshot`)
- [Microsoft Learn: Service lifetimes](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection/service-lifetimes)
- [Microsoft Learn: Dependency injection guidelines](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection/guidelines) (anti-patterns such as a `Singleton` capturing a `Scoped` service)
- [Microsoft Learn: Use scoped services within a BackgroundService](https://learn.microsoft.com/dotnet/core/extensions/scoped-service)
- [Microsoft Learn: Logging in C# and .NET](https://learn.microsoft.com/dotnet/core/extensions/logging/overview) (message templates, levels and scopes)
- [Microsoft Learn: Compile-time logging source generation](https://learn.microsoft.com/dotnet/core/extensions/logging/source-generation) (`[LoggerMessage]`)
- [Microsoft Learn: CA2254: Template should be a static expression](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca2254)
- [Microsoft Learn: BackgroundService runs all of ExecuteAsync as a Task](https://learn.microsoft.com/dotnet/core/compatibility/extensions/10.0/backgroundservice-executeasync-task) (the .NET 10 behavior change)
- [Microsoft Learn: IHost.RunAsync and IHost.StopAsync throw when a BackgroundService fails](https://learn.microsoft.com/dotnet/core/compatibility/extensions/11/ihost-runasync-stopasync-throw-backgroundservice-failure) (the .NET 11 behavior change)
- [Microsoft Learn: Safe storage of app secrets in development](https://learn.microsoft.com/aspnet/core/security/app-secrets) (user secrets)

All links were opened and checked on 2026-12-31. The configuration order, lifetime checks, changes seen by the three `IOptions` interfaces, validation timing, log fields and the exception from `RunAsync` were all confirmed by running the example on .NET 11; behavior before .NET 11 follows the official documentation and wasn't run on older versions.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs). The first build downloads the `Microsoft.Extensions.Hosting` package from NuGet; running it needs no network.

```
cd 07-advanced-topics/43-generic-host
dotnet run
```

---

[← Previous](../42-system-text-json/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../44-aspnet-core-web-api/README.md)
