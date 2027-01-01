# 第 54 章：發佈與部署（發佈模式、原生 AOT 與容器）

[English](README.md) ｜ 繁體中文

程式在自己的電腦跑得起來，只完成了一半；還要把它放到別的機器上，用那裡的設定執行，出問題時能被發現，更新時不打斷使用者。這一章用同一個小網站，實際走過各種發佈模式、原生 AOT 和容器映像檔，比較大小與啟動時間。

前置知識：[第 43 章 Generic Host](../43-generic-host/README.zh-TW.md)（設定的來源與順序）、[第 44 章 ASP.NET Core Web API](../44-aspnet-core-web-api/README.zh-TW.md)、[第 42 章 System.Text.Json](../42-system-text-json/README.zh-TW.md)（原始碼產生器）、[第 52 章 MSBuild](../52-msbuild/README.zh-TW.md)（專案檔的屬性與 `-p:`）。

### 重點摘要

- 部署用 `dotnet publish -c Release` 的輸出，不要複製 `bin/Debug`
- 目標機器有 .NET 就用預設的 framework-dependent；不能安裝 .NET 才用 self-contained，但之後的安全性更新要由你重新發佈
- 原生 AOT 啟動最快、檔案小，代價是不能在執行時產生程式碼，而且每個作業系統要分別建置
- 單獨修剪（trimming）會讓檔案變小，啟動卻可能**變慢**；重視啟動時間就再加上 ReadyToRun
- 同一份映像檔用在每個環境，差別只在設定；密鑰不要放進映像檔
- 容器用非 root 使用者執行，並提供健康檢查，收到停止訊號時先做完手上的請求

### 觀念講解

**比喻：** framework-dependent 像只帶食譜，到對方的廚房做菜；self-contained 像連廚房一起搬過去；修剪是把用不到的鍋子留在家；原生 AOT 像先煮好的便當，到了就能吃，但不能臨時改菜色。容器則是統一規格的餐車，開到哪裡都一樣。

#### 發佈模式

`dotnet publish` 編譯程式，把執行需要的檔案集中到一個資料夾。.NET 8 之後預設就是 Release，寫出 `-c Release` 只是讓意圖更清楚。

| 模式 | 加上的選項 | 目標機器要裝 .NET | 適合 |
| --- | --- | --- | --- |
| Framework-dependent | （預設） | 要 | 自己管理的伺服器、一般的容器 |
| Self-contained | `-r win-x64 --self-contained` | 不用 | 不能安裝 .NET 的機器 |
| 單一檔案 | 再加 `-p:PublishSingleFile=true` | 看上面兩種 | 交給別人下載的工具 |
| 修剪 | 再加 `-p:PublishTrimmed=true` | 不用 | 在意大小，而且沒有修剪警告 |
| ReadyToRun | 再加 `-p:PublishReadyToRun=true` | 看上面兩種 | 自己的程式碼很多，啟動太慢 |
| 原生 AOT | `-r win-x64 -p:PublishAot=true` | 不用 | 啟動要快、記憶體要少 |

`-r` 後面是執行階段識別碼（RID），例如 `win-x64`、`linux-x64`、`linux-arm64`、`osx-arm64`。

**誰負責更新 .NET？** framework-dependent 的程式會使用機器上最新的修補版，管理的人更新 .NET 就好。其他把 runtime 帶著走的模式，每次 .NET 發佈安全性更新都要重新發佈、重新部署，包括原生 AOT。容器也一樣：基礎映像檔更新後，要重建自己的映像檔。

#### 量出來的大小與啟動時間

下表用同一個範例發佈六次。啟動時間是從啟動處理序，到回應第一個請求並結束；大小不含除錯用的 `.pdb`。

| 模式 | 檔案數 | 大小 | 啟動時間（平均） |
| --- | --- | --- | --- |
| Framework-dependent | 7 | 0.1 MB | 266 ms |
| Self-contained | 336 | 117.3 MB | 271 ms |
| Self-contained＋單一檔案 | 5 | 109.9 MB | 266 ms |
| 單一檔案＋修剪 | 5 | 20.2 MB | 725 ms |
| 單一檔案＋修剪＋ReadyToRun | 5 | 40.9 MB | 185 ms |
| 原生 AOT | 3 | 13.1 MB | 63 ms |

量測環境：Intel Core i7-12700、Windows 11、.NET 11.0.1，完整報告見[量測專案](../../benchmarks/54-publishing-benchmarks/README.zh-TW.md)。換一台機器數字會不同，看相對的差距就好。

- **只修剪反而最慢。** .NET 內建的程式庫原本就帶著預先編譯好的機器碼，修剪會改寫這些組件，那些機器碼就沒了，啟動時全部要重新 JIT。加上 ReadyToRun 重新編譯，啟動就變快，檔案也跟著變大。
- **這個範例只對自己的程式碼開 ReadyToRun 幾乎沒有差別**（這項沒有放進量測專案），因為自己的程式碼很少，官方文件也這麼說。
- 這裡只比較啟動。長時間執行的服務，JIT 會依實際的使用情況最佳化常用的方法，啟動快不等於之後也比較快。

#### 原生 AOT：先看能不能用

AOT 是 ahead-of-time，發佈時就把 C# 變成機器碼，執行時沒有 JIT。所以下面這些不能用或要換寫法：

- **執行時產生程式碼**（`System.Reflection.Emit`）與動態載入組件。實測 `Emit` 丟 `PlatformNotSupportedException`。
- **用反射的 JSON**。實測 `JsonSerializer.Serialize(物件)` 丟 `InvalidOperationException`，要改用原始碼產生器（見[第 42 章](../42-system-text-json/README.zh-TW.md)），範例的 `ShopJsonContext` 就是。
- **MVC 控制器**。Minimal API 可以用，並搭配 `CreateSlimBuilder`。EF Core 與第三方套件要先查它們的支援情況。

判斷的依據是**發佈時的警告**：`IL2026`、`IL2057`（修剪）與 `IL3050`（AOT）代表執行時可能出錯。沒有警告才放心，而且要把**發佈後的程式**再測一次，因為 `dotnet run` 用的仍然是 JIT。

這一章為了比較，在命令列指定 `PublishAot`。真的決定採用時，寫進專案檔（`<PublishAot>true</PublishAot>`），平常建置就會看到警告，JSON 的反射也會一起關閉，開發時的行為才和正式環境一致。

建置需要各平台的 C++ 連結工具：Windows 要 Visual Studio 的「使用 C++ 的桌面開發」，Linux 要 `clang`。而且**不能跨作業系統**：在 Windows 上指定 `linux-x64` 會得到 `Cross-OS native compilation is not supported`，要在 Linux 或容器裡建置。

#### 容器：兩種做法

**做法一：讓 SDK 直接產生**，不用寫 Dockerfile：

```
dotnet publish -c Release --os linux --arch x64 -t:PublishContainer -p:LocalRegistry=Docker
```

它會自動選基礎映像檔、設成非 root 使用者。映像檔的名稱、預設參數等寫在專案檔，例如範例的 `ContainerRepository` 與 `ContainerDefaultArgs`。限制是不能執行 `RUN` 指令（例如安裝系統套件），也沒有設定 `HEALTHCHECK` 的屬性。

**.NET 11 在 Windows 上會優先使用 `wslc`**（WSL 內建的容器工具）。實測沒寫 `LocalRegistry=Docker` 時，指令顯示成功，`docker images` 卻找不到，因為映像檔在 `wslc images` 裡。

**做法二：寫 Dockerfile**，需要安裝系統套件、在容器裡建置原生 AOT，或公司規定統一用 Dockerfile 時使用。範例的 [`Dockerfile`](Dockerfile)：

```dockerfile
# 建置階段：-aot 版的 SDK 映像檔多了 clang 等連結工具
FROM mcr.microsoft.com/dotnet/sdk:11.0-aot AS build
WORKDIR /src
# 先只複製專案檔再還原，程式碼改了也能重用這一層
COPY *.csproj ./
RUN dotnet restore -r linux-x64 -p:PublishAot=true
COPY . .
RUN dotnet publish --no-restore -c Release -r linux-x64 -p:PublishAot=true -o /app \
    && rm -f /app/*.dbg

# 執行階段：只有程式需要的系統程式庫，沒有 shell，也沒有套件管理員
FROM mcr.microsoft.com/dotnet/runtime-deps:11.0-resolute-chiseled
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=3s --start-period=5s CMD ["./54-publishing-and-deployment", "healthcheck"]
ENTRYPOINT ["./54-publishing-and-deployment"]
CMD ["serve"]
```

- **分成兩個階段**：第一階段有完整的 SDK，第二階段只複製結果，編譯器和原始碼都不會進到最後的映像檔。
- **先複製專案檔再還原**：只改程式碼時，Docker 可以重用還原好的那一層。
- **`ENTRYPOINT` 用陣列的寫法**，程式才會直接收到停止訊號。
- **`.dockerignore`** 排除 `bin/`、`obj/`，避免把 Windows 上的建置結果帶進去。

不用 AOT 時，第一階段改用 `sdk:11.0`、一般的 `dotnet publish`，第二階段改用 `aspnet:11.0-resolute-chiseled`，進入點改成 `["dotnet", "54-publishing-and-deployment.dll"]`。

| 映像檔 | 基礎映像檔 | 下載大小 | 磁碟用量 | 裡面有 shell |
| --- | --- | --- | --- | --- |
| SDK，預設 | `aspnet:11.0` | 113 MB | 391 MB | 有 |
| SDK，`-p:ContainerFamily=resolute-chiseled` | `aspnet:11.0-resolute-chiseled-extra` | 76.3 MB | 250 MB | 沒有 |
| Dockerfile，不用 AOT | `aspnet:11.0-resolute-chiseled` | 59.4 MB | 189 MB | 沒有 |
| Dockerfile，原生 AOT | `runtime-deps:11.0-resolute-chiseled` | 13.8 MB | 44.6 MB | 沒有 |

（2026-12-31 用 `docker images` 看到的 `CONTENT SIZE` 與 `DISK USAGE`，基礎映像檔更新後會變。）

**chiseled** 是只留下必要檔案的 Ubuntu，沒有 shell 和套件管理員，攻擊者能用的東西比較少，要更新的漏洞也比較少。代價是不能 `docker exec ... sh` 進去看，平常就要靠日誌與指標（見[第 49 章](../49-observability/README.zh-TW.md)）。沒有 `-extra` 的版本也沒有各國文化與時區資料，需要用 `zh-TW` 格式化金額、換算時區時，選有 `-extra` 的。

#### 非 root 與最小權限

.NET 的映像檔都有一個一般使用者 `app`（編號放在 `APP_UID`）。SDK 產生的映像檔與 chiseled 版預設就用它；用一般的 `aspnet` 寫 Dockerfile 時，要自己寫 `USER $APP_UID`。一般使用者不能監聽 1024 以下的埠，所以 .NET 映像檔預設聽 **8080**。

其中三種映像檔（SDK 產生的兩種與原生 AOT）都用 `--read-only`（唯讀檔案系統）和 `--cap-drop ALL` 執行過，都能正常回應。要寫檔案時，明確掛載一個資料夾，不要寫在容器裡，容器刪除後就沒了。

#### 設定與密鑰

**同一份映像檔要能用在測試和正式環境**，差別只在外面給的設定。後面的蓋掉前面的：

1. `appsettings.json`：不敏感的預設值，跟著程式走
2. 環境變數：每個環境不同的值，階層用兩個底線，`Shop__Name` 就是 `Shop:Name`
3. 命令列參數：臨時覆蓋
4. 密鑰檔案：範例最後才加上 `AddKeyPerFile("/run/secrets")`，所以優先權最高

常見的部署設定：

| 環境變數 | 用途 |
| --- | --- |
| `ASPNETCORE_HTTP_PORTS` | 聽哪個埠，.NET 映像檔預設 8080 |
| `ASPNETCORE_ENVIRONMENT` | 環境名稱；沒設定就是 `Production` |
| `ConnectionStrings__Shop` | 連線字串 |

**密鑰不要寫進 `appsettings.json`、Dockerfile 或映像檔**：拿到映像檔的人都看得到，後面的步驟刪掉也沒用，前面的層仍然留著。環境變數比較好，但 `docker inspect` 看得到內容。平台支援時，用掛載的檔案（Docker 與 Kubernetes 的 secret）或雲端的密鑰服務。

**從執行檔旁邊讀設定檔。** 預設從「目前目錄」找 `appsettings.json`，由系統服務或排程啟動時，目前目錄常常不是程式的資料夾，設定就默默不見了。範例把 `ContentRootPath` 設成 `AppContext.BaseDirectory`。

#### 健康檢查

| 端點 | 問的問題 | 失敗時平台該做什麼 |
| --- | --- | --- |
| `/health/live` | 程式還能回應嗎 | 重新啟動 |
| `/health/ready` | 現在可以接請求嗎 | 先不要把請求送過來 |

**live 不要檢查資料庫**：資料庫一故障，所有實例都會被重新啟動，問題只會更大。連線檢查放在 ready。

Dockerfile 的 `HEALTHCHECK` 給 Docker 用；Kubernetes 不看它，要另外設定 liveness 與 readiness probe。官方範例用 `curl`，但精簡的映像檔沒有，所以範例讓程式多一個 `healthcheck` 參數，自己檢查自己。

#### 優雅關閉

更新版本時，平台會送出 `SIGTERM`，等一段時間還沒結束就強制終止（`docker stop` 預設 10 秒）。ASP.NET Core 收到後不再接新的請求，並等處理中的請求完成，預設最多 30 秒。**主機等待的時間要比平台短**，否則還沒做完就被強制終止；用 `HostOptions.ShutdownTimeout` 調整。

實際對 AOT 的容器送出一個 300 毫秒的請求後馬上 `docker stop`，請求仍然收到 200，容器的結束代碼是 0。

### 範例程式

程式有四種用法：不帶參數是示範，`serve` 當成服務執行，`healthcheck` 給容器檢查，`startup` 給量測專案使用。除了 `Program.cs`，資料夾裡還有 `appsettings.json`、`Dockerfile` 與 `.dockerignore`。

```csharp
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

        // 原生 AOT 不能用反射做 JSON，所以交給原始碼產生器（見第 42 章）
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
```

`dotnet run` 的執行結果：

```
== 1. 這個程式是怎麼發佈的 ==
執行方式：JIT
runtime：使用電腦上安裝的 .NET

== 2. 同一份程式，設定由外面給 ==
只有 appsettings.json：本機測試店
加上環境變數 Shop__Name：台北店（環境變數）
再加上命令列參數：高雄店（命令列）
密鑰從檔案讀：已設定（不印出內容）

== 3. 健康檢查：活著，不等於可以接客 ==
準備中：live=200，ready=503
準備好：live=200，ready=200

== 4. 優雅關閉：先做完手上的請求 ==
關閉前送出的請求：做完了
關閉有等它做完：True
```

發佈成原生 AOT 再執行，只有第 1 段不同，其他完全一樣：

```
== 1. 這個程式是怎麼發佈的 ==
執行方式：原生 AOT
runtime：跟著程式一起發佈
```

### 常見錯誤

- **部署 `bin/Debug`**：沒有最佳化，也可能缺檔案。一律用 `dotnet publish` 的輸出。
- **忽略 `IL` 開頭的警告**：建置成功，執行到那一行才出錯。
- **只測 `dotnet run` 就發佈 AOT**：兩者的執行方式不同，要測發佈後的程式。
- **self-contained 發佈後就不再更新**：安全性更新不會自己進來。
- **在單一檔案裡用 `Assembly.Location`**：得到空字串（警告 `IL3000`），改用 `AppContext.BaseDirectory`。
- **映像檔只用 `latest` 標籤**：不知道正在執行哪一版，也很難退回。用版本號或 commit 編號。
- **在容器裡只聽 `localhost`**：從外面連不進去。保留預設的 `ASPNETCORE_HTTP_PORTS` 就好。
- **沒有設定埠就直接執行**：在容器外預設是 5000，被別的程式占用時會啟動失敗。

### 資料來源與延伸閱讀

- [Microsoft Learn：.NET 應用程式發佈概觀](https://learn.microsoft.com/zh-tw/dotnet/core/deploying/)（各種模式的優缺點）
- [Microsoft Learn：選取要使用的 .NET 版本](https://learn.microsoft.com/zh-tw/dotnet/core/versions/selection)（修補版如何套用）、[RID 目錄](https://learn.microsoft.com/zh-tw/dotnet/core/rid-catalog)
- [Microsoft Learn：單一檔案部署](https://learn.microsoft.com/zh-tw/dotnet/core/deploying/single-file/overview)、[ReadyToRun 編譯](https://learn.microsoft.com/zh-tw/dotnet/core/deploying/ready-to-run)
- [Microsoft Learn：修剪自封式部署](https://learn.microsoft.com/zh-tw/dotnet/core/deploying/trimming/trim-self-contained)、[修正修剪警告](https://learn.microsoft.com/zh-tw/dotnet/core/deploying/trimming/fixing-warnings)
- [Microsoft Learn：原生 AOT 部署](https://learn.microsoft.com/zh-tw/dotnet/core/deploying/native-aot/)、[ASP.NET Core 對原生 AOT 的支援](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/native-aot)
- [Microsoft Learn：使用 dotnet publish 將應用程式容器化](https://learn.microsoft.com/zh-tw/dotnet/core/containers/sdk-publish)、[容器的設定屬性](https://learn.microsoft.com/zh-tw/dotnet/core/containers/publish-configuration)（含 `LocalRegistry` 的選擇順序）
- [Microsoft Learn：用 Dockerfile 將應用程式容器化](https://learn.microsoft.com/zh-tw/dotnet/core/docker/build-container)、[.NET 容器映像](https://learn.microsoft.com/zh-tw/dotnet/core/docker/container-images)
- [Microsoft Learn：ASP.NET Core 的設定](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/configuration/)、[健康檢查](https://learn.microsoft.com/zh-tw/aspnet/core/host-and-deploy/health-checks)
- [Docker：Dockerfile 參考](https://docs.docker.com/reference/dockerfile/)、[docker stop](https://docs.docker.com/reference/cli/docker/container/stop/)
- [Kubernetes：Liveness、Readiness 與 Startup Probe](https://kubernetes.io/docs/concepts/configuration/liveness-readiness-startup-probes/)

以上連結皆於 2026-12-31 實際開啟確認。六種發佈模式與四種映像檔都在 Windows 11（x64）與 Docker Desktop 上實際建置並執行過，文中標示「實測」的行為也是。沒有推送到映像檔登錄（registry），也沒有部署到 Kubernetes、IIS 或雲端；Linux 只測過容器裡的 x64，macOS 與 Arm64 沒有測試，這些部分依官方文件整理。

### 執行範例

這個資料夾是一個 Web 專案，範例程式放在 [`Program.cs`](Program.cs)。示範只在 `127.0.0.1` 開由系統挑選的連接埠，跑完自動結束，不需要 Docker。

```
cd 07-advanced-topics/54-publishing-and-deployment
dotnet run
```

發佈成原生 AOT 並執行（Windows，需要 C++ 工具；第一次會下載編譯器）：

```
dotnet publish -c Release -r win-x64 -p:PublishAot=true
bin/Release/net11.0/win-x64/publish/54-publishing-and-deployment.exe
```

建立容器並執行。`-p 127.0.0.1::8080` 讓 Docker 挑一個空的埠，用 `docker port` 查詢：

```
docker build -t learn-csharp-publishing:aot .
docker run -d --name shop -p 127.0.0.1::8080 -e Shop__Name=台北店 learn-csharp-publishing:aot
docker port shop
docker stop shop
```

用完清除：

```
docker rm shop
docker rmi learn-csharp-publishing:aot
```

---

[← 上一章](../53-nuget-and-dependencies/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../../08-roslyn-sdk/55-roslyn-sdk/README.zh-TW.md)
