using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

// 同一個執行檔有四種用法：
//   （不帶參數）  示範，跑完自動結束
//   serve         真的當成服務執行，直到收到停止的訊號；容器用這個
//   healthcheck   檢查同一個容器裡的服務，用結束代碼 0／1 回報
//   startup       啟動、回應一個請求就結束，給 benchmarks/ 量啟動時間
switch (args.FirstOrDefault())
{
    case "serve":
        await using (WebApplication service = ShopApp.Create(args[1..]))
        {
            service.Lifetime.ApplicationStarted.Register(() => Console.WriteLine($"已啟動：{string.Join("、", service.Urls)}"));
            service.Lifetime.ApplicationStopping.Register(() => Console.WriteLine("收到停止訊號，等處理中的請求做完"));
            await service.RunAsync();
            Console.WriteLine("已結束");
        }
        return 0;

    case "healthcheck":
        return await HealthProbe.RunAsync();

    case "startup":
        await using (WebApplication app = ShopApp.Create(["--urls", "http://127.0.0.1:0"]))
        {
            await app.StartAsync();
            using HttpClient client = new() { BaseAddress = new Uri(app.Urls.First()) };
            await client.GetStringAsync("/");
            await app.StopAsync();
        }
        return 0;
}

// ##### 示範 #####

Console.WriteLine("== 1. 這個程式是怎麼發佈的 ==");
Console.WriteLine(PublishInfo.Describe());

Console.WriteLine();
Console.WriteLine("== 2. 同一份程式，設定由外面給 ==");
await using (WebApplication app = ShopApp.Create([]))
{
    Console.WriteLine($"只有 appsettings.json：{app.Configuration["Shop:Name"]}");
}

Environment.SetEnvironmentVariable("Shop__Name", "台北店（環境變數）");   // 部署時由容器或系統設定
await using (WebApplication app = ShopApp.Create([]))
{
    Console.WriteLine($"加上環境變數 Shop__Name：{app.Configuration["Shop:Name"]}");
}

await using (WebApplication app = ShopApp.Create(["--Shop:Name", "高雄店（命令列）"]))
{
    Console.WriteLine($"再加上命令列參數：{app.Configuration["Shop:Name"]}");
}

string secrets = Directory.CreateTempSubdirectory("shop-secrets-").FullName;   // 假裝是平台掛進來的 /run/secrets
try
{
    File.WriteAllText(Path.Combine(secrets, "Shop__ApiKey"), Guid.NewGuid().ToString());
    await using WebApplication app = ShopApp.Create([], secrets);
    Console.WriteLine($"密鑰從檔案讀：{(app.Configuration["Shop:ApiKey"] is { Length: > 0 } ? "已設定（不印出內容）" : "沒有設定")}");
}
finally
{
    Directory.Delete(secrets, recursive: true);
}

Console.WriteLine();
Console.WriteLine("== 3. 健康檢查：活著，不等於可以接客 ==");
await using (WebApplication app = ShopApp.Create(["--urls", "http://127.0.0.1:0"]))   // 埠號 0：由系統挑一個沒人用的
{
    await app.StartAsync();
    using HttpClient client = new() { BaseAddress = new Uri(app.Urls.First()) };
    Readiness readiness = app.Services.GetRequiredService<Readiness>();

    readiness.IsReady = false;   // 例如還在載入資料
    await PrintHealthAsync(client, "準備中");
    readiness.IsReady = true;
    await PrintHealthAsync(client, "準備好");

    Console.WriteLine();
    Console.WriteLine("== 4. 優雅關閉：先做完手上的請求 ==");
    Task<string> slow = client.GetStringAsync("/slow");
    await readiness.SlowStarted.Task;   // 確定請求已經在處理
    Stopwatch watch = Stopwatch.StartNew();
    await app.StopAsync();              // docker stop 與 Kubernetes 送出 SIGTERM 時，也會走到這裡
    Console.WriteLine($"關閉前送出的請求：{await slow}");
    Console.WriteLine($"關閉有等它做完：{watch.ElapsedMilliseconds >= 200}");
}

return 0;

static async Task PrintHealthAsync(HttpClient client, string label)
{
    using HttpResponseMessage live = await client.GetAsync("/health/live");
    using HttpResponseMessage ready = await client.GetAsync("/health/ready");
    Console.WriteLine($"{label}：live={(int)live.StatusCode}，ready={(int)ready.StatusCode}");
}

static class ShopApp
{
    public static WebApplication Create(string[] args, string secretsPath = "/run/secrets")
    {
        // Slim 版只登記最基本的功能，適合修剪與原生 AOT
        WebApplicationBuilder builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions
        {
            Args = args,
            ContentRootPath = AppContext.BaseDirectory,   // 從執行檔旁邊讀 appsettings.json，不受目前目錄影響
        });
        builder.Logging.ClearProviders();
        builder.Configuration.AddKeyPerFile(secretsPath, optional: true);   // 一個檔案一個設定，檔名是鍵，__ 代表階層

        // 原生 AOT 不能用反射做 JSON，所以交給原始碼產生器（見第 37 章）
        builder.Services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.TypeInfoResolverChain.Insert(0, ShopJsonContext.Default));

        builder.Services.AddSingleton<Readiness>();
        builder.Services.AddHealthChecks().AddCheck<ReadinessCheck>("ready", tags: ["ready"]);

        WebApplication app = builder.Build();

        app.MapGet("/", (IConfiguration configuration) =>
            new ShopInfo(configuration["Shop:Name"] ?? "（沒有設定）", PublishInfo.Mode, Environment.UserName));

        app.MapGet("/slow", async (Readiness readiness) =>
        {
            readiness.SlowStarted.TrySetResult();
            await Task.Delay(300);
            return "做完了";
        });

        // live：程式還能回應嗎？不檢查任何東西，失敗代表該重新啟動
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
        // ready：可以把請求送過來嗎？失敗只是先不要送，不必重新啟動
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });
        return app;
    }
}

static class PublishInfo
{
    // 原生 AOT 沒有 JIT，不能在執行時產生程式碼
    public static string Mode => RuntimeFeature.IsDynamicCodeSupported ? "JIT" : "原生 AOT";

    public static string Describe()
    {
        // runtime 的檔案在程式自己的資料夾裡，就是 self-contained；否則用的是電腦上安裝的 .NET
        string runtime = Path.TrimEndingDirectorySeparator(RuntimeEnvironment.GetRuntimeDirectory());
        string app = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
        return $"""
            執行方式：{Mode}
            runtime：{(runtime == app ? "跟著程式一起發佈" : "使用電腦上安裝的 .NET")}
            """;
    }
}

static class HealthProbe
{
    // 精簡的映像檔沒有 curl 和 shell，所以讓程式自己檢查自己
    public static async Task<int> RunAsync()
    {
        string port = Environment.GetEnvironmentVariable("ASPNETCORE_HTTP_PORTS")?.Split(';')[0] ?? "8080";
        using HttpClient client = new() { Timeout = TimeSpan.FromSeconds(2) };
        try
        {
            using HttpResponseMessage response = await client.GetAsync($"http://127.0.0.1:{port}/health/live");
            return response.IsSuccessStatusCode ? 0 : 1;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return 1;
        }
    }
}

sealed class Readiness
{
    public volatile bool IsReady = true;
    public TaskCompletionSource SlowStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}

sealed class ReadinessCheck(Readiness readiness) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(readiness.IsReady ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("還在準備"));
}

record ShopInfo(string Shop, string Mode, string User);

[JsonSerializable(typeof(ShopInfo))]
partial class ShopJsonContext : JsonSerializerContext;
