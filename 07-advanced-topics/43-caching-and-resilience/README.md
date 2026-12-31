# Chapter 43: Caching and resilience: doing less repeated work and surviving temporary failures

English ｜ [繁體中文](README.zh-TW.md)

Databases and external services are the slowest parts of a program and the most likely to go wrong. **Caching** keeps results so you bother them less; **resilience** deals with the times they're slow or temporarily failing. Both take only a few lines to add, and both are easy to add wrongly: a cache can show people old data, and retries can crush a service that's already struggling.

Background: [Chapter 42 IHttpClientFactory](../42-ihttpclientfactory/README.md) (the standard resilience pipeline for HTTP requests), [Chapter 39 ASP.NET Core web APIs](../39-aspnet-core-web-api/README.md) (middleware), [Chapter 38 The Generic Host](../38-generic-host/README.md) (dependency injection), [Chapter 23 Advanced async](../../05-asynchronous-programming/23-advanced-async/README.md) (`CancellationToken`).

### At a glance

- First decide how old the data may be, then set the expiration; if you can't answer that, don't cache yet
- Prefer `HybridCache` in new code: it looks up each key only once at a time, and supports a second level (such as Redis) and tags
- `IMemoryCache` has **no size limit** by default, and `GetOrCreateAsync` **doesn't** stop simultaneous duplicate lookups
- Output caching stores whole HTTP responses and the server decides; response caching relies on HTTP headers, and browsers and proxies decide
- Retry only **temporary** errors, with a limit, backoff and jitter; retry operations that change data only if they're safe to repeat
- The order of strategies is the order of wrapping: a timeout written after the retry applies to each attempt

### Concepts

**Analogy:** a cache is like copying the numbers you call often onto a sticky note, so you don't open the phone book every time; but when someone changes their number, the note doesn't update itself. Resilience is like good phone habits: if the line is busy, wait and call again (retry); if it rings too long, hang up (timeout); if several calls in a row fail, do something else and try once later (circuit breaker).

#### First, can it be cached at all?

Good candidates are **read often, changed rarely, and fine when slightly old**, such as menus, categories and exchange rates. Data that must be current, such as stock, account balances and permissions, shouldn't be cached, or only for display, with another lookup when you actually act on it.

| Kind | Stored in | Good for | Note |
| --- | --- | --- | --- |
| `IMemoryCache` | this program's memory | a single server, objects that can't be serialized | each server has its own copy, lost on restart |
| `IDistributedCache` | an external service such as Redis | several servers that must see the same copy | only `byte[]`, so you serialize yourself; every access crosses the network |
| `HybridCache` | memory plus an external service | most new code | needs the package `Microsoft.Extensions.Caching.Hybrid` |
| Output caching | the server, as whole responses | pages or APIs that are the same for everyone | needs middleware |

#### Four traps in `IMemoryCache`

- **There's no limit.** By default it keeps growing, and it doesn't shrink when the system runs low on memory. Once you set `SizeLimit`, every entry **must** have a `Size`, or you get `InvalidOperationException`. The unit is up to you; giving every entry 1 limits the number of entries. When it's full, a new entry may not be stored, without any exception (in testing, with a limit of 1 and two entries, the second wasn't there).
- **Sliding expiration alone may never expire.** Every read restarts the clock, so the most popular data stays old forever (in testing, an entry with a 200 ms sliding expiration survived as long as it kept being read). Always add an absolute expiration too.
- **You get the same object back**, so changing it changes the cache, as with the list in section 1. Store immutable objects. `HybridCache` gives you a new copy each time by default and doesn't have this problem.
- **It doesn't stop a cache stampede.** When popular data expires, all the requests arriving at that moment find nothing and query the database together. In the example, 20 requests made 20 queries.

#### `HybridCache`: the default choice

`GetOrCreateAsync(key, how to load the data)` handles reading, loading and storing in one call:

- **One lookup per key at a time**; everyone else waits for the same result. The example's 20 requests made 1 query. The protection only works within one server, so 10 servers may make up to 10 queries, which is usually good enough.
- **Two levels**: memory first, then the second level, and only then the data source. If an `IDistributedCache` is registered (for example with `AddStackExchangeRedisCache`) it's used automatically; otherwise only memory is. `LocalCacheExpiration` is the time for the memory level and `Expiration` the overall time.
- **Tags**: store an entry with the tag `"menu"`, and `RemoveByTagAsync("menu")` later invalidates everything related, without remembering each key.
- **The second level is written in the background.** This came up while writing the example: when server B read right after server A got its result, the second level hadn't been written yet, and B queried the database again.
- **Exceptions aren't stored, but `null` is** (tested). Storing "not found" avoids repeated lookups of IDs that don't exist, but remember to remove the old `null` when you add the data.

**Removal only affects this server and the second level**: after A removes the tag in the example, B keeps using the old data in its own memory until `LocalCacheExpiration` passes. With several servers, keep the memory level's time short: it's how out of date the other servers can be.

**A key must fully identify the data.** For data that depends on the user, the key must contain the user's ID, or you'll hand out someone else's data. Use separators, so that `"order:42:123"` isn't confused with `"order:421:23"`. Don't use text typed by users directly as a key: attackers could flood the cache with different values.

#### Invalidation strategies

| Approach | Advantage | Drawback |
| --- | --- | --- |
| Expiration only | simplest; nothing to forget | old until it expires |
| Remove when data changes (key or tag) | updates quickly | every place that changes data must remember |
| Both | removal is fast, expiration catches what was missed | the choice in most cases |

**Change the database first, then remove from the cache.** The other way round, a read between the removal and the write puts the old data back. It's a good idea to add a little randomness to expiration times so that a large batch of data doesn't expire at once.

#### Output caching and response caching

| | Output caching | Response caching |
| --- | --- | --- |
| Who decides | the server's code | the HTTP `Cache-Control` header |
| Stored in | the server | browsers, proxies, or middleware on the server |
| Can you remove it | yes, by tag | no, it's already in someone's browser |
| Can the client ask to skip it | no | yes |

In section 4, the second `GET` doesn't run the endpoint, a different query string is a separate entry, and after `POST` removes the tag the endpoint runs again. Output caching also stops stampedes by default (in testing, 20 simultaneous requests ran the endpoint once).

By default it only stores 200 responses to `GET` and `HEAD`. It **doesn't store** requests that carry sign-in information or responses that set cookies, so one person's content isn't given to everyone. That's why the endpoint ran again when the example sent an `Authorization` header. Before you change this default, make sure the content really doesn't depend on the user. Put `UseOutputCache` after `UseAuthentication` and `UseAuthorization` (see [Chapter 40](../40-authentication-and-authorization/README.md)), or stored responses go out before permissions are checked.

#### Resilience pipelines

`AddStandardResilienceHandler()` in [Chapter 42](../42-ihttpclientfactory/README.md) is a ready-made combination for `HttpClient`; use it when you call HTTP services. For calls that don't go through `HttpClient`, such as databases, message queues and SDKs, or when you need a different combination, build a pipeline with `Microsoft.Extensions.Resilience`. Both are built on Polly 8.

`AddResiliencePipeline("name", ...)` registers a pipeline; get it from `ResiliencePipelineProvider<string>` and run the code you want to protect with `ExecuteAsync`. The same name gives you the same pipeline, which is how a circuit breaker can add up the results of all calls. **Don't create a new one for every call.**

| Strategy | Deals with | Exception |
| --- | --- | --- |
| Retry | errors that soon go away | the last error, once attempts run out |
| Timeout | no answer | `TimeoutRejectedException` |
| Circuit breaker | the other side is down; stop calling | `BrokenCircuitException` |
| Concurrency and rate limiters | sending too much yourself | `RateLimiterRejectedException` |
| Hedging | occasionally very slow | none |
| Fallback | everything failed; give a substitute | none |

**What you write first is on the outside.** The example writes the retry first and then the timeout, so each attempt has its own 200 ms, and after the second one hangs there's still a third. Written the other way round, 200 ms becomes the total including retries (in testing it ended after 1 call). When you need both, use "total timeout → retry → circuit breaker → attempt timeout", the order of the standard pipeline in Chapter 42.

**Retry**
- Say which errors to retry with `ShouldHandle`. By default almost every exception is retried, even `ArgumentException` (4 calls in testing), which only wastes time.
- The default wait is a fixed 2 seconds with neither backoff nor jitter, so the example sets `Exponential` and `UseJitter` explicitly. Without jitter, all clients retry at the same moment.
- An operation that changes data may have succeeded with only the response lost. To retry it, make it safe to repeat, for example by sending a unique ID that the other side checks.
- **Retry in one layer only.** With 3 retries in each of three layers, the bottom one gets 64 calls.

**Timeouts** tell your code to stop through a `CancellationToken`. If you don't pass on the token the pipeline gives you, the timeout has no effect: in testing, with a 100 ms timeout, it still waited for 600 ms of work to finish, and there was no exception.

A **circuit breaker** has three states. Normally it's closed (calls go through). When too large a share fails, it opens and rejects calls immediately for a while, so you don't wait for timeouts and the other side can recover. When the time is up it's half-open and lets one call through; if that succeeds, it closes again. In the example, 6 calls reach the service only 4 times. By default it needs at least 100 calls in 30 seconds before it judges, so lower `MinimumThroughput` for a service with little traffic, or it never opens. Use one pipeline per service, so that a failure in A doesn't stop calls to B.

A **concurrency limiter** keeps one slow service from taking all your resources. It limits the calls you **send**; to limit calls others make to your API, use ASP.NET Core's rate limiting middleware (`AddRateLimiter`).

**Hedging** sends another request when the first is too slow and uses whichever comes back first, which evens out occasional slowness. The price is more load on the other side, so use it only for reads, and only when the other side can take it.

#### Using caching and resilience together

When a service is down, old data is often better than an error page. Keep a separate copy with a longer expiration, and use it, with its time shown, when the circuit is open or retries run out. The question from the beginning still applies: is it acceptable for this data to be old?

### Example code

The project also references `Microsoft.Extensions.Caching.Hybrid` and `Microsoft.Extensions.Resilience`. The example doesn't need Redis: `SharedCache` plays the second level shared by two servers.

```csharp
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
```

Output:

```
== 1. IMemoryCache：到期與大小限制 ==
馬上讀：True
300 毫秒後：False
設了上限卻沒寫 Size：InvalidOperationException
改了拿出來的清單，快取裡變成：紅茶、被改掉了
== 2. 快取失效的瞬間，20 個請求一起來 ==
IMemoryCache：查了 20 次資料庫
HybridCache：查了 1 次資料庫
== 3. HybridCache：兩層快取與標籤 ==
伺服器 B 第一次讀，資料庫總共被查 1 次（從共用的第二層拿到）
伺服器 A 清除標籤後再讀，總共 2 次
伺服器 B 再讀，總共 2 次（B 還在用自己記憶體裡的舊資料）
== 4. 輸出快取：整個回應都存起來 ==
GET：第 1 次執行端點
GET：第 1 次執行端點
GET 加上查詢字串：第 2 次執行端點
POST：菜單已更新
GET：第 3 次執行端點
GET 帶 Authorization 標頭：第 4 次執行端點
== 5. 重試與逾時 ==
第 1 次斷線、第 2 次卡住、第 3 次成功
格式錯誤：呼叫 1 次，ArgumentException（重試也沒用，所以不重試）
== 6. 斷路器 ==
  第 1 次：IOException
  第 2 次：IOException
  第 3 次：IOException
  斷路器：斷開
  第 4 次：IOException
  第 5 次：BrokenCircuitException
  第 6 次：BrokenCircuitException
呼叫 6 次，服務只收到 4 次
  斷路器：半開，放一個試試
  斷路器：恢復
  等 700 毫秒之後：沒有例外
== 7. 並行限制 ==
同時 5 個：3 個完成，2 個被拒絕
== 8. Hedging：太慢就再送一個，用先回來的 ==
送出 2 個，用了第 2 個的結果
```

What the output shows, section by section:

- **Section 1**: the entry is there at once and gone after 300 ms; without a `Size` it throws; changing the list you got back changes the cached one.
- **Section 2**: for 20 simultaneous requests, `IMemoryCache` queries the database 20 times and `HybridCache` once.
- **Section 3**: server B gets the data from the shared level, so the total stays 1; after A removes the tag, A queries again (2); B still uses its old copy.
- **Section 4**: the number is how many times the endpoint has run: the second `GET` is cached, a different query string isn't, and neither is the `GET` after the `POST` or the one with an `Authorization` header.
- **Section 5**: the first attempt loses the connection, the second hangs until the timeout, the third succeeds; a format error is called once and not retried.
- **Section 6**: after 4 failures the breaker opens and calls 5 and 6 are rejected; after 700 ms it goes half-open, the call succeeds and it closes.
- **Section 7**: of 5 simultaneous calls, 3 complete (2 at once, 1 queued) and 2 are rejected.
- **Section 8**: two requests are sent and the second one's result is used.

All times are very short so that you see results quickly. They aren't recommended values, and on a very busy computer the sections that depend on time may give different results.

### Common mistakes

- **Caching without an expiration**: miss one removal and the data is old forever.
- **Leaving the user out of the key for user-specific data**: other people will see it.
- **Treating the cache as a database**: it can be emptied at any time, so the program must work without it, only more slowly.
- **Adding a cache before measuring**: check for a missing index or too many queries first (see [Chapter 41](../41-ef-core/README.md)); once that's fixed you may not need a cache.
- **Retrying every exception**: a wrong format or missing permission gives the same answer however often you try.
- **Retrying in several layers**: the numbers multiply and the other side recovers more slowly.
- **Not passing on the `CancellationToken`**: neither timeouts nor hedging can stop work that has started.
- **Creating a new pipeline for each call**: the circuit breaker always starts counting from zero.
- **Not observing it**: hit rates, retry counts and breaker states must be visible (see [Chapter 44](../44-observability/README.md)), or retries hide the problem.

### Sources and further reading

- [Microsoft Learn: Overview of caching in ASP.NET Core](https://learn.microsoft.com/aspnet/core/performance/caching/overview)
- [Microsoft Learn: HybridCache](https://learn.microsoft.com/aspnet/core/performance/caching/hybrid) (keys, tags, the second level)
- [Microsoft Learn: Cache in-memory](https://learn.microsoft.com/aspnet/core/performance/caching/memory), [Caching in .NET](https://learn.microsoft.com/dotnet/core/extensions/caching)
- [Microsoft Learn: Distributed caching](https://learn.microsoft.com/aspnet/core/performance/caching/distributed)
- [Microsoft Learn: Output caching](https://learn.microsoft.com/aspnet/core/performance/caching/output), [Response caching](https://learn.microsoft.com/aspnet/core/performance/caching/response)
- [Microsoft Learn: Introduction to resilient app development](https://learn.microsoft.com/dotnet/core/resilience/) (`AddResiliencePipeline` and the strategies)
- [Microsoft Learn: Rate limiting middleware](https://learn.microsoft.com/aspnet/core/performance/rate-limit)
- [Azure Architecture Center: Cache-Aside pattern](https://learn.microsoft.com/azure/architecture/patterns/cache-aside), [Retry pattern](https://learn.microsoft.com/azure/architecture/patterns/retry), [Circuit Breaker pattern](https://learn.microsoft.com/azure/architecture/patterns/circuit-breaker), [Retry storm antipattern](https://learn.microsoft.com/azure/architecture/antipatterns/retry-storm/)
- [Polly: Strategies](https://www.pollydocs.org/strategies/), [Pipelines](https://www.pollydocs.org/pipelines/), [Timeout](https://www.pollydocs.org/strategies/timeout.html), [Circuit breaker](https://www.pollydocs.org/strategies/circuit-breaker.html), [Hedging](https://www.pollydocs.org/strategies/hedging.html)

All links were opened and checked on 2026-12-31. The behavior described as tested and the default values of the strategies were confirmed by running a scratch project (.NET 11, Polly 8) outside the repository. A real Redis, response caching, the rate limiting middleware, Fallback and "old data when the service is down" weren't run; those parts follow the official documentation and common practice. This chapter shows effects by counting calls and doesn't compare speed, so it has no benchmark project.

### Run the example

This folder is a web project; the example code is in [`Program.cs`](Program.cs). The first build downloads packages from NuGet. It only listens on `127.0.0.1`, on a port chosen by the system, doesn't connect anywhere else, and ends by itself after about 3 seconds.

```
cd 07-advanced-topics/43-caching-and-resilience
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../42-ihttpclientfactory/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../44-observability/README.md)
