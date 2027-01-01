# 第 47 章：`IHttpClientFactory` 與 `HttpClient` 的正確用法

[English](README.md) ｜ 繁體中文

`HttpClient` 是 .NET 呼叫 Web API 的工具，寫起來只要一行 `new HttpClient()`，但「什麼時候建立、留多久」很容易弄錯：每次都 `new` 會把連線用的埠耗盡，永遠共用同一個又可能看不到 DNS 的變更。這一章先用一個只聽本機的小伺服器把兩個問題重現出來，再用 `IHttpClientFactory` 解決，並加上外送請求的中介層、重試與逾時。

前置知識：[第 14 章 SOLID 五大原則](../../02-fundamentals/14-solid-principles/README.zh-TW.md)（依賴注入與 `ServiceCollection`）、[第 26 章 async/await](../../05-asynchronous-programming/26-async-await/README.zh-TW.md)。

### 重點摘要

- 每次 `new HttpClient()` 再 `Dispose`：每個請求都開一條新連線，關掉後還會在 `TIME_WAIT` 停留一陣子；請求量大時埠會用完（socket 耗盡）
- 永遠共用一個預設的 `HttpClient`：連線一直重複使用，但 DNS 只在建立連線時查詢，網域改指向別台機器也不知道
- 兩種正確做法：**長壽**的 `HttpClient` 加上 `PooledConnectionLifetime`，或由 `IHttpClientFactory` 建立**短命**的 `HttpClient`
- 工廠的四種用法：基本、具名、具型、Refit（用介面描述 API，由套件產生實作）
- .NET 9 起，工廠預設的主要 handler 是 `SocketsHttpHandler`，`PooledConnectionLifetime` 等於 `HandlerLifetime`（預設 2 分鐘），連線會定期重建
- `DelegatingHandler` 是外送請求的中介層；`Microsoft.Extensions.Http.Resilience` 用一行加上重試、逾時與斷路器

### 觀念講解

**比喻：** 把送請求想成打電話。每次 `new HttpClient()` 像每打一通電話就申請一條新的電話線，講完就退租，但電信公司規定退掉的號碼要冷卻一陣子才能再用，打得太勤，號碼就用完了。永遠共用一個 `HttpClient` 像一直不掛斷同一通電話，很省，但對方搬家換了號碼，你還在跟舊地址的人講話。`IHttpClientFactory` 是公司的總機：你每次跟總機要一支話筒（`HttpClient`），用完就放下；底下的電話線（handler）由總機共用，並定期換新，換線時會重新查電話簿（DNS）。

#### 為什麼不要每次 `new HttpClient()`

`HttpClient` 本身很輕，真正貴的是它底下的 handler：每個 handler 有自己的連線集區。`new HttpClient()` 會連 handler 一起建立，`Dispose` 時連線集區也一起關掉，下一個請求只能重新建立 TCP 連線（HTTPS 還要重做一次 TLS 交握）。

更麻煩的是，主動關閉連線的一方，埠不會馬上釋放，會停在 `TIME_WAIT` 狀態一段時間（這是 TCP 的規定）。請求很頻繁時，可用的埠會用完，之後連新連線都開不了，這就是 **socket 耗盡**。範例送 20 個請求：每次 `new` 開了 20 條連線，`HttpClient` 都 `Dispose` 之後，還有約 20 條停在 `TIME_WAIT`；共用一個只開 1 條。

一般的規則是「實作 `IDisposable` 就用 `using`」（見[第 34 章](../34-garbage-collection/README.zh-TW.md)），`HttpClient` 的重點則是**不要每個請求建立一個**。

#### 為什麼永遠共用一個也不夠

`HttpClient` 只在**建立連線時**查 DNS，也不管 DNS 紀錄的存活時間（TTL）。只要連線一直有人用，就一直連到舊的 IP。雲端服務切換機器、藍綠部署時，就會有程式還在打舊的那一台。

解法是讓連線定期重建，用 `SocketsHttpHandler.PooledConnectionLifetime` 設定，它的預設值是無限：

| | 建立方式 | 連線重複使用 | 跟得上 DNS 變更 |
| --- | --- | --- | --- |
| 每次 `new` | 每個請求一個 | 否，可能耗盡埠 | 是 |
| 共用一個，不設定 | `static` 或 `Singleton` | 是 | 不保證，連線可能一直留著 |
| 共用一個，設 `PooledConnectionLifetime` | `static` 或 `Singleton` | 是 | 是 |
| `IHttpClientFactory` | 每次向工廠拿 | 是，handler 由工廠共用 | 是 |

範例不改真正的 DNS，而是用 `ConnectCallback` 接手「建立連線」這一步，查一個字典決定連到哪個埠；它被呼叫的時機和真正的 DNS 查詢相同。字典改指向伺服器 B 之後，沒設存活時間的 `HttpClient` 還是連到 A，有設的已經換到 B。

#### `IHttpClientFactory` 做了什麼

`services.AddHttpClient()` 會登記工廠。每次 `CreateClient` 都回傳一個**新的** `HttpClient`，但底下的 handler 依名稱快取、大家共用；handler 用超過 `HandlerLifetime`（預設 2 分鐘，用 `SetHandlerLifetime` 修改）就換一個新的，舊的等沒有人用了才釋放。所以：

- 工廠建立的 `HttpClient` 用完就丟，要不要 `Dispose` 都可以，`Dispose` 不會關掉共用的 handler
- 不要把它存進 `static` 欄位或 `Singleton` 長期使用，否則工廠沒辦法替它換 handler

範例連續 `CreateClient` 20 次，各送一個請求，伺服器沒有收到任何新連線。

#### 四種用法

| 用法 | 登記 | 取得 | 適合 |
| --- | --- | --- | --- |
| 基本 | `AddHttpClient()` | `factory.CreateClient()` | 改寫既有程式，把 `new HttpClient()` 換掉 |
| 具名 | `AddHttpClient("todo", ...)` | `factory.CreateClient("todo")` | 有好幾組不同設定（網址、標頭），或要在 `Singleton` 裡使用 |
| 具型 | `AddHttpClient<TodoClient>(...)` | 建構函式注入 `TodoClient` | 把一個 API 的呼叫細節包進一個類別，不用記字串名稱 |
| Refit | `AddRefitGeneratedClient<ITodoApi>(...)` | 建構函式注入 `ITodoApi` | API 很多、呼叫方式很制式，只想寫介面 |

具型用戶端登記為 `Transient`。把它注入 `Singleton` 等於一直留著同一個 `HttpClient`；`Singleton` 裡應該注入 `IHttpClientFactory`，要用時再 `CreateClient`。

[Refit](https://github.com/reactiveui/refit) 是第三方套件（MIT 授權），用屬性標記（見[第 30 章](../30-reflection-and-attributes/README.zh-TW.md)）描述 API。範例使用的 18.2.1 版在編譯時產生實作，預設不用反射，所以登記方法是 `AddRefitGeneratedClient`，JSON 也要傳入原始碼產生器做出來的 `JsonSerializerContext`（見[第 42 章](../42-system-text-json/README.zh-TW.md)；原始碼產生器見[第 53 章](../../08-roslyn-sdk/53-roslyn-sdk/README.zh-TW.md)）。Microsoft Learn 的範例與網路上許多文章寫的是 `AddRefitClient`，在這一版只參考 `Refit.HttpClientFactory` 時無法編譯。

#### .NET 9 起的行為變化

以前工廠預設的主要 handler（真正送出請求的那一層）是 `HttpClientHandler`，連線沒有存活上限。如果有人不小心把工廠建立的 `HttpClient` 留在 `Singleton` 裡，工廠換不掉它的 handler，就會遇到 DNS 不更新的老問題。

**.NET 9 起**，在支援的平台上預設改成 `SocketsHttpHandler`，並把 `PooledConnectionLifetime` 設成和 `HandlerLifetime` 相同。就算 `HttpClient` 被留得太久，連線也會定期重建。範例的 `dns` 用戶端把 `HandlerLifetime` 設成 1 秒，故意一直用同一個 `HttpClient`，DNS 改了之後它還是換到伺服器 B。

兩件事要注意：

- 這是預防措施，不是鼓勵長期留著；自己指定主要 handler 時（例如 `ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler())`）不會套用
- 把預設的 handler 強制轉型成 `HttpClientHandler` 的舊程式，升級後會丟出 `InvalidCastException`

#### `DelegatingHandler`：外送請求的中介層

`DelegatingHandler` 包在主要 handler 外面，一層包一層。覆寫 `SendAsync`，在呼叫 `base.SendAsync` 之前改請求、之後看回應，適合放每個請求都要做的事：記錄、加追蹤碼、加授權標頭。

用 `AddHttpMessageHandler<T>()` 加入，**先加的在外層**，請求由外往內、回應由內往外：

```
LoggingHandler → CorrelationIdHandler → SocketsHttpHandler → 網路
```

範例的 `X-Correlation-Id` 是為了示範 handler。要把好幾個服務的紀錄串起來，用 `HttpClient` 會自動帶上的標準標頭 `traceparent`，見[第 49 章](../49-observability/README.zh-TW.md)。

handler 類別要登記成 `Transient`。工廠替每個 handler 建立自己的 DI scope，而且會跨多個請求重複使用，所以不要在 handler 的欄位裡存「這一次請求」的資料，例如目前登入的使用者。

#### 重試與逾時：`Microsoft.Extensions.Http.Resilience`

網路偶爾失敗很正常。`AddStandardResilienceHandler()` 一行就加上五層保護，底層是 [Polly](https://www.pollydocs.org/strategies/retry.html)，由外到內：

| 順序 | 策略 | 預設值 |
| --- | --- | --- |
| 1 | 限流：同時進行的請求數上限 | 1,000 個，不排隊 |
| 2 | 總逾時：連同所有重試的時間上限 | 30 秒 |
| 3 | 重試：指數退避加上隨機抖動 | 最多重試 3 次，從 2 秒開始 |
| 4 | 斷路器：失敗太多就先停止送出 | 30 秒內至少 100 個請求、10% 失敗時，斷開 5 秒 |
| 5 | 單次逾時：每一次嘗試的上限 | 10 秒 |

會重試的情況是 HTTP 500 以上、408、429，以及 `HttpRequestException`、`TimeoutRejectedException`。404 這類錯誤重試也沒用，所以不會重試。

**預設所有 HTTP 方法都會重試，包括 `POST`。** 伺服器可能已經處理完、只是回應沒送到，重試就會多一筆訂單。除非 API 保證重複呼叫沒有副作用，否則加上 `options.Retry.DisableForUnsafeHttpMethods()`。

範例的 `/flaky` 前兩次回 503、第三次成功，呼叫端只看到 200；`/orders` 是 `POST`，失敗後不重試；`/slow` 每次都超過 300 ms，第一次加三次重試都逾時，最後丟出 `TimeoutRejectedException`。

#### 怎麼選

| 情況 | 選擇 |
| --- | --- |
| 有 DI 容器（ASP.NET Core、Worker Service） | `IHttpClientFactory`，優先用具型用戶端 |
| 在 `Singleton` 裡呼叫 API | 注入 `IHttpClientFactory`，用具名用戶端，每次要用再 `CreateClient` |
| 沒有 DI 的小工具或函式庫 | 一個 `static` 的 `HttpClient`，加上 `PooledConnectionLifetime` |
| 需要 cookie | 不要用工廠：handler 共用會讓 cookie 也共用，handler 換新時 cookie 也會不見。自己管理 `HttpClient` |
| 對外呼叫不穩定的服務 | 再加 `AddStandardResilienceHandler`，並決定 `POST` 要不要重試 |

### 範例程式

範例分成六段，全部連到程式自己開的小伺服器（只聽 `127.0.0.1`），不需要網路。小伺服器會數收到幾條連線、每個路徑收到幾次請求。專案多參考兩個 NuGet 套件：`Microsoft.Extensions.Http.Resilience`（會一併帶入 `IHttpClientFactory` 所在的 `Microsoft.Extensions.Http`）與 `Refit.HttpClientFactory`。

```csharp
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly.Timeout;
using Refit;

const int Requests = 20;

// 只聽本機（127.0.0.1）的小伺服器，會數自己收到幾條連線；整個範例不連外網
await using var server = new LocalServer("A");

// ===== 1. 每次 new HttpClient：每個請求都開一條新連線 =====
Console.WriteLine("== 1. 每次 new HttpClient 與共用一個 HttpClient ==");
for (int i = 0; i < Requests; i++)
{
    using var client = new HttpClient();
    await client.GetStringAsync($"{server.Url}/todos/1");
}
Console.WriteLine($"每次 new：{Requests} 個請求，伺服器收到 {server.TakeConnectionCount()} 條連線");
Console.WriteLine($"HttpClient 都 Dispose 了，還有 {CountTimeWait(server.Port)} 條連線停在 TIME_WAIT");

using (var shared = new HttpClient())
{
    for (int i = 0; i < Requests; i++)
    {
        await shared.GetStringAsync($"{server.Url}/todos/1");
    }
}
Console.WriteLine($"共用一個：{Requests} 個請求，伺服器收到 {server.TakeConnectionCount()} 條連線");

// ===== 2. 一直共用一個 HttpClient：DNS 改了也不知道 =====
Console.WriteLine();
Console.WriteLine("== 2. 長壽的 HttpClient 與 DNS 更新 ==");
await using var serverB = new LocalServer("B");

// 用字典假裝是 DNS：建立連線時才查一次，和真正的 DNS 查詢時機相同
var fakeDns = new ConcurrentDictionary<string, int> { ["api.test"] = server.Port };

using var forever = new HttpClient(new SocketsHttpHandler
{
    ConnectCallback = ConnectByFakeDns // PooledConnectionLifetime 預設是無限
});
using var recycled = new HttpClient(new SocketsHttpHandler
{
    ConnectCallback = ConnectByFakeDns,
    PooledConnectionLifetime = TimeSpan.FromMilliseconds(200) // 示範用，實務上以分鐘計
});
Console.WriteLine($"改 DNS 之前：沒設存活時間 → {await forever.GetStringAsync("http://api.test/name")}，有設 → {await recycled.GetStringAsync("http://api.test/name")}");

fakeDns["api.test"] = serverB.Port; // 網域改指向伺服器 B
await Task.Delay(500);
Console.WriteLine($"改 DNS 之後：沒設存活時間 → {await forever.GetStringAsync("http://api.test/name")}，有設 → {await recycled.GetStringAsync("http://api.test/name")}");

// ===== 3. IHttpClientFactory 的四種用法 =====
Console.WriteLine();
Console.WriteLine("== 3. IHttpClientFactory 的四種用法 ==");
var services = new ServiceCollection();

services.AddHttpClient(); // 基本用法

services.AddHttpClient("todo", client => // 具名用戶端
{
    client.BaseAddress = new Uri(server.Url);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("csharp-notes");
});

services.AddHttpClient<TodoClient>(client => client.BaseAddress = new Uri(server.Url)); // 具型用戶端

services.AddRefitGeneratedClient<ITodoApi>(TodoJsonContext.Default) // Refit：只寫介面，實作由 Refit 在編譯時產生
    .ConfigureHttpClient(client => client.BaseAddress = new Uri(server.Url));

// 第 4 段用：handler 只活 1 秒，並改用假的 DNS
services.AddHttpClient("dns")
    .SetHandlerLifetime(TimeSpan.FromSeconds(1))
    .ConfigurePrimaryHttpMessageHandler((handler, _) =>
        ((SocketsHttpHandler)handler).ConnectCallback = ConnectByFakeDns);

// 第 5 段用：外送請求的中介層，先加的在外層
services.AddTransient<LoggingHandler>();
services.AddTransient<CorrelationIdHandler>();
services.AddHttpClient("with-handlers", client => client.BaseAddress = new Uri(server.Url))
    .AddHttpMessageHandler<LoggingHandler>()
    .AddHttpMessageHandler<CorrelationIdHandler>();

// 第 6 段用：標準韌性管線（限流、總逾時、重試、斷路器、單次逾時）
services.AddHttpClient("resilient", client => client.BaseAddress = new Uri(server.Url))
    .AddStandardResilienceHandler(options =>
    {
        options.Retry.MaxRetryAttempts = 3;
        options.Retry.Delay = TimeSpan.FromMilliseconds(50); // 示範用，預設是 2 秒
        options.Retry.DisableForUnsafeHttpMethods(); // POST、PUT、PATCH、DELETE、CONNECT 不重試
        options.AttemptTimeout.Timeout = TimeSpan.FromMilliseconds(300); // 每一次嘗試的上限
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(5); // 連同重試的總上限
    });

await using var provider = services.BuildServiceProvider();
var factory = provider.GetRequiredService<IHttpClientFactory>();

var basic = factory.CreateClient();
Console.WriteLine($"基本：{await basic.GetFromJsonAsync<Todo>($"{server.Url}/todos/1")}");

var named = factory.CreateClient("todo");
Console.WriteLine($"具名：{await named.GetFromJsonAsync<Todo>("/todos/2")}");

var typed = provider.GetRequiredService<TodoClient>();
Console.WriteLine($"具型：{await typed.GetAsync(3)}");

var refit = provider.GetRequiredService<ITodoApi>();
Console.WriteLine($"Refit：{await refit.GetAsync(4)}");

server.TakeConnectionCount(); // 歸零，重新數
for (int i = 0; i < Requests; i++)
{
    using var client = factory.CreateClient("todo"); // 每次都拿新的 HttpClient，底下的 handler 是共用的
    await client.GetStringAsync("/todos/1");
}
Console.WriteLine($"CreateClient {Requests} 次，伺服器收到 {server.TakeConnectionCount()} 條新連線（沿用具名用戶端剛才那條）");

// ===== 4. .NET 9 起的預設：SocketsHttpHandler，連線會定期重建 =====
Console.WriteLine();
Console.WriteLine("== 4. 工廠預設的主要 handler ==");
var handlerFactory = provider.GetRequiredService<IHttpMessageHandlerFactory>();
foreach (var name in new[] { "todo", "dns" })
{
    HttpMessageHandler? handler = handlerFactory.CreateHandler(name);
    while (handler is DelegatingHandler outer)
    {
        handler = outer.InnerHandler; // 一層一層往內找到真正送出請求的 handler
    }
    Console.WriteLine($"{name}：{handler?.GetType().Name}，PooledConnectionLifetime = {(handler as SocketsHttpHandler)?.PooledConnectionLifetime}");
}

fakeDns["api.test"] = server.Port;
var captured = factory.CreateClient("dns"); // 故意一直留著同一個 HttpClient
Console.WriteLine($"改 DNS 之前：{await captured.GetStringAsync("http://api.test/name")}");
fakeDns["api.test"] = serverB.Port;
await Task.Delay(1500);
Console.WriteLine($"改 DNS 之後，同一個 HttpClient：{await captured.GetStringAsync("http://api.test/name")}");

// ===== 5. DelegatingHandler：外送請求的中介層 =====
Console.WriteLine();
Console.WriteLine("== 5. DelegatingHandler ==");
var withHandlers = factory.CreateClient("with-handlers");
Console.WriteLine($"伺服器看到的 X-Correlation-Id：{await withHandlers.GetStringAsync("/correlation-id")}");

// ===== 6. 重試與逾時 =====
Console.WriteLine();
Console.WriteLine("== 6. Microsoft.Extensions.Http.Resilience ==");
var resilient = factory.CreateClient("resilient");

using (var response = await resilient.GetAsync("/flaky"))
{
    Console.WriteLine($"GET /flaky：最後拿到 {(int)response.StatusCode}，伺服器收到 {server.Hits("/flaky")} 次請求");
}

using (var response = await resilient.PostAsync("/orders", null))
{
    Console.WriteLine($"POST /orders：拿到 {(int)response.StatusCode}，伺服器收到 {server.Hits("/orders")} 次請求（不重試）");
}

try
{
    await resilient.GetAsync("/slow");
}
catch (TimeoutRejectedException)
{
    Console.WriteLine($"GET /slow：每次都超過 300 ms，重試用完後丟出 TimeoutRejectedException，伺服器收到 {server.Hits("/slow")} 次請求");
}

// 用假的 DNS 決定要連到哪個埠
async ValueTask<Stream> ConnectByFakeDns(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
{
    var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
    try
    {
        await socket.ConnectAsync(IPAddress.Loopback, fakeDns[context.DnsEndPoint.Host], cancellationToken);
        return new NetworkStream(socket, ownsSocket: true);
    }
    catch
    {
        socket.Dispose();
        throw;
    }
}

static int CountTimeWait(int port) =>
    IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpConnections()
        .Count(c => c.State == TcpState.TimeWait && (c.LocalEndPoint.Port == port || c.RemoteEndPoint.Port == port));

record Todo(int Id, string Title);

// 具型用戶端：HttpClient 由工廠注入，呼叫端只看得到 GetAsync
class TodoClient(HttpClient client)
{
    public Task<Todo?> GetAsync(int id) => client.GetFromJsonAsync<Todo>($"/todos/{id}");
}

// Refit 用戶端：只用屬性標記描述 API
interface ITodoApi
{
    [Get("/todos/{id}")]
    Task<Todo> GetAsync(int id);
}

// Refit 18 預設不用反射，要用 JSON 原始碼產生器提供 Todo 的型別資訊
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Todo))]
partial class TodoJsonContext : JsonSerializerContext;

class LoggingHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Console.WriteLine($"[記錄] → {request.Method} {request.RequestUri?.AbsolutePath}");
        var response = await base.SendAsync(request, cancellationToken); // 交給內層
        Console.WriteLine($"[記錄] ← {(int)response.StatusCode}");
        return response;
    }
}

class CorrelationIdHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Console.WriteLine("[追蹤碼] 加上 X-Correlation-Id");
        request.Headers.Add("X-Correlation-Id", "demo-001"); // 實務上用 Guid 或目前的追蹤識別碼
        return base.SendAsync(request, cancellationToken);
    }
}

// 示範用的迷你 HTTP/1.1 伺服器，只處理沒有內容（body）的請求；正式程式請用 ASP.NET Core
sealed class LocalServer : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0); // 埠 0：由作業系統挑一個空的
    private readonly CancellationTokenSource _stop = new();
    private readonly ConcurrentDictionary<string, int> _hits = new();
    private readonly string _name;
    private readonly Task _loop;
    private int _connections;

    public LocalServer(string name)
    {
        _name = name;
        _listener.Start();
        _loop = AcceptAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;
    public string Url => $"http://127.0.0.1:{Port}";
    public int Hits(string path) => _hits.GetValueOrDefault(path);
    public int TakeConnectionCount() => Interlocked.Exchange(ref _connections, 0);

    public async ValueTask DisposeAsync()
    {
        _stop.Cancel();
        await _loop;
        _listener.Stop();
        _stop.Dispose();
    }

    private async Task AcceptAsync()
    {
        var connections = new List<Task>();
        try
        {
            while (true)
            {
                var connection = await _listener.AcceptTcpClientAsync(_stop.Token);
                Interlocked.Increment(ref _connections);
                connections.Add(ServeAsync(connection));
            }
        }
        catch (OperationCanceledException)
        {
            await Task.WhenAll(connections); // 停止時等每條連線收尾
        }
    }

    private async Task ServeAsync(TcpClient connection)
    {
        using var _ = connection;
        try
        {
            var stream = connection.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII);
            while (await reader.ReadLineAsync(_stop.Token) is { Length: > 0 } requestLine) // 同一條連線可以送很多個請求
            {
                string correlationId = "（沒有）";
                while (await reader.ReadLineAsync(_stop.Token) is { Length: > 0 } header)
                {
                    if (header.StartsWith("X-Correlation-Id:", StringComparison.OrdinalIgnoreCase))
                    {
                        correlationId = header.Split(':', 2)[1].Trim();
                    }
                }

                string path = requestLine.Split(' ')[1];
                var (status, body) = await RespondAsync(path, correlationId);
                byte[] content = Encoding.UTF8.GetBytes(body);
                byte[] head = Encoding.ASCII.GetBytes(
                    $"HTTP/1.1 {status}\r\nContent-Type: application/json; charset=utf-8\r\nContent-Length: {content.Length}\r\n\r\n");
                await stream.WriteAsync((byte[])[.. head, .. content], _stop.Token);
            }
        }
        catch (Exception ex) when (ex is IOException or OperationCanceledException)
        {
            // 用戶端先斷線，或伺服器要停止了
        }
    }

    private async Task<(string Status, string Body)> RespondAsync(string path, string correlationId)
    {
        int hit = _hits.AddOrUpdate(path, 1, (_, count) => count + 1);
        switch (path)
        {
            case "/name":
                return ("200 OK", $"伺服器 {_name}");
            case "/correlation-id":
                return ("200 OK", correlationId);
            case "/flaky": // 前兩次失敗，第三次成功
                return hit <= 2 ? ("503 Service Unavailable", "") : ("200 OK", "");
            case "/orders":
                return ("503 Service Unavailable", "");
            case "/slow":
                await Task.Delay(2000, _stop.Token);
                return ("200 OK", "");
            default: // /todos/{id}
                string id = path.Split('/')[^1];
                return ("200 OK", $$"""{"id":{{id}},"title":"待辦 {{id}}"}""");
        }
    }
}
```

執行結果（在 Windows 11、.NET 11.0.1 上執行；`TIME_WAIT` 的條數由作業系統決定，可能不同）：

```
== 1. 每次 new HttpClient 與共用一個 HttpClient ==
每次 new：20 個請求，伺服器收到 20 條連線
HttpClient 都 Dispose 了，還有 20 條連線停在 TIME_WAIT
共用一個：20 個請求，伺服器收到 1 條連線

== 2. 長壽的 HttpClient 與 DNS 更新 ==
改 DNS 之前：沒設存活時間 → 伺服器 A，有設 → 伺服器 A
改 DNS 之後：沒設存活時間 → 伺服器 A，有設 → 伺服器 B

== 3. IHttpClientFactory 的四種用法 ==
基本：Todo { Id = 1, Title = 待辦 1 }
具名：Todo { Id = 2, Title = 待辦 2 }
具型：Todo { Id = 3, Title = 待辦 3 }
Refit：Todo { Id = 4, Title = 待辦 4 }
CreateClient 20 次，伺服器收到 0 條新連線（沿用具名用戶端剛才那條）

== 4. 工廠預設的主要 handler ==
todo：SocketsHttpHandler，PooledConnectionLifetime = 00:02:00
dns：SocketsHttpHandler，PooledConnectionLifetime = 00:00:01
改 DNS 之前：伺服器 A
改 DNS 之後，同一個 HttpClient：伺服器 B

== 5. DelegatingHandler ==
[記錄] → GET /correlation-id
[追蹤碼] 加上 X-Correlation-Id
[記錄] ← 200
伺服器看到的 X-Correlation-Id：demo-001

== 6. Microsoft.Extensions.Http.Resilience ==
GET /flaky：最後拿到 200，伺服器收到 3 次請求
POST /orders：拿到 503，伺服器收到 1 次請求（不重試）
GET /slow：每次都超過 300 ms，重試用完後丟出 TimeoutRejectedException，伺服器收到 4 次請求
```

### 常見錯誤

- **每個請求 `using var client = new HttpClient()`**：看起來有好好釋放資源，其實是 socket 耗盡的主因。向工廠拿，或共用一個。
- **共用一個 `static HttpClient` 卻沒設 `PooledConnectionLifetime`**：平常沒事，等到對方換機器才出問題，而且重新啟動程式就「好了」，很難查。
- **把工廠建立的 `HttpClient` 或具型用戶端存進 `Singleton`**：工廠換不掉它的 handler。.NET 9 起預設會定期重建連線，影響變小，但自己指定主要 handler 時沒有這層保護。
- **具型用戶端又另外登記一次**：`AddHttpClient<TodoClient>()` 已經登記了 `TodoClient`，再寫 `AddTransient<TodoClient>()` 會蓋掉它，拿到的 `HttpClient` 就沒有設定好的網址。
- **具名用戶端的名稱打錯**：不會有錯誤訊息，`CreateClient` 會回傳一個沒有設定的 `HttpClient`，送出相對網址時才丟出 `InvalidOperationException`。名稱放在常數裡，或改用具型用戶端。
- **忘了檢查狀態碼**：`GetAsync` 遇到 404、500 不會丟出例外，要看 `IsSuccessStatusCode` 或呼叫 `EnsureSuccessStatusCode()`；`GetStringAsync` 和 `GetFromJsonAsync` 會自己丟 `HttpRequestException`（例外處理見[第 20 章](../../02-fundamentals/20-exception-handling/README.zh-TW.md)）。
- **對 `POST` 重試**：可能重複建立資料，見上方「重試與逾時」。
- **疊了好幾個韌性 handler**：重試次數會相乘，例如外層 3 次重試、內層 3 次重試，最多會送出 16 個請求。只加一個，要客製就用 `AddResilienceHandler`。
- **只抓 `TaskCanceledException` 處理逾時**：`HttpClient.Timeout` 逾時丟的是 `TaskCanceledException`，韌性管線的逾時丟的是 Polly 的 `TimeoutRejectedException`。
- **在 `DelegatingHandler` 裡直接重送同一個請求迴圈，卻沒有上限或等待**：對方已經忙不過來時只會雪上加霜。用現成的韌性套件，它有退避、抖動和斷路器（各策略的細節見[第 48 章](../48-caching-and-resilience/README.zh-TW.md)）。

### 資料來源與延伸閱讀

- [Microsoft Learn：使用 IHttpClientFactory](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/httpclient-factory)（這一章的主要來源：四種用法、存活時間、`Singleton` 與 cookie 的注意事項）
- [Microsoft Learn：.NET 的 HttpClient 指導方針](https://learn.microsoft.com/zh-tw/dotnet/fundamentals/networking/http/httpclient-guidelines)（DNS 行為、連線集區、建議用法）
- [Microsoft Learn：HttpClientFactory 使用 SocketsHttpHandler 作為主要處理程式](https://learn.microsoft.com/zh-tw/dotnet/core/compatibility/networking/9.0/default-handler)（.NET 9 的行為變化）
- [Microsoft Learn：建置具復原性的 HTTP 應用程式](https://learn.microsoft.com/zh-tw/dotnet/core/resilience/http-resilience)（標準韌性管線的策略與預設值）
- [Microsoft Learn：在 ASP.NET Core 使用 IHttpClientFactory 發出 HTTP 要求](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/http-requests)（多個 `DelegatingHandler` 的順序與 DI scope）
- [Microsoft Learn：DelegatingHandler 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.net.http.delegatinghandler)
- [Microsoft Learn：SocketsHttpHandler.PooledConnectionLifetime 屬性](https://learn.microsoft.com/zh-tw/dotnet/api/system.net.http.socketshttphandler.pooledconnectionlifetime)
- [Microsoft Learn：HttpClientBuilderExtensions.SetHandlerLifetime 方法](https://learn.microsoft.com/zh-tw/dotnet/api/microsoft.extensions.dependencyinjection.httpclientbuilderextensions.sethandlerlifetime)
- [Refit（GitHub）](https://github.com/reactiveui/refit)（英文；第三方套件）
- [Polly：Retry resilience strategy](https://www.pollydocs.org/strategies/retry.html)（英文）
- [RFC 9293：Transmission Control Protocol](https://www.rfc-editor.org/rfc/rfc9293.html)（英文；`TIME-WAIT` 狀態）

以上連結皆於 2026-12-29 實際開啟確認。連線數、DNS 更新、預設 handler 的型別與重試次數，都用範例程式在 Windows 上實際執行確認；`AddRefitGeneratedClient` 的用法依 Refit 18.2.1 套件附的說明，並以範例編譯執行確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。第一次建置時會從 NuGet 下載套件；執行時只連本機，不需要網路。

```
cd 07-advanced-topics/47-ihttpclientfactory
dotnet run
```

整段大約需要 5 秒，大多花在等 DNS 變更生效與示範逾時。

---

[← 上一章](../46-ef-core/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../48-caching-and-resilience/README.zh-TW.md)
