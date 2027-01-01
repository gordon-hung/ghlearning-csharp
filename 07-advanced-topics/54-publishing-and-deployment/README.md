# Chapter 54: Publishing and deployment (publish modes, Native AOT and containers)

English ｜ [繁體中文](README.zh-TW.md)

A program that runs on your own computer is only half finished. It also has to run on another machine with that machine's settings, show when something is wrong, and be updated without interrupting anyone. This chapter takes one small website through the publish modes, Native AOT and container images, and compares size and startup time.

Background: [Chapter 43 The Generic Host](../43-generic-host/README.md) (configuration sources and their order), [Chapter 44 ASP.NET Core web APIs](../44-aspnet-core-web-api/README.md), [Chapter 42 System.Text.Json](../42-system-text-json/README.md) (the source generator), [Chapter 52 MSBuild](../52-msbuild/README.md) (properties in the project file and `-p:`).

### At a glance

- Deploy the output of `dotnet publish -c Release`; don't copy `bin/Debug`
- If the target machine has .NET, use the default, framework-dependent; use self-contained only when .NET can't be installed, and remember that security updates then require you to publish again
- Native AOT starts fastest and is small, but can't generate code at run time and must be built separately for each operating system
- Trimming alone makes the files smaller but can make startup **slower**; if startup matters, add ReadyToRun
- Use the same image in every environment and change only the configuration; keep secrets out of the image
- Run containers as a non-root user, provide health checks, and finish the requests in progress when told to stop

### Concepts

**Analogy:** framework-dependent is bringing only the recipe and cooking in someone else's kitchen; self-contained is bringing the kitchen too; trimming leaves the pots you don't need at home; Native AOT is a packed lunch, ready to eat on arrival, but you can't change the menu. A container is a standard food truck that is the same wherever it's parked.

#### Publish modes

`dotnet publish` compiles the program and gathers the files it needs into one folder. Since .NET 8 it uses Release by default; writing `-c Release` just makes the intent clear.

| Mode | Options to add | .NET needed on the target | Good for |
| --- | --- | --- | --- |
| Framework-dependent | (default) | yes | servers you manage, ordinary containers |
| Self-contained | `-r win-x64 --self-contained` | no | machines where .NET can't be installed |
| Single file | also `-p:PublishSingleFile=true` | depends on the two above | tools other people download |
| Trimmed | also `-p:PublishTrimmed=true` | no | size matters and there are no trim warnings |
| ReadyToRun | also `-p:PublishReadyToRun=true` | depends on the first two | a lot of your own code and slow startup |
| Native AOT | `-r win-x64 -p:PublishAot=true` | no | fast startup and little memory |

The value after `-r` is a runtime identifier (RID), such as `win-x64`, `linux-x64`, `linux-arm64` or `osx-arm64`.

**Who updates .NET?** A framework-dependent program uses the latest patch installed on the machine, so whoever runs the machine only updates .NET. In the modes that carry the runtime with them, including Native AOT, you have to publish and deploy again for every .NET security update. The same goes for containers: when the base image is updated, rebuild yours.

#### Measured size and startup time

The table publishes the same example six times. Startup time runs from starting the process to answering the first request and exiting; sizes exclude the `.pdb` files used for debugging.

| Mode | Files | Size | Startup time (mean) |
| --- | --- | --- | --- |
| Framework-dependent | 7 | 0.1 MB | 266 ms |
| Self-contained | 336 | 117.3 MB | 271 ms |
| Self-contained + single file | 5 | 109.9 MB | 266 ms |
| Single file + trimmed | 5 | 20.2 MB | 725 ms |
| Single file + trimmed + ReadyToRun | 5 | 40.9 MB | 185 ms |
| Native AOT | 3 | 13.1 MB | 63 ms |

Measured on an Intel Core i7-12700, Windows 11 and .NET 11.0.1; see the [benchmark project](../../benchmarks/54-publishing-benchmarks/README.md) for the full reports. Numbers differ between machines, so look at the relative differences.

- **Trimming alone is the slowest.** The libraries built into .NET come with precompiled machine code. Trimming rewrites those assemblies and the machine code is lost, so everything has to be JIT-compiled again at startup. Adding ReadyToRun compiles it again: startup gets faster and the files get larger.
- **ReadyToRun on the example's own code alone made almost no difference** (this isn't in the benchmark project), because there is so little of it. The official documentation says the same.
- This only compares startup. In a service that runs for a long time, the JIT optimizes frequently used methods for how they're really used, so starting faster doesn't mean running faster later.

#### Native AOT: first see whether you can use it

AOT stands for ahead-of-time: C# becomes machine code when you publish, and there's no JIT at run time. So these don't work or need a different approach:

- **Generating code at run time** (`System.Reflection.Emit`) and loading assemblies dynamically. In testing, `Emit` threw `PlatformNotSupportedException`.
- **JSON through reflection**. In testing, `JsonSerializer.Serialize(value)` threw `InvalidOperationException`; use the source generator (see [Chapter 42](../42-system-text-json/README.md)), like `ShopJsonContext` in the example.
- **MVC controllers**. Minimal APIs work, together with `CreateSlimBuilder`. For EF Core and third-party packages, check their support first.

Judge by the **warnings when publishing**: `IL2026` and `IL2057` (trimming) and `IL3050` (AOT) mean something may fail at run time. Rely on it only when there are none, and test the **published program** again, because `dotnet run` still uses the JIT.

This chapter passes `PublishAot` on the command line so it can compare modes. Once you've decided on it, put it in the project file (`<PublishAot>true</PublishAot>`): ordinary builds then show the warnings and reflection-based JSON is turned off, so development behaves like production.

Building needs the platform's C++ linker tools: "Desktop development with C++" in Visual Studio on Windows, `clang` on Linux. And **you can't cross operating systems**: asking for `linux-x64` on Windows gives `Cross-OS native compilation is not supported`, so build on Linux or in a container.

#### Containers: two ways

**One: let the SDK create the image**, without a Dockerfile:

```
dotnet publish -c Release --os linux --arch x64 -t:PublishContainer -p:LocalRegistry=Docker
```

It chooses the base image and sets a non-root user for you. The image name, default arguments and so on go in the project file, like `ContainerRepository` and `ContainerDefaultArgs` in the example. The limits are that it can't run `RUN` instructions (for example to install system packages) and has no property for a `HEALTHCHECK`.

**On Windows, .NET 11 prefers `wslc`** (the container tool built into WSL). In testing, without `LocalRegistry=Docker` the command reported success but `docker images` didn't show the image, because it was in `wslc images`.

**Two: write a Dockerfile**, when you need system packages, want to build Native AOT in a container, or your company standardizes on Dockerfiles. The example's [`Dockerfile`](Dockerfile) (its comments, in Chinese, say that the `-aot` SDK image adds linker tools such as clang, that copying the project file first lets Docker reuse the restore layer, and that the final image has no shell or package manager):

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

- **Two stages**: the first has the full SDK, and the second copies only the result, so neither the compiler nor the source code ends up in the final image.
- **Copy the project file and restore first**: when only code changes, Docker can reuse the restored layer.
- **Write `ENTRYPOINT` as an array**, so the program receives the stop signal directly.
- **`.dockerignore`** leaves out `bin/` and `obj/`, so build output from Windows doesn't get in.

Without AOT, use `sdk:11.0` and a plain `dotnet publish` in the first stage, `aspnet:11.0-resolute-chiseled` in the second, and `["dotnet", "54-publishing-and-deployment.dll"]` as the entry point.

| Image | Base image | Download size | Disk usage | Has a shell |
| --- | --- | --- | --- | --- |
| SDK, default | `aspnet:11.0` | 113 MB | 391 MB | yes |
| SDK, `-p:ContainerFamily=resolute-chiseled` | `aspnet:11.0-resolute-chiseled-extra` | 76.3 MB | 250 MB | no |
| Dockerfile, without AOT | `aspnet:11.0-resolute-chiseled` | 59.4 MB | 189 MB | no |
| Dockerfile, Native AOT | `runtime-deps:11.0-resolute-chiseled` | 13.8 MB | 44.6 MB | no |

(`CONTENT SIZE` and `DISK USAGE` from `docker images` on 2026-12-31; they change when the base images are updated.)

**Chiseled** images are Ubuntu with only the necessary files. Without a shell or package manager, attackers have less to work with and there are fewer vulnerabilities to patch. The price is that you can't look around with `docker exec ... sh`, so you rely on logs and metrics (see [Chapter 49](../49-observability/README.md)). The versions without `-extra` also have no culture or time zone data; choose `-extra` if you format amounts for a culture such as `zh-TW` or convert time zones.

#### Non-root and least privilege

Every .NET image has an ordinary user, `app` (its ID is in `APP_UID`). Images created by the SDK and chiseled images use it by default; when you write a Dockerfile on the ordinary `aspnet` image, add `USER $APP_UID` yourself. Ordinary users can't listen on ports below 1024, so .NET images listen on **8080** by default.

Three of the example's images (the two from the SDK and the AOT one) were run with `--read-only` (a read-only file system) and `--cap-drop ALL`, and all of them responded normally. If you need to write files, mount a folder explicitly; anything written inside the container disappears with it.

#### Configuration and secrets

**The same image should work in test and production**, with only the configuration coming from outside. Later sources override earlier ones:

1. `appsettings.json`: defaults that aren't sensitive, shipped with the program
2. Environment variables: values that differ per environment; two underscores mean a level, so `Shop__Name` is `Shop:Name`
3. Command-line arguments: temporary overrides
4. Secret files: the example adds `AddKeyPerFile("/run/secrets")` last, so they have the highest priority

Common deployment settings:

| Environment variable | Purpose |
| --- | --- |
| `ASPNETCORE_HTTP_PORTS` | which port to listen on; 8080 in .NET images |
| `ASPNETCORE_ENVIRONMENT` | the environment name; `Production` if not set |
| `ConnectionStrings__Shop` | a connection string |

**Don't put secrets in `appsettings.json`, the Dockerfile or the image**: anyone with the image can see them, and deleting them in a later step doesn't help, because the earlier layer is still there. Environment variables are better, but `docker inspect` shows them. Where the platform supports it, use mounted files (Docker and Kubernetes secrets) or a cloud secret service.

**Read configuration files from next to the executable.** By default `appsettings.json` is looked up in the current directory. When a system service or scheduler starts the program, that often isn't the program's folder, and the settings silently go missing. The example sets `ContentRootPath` to `AppContext.BaseDirectory`.

#### Health checks

| Endpoint | The question | What the platform should do on failure |
| --- | --- | --- |
| `/health/live` | can the program still respond? | restart it |
| `/health/ready` | can it take requests now? | stop sending requests for the moment |

**Don't check the database in live**: when the database fails, every instance would be restarted, which only makes things worse. Put connection checks in ready.

`HEALTHCHECK` in a Dockerfile is for Docker. Kubernetes ignores it, and you configure liveness and readiness probes there instead. The official example uses `curl`, which the small images don't have, so the example program has a `healthcheck` argument and checks itself.

#### Graceful shutdown

When you update a version, the platform sends `SIGTERM` and forcibly ends the program if it hasn't finished after a while (10 seconds by default for `docker stop`). ASP.NET Core then stops accepting new requests and waits for those in progress, for up to 30 seconds by default. **The host's waiting time should be shorter than the platform's**, or the program is ended before it's done; adjust it with `HostOptions.ShutdownTimeout`.

In testing, `docker stop` was run right after sending a 300 ms request to the AOT container. The request still got a 200, and the container's exit code was 0.

### Example code

The program has four uses: without arguments it's a demonstration, `serve` runs it as a service, `healthcheck` is for the container's check, and `startup` is for the benchmark project. Besides `Program.cs`, the folder has `appsettings.json`, a `Dockerfile` and `.dockerignore`.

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

Output of `dotnet run`:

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

Published as Native AOT, only section 1 changes; everything else is the same:

```
== 1. 這個程式是怎麼發佈的 ==
執行方式：原生 AOT
runtime：跟著程式一起發佈
```

What the output shows, section by section:

- **Section 1**: how the program runs (JIT or Native AOT) and where the runtime comes from: the .NET installed on the computer, or published along with the program.
- **Section 2**: the same code gets the shop name from `appsettings.json`, then from an environment variable, then from the command line, each overriding the one before. The key in the secret file is read, but only "set, not printed" is shown.
- **Section 3**: while preparing, live is 200 but ready is 503; once ready, both are 200.
- **Section 4**: a request sent before shutdown still completes, and the shutdown waited for it.

### Common mistakes

- **Deploying `bin/Debug`**: it isn't optimized and files may be missing. Always use the output of `dotnet publish`.
- **Ignoring warnings that start with `IL`**: the build succeeds, and the failure comes when that line runs.
- **Testing only with `dotnet run` and then publishing AOT**: they run differently, so test the published program.
- **Never updating after a self-contained publish**: security updates don't arrive by themselves.
- **Using `Assembly.Location` in a single file**: it's an empty string (warning `IL3000`); use `AppContext.BaseDirectory`.
- **Tagging images only as `latest`**: you can't tell which version is running, and going back is hard. Use a version number or commit ID.
- **Listening only on `localhost` in a container**: nothing outside can connect. Keep the default `ASPNETCORE_HTTP_PORTS`.
- **Running without setting a port**: outside a container the default is 5000, and startup fails if another program is using it.

### Sources and further reading

- [Microsoft Learn: .NET application publishing overview](https://learn.microsoft.com/dotnet/core/deploying/) (advantages and disadvantages of each mode)
- [Microsoft Learn: Select which .NET version to use](https://learn.microsoft.com/dotnet/core/versions/selection) (how patches apply), [RID catalog](https://learn.microsoft.com/dotnet/core/rid-catalog)
- [Microsoft Learn: Single-file deployment](https://learn.microsoft.com/dotnet/core/deploying/single-file/overview), [ReadyToRun compilation](https://learn.microsoft.com/dotnet/core/deploying/ready-to-run)
- [Microsoft Learn: Trim self-contained deployments](https://learn.microsoft.com/dotnet/core/deploying/trimming/trim-self-contained), [Fix trim warnings](https://learn.microsoft.com/dotnet/core/deploying/trimming/fixing-warnings)
- [Microsoft Learn: Native AOT deployment](https://learn.microsoft.com/dotnet/core/deploying/native-aot/), [ASP.NET Core support for Native AOT](https://learn.microsoft.com/aspnet/core/fundamentals/native-aot)
- [Microsoft Learn: Containerize an app with dotnet publish](https://learn.microsoft.com/dotnet/core/containers/sdk-publish), [container properties](https://learn.microsoft.com/dotnet/core/containers/publish-configuration) (including how `LocalRegistry` is chosen)
- [Microsoft Learn: Containerize an app with a Dockerfile](https://learn.microsoft.com/dotnet/core/docker/build-container), [.NET container images](https://learn.microsoft.com/dotnet/core/docker/container-images)
- [Microsoft Learn: Configuration in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/), [Health checks](https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks)
- [Docker: Dockerfile reference](https://docs.docker.com/reference/dockerfile/), [docker stop](https://docs.docker.com/reference/cli/docker/container/stop/)
- [Kubernetes: Liveness, readiness and startup probes](https://kubernetes.io/docs/concepts/configuration/liveness-readiness-startup-probes/)

All links were opened and checked on 2026-12-31. The six publish modes and four images were really built and run on Windows 11 (x64) and Docker Desktop, as was everything described as tested. Nothing was pushed to an image registry or deployed to Kubernetes, IIS or a cloud; Linux was only tested as x64 in containers, and macOS and Arm64 weren't tested. Those parts follow the official documentation.

### Run the example

This folder is a web project; the example code is in [`Program.cs`](Program.cs). The demonstration only listens on `127.0.0.1`, on a port chosen by the system, ends by itself and doesn't need Docker.

```
cd 07-advanced-topics/54-publishing-and-deployment
dotnet run
```

Publish as Native AOT and run it (Windows; needs the C++ tools, and downloads the compiler the first time):

```
dotnet publish -c Release -r win-x64 -p:PublishAot=true
bin/Release/net11.0/win-x64/publish/54-publishing-and-deployment.exe
```

Build and run the container. `-p 127.0.0.1::8080` lets Docker choose a free port, which `docker port` shows:

```
docker build -t learn-csharp-publishing:aot .
docker run -d --name shop -p 127.0.0.1::8080 -e Shop__Name=Taipei learn-csharp-publishing:aot
docker port shop
docker stop shop
```

Clean up afterwards:

```
docker rm shop
docker rmi learn-csharp-publishing:aot
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../53-nuget-and-dependencies/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../../08-roslyn-sdk/55-roslyn-sdk/README.md)
