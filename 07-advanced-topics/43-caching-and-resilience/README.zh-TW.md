# 第 43 章：快取與韌性：少做重複的事，撐過暫時的故障

[English](README.md) ｜ 繁體中文

資料庫和外部服務是程式裡最慢、也最容易出問題的部分。**快取**把結果留下來，少去打擾它們；**韌性**（resilience）處理它們變慢或暫時失敗的時候。兩者都是幾行就能加上，也都很容易加錯：快取可能讓人看到舊資料，重試可能把快撐不住的服務壓垮。

前置知識：[第 42 章 IHttpClientFactory](../42-ihttpclientfactory/README.zh-TW.md)（HTTP 請求的標準韌性管線）、[第 39 章 ASP.NET Core Web API](../39-aspnet-core-web-api/README.zh-TW.md)（中介軟體）、[第 38 章 Generic Host](../38-generic-host/README.zh-TW.md)（依賴注入）、[第 23 章 非同步進階](../../05-asynchronous-programming/23-advanced-async/README.zh-TW.md)（`CancellationToken`）。

### 重點摘要

- 先決定「資料舊多久可以接受」，再決定快取的到期時間；答不出來就先不要快取
- 新程式優先用 `HybridCache`：同一個鍵同時只查一次，還能加上第二層（例如 Redis）和標籤
- `IMemoryCache` 預設**沒有大小上限**，`GetOrCreateAsync` 也**不會**擋住同時的重複查詢
- 輸出快取存整個 HTTP 回應，由伺服器決定；回應快取靠 HTTP 標頭，由瀏覽器與代理伺服器決定
- 只重試**暫時的**錯誤，而且要有上限、退避和抖動；會改資料的操作要能安全重複才重試
- 策略的順序就是包裝的順序：逾時寫在重試後面，才是每一次嘗試各自計時

### 觀念講解

**比喻：** 快取像把常查的電話抄在便條紙上，不用每次翻電話簿；但對方換了號碼，便條紙不會自己更新。韌性像打電話的習慣：忙線就等一下再打（重試），響太久就掛掉（逾時），連打幾次都不通就先去做別的事，晚點再試一通（斷路器）。

#### 先想清楚能不能快取

適合快取的是**讀得多、改得少、舊一點沒關係**的資料，例如菜單、分類、匯率。庫存、帳戶餘額和權限這類一定要最新的資料，不要快取，或只在顯示時用，真正執行時再查一次。

| 種類 | 存在哪裡 | 適合 | 注意 |
| --- | --- | --- | --- |
| `IMemoryCache` | 這個程式的記憶體 | 單一伺服器、不能序列化的物件 | 每台伺服器各一份，重新啟動就沒了 |
| `IDistributedCache` | 外部服務，例如 Redis | 多台伺服器要看到同一份 | 只有 `byte[]`，要自己序列化；每次都要經過網路 |
| `HybridCache` | 記憶體加上外部服務 | 大多數的新程式 | 要安裝套件 `Microsoft.Extensions.Caching.Hybrid` |
| 輸出快取 | 伺服器，存整個回應 | 對每個人都相同的頁面或 API | 要加中介軟體 |

#### `IMemoryCache` 的四個陷阱

- **沒有上限**。預設會一直長大，系統記憶體不足時也不會自動縮小。設定 `SizeLimit` 後，每一筆都**必須**寫 `Size`，否則丟 `InvalidOperationException`。單位由你決定，每筆寫 1 就等於限制筆數。滿了之後新的一筆可能存不進去，而且沒有例外（實測上限 1、放兩筆，第二筆不在）。
- **只設滑動到期（`SlidingExpiration`）可能永遠不過期**。每次讀取都會重新計時，常用的資料反而永遠是舊的（實測 200 毫秒的滑動到期，一直讀就一直在）。一定要再加上絕對到期。
- **拿到的是同一個物件**，改了它就改了快取，範例第 1 段的清單就是這樣。快取裡放不可變的物件。`HybridCache` 預設每次給一份新的複本，沒有這個問題。
- **擋不住快取踩踏**（cache stampede）。熱門的資料到期時，同時來的請求都發現沒有，就一起去查資料庫。範例的 20 個請求查了 20 次。

#### `HybridCache`：預設的選擇

`GetOrCreateAsync(鍵, 查資料的方法)` 一次處理完讀取、查詢和寫入：

- **同一個鍵同時只查一次**，其他人等同一個結果，範例的 20 個請求只查了 1 次。這個保護只在同一台伺服器裡有效，10 台伺服器最多會查 10 次，通常已經足夠。
- **兩層**：先看記憶體，沒有再看第二層，都沒有才查資料。只要登記了 `IDistributedCache`（例如 `AddStackExchangeRedisCache`）就會自動使用，沒登記就只用記憶體。`LocalCacheExpiration` 是記憶體那一層的時間，`Expiration` 是整體的時間。
- **標籤**：存的時候貼上 `"menu"`，之後 `RemoveByTagAsync("menu")` 讓所有相關的資料一起失效，不用記住每個鍵。
- **第二層在背景寫入**。寫這個範例時就遇到：伺服器 A 一拿到結果，B 馬上去讀，第二層還沒寫好，B 又查了一次資料庫。
- **例外不會被存起來，`null` 會**（實測）。查不到的結果也存著，可以避免一直查不存在的編號；但剛新增的資料，要記得移除舊的 `null`。

**清除只對自己和第二層有效**：範例中 A 清除標籤後，B 仍然用自己記憶體裡的舊資料，要等 `LocalCacheExpiration` 到期。有多台伺服器時，把記憶體那一層的時間設短，它就是「別台最久會舊多久」。

**鍵要能完整區分資料**。和使用者有關的資料，鍵裡一定要有使用者的編號，否則會把別人的資料給出去；用分隔符號，`"order:42:123"` 不會和 `"order:421:23"` 混淆。不要直接用使用者輸入的文字當鍵，攻擊者可以用大量不同的值塞滿快取。

#### 失效策略

| 做法 | 優點 | 缺點 |
| --- | --- | --- |
| 只靠到期時間 | 最簡單，不會漏 | 到期前都是舊的 |
| 改資料時移除（鍵或標籤） | 很快就更新 | 每個會改資料的地方都要記得 |
| 兩者一起 | 移除負責快，到期負責補漏 | 大多數情況的選擇 |

順序是**先改資料庫，再移除快取**。反過來的話，移除之後、寫入之前有人來讀，會把舊資料又存回去。到期時間最好加一點隨機，免得一大批資料同時到期。

#### 輸出快取與回應快取

| | 輸出快取（output caching） | 回應快取（response caching） |
| --- | --- | --- |
| 誰決定 | 伺服器的程式 | HTTP 的 `Cache-Control` 標頭 |
| 存在哪裡 | 伺服器 | 瀏覽器、代理伺服器，或伺服器的中介軟體 |
| 能不能主動清除 | 可以，用標籤 | 不行，已經在別人的瀏覽器裡 |
| 客戶端能不能要求略過 | 不行 | 可以 |

範例第 4 段：第二次 `GET` 沒有執行端點；查詢字串不同就是另一筆；`POST` 清除標籤後重新執行。輸出快取預設也會擋住快取踩踏（實測同時 20 個請求只執行 1 次）。

它預設只存 `GET` 與 `HEAD` 的 200 回應，**不存**帶有登入資訊的請求，也不存會設定 Cookie 的回應，避免把某個人的內容給所有人。範例帶上 `Authorization` 標頭後就重新執行了。改掉這個預設之前，先確定內容真的和使用者無關。`UseOutputCache` 要放在 `UseAuthentication` 與 `UseAuthorization` 之後（見[第 40 章](../40-authentication-and-authorization/README.zh-TW.md)），否則存好的回應會在檢查權限之前就送出。

#### 韌性管線

[第 42 章](../42-ihttpclientfactory/README.zh-TW.md)的 `AddStandardResilienceHandler()` 是給 `HttpClient` 用的現成組合，呼叫 HTTP 服務時用它就好。資料庫、訊息佇列、SDK 這些不經過 `HttpClient` 的呼叫，或需要不同的組合時，用 `Microsoft.Extensions.Resilience` 自己組管線。底層都是 Polly 8。

`AddResiliencePipeline("名稱", ...)` 登記管線，再從 `ResiliencePipelineProvider<string>` 取出，把要保護的程式放進 `ExecuteAsync`。同一個名稱會拿到同一條管線，斷路器才能累計所有呼叫的結果；**不要每次呼叫都重新建立**。

| 策略 | 處理什麼 | 例外 |
| --- | --- | --- |
| 重試 | 一下子就會好的錯誤 | 用完次數後，丟出最後一次的錯誤 |
| 逾時 | 一直沒有回應 | `TimeoutRejectedException` |
| 斷路器 | 對方已經掛了，不要再打 | `BrokenCircuitException` |
| 並行限制、速率限制 | 自己送太多 | `RateLimiterRejectedException` |
| Hedging | 偶爾特別慢 | 無 |
| Fallback | 都失敗了，給一個替代的結果 | 無 |

**先寫的在外層。** 範例先寫重試、再寫逾時，所以每一次嘗試各有 200 毫秒，第 2 次卡住後還有第 3 次。反過來寫，200 毫秒就變成連同重試的總時間（實測只呼叫 1 次就結束）。兩種都需要時，寫成「總逾時 → 重試 → 斷路器 → 單次逾時」，也就是第 42 章標準管線的順序。

**重試**
- 用 `ShouldHandle` 指定要重試的錯誤。預設幾乎所有例外都重試，連 `ArgumentException` 也是（實測共呼叫 4 次），只是浪費時間。
- 預設等待固定的 2 秒，沒有退避也沒有抖動，所以範例明確設定 `Exponential` 和 `UseJitter`。沒有抖動，所有客戶端會在同一時間一起重試。
- 會改資料的操作可能已經成功、只是回應沒收到。要重試就讓它可以安全重複，例如帶一個唯一的編號，由對方檢查是否已經處理過。
- **只在一層重試**。三層各重試 3 次，最底層會收到 64 次呼叫。

**逾時**靠 `CancellationToken` 通知你的程式停下來。沒有把管線給的 token 傳下去，逾時就沒有作用：實測設定 100 毫秒，仍然等到 600 毫秒的工作做完，而且沒有例外。

**斷路器**有三種狀態。平常是關閉（正常通過）；失敗比例太高就斷開，一段時間內直接拒絕，自己不必等逾時，對方也有機會恢復；時間到了變成半開，放一個過去試，成功就恢復。範例呼叫 6 次，服務只收到 4 次。預設要 30 秒內至少 100 次呼叫才會判斷，流量小的服務要調低 `MinimumThroughput`，否則永遠不會斷開。一條管線只保護一個服務，不要讓 A 服務掛掉時連 B 也不能呼叫。

**並行限制**避免一個慢的服務占用所有資源。這裡限制的是自己**送出**的呼叫；要限制別人對你的 API 的呼叫，用 ASP.NET Core 的速率限制中介軟體（`AddRateLimiter`）。

**Hedging** 太慢時再送一個，用先回來的結果，可以減少偶爾特別慢的情況。代價是對方的負擔變多，所以只用在讀取，而且對方撐得住的時候。

#### 快取和韌性一起用

服務掛掉時，舊資料常常比錯誤頁面好。做法是另外存一份到期時間較長的資料，斷路器斷開或重試用完時，改給這一份並註明時間。前提仍然是開頭的問題：這份資料舊一點可以嗎？

### 範例程式

專案多參考 `Microsoft.Extensions.Caching.Hybrid` 與 `Microsoft.Extensions.Resilience`。範例不需要 Redis：`SharedCache` 假裝是兩台伺服器共用的第二層。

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

執行結果：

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

時間都設得很短，是為了快速看到結果。這些數字不是建議值；電腦非常忙碌時，和時間有關的段落結果可能不同。

### 常見錯誤

- **快取沒有設到期時間**：漏清一次就永遠是舊的。
- **和使用者有關的資料，鍵裡沒有使用者**：別人會看到。
- **把快取當成資料庫**：快取隨時可能被清空，程式必須在沒有它時也能運作，只是比較慢。
- **還沒量就先加快取**：先看是不是少了索引或一次查太多（見[第 41 章](../41-ef-core/README.zh-TW.md)），修好那些可能就不需要快取。
- **看到例外就重試**：格式錯誤、沒有權限重試多少次都一樣。
- **好幾層都重試**：次數會相乘，對方恢復得更慢。
- **沒有把 `CancellationToken` 傳下去**：逾時與 hedging 都停不下已經開始的工作。
- **每次呼叫都建立新的管線**：斷路器永遠從零開始計算。
- **沒有觀察**：命中率、重試次數和斷路器狀態都要看得到（見[第 44 章](../44-observability/README.zh-TW.md)），否則重試會把問題藏起來。

### 資料來源與延伸閱讀

- [Microsoft Learn：ASP.NET Core 快取概觀](https://learn.microsoft.com/zh-tw/aspnet/core/performance/caching/overview)
- [Microsoft Learn：HybridCache](https://learn.microsoft.com/zh-tw/aspnet/core/performance/caching/hybrid)（鍵的寫法、標籤、第二層）
- [Microsoft Learn：記憶體內部快取](https://learn.microsoft.com/zh-tw/aspnet/core/performance/caching/memory)、[.NET 的快取](https://learn.microsoft.com/zh-tw/dotnet/core/extensions/caching)
- [Microsoft Learn：分散式快取](https://learn.microsoft.com/zh-tw/aspnet/core/performance/caching/distributed)
- [Microsoft Learn：輸出快取](https://learn.microsoft.com/zh-tw/aspnet/core/performance/caching/output)、[回應快取](https://learn.microsoft.com/zh-tw/aspnet/core/performance/caching/response)
- [Microsoft Learn：復原性簡介](https://learn.microsoft.com/zh-tw/dotnet/core/resilience/)（`AddResiliencePipeline` 與各種策略）
- [Microsoft Learn：ASP.NET Core 的速率限制](https://learn.microsoft.com/zh-tw/aspnet/core/performance/rate-limit)
- [Azure 架構中心：Cache-Aside 模式](https://learn.microsoft.com/zh-tw/azure/architecture/patterns/cache-aside)、[重試模式](https://learn.microsoft.com/zh-tw/azure/architecture/patterns/retry)、[斷路器模式](https://learn.microsoft.com/zh-tw/azure/architecture/patterns/circuit-breaker)、[重試風暴](https://learn.microsoft.com/zh-tw/azure/architecture/antipatterns/retry-storm/)
- [Polly：策略總覽](https://www.pollydocs.org/strategies/)、[管線](https://www.pollydocs.org/pipelines/)、[逾時](https://www.pollydocs.org/strategies/timeout.html)、[斷路器](https://www.pollydocs.org/strategies/circuit-breaker.html)、[Hedging](https://www.pollydocs.org/strategies/hedging.html)（英文）

以上連結皆於 2026-12-31 實際開啟確認。文中寫「實測」的行為與各策略的預設值，都在 repo 外的暫存專案（.NET 11、Polly 8）執行確認過。真正的 Redis、回應快取、速率限制中介軟體、Fallback 與「服務掛掉時給舊資料」沒有實際執行，依官方文件與一般做法整理。這一章用呼叫次數說明效果，沒有比較執行速度，所以沒有量測專案。

### 執行範例

這個資料夾是一個 Web 專案，範例程式放在 [`Program.cs`](Program.cs)。第一次建置時會從 NuGet 下載套件。它只在 `127.0.0.1` 開一個由系統挑選的連接埠，不連外，大約 3 秒後自己結束。

```
cd 07-advanced-topics/43-caching-and-resilience
dotnet run
```

---

[← 上一章](../42-ihttpclientfactory/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../44-observability/README.zh-TW.md)
