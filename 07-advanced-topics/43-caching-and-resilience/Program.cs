using System.Net.Http.Headers;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Polly;
using Polly.CircuitBreaker;
using Polly.Hedging;
using Polly.RateLimiting;
using Polly.Registry;
using Polly.Retry;
using Polly.Timeout;

// ##### 第一部分：快取 #####

Console.WriteLine("== 1. IMemoryCache：到期與大小限制 ==");
using (var cache = new MemoryCache(new MemoryCacheOptions { SizeLimit = 2 }))   // 最多 2 個單位，單位由自己決定
{
    MemoryCacheEntryOptions entry = new() { AbsoluteExpirationRelativeToNow = TimeSpan.FromMilliseconds(200), Size = 1 };
    cache.Set("紅茶", 35, entry);
    Console.WriteLine($"馬上讀：{cache.TryGetValue("紅茶", out int _)}");
    await Task.Delay(300);
    Console.WriteLine($"300 毫秒後：{cache.TryGetValue("紅茶", out int _)}");
    Console.WriteLine($"設了上限卻沒寫 Size：{ErrorOf(() => cache.Set("綠茶", 30))}");

    MemoryCacheEntryOptions longer = new() { Size = 1 };
    cache.Set("menu", new List<string> { "紅茶" }, longer);
    cache.Get<List<string>>("menu")!.Add("被改掉了");       // 拿到的是同一個物件，不是複本
    Console.WriteLine($"改了拿出來的清單，快取裡變成：{string.Join("、", cache.Get<List<string>>("menu")!)}");
}

Console.WriteLine("== 2. 快取失效的瞬間，20 個請求一起來 ==");
int loads = 0;
async Task<int> LoadPriceAsync(CancellationToken cancellationToken = default)
{
    Interlocked.Increment(ref loads);
    await Task.Delay(100, cancellationToken);              // 假裝在查資料庫
    return 35;
}

using (var cache = new MemoryCache(new MemoryCacheOptions()))
{
    await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => cache.GetOrCreateAsync("price", _ => LoadPriceAsync())));
    Console.WriteLine($"IMemoryCache：查了 {loads} 次資料庫");
}

var redis = new SharedCache();                             // 假裝是 Redis，兩台伺服器共用
using IHost serverA = CreateServer(redis);
using IHost serverB = CreateServer(redis);
HybridCache cacheA = serverA.Services.GetRequiredService<HybridCache>();
HybridCache cacheB = serverB.Services.GetRequiredService<HybridCache>();

loads = 0;
await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => GetPriceAsync(cacheA)));
Console.WriteLine($"HybridCache：查了 {loads} 次資料庫");

Console.WriteLine("== 3. HybridCache：兩層快取與標籤 ==");
await Task.Delay(200);                                     // 第二層是在背景寫入的，等它寫完
await GetPriceAsync(cacheB);
Console.WriteLine($"伺服器 B 第一次讀，資料庫總共被查 {loads} 次（從共用的第二層拿到）");
await cacheA.RemoveByTagAsync("menu");                     // 菜單改了，讓所有貼上 menu 標籤的資料失效
await GetPriceAsync(cacheA);
Console.WriteLine($"伺服器 A 清除標籤後再讀，總共 {loads} 次");
await GetPriceAsync(cacheB);
Console.WriteLine($"伺服器 B 再讀，總共 {loads} 次（B 還在用自己記憶體裡的舊資料）");

Console.WriteLine("== 4. 輸出快取：整個回應都存起來 ==");
WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, EnvironmentName = Environments.Production });
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Logging.ClearProviders();
builder.Services.AddOutputCache();
await using (WebApplication app = builder.Build())
{
    int executed = 0;
    app.UseOutputCache();                                  // 有驗證與授權時，要放在它們後面
    app.MapGet("/menu", () => $"第 {Interlocked.Increment(ref executed)} 次執行端點")
        .CacheOutput(p => p.Expire(TimeSpan.FromMinutes(1)).Tag("menu"));
    app.MapPost("/menu", async (IOutputCacheStore store, CancellationToken cancellationToken) =>
    {
        await store.EvictByTagAsync("menu", cancellationToken);
        return "菜單已更新";
    });
    await app.StartAsync();

    using HttpClient client = new() { BaseAddress = new Uri(app.Urls.First()) };
    Console.WriteLine($"GET：{await client.GetStringAsync("/menu")}");
    Console.WriteLine($"GET：{await client.GetStringAsync("/menu")}");
    Console.WriteLine($"GET 加上查詢字串：{await client.GetStringAsync("/menu?page=2")}");
    using HttpResponseMessage updated = await client.PostAsync("/menu", null);
    Console.WriteLine($"POST：{await updated.Content.ReadAsStringAsync()}");
    Console.WriteLine($"GET：{await client.GetStringAsync("/menu")}");
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "demo");
    Console.WriteLine($"GET 帶 Authorization 標頭：{await client.GetStringAsync("/menu")}");
    await app.StopAsync();
}

// ##### 第二部分：韌性 #####

HostApplicationBuilder host = Host.CreateEmptyApplicationBuilder(null);
host.Services.AddResiliencePipeline("retry", pipeline => pipeline
    .AddRetry(new RetryStrategyOptions
    {
        ShouldHandle = new PredicateBuilder().Handle<IOException>().Handle<TimeoutRejectedException>(),  // 只重試暫時的錯誤
        MaxRetryAttempts = 3,
        Delay = TimeSpan.FromMilliseconds(20),
        BackoffType = DelayBackoffType.Exponential,        // 每次等待加倍
        UseJitter = true,                                  // 加上隨機，避免大家同時重試
    })
    .AddTimeout(TimeSpan.FromMilliseconds(200)));          // 寫在重試後面：每一次嘗試各有 200 毫秒
host.Services.AddResiliencePipeline("breaker", pipeline => pipeline
    .AddCircuitBreaker(new CircuitBreakerStrategyOptions
    {
        ShouldHandle = new PredicateBuilder().Handle<IOException>(),
        FailureRatio = 0.5,                                // 一半以上失敗
        MinimumThroughput = 4,                             // 而且至少有 4 次呼叫
        SamplingDuration = TimeSpan.FromSeconds(10),
        BreakDuration = TimeSpan.FromMilliseconds(500),    // 斷開多久
        OnOpened = _ => Log("  斷路器：斷開"),
        OnHalfOpened = _ => Log("  斷路器：半開，放一個試試"),
        OnClosed = _ => Log("  斷路器：恢復"),
    }));
host.Services.AddResiliencePipeline("limiter", pipeline => pipeline
    .AddConcurrencyLimiter(permitLimit: 2, queueLimit: 1));   // 同時 2 個，再多 1 個排隊，其他拒絕
host.Services.AddResiliencePipeline<string, string>("hedging", pipeline => pipeline
    .AddHedging(new HedgingStrategyOptions<string>
    {
        MaxHedgedAttempts = 1,
        Delay = TimeSpan.FromMilliseconds(100),            // 100 毫秒還沒回來，就再送一個
    }));
using IHost worker = host.Build();
ResiliencePipelineProvider<string> pipelines = worker.Services.GetRequiredService<ResiliencePipelineProvider<string>>();

Console.WriteLine("== 5. 重試與逾時 ==");
ResiliencePipeline retry = pipelines.GetPipeline("retry");
int calls = 0;
string answer = await retry.ExecuteAsync(async cancellationToken =>
{
    switch (++calls)
    {
        case 1:
            throw new IOException("連線中斷");
        case 2:
            await Task.Delay(Timeout.Infinite, cancellationToken);   // 卡住，由逾時取消；一定要把 token 傳下去
            break;
    }
    return "成功";
});
Console.WriteLine($"第 1 次斷線、第 2 次卡住、第 {calls} 次{answer}");

calls = 0;
string error = await ErrorOfAsync(() => retry.ExecuteAsync(_ => { calls++; throw new ArgumentException("資料格式錯誤"); }).AsTask());
Console.WriteLine($"格式錯誤：呼叫 {calls} 次，{error}（重試也沒用，所以不重試）");

Console.WriteLine("== 6. 斷路器 ==");
ResiliencePipeline breaker = pipelines.GetPipeline("breaker");
bool healthy = false;
calls = 0;
Task CallServiceAsync() => breaker.ExecuteAsync(_ =>
{
    calls++;
    return healthy ? ValueTask.CompletedTask : throw new IOException("服務掛了");
}).AsTask();

for (int i = 1; i <= 6; i++)
{
    Console.WriteLine($"  第 {i} 次：{await ErrorOfAsync(CallServiceAsync)}");
}
Console.WriteLine($"呼叫 6 次，服務只收到 {calls} 次");
healthy = true;
await Task.Delay(700);
Console.WriteLine($"  等 700 毫秒之後：{await ErrorOfAsync(CallServiceAsync)}");

Console.WriteLine("== 7. 並行限制 ==");
ResiliencePipeline limiter = pipelines.GetPipeline("limiter");
string[] results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
    ErrorOfAsync(() => limiter.ExecuteAsync(async cancellationToken => await Task.Delay(100, cancellationToken)).AsTask())));
Console.WriteLine($"同時 5 個：{results.Count(r => r == "沒有例外")} 個完成，{results.Count(r => r == nameof(RateLimiterRejectedException))} 個被拒絕");

Console.WriteLine("== 8. Hedging：太慢就再送一個，用先回來的 ==");
ResiliencePipeline<string> hedging = pipelines.GetPipeline<string>("hedging");
calls = 0;
string winner = await hedging.ExecuteAsync(async cancellationToken =>
{
    int number = Interlocked.Increment(ref calls);
    await Task.Delay(number == 1 ? 5000 : 10, cancellationToken);   // 第一個特別慢，輸了會被取消
    return $"第 {number} 個";
});
Console.WriteLine($"送出 {calls} 個，用了{winner}的結果");

// ---- 方法定義區 ----

Task<int> GetPriceAsync(HybridCache cache) => cache.GetOrCreateAsync(
    "price:1",
    async cancellationToken => await LoadPriceAsync(cancellationToken),
    new HybridCacheEntryOptions { Expiration = TimeSpan.FromMinutes(10), LocalCacheExpiration = TimeSpan.FromMinutes(1) },
    tags: ["menu"]).AsTask();

static IHost CreateServer(IDistributedCache shared)
{
    HostApplicationBuilder builder = Host.CreateEmptyApplicationBuilder(null);
    builder.Services.AddSingleton(shared);                 // 有登記 IDistributedCache，HybridCache 就拿它當第二層
    builder.Services.AddHybridCache();
    return builder.Build();
}

static ValueTask Log(string message)
{
    Console.WriteLine(message);
    return default;
}

static string ErrorOf(Action action)
{
    try
    {
        action();
        return "沒有例外";
    }
    catch (Exception ex)
    {
        return ex.GetType().Name;
    }
}

static async Task<string> ErrorOfAsync(Func<Task> action)
{
    try
    {
        await action();
        return "沒有例外";
    }
    catch (Exception ex)
    {
        return ex.GetType().Name;
    }
}

// ---- 型別定義區 ----

// 示範用：真正的專案用 AddStackExchangeRedisCache 連到 Redis。
// 直接登記 AddDistributedMemoryCache 時，HybridCache 不會把它當成第二層，所以包一層
class SharedCache : IDistributedCache
{
    private readonly MemoryDistributedCache _inner = new(Options.Create(new MemoryDistributedCacheOptions()));

    public byte[]? Get(string key) => _inner.Get(key);
    public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => _inner.GetAsync(key, token);
    public void Refresh(string key) => _inner.Refresh(key);
    public Task RefreshAsync(string key, CancellationToken token = default) => _inner.RefreshAsync(key, token);
    public void Remove(string key) => _inner.Remove(key);
    public Task RemoveAsync(string key, CancellationToken token = default) => _inner.RemoveAsync(key, token);
    public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => _inner.Set(key, value, options);
    public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) =>
        _inner.SetAsync(key, value, options, token);
}
