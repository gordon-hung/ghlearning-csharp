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
