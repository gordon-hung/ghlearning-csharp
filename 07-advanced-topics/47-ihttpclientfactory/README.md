# Chapter 47: `IHttpClientFactory` and using `HttpClient` correctly

English ｜ [繁體中文](README.zh-TW.md)

`HttpClient` is how .NET calls web APIs. Creating one takes a single `new HttpClient()`, but it is easy to get wrong when to create it and how long to keep it: a new one every time can use up the ports available for connections, while sharing one forever can miss DNS changes. This chapter first reproduces both problems with a small server that listens only on the local machine, then solves them with `IHttpClientFactory`, and adds outgoing request middleware, retries and timeouts.

Background: [Chapter 14 The SOLID principles](../../02-fundamentals/14-solid-principles/README.md) (dependency injection and `ServiceCollection`), [Chapter 26 async/await](../../05-asynchronous-programming/26-async-await/README.md).

### At a glance

- `new HttpClient()` plus `Dispose` for every request: each request opens a new connection, which lingers in `TIME_WAIT` after it closes; under heavy load the ports run out (socket exhaustion)
- One default `HttpClient` shared forever: connections are reused, but DNS is only looked up when a connection is created, so it doesn't notice when a name points to another machine
- Two correct approaches: a **long-lived** `HttpClient` with `PooledConnectionLifetime`, or **short-lived** `HttpClient`s created by `IHttpClientFactory`
- Four ways to use the factory: basic, named, typed, and Refit (describe the API as an interface and the package generates the implementation)
- Since .NET 9 the factory's default primary handler is `SocketsHttpHandler`, with `PooledConnectionLifetime` equal to `HandlerLifetime` (2 minutes by default), so connections are recreated regularly
- `DelegatingHandler` is middleware for outgoing requests; `Microsoft.Extensions.Http.Resilience` adds retries, timeouts and a circuit breaker in one line

### Concepts

**Analogy:** think of sending a request as making a phone call. `new HttpClient()` every time is like ordering a new phone line for each call and cancelling it afterwards, except the phone company keeps a cancelled number out of use for a while; call often enough and you run out of numbers. Sharing one `HttpClient` forever is like never hanging up: cheap, but when the other side moves to a new number you are still talking to whoever is at the old address. `IHttpClientFactory` is the company switchboard: you ask it for a handset (`HttpClient`) each time and put it down when you're done, while the switchboard shares the lines underneath (handlers) and replaces them regularly, looking the number up in the directory (DNS) again each time.

#### Why not `new HttpClient()` every time

`HttpClient` itself is light. The expensive part is the handler underneath, because each handler has its own connection pool. `new HttpClient()` creates a handler too, and `Dispose` closes its connection pool, so the next request has to open a new TCP connection (and, for HTTPS, repeat the TLS handshake).

Worse, the side that closes a connection doesn't get its port back right away: it stays in the `TIME_WAIT` state for a while, as TCP requires. With very frequent requests the available ports run out and no new connection can be opened. This is **socket exhaustion**. The example sends 20 requests: a new client each time opens 20 connections, and after every `HttpClient` has been disposed about 20 are still in `TIME_WAIT`; a shared client opens just 1.

The usual rule is "if it implements `IDisposable`, put it in `using`" (see [Chapter 34](../34-garbage-collection/README.md)). For `HttpClient`, what matters is **not creating one per request**.

#### Why sharing one forever isn't enough either

`HttpClient` looks up DNS only **when it creates a connection**, and it ignores the DNS record's time to live (TTL). As long as the connection stays in use, it keeps going to the old IP address. When a cloud service moves to other machines or during a blue-green deployment, some programs keep calling the old one.

The fix is to recreate connections regularly with `SocketsHttpHandler.PooledConnectionLifetime`, which is infinite by default:

| | How it is created | Reuses connections | Follows DNS changes |
| --- | --- | --- | --- |
| `new` every time | one per request | No, may exhaust ports | Yes |
| One shared, not configured | `static` or `Singleton` | Yes | Not guaranteed; a connection may live on |
| One shared, with `PooledConnectionLifetime` | `static` or `Singleton` | Yes | Yes |
| `IHttpClientFactory` | ask the factory each time | Yes, the factory shares handlers | Yes |

The example doesn't change real DNS. It uses `ConnectCallback` to take over the "open a connection" step and looks up a dictionary to decide which port to connect to; it is called at the same moment a real DNS lookup would happen. After the dictionary points to server B, the `HttpClient` without a lifetime still reaches A, and the one with a lifetime has moved to B.

#### What `IHttpClientFactory` does

`services.AddHttpClient()` registers the factory. Every `CreateClient` call returns a **new** `HttpClient`, but the handler underneath is cached by name and shared. Once a handler is older than `HandlerLifetime` (2 minutes by default, changed with `SetHandlerLifetime`), the factory switches to a new one and disposes the old one when nobody uses it any more. So:

- Use a factory-created `HttpClient` and throw it away. Disposing it is optional, and doesn't close the shared handler
- Don't keep it for a long time in a `static` field or a `Singleton`, or the factory can't replace its handler

The example calls `CreateClient` 20 times and sends one request with each; the server receives no new connections.

#### Four ways to use it

| Way | Registration | Getting one | Good for |
| --- | --- | --- | --- |
| Basic | `AddHttpClient()` | `factory.CreateClient()` | Replacing `new HttpClient()` in existing code |
| Named | `AddHttpClient("todo", ...)` | `factory.CreateClient("todo")` | Several configurations (addresses, headers), or use inside a `Singleton` |
| Typed | `AddHttpClient<TodoClient>(...)` | inject `TodoClient` in a constructor | Wrapping the details of one API in a class, with no string names to remember |
| Refit | `AddRefitGeneratedClient<ITodoApi>(...)` | inject `ITodoApi` in a constructor | Many API calls that all look alike, when you only want to write the interface |

Typed clients are registered as `Transient`. Injecting one into a `Singleton` amounts to keeping the same `HttpClient` forever; in a `Singleton`, inject `IHttpClientFactory` and call `CreateClient` when you need a client.

[Refit](https://github.com/reactiveui/refit) is a third-party package (MIT license) that describes an API with attributes (see [Chapter 30](../30-reflection-and-attributes/README.md)). Version 18.2.1, used here, generates the implementation at compile time and doesn't use reflection by default, so the registration method is `AddRefitGeneratedClient`, and JSON needs a `JsonSerializerContext` produced by a source generator (see [Chapter 42](../42-system-text-json/README.md); for source generators, see [Chapter 53](../../08-roslyn-sdk/53-roslyn-sdk/README.md)). The Microsoft Learn sample and many articles use `AddRefitClient`, which doesn't compile with this version when only `Refit.HttpClientFactory` is referenced.

#### What changed in .NET 9

The factory's default primary handler (the layer that actually sends the request) used to be `HttpClientHandler`, with no limit on how long connections live. If someone accidentally kept a factory-created `HttpClient` in a `Singleton`, the factory couldn't replace its handler and the old DNS problem came back.

**Since .NET 9**, on platforms that support it, the default is `SocketsHttpHandler` with `PooledConnectionLifetime` set to the same value as `HandlerLifetime`. Even an `HttpClient` that is kept too long recreates its connections regularly. The example's `dns` client sets `HandlerLifetime` to 1 second and deliberately keeps using the same `HttpClient`; after the DNS change it still moves to server B.

Two things to note:

- This is a safety net, not encouragement to keep clients around. It doesn't apply when you supply your own primary handler (for example `ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler())`)
- Old code that casts the default handler to `HttpClientHandler` throws `InvalidCastException` after upgrading

#### `DelegatingHandler`: middleware for outgoing requests

`DelegatingHandler`s wrap the primary handler, one inside another. Override `SendAsync`, change the request before calling `base.SendAsync`, and look at the response after it. They suit work every request needs: logging, correlation IDs, authorization headers.

Add them with `AddHttpMessageHandler<T>()`. **The first one added is the outermost**; requests travel inward and responses travel outward:

```
LoggingHandler → CorrelationIdHandler → SocketsHttpHandler → network
```

The `X-Correlation-Id` in the example is there to demonstrate handlers. To link records across services, use the standard `traceparent` header that `HttpClient` sends automatically; see [Chapter 49](../49-observability/README.md).

Register the handler class as `Transient`. The factory creates a separate DI scope for each handler and reuses the handler across requests, so don't keep data about "this request", such as the signed-in user, in a handler's fields.

#### Retries and timeouts: `Microsoft.Extensions.Http.Resilience`

Networks fail now and then. One call to `AddStandardResilienceHandler()` adds five layers of protection, built on [Polly](https://www.pollydocs.org/strategies/retry.html), from the outside in:

| Order | Strategy | Default |
| --- | --- | --- |
| 1 | Rate limiter: maximum concurrent requests | 1,000, no queue |
| 2 | Total timeout: limit for the request including all retries | 30 seconds |
| 3 | Retry: exponential backoff with random jitter | up to 3 retries, starting at 2 seconds |
| 4 | Circuit breaker: stop sending after too many failures | opens for 5 seconds when at least 100 requests in 30 seconds have 10% failures |
| 5 | Attempt timeout: limit for each attempt | 10 seconds |

It retries on HTTP 500 and above, 408, 429, `HttpRequestException` and `TimeoutRejectedException`. Retrying an error such as 404 wouldn't help, so it doesn't.

**By default every HTTP method is retried, including `POST`.** The server may have finished the work and only the response got lost, in which case a retry creates a second order. Unless the API guarantees that repeated calls are harmless, add `options.Retry.DisableForUnsafeHttpMethods()`.

In the example, `/flaky` returns 503 twice and then succeeds, and the caller only sees 200; `/orders` is a `POST` and isn't retried after it fails; `/slow` always takes longer than 300 ms, so the first attempt and all three retries time out, and `TimeoutRejectedException` is thrown.

#### How to choose

| Situation | Choice |
| --- | --- |
| You have a DI container (ASP.NET Core, Worker Service) | `IHttpClientFactory`, preferably typed clients |
| Calling an API from a `Singleton` | Inject `IHttpClientFactory`, use a named client, and call `CreateClient` each time |
| A small tool or library without DI | One `static` `HttpClient` with `PooledConnectionLifetime` |
| You need cookies | Not the factory: shared handlers share cookies, and cookies disappear when a handler is replaced. Manage `HttpClient` yourself |
| Calling an unreliable service | Also add `AddStandardResilienceHandler`, and decide whether `POST` may be retried |

### Example code

The example has six parts, and all of them call a small server started by the program itself (listening only on `127.0.0.1`), so no network is needed. The server counts how many connections it receives and how many requests each path gets. The project references two extra NuGet packages: `Microsoft.Extensions.Http.Resilience` (which brings in `Microsoft.Extensions.Http`, where `IHttpClientFactory` lives) and `Refit.HttpClientFactory`.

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

Output (on Windows 11 with .NET 11.0.1; the operating system decides the number of `TIME_WAIT` connections, so it may differ):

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

In order, the output shows: 20 requests opening 20 connections versus 1; the client without a lifetime staying on server A (伺服器 A) while the other moves to B; one to-do item from each of the four kinds of client, then 20 `CreateClient` calls with no new connections; the default handler types and lifetimes; the order in which the two `DelegatingHandler`s run; and the number of requests the server received for a retried `GET`, a `POST` that isn't retried, and a timeout.

### Common mistakes

- **`using var client = new HttpClient()` for every request**: it looks like careful cleanup, but it is the main cause of socket exhaustion. Ask the factory, or share one.
- **Sharing a `static HttpClient` without `PooledConnectionLifetime`**: everything works until the other side moves to another machine, and restarting the program "fixes" it, which makes it hard to track down.
- **Keeping a factory-created `HttpClient` or a typed client in a `Singleton`**: the factory can't replace its handler. Since .NET 9 connections are recreated regularly by default, which softens the impact, but you lose that protection when you supply your own primary handler.
- **Registering a typed client a second time**: `AddHttpClient<TodoClient>()` already registers `TodoClient`. Adding `AddTransient<TodoClient>()` overrides it, and the `HttpClient` you get no longer has the configured address.
- **Misspelling a named client's name**: there is no error message. `CreateClient` returns an unconfigured `HttpClient`, and `InvalidOperationException` only appears when you send a relative URL. Keep the name in a constant, or use a typed client.
- **Not checking the status code**: `GetAsync` doesn't throw on 404 or 500; check `IsSuccessStatusCode` or call `EnsureSuccessStatusCode()`. `GetStringAsync` and `GetFromJsonAsync` throw `HttpRequestException` themselves (for exception handling, see [Chapter 20](../../02-fundamentals/20-exception-handling/README.md)).
- **Retrying `POST`**: it can create duplicate data; see "Retries and timeouts" above.
- **Stacking several resilience handlers**: the attempts multiply. With 3 retries outside and 3 inside, up to 16 requests are sent. Add only one, and use `AddResilienceHandler` to customize it.
- **Catching only `TaskCanceledException` for timeouts**: `HttpClient.Timeout` throws `TaskCanceledException`, but the resilience pipeline's timeouts throw Polly's `TimeoutRejectedException`.
- **Writing your own retry loop in a `DelegatingHandler` with no limit or delay**: when the other side is already overloaded, it only makes things worse. Use the resilience package, which has backoff, jitter and a circuit breaker ([Chapter 48](../48-caching-and-resilience/README.md) covers each strategy in detail).

### Sources and further reading

- [Microsoft Learn: IHttpClientFactory with .NET](https://learn.microsoft.com/dotnet/core/extensions/httpclient-factory) (the main source for this note: the four ways to use it, lifetimes, and cautions about singletons and cookies)
- [Microsoft Learn: Guidelines for using HttpClient](https://learn.microsoft.com/dotnet/fundamentals/networking/http/httpclient-guidelines) (DNS behavior, connection pools, recommended use)
- [Microsoft Learn: HttpClientFactory uses SocketsHttpHandler as primary handler](https://learn.microsoft.com/dotnet/core/compatibility/networking/9.0/default-handler) (the .NET 9 behavior change)
- [Microsoft Learn: Build resilient HTTP apps](https://learn.microsoft.com/dotnet/core/resilience/http-resilience) (the strategies and defaults of the standard resilience handler)
- [Microsoft Learn: Make HTTP requests with IHttpClientFactory in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/http-requests) (the order of multiple `DelegatingHandler`s, and DI scopes)
- [Microsoft Learn: DelegatingHandler class](https://learn.microsoft.com/dotnet/api/system.net.http.delegatinghandler)
- [Microsoft Learn: SocketsHttpHandler.PooledConnectionLifetime property](https://learn.microsoft.com/dotnet/api/system.net.http.socketshttphandler.pooledconnectionlifetime)
- [Microsoft Learn: HttpClientBuilderExtensions.SetHandlerLifetime method](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection.httpclientbuilderextensions.sethandlerlifetime)
- [Refit (GitHub)](https://github.com/reactiveui/refit) (a third-party package)
- [Polly: Retry resilience strategy](https://www.pollydocs.org/strategies/retry.html)
- [RFC 9293: Transmission Control Protocol](https://www.rfc-editor.org/rfc/rfc9293.html) (the `TIME-WAIT` state)

All links were opened and checked on 2026-12-29. The connection counts, DNS updates, default handler type and retry counts were all confirmed by running the example on Windows; the use of `AddRefitGeneratedClient` follows the documentation shipped with the Refit 18.2.1 package and was confirmed by compiling and running the example.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs). The first build downloads the packages from NuGet; running it only connects to the local machine and needs no network.

```
cd 07-advanced-topics/47-ihttpclientfactory
dotnet run
```

The whole run takes about 5 seconds, most of it waiting for the DNS change to take effect and demonstrating timeouts.

---

[← Previous](../46-ef-core/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../48-caching-and-resilience/README.md)
