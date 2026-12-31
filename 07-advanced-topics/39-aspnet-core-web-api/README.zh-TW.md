# 第 39 章：ASP.NET Core Web API：請求從進來到回應

[English](README.md) ｜ 繁體中文

ASP.NET Core 是 .NET 寫網站與 Web API 的框架。一個 HTTP 請求進來後，會先經過一串中介軟體，再由路由找到對應的端點，把網址和 JSON 變成方法的參數，最後把回傳值變成回應。這一章用一個飲料店 API 走過整條路，並看看順序放錯、輸入不合格、程式丟出例外時會回應什麼。登入與權限見[第 40 章](../40-authentication-and-authorization/README.zh-TW.md)，快取見[第 43 章](../43-caching-and-resilience/README.zh-TW.md)。

前置知識：[第 38 章 Generic Host](../38-generic-host/README.zh-TW.md)（依賴注入、設定、`Scoped`）、[第 37 章 System.Text.Json](../37-system-text-json/README.zh-TW.md)、[第 16 章 例外處理](../../02-fundamentals/16-exception-handling/README.zh-TW.md)、[第 22 章 async／await](../../05-asynchronous-programming/22-async-await/README.zh-TW.md)。

### 重點摘要

- `Program.cs` 分三段：登記服務 → 排中介軟體 → 對應端點
- 中介軟體**照寫的順序**進去、反過來出來；接例外的 `UseExceptionHandler` 要放在最前面
- 新專案用 Minimal API（官方建議）；團隊熟悉 MVC 或需要 MVC 功能時用 Controller
- 參數從哪裡來是推斷的：路由有同名的就用路由，簡單型別用查詢字串，已登記的型別用容器，其他當成 JSON 內容
- Minimal API 要呼叫 `AddValidation()` 才會檢查輸入，沒有呼叫時**不會有任何提醒**
- 錯誤用 `ProblemDetails` 這個標準格式回應，不要把例外訊息送給外面

### 觀念講解

**比喻：** 請求像進辦公大樓洽公的訪客。中介軟體是一道道關卡：大門警衛、登記櫃檯、電梯管制，進去時依序經過，離開時反過來走一遍。任何一關都可以當場請人回去（短路）。路由是樓層指引，告訴訪客該找哪個櫃檯；端點是真正辦事的櫃檯。大門警衛負責處理裡面發生的意外，所以一定要站在最外面，站到裡面去，外面的事就管不到了。

#### 建立在 Generic Host 上

`WebApplication.CreateBuilder(args)` 就是[第 38 章](../38-generic-host/README.zh-TW.md)的主機，再加上網頁伺服器 Kestrel。所以依賴注入、設定來源的順序、`IOptions`、日誌和背景服務都一樣，差別是每個 HTTP 請求會自動建立一個 scope。範例第 5 段在同一個請求裡拿兩次 `RequestId`，是同一個物件；下一個請求就換了一個。

- **登記服務**（`builder.Services...`）要在 `Build()` 之前，之後容器就固定了。
- **`Singleton` 會同時被很多請求使用**，裡面的資料要能安全地多執行緒存取，所以範例的 `DrinkStore` 用 `ConcurrentDictionary`（見[第 33 章](../33-dictionary-vs-concurrent-dictionary/README.zh-TW.md)）。這只是示範，真實的資料放資料庫（見[第 41 章](../41-ef-core/README.zh-TW.md)）。

#### 中介軟體管線

`app.Use(async (context, next) => ...)` 加入一個中介軟體：`await next(context)` 之前的程式在請求進去時執行，之後的在回應出來時執行。不呼叫 `next` 就是**短路**，後面的中介軟體和端點都不會執行，範例的 `/closed` 就在內層直接回 503。

順序由你寫的先後決定，放錯位置通常沒有錯誤訊息，只是沒有效果。常見的順序：

| 順序 | 中介軟體 | 為什麼在這裡 |
| --- | --- | --- |
| 1 | `UseExceptionHandler` | 只接得到在它後面丟出的例外 |
| 2 | `UseHttpsRedirection` | 越早轉到 HTTPS 越好 |
| 3 | `UseStaticFiles` | 找到檔案就直接回應，後面不必執行 |
| 4 | `UseCors` | 要在驗證之前 |
| 5 | `UseAuthentication` | 先知道是誰 |
| 6 | `UseAuthorization` | 再決定能不能做（見[第 40 章](../40-authentication-and-authorization/README.zh-TW.md)） |
| 7 | 自己的中介軟體與端點 | |

實測把會丟例外的中介軟體放在 `UseExceptionHandler` 前面，客戶端得到的是沒有內容的 500；放在後面才得到 `ProblemDetails`。

`WebApplication` 會自動加上幾個：環境是 Development 時最前面有開發人員例外頁面，接著是 `UseRouting`，最後是 `UseEndpoints`。有登記驗證與授權服務時，也會自動加上那兩個中介軟體。

**回應開始送出後，就不能再改標頭和狀態碼**。在 `await next(context)` 之後設定標頭，會丟 `InvalidOperationException`；要在送出前最後一刻加標頭，用 `context.Response.OnStarting(...)`。

中介軟體處理**每一個請求**都要的事。只有某些端點需要時，用端點篩選器 `AddEndpointFilter`，它在參數繫結之後執行，拿得到轉換好的參數。

#### 路由

路由依 HTTP 方法和網址選出一個端點。

- **約束** `{id:int}`：不是整數就當作沒有這個路由，所以 `/drinks/abc` 是 404。沒有寫約束時路由會符合，但參數轉換失敗，結果是 400。約束用來區分路由，不是用來檢查輸入。
- **固定的字比參數優先**：`/drinks/new` 會選到 `"/drinks/new"`，不是 `"/drinks/{name}"`，和寫的順序無關。網址不分大小寫。
- **網址符合但方法不對**是 405，不是 404。
- **兩個端點完全分不出來時**，啟動不會報錯，有人呼叫時才回 500。
- **`MapGroup("/drinks")`** 讓一組端點共用前綴，也可以在群組上一次套用篩選器或授權。

#### 參數從哪裡來

Minimal API 依下面的順序推斷：

1. 有寫 `[FromRoute]`、`[FromQuery]`、`[FromHeader]`、`[FromBody]`、`[FromServices]` 等標記，就照標記
2. 特殊型別：`HttpContext`、`CancellationToken`（客戶端中斷連線時取消）等
3. `string` 或能從字串解析的型別（`int`、`DateOnly`、`Guid`⋯）：路由有同名的就用路由，否則用查詢字串
4. 登記在容器裡的型別：從容器取得
5. 其他：當成請求內容，從 JSON 轉換，一個端點只能有一個

第 4、5 點有個陷阱：**忘了登記服務時，那個參數會被當成 JSON 內容**，錯誤訊息看起來和依賴注入無關。看到「推斷成 Body」之類的訊息，先檢查有沒有登記。

參數可為 null（`int? maxPrice`）或有預設值就是選填，否則沒給就回 400。JSON 的規則和第 37 章相同，用的是 Web 預設值，所以多出來的欄位會略過。要調整就用 `ConfigureHttpJsonOptions`。它只影響 Minimal API；Controller 要另外用 `AddControllers().AddJsonOptions(...)`。

#### 回應：狀態碼要表達結果

| 狀態碼 | 意思 | 寫法 |
| --- | --- | --- |
| 200 OK | 成功，有內容 | 直接回傳物件，或 `TypedResults.Ok(...)` |
| 201 Created | 建立了新資料，`Location` 標頭是它的網址 | `TypedResults.Created(url, value)` |
| 204 No Content | 成功，沒有內容 | `TypedResults.NoContent()` |
| 400 Bad Request | 請求的內容不合格 | 自動檢查，或 `TypedResults.ValidationProblem(...)` |
| 404 Not Found | 沒有這筆資料 | `TypedResults.NotFound()` |
| 409 Conflict | 格式沒錯，但和目前的狀態衝突 | `TypedResults.Conflict(...)` |
| 500 | 伺服器自己的錯 | 不要主動回傳，讓例外處理去做 |

方法可能回傳好幾種結果時，用 `Results<Ok<Drink>, NotFound>` 把它們寫在回傳型別上：回傳了沒列出的種類會編譯失敗，產生 OpenAPI 文件的工具也讀得到。

`return null` 不會變成 404：回傳型別是物件時，會得到 200 和內容 `null`。

#### 檢查輸入

在型別上用 `[Required]`、`[StringLength]`、`[Range]` 等標記寫規則，呼叫 `AddValidation()`（.NET 10 起）後，不合格的請求在進入端點之前就回 400，並列出每個欄位的問題。檢查的程式碼由原始碼產生器在編譯時產生。

- **沒有呼叫 `AddValidation()` 時標記完全沒有作用**。實測空白的名稱與 0 元照樣通過，沒有警告也沒有日誌。所以值得寫一個送出錯誤資料的整合測試（見[第 46 章](../46-integration-testing/README.zh-TW.md)）。
- **C# 的「不可為 null」不等於必填**：JSON 沒有 `name` 時，`string Name` 會是 `null`，要加 `[Required]`。`int` 沒給會是 0，`[Required]` 擋不住，要用 `[Range]`、`required` 關鍵字，或改成 `int?` 再加 `[Required]`。
- **規則需要查資料庫**：.NET 11 起可以繼承 `AsyncValidationAttribute` 寫非同步的檢查。和目前狀態有關的規則（庫存、是否重複）在檢查之後仍可能改變，最後還是要靠資料庫的約束。
- **輸入用自己的型別**：`NewDrink` 沒有 `Id`，呼叫的人就不能指定編號。直接用資料庫的實體類別接收，等於讓外面的人能改任何欄位。

#### 錯誤一律用 `ProblemDetails`

`ProblemDetails` 是 HTTP API 錯誤的標準格式（RFC 9457），有 `type`、`title`、`status`、`detail` 等欄位。統一用它，呼叫的人只要寫一種錯誤處理。三個部分要一起用：

- **`AddProblemDetails()`**：登記產生這個格式的服務。
- **`UseExceptionHandler()`**：接住沒有處理的例外，回 500。內容**不含例外訊息**，範例的「資料庫密碼是 1234」不會送出去；詳細內容寫在日誌裡，用 `traceId` 對照（見[第 44 章](../44-observability/README.zh-TW.md)）。
- **`UseStatusCodePages()`**：替沒有內容的 4xx、5xx 補上 `ProblemDetails`。沒有它，404 的內容是空的。

預期會發生的例外可以實作 `IExceptionHandler`，轉成合適的狀態碼。範例把 `SoldOutException` 轉成 409；其他例外傳回 `false`，交給預設處理。能預期的結果最好直接回傳（例如找不到就 `NotFound()`），例外留給中斷流程的情況。

Development 環境會自動顯示例外的詳細內容，方便除錯，所以要在 Production 環境確認過實際的回應。

#### Minimal API 或 Controller

| | Minimal API | Controller |
| --- | --- | --- |
| 寫法 | `app.MapGet(網址, 方法)` | 繼承 `ControllerBase` 的類別，用標記寫路由 |
| 登記 | 不用 | `AddControllers()` 與 `MapControllers()` |
| 檢查輸入 | `AddValidation()` | 有 `[ApiController]` 就自動檢查 |
| 套用在部分端點 | 端點篩選器、群組 | 動作篩選器 |
| 適合 | 新專案（官方建議），負擔較小 | 團隊熟悉 MVC、既有的大型專案、需要 MVC 才有的功能 |

兩種可以放在同一個專案，共用中介軟體、路由和容器。範例第 6 段用 Controller 做同樣的事，回應也相同。`[ApiController]` 不能省：實測拿掉之後，不合格的輸入照樣進到方法裡，要自己檢查 `ModelState.IsValid`。

端點一多，`Program.cs` 會變得很長。把同一組的對應寫成擴充方法，例如 `app.MapDrinks()`，每個功能一個檔案（和[第 14 章](../../02-fundamentals/14-vertical-slice-architecture/README.zh-TW.md)的切片很合）。商業規則放在一般的類別裡，端點只負責把 HTTP 轉成方法呼叫，規則才能用[第 45 章](../45-unit-testing/README.zh-TW.md)的單元測試檢查。

### 範例程式

為了能自動結束並印出結果，範例啟動網站後用 `HttpClient` 對自己發出請求，然後關閉。一般的網站把這部分換成一行 `app.Run()`。

```csharp
using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using System.Text.Unicode;
using System.Threading.Channels;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

// ===== 第一階段：登記服務（Build 之前） =====
WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    EnvironmentName = Environments.Production,             // 示範用：固定環境，輸出才不會隨電腦改變
});
builder.WebHost.UseUrls("http://127.0.0.1:0");             // 只給本機連線，連接埠由系統挑一個空的
builder.Logging.ClearProviders();                          // 示範用：不印日誌，畫面只留下結果
builder.Configuration["Shop:MaxCups"] = "20";              // 示範用：平常寫在 appsettings.json

builder.Services.AddOptions<ShopOptions>().BindConfiguration("Shop");
builder.Services.AddSingleton<DrinkStore>();               // 整個程式共用一個
builder.Services.AddScoped<RequestId>();                   // 每個請求一個
builder.Services.AddValidation();                          // Minimal API 依屬性標記檢查輸入
builder.Services.AddProblemDetails();                      // 錯誤一律用 ProblemDetails 格式
builder.Services.AddExceptionHandler<SoldOutHandler>();    // 把特定例外轉成合適的狀態碼
builder.Services.AddControllers();                         // Controller 寫法才需要
builder.Services.ConfigureHttpJsonOptions(o =>             // 中文不轉成 \uXXXX
    o.SerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All));

await using WebApplication app = builder.Build();

// ===== 第二階段：中介軟體，寫的順序就是執行的順序 =====
Channel<string> traces = Channel.CreateUnbounded<string>();   // 收集每個請求經過的步驟

app.Use(async (context, next) =>
{
    List<string> steps = ["外層進"];
    context.Items["steps"] = steps;
    await next(context);                                   // 交給下一個，等它回來
    steps.Add($"外層出（{context.Response.StatusCode}）");
    traces.Writer.TryWrite(string.Join(" → ", steps));
});
app.UseExceptionHandler();                                 // 接住後面丟出的例外
app.UseStatusCodePages();                                  // 沒有內容的 4xx、5xx 補上 ProblemDetails
app.Use(async (context, next) =>
{
    var steps = (List<string>)context.Items["steps"]!;
    steps.Add("內層進");
    if (context.Request.Path.StartsWithSegments("/closed"))
    {
        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        return;                                            // 不呼叫 next：短路，後面都不執行
    }
    await next(context);
    steps.Add("內層出");
});

// ===== 第三階段：端點 =====
RouteGroupBuilder drinks = app.MapGroup("/drinks");        // 共用網址前綴

// store 來自容器，maxPrice 來自查詢字串
drinks.MapGet("/", (DrinkStore store, int? maxPrice) =>
    store.All().Where(d => maxPrice is null || d.Price <= maxPrice));

// id 來自網址；:int 是路由條件約束
drinks.MapGet("/{id:int}", Results<Ok<Drink>, NotFound> (int id, DrinkStore store) =>
    store.Find(id) is { } drink ? TypedResults.Ok(drink) : TypedResults.NotFound());

// request 來自請求內容的 JSON
drinks.MapPost("/", (NewDrink request, DrinkStore store) =>
{
    Drink drink = store.Add(request);
    return TypedResults.Created($"/drinks/{drink.Id}", drink);
});

drinks.MapPost("/{id:int}/orders", (int id, NewOrder request, IOptions<ShopOptions> shop) =>
{
    if (request.Cups > shop.Value.MaxCups)
    {
        throw new SoldOutException($"一次最多 {shop.Value.MaxCups} 杯");
    }
    return TypedResults.Ok(new { drinkId = id, request.Cups });
})
.AddEndpointFilter(async (context, next) =>                // 只套用在這個端點
{
    ((List<string>)context.HttpContext.Items["steps"]!).Add("篩選器");
    return await next(context);
});

app.MapGet("/broken", string () => throw new InvalidOperationException("資料庫密碼是 1234"));
app.MapGet("/request-id", (RequestId a, RequestId b) =>
    new { sameInRequest = a == b, number = a.Number });
app.MapControllers();                                      // 找出所有 Controller 的路由

await app.StartAsync();                                    // 一般的網站寫 app.Run()，會一直執行到按 Ctrl+C

// ===== 用 HttpClient 對自己發出請求 =====
using HttpClient client = new() { BaseAddress = new Uri(app.Urls.First()) };

Console.WriteLine("== 1. 中介軟體的順序 ==");
await Show("GET", "/drinks/1", trace: true);
await Show("GET", "/closed", trace: true);
await Show("POST", "/drinks/1/orders", new { cups = 2 }, trace: true);

Console.WriteLine("== 2. 路由與參數繫結 ==");
await Show("GET", "/drinks?maxPrice=30");
await Show("GET", "/drinks/abc");                          // 不符合 :int，沒有這個路由
await Show("GET", "/drinks?maxPrice=abc");                 // 路由符合，但轉不成 int
await Show("DELETE", "/drinks/1");                         // 網址對，方法不對

Console.WriteLine("== 3. 新增與檢查輸入 ==");
await Show("POST", "/drinks", new { name = "奶茶", price = 50 });
await Show("POST", "/drinks", new { name = "", price = 5000 });
await Show("GET", "/drinks/3");

Console.WriteLine("== 4. 例外變成 ProblemDetails ==");
await Show("POST", "/drinks/1/orders", new { cups = 21 });
await Show("GET", "/broken");                              // 不會洩漏例外訊息

Console.WriteLine("== 5. 依賴注入：每個請求一個 scope ==");
await Show("GET", "/request-id");
await Show("GET", "/request-id");

Console.WriteLine("== 6. 同樣的功能用 Controller 寫 ==");
await Show("GET", "/api/drinks/1");
await Show("GET", "/api/drinks/99");
await Show("POST", "/api/drinks", new { name = "", price = 50 });

await app.StopAsync();

// ---- 方法定義區 ----

// 發出請求，印出狀態碼、Location 標頭和內容（trace 時改印經過的步驟）
async Task Show(string method, string url, object? body = null, bool trace = false)
{
    using HttpRequestMessage request = new(new HttpMethod(method), url);
    request.Content = body is null ? null : JsonContent.Create(body);
    using HttpResponseMessage response = await client.SendAsync(request);
    string steps = await traces.Reader.ReadAsync();
    Console.WriteLine($"{method} {url} → {(int)response.StatusCode} {response.Headers.Location}".TrimEnd());

    string content = await response.Content.ReadAsStringAsync();
    content = Regex.Replace(content, "\"traceId\":\"[^\"]+\"", "\"traceId\":\"(每次不同)\"");   // 用來在日誌裡找到這個請求
    Console.WriteLine($"  {(trace ? steps : content)}");
}

// ---- 型別定義區 ----

public record Drink(int Id, string Name, int Price);

public record NewDrink(
    [Required, StringLength(10)] string Name,
    [Range(1, 1000)] int Price);

public record NewOrder([Range(1, 100)] int Cups);

public class ShopOptions
{
    public int MaxCups { get; set; }
}

// Singleton 會同時被很多請求使用，所以要用執行緒安全的集合
public class DrinkStore
{
    private readonly ConcurrentDictionary<int, Drink> _drinks = new()
    {
        [1] = new Drink(1, "紅茶", 35),
        [2] = new Drink(2, "綠茶", 30),
    };
    private int _lastId = 2;

    public IEnumerable<Drink> All() => _drinks.Values.OrderBy(d => d.Id);

    public Drink? Find(int id) => _drinks.GetValueOrDefault(id);

    public Drink Add(NewDrink request)
    {
        Drink drink = new(Interlocked.Increment(ref _lastId), request.Name, request.Price);
        _drinks[drink.Id] = drink;
        return drink;
    }
}

public class RequestId
{
    private static int s_count;

    public int Number { get; } = Interlocked.Increment(ref s_count);
}

public class SoldOutException(string message) : Exception(message);

// 傳回 true 表示已經處理；傳回 false 就交給下一個處理常式，最後是預設的 500
public class SoldOutHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not SoldOutException)
        {
            return false;
        }
        context.Response.StatusCode = StatusCodes.Status409Conflict;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = { Title = "無法接受訂單", Detail = exception.Message, Status = StatusCodes.Status409Conflict },
        });
    }
}

[ApiController]                                            // 自動檢查輸入，不合格就回 400
[Route("api/drinks")]
public class DrinksController(DrinkStore store) : ControllerBase
{
    [HttpGet("{id:int}")]
    public ActionResult<Drink> Get(int id) => store.Find(id) is { } drink ? drink : NotFound();

    [HttpPost]
    public ActionResult<Drink> Create(NewDrink request)
    {
        Drink drink = store.Add(request);
        return CreatedAtAction(nameof(Get), new { id = drink.Id }, drink);
    }
}
```

執行結果：

```
== 1. 中介軟體的順序 ==
GET /drinks/1 → 200
  外層進 → 內層進 → 內層出 → 外層出（200）
GET /closed → 503
  外層進 → 內層進 → 外層出（503）
POST /drinks/1/orders → 200
  外層進 → 內層進 → 篩選器 → 內層出 → 外層出（200）
== 2. 路由與參數繫結 ==
GET /drinks?maxPrice=30 → 200
  [{"id":2,"name":"綠茶","price":30}]
GET /drinks/abc → 404
  {"type":"https://tools.ietf.org/html/rfc9110#section-15.5.5","title":"Not Found","status":404,"traceId":"(每次不同)"}
GET /drinks?maxPrice=abc → 400
  {"type":"https://tools.ietf.org/html/rfc9110#section-15.5.1","title":"Bad Request","status":400,"traceId":"(每次不同)"}
DELETE /drinks/1 → 405
  {"type":"https://tools.ietf.org/html/rfc9110#section-15.5.6","title":"Method Not Allowed","status":405,"traceId":"(每次不同)"}
== 3. 新增與檢查輸入 ==
POST /drinks → 201 /drinks/3
  {"id":3,"name":"奶茶","price":50}
POST /drinks → 400
  {"type":"https://tools.ietf.org/html/rfc9110#section-15.5.1","title":"One or more validation errors occurred.","status":400,"errors":{"Name":["The Name field is required."],"Price":["The field Price must be between 1 and 1000."]},"traceId":"(每次不同)"}
GET /drinks/3 → 200
  {"id":3,"name":"奶茶","price":50}
== 4. 例外變成 ProblemDetails ==
POST /drinks/1/orders → 409
  {"type":"https://tools.ietf.org/html/rfc9110#section-15.5.10","title":"無法接受訂單","status":409,"detail":"一次最多 20 杯","traceId":"(每次不同)"}
GET /broken → 500
  {"type":"https://tools.ietf.org/html/rfc9110#section-15.6.1","title":"Internal Server Error","status":500,"traceId":"(每次不同)"}
== 5. 依賴注入：每個請求一個 scope ==
GET /request-id → 200
  {"sameInRequest":true,"number":1}
GET /request-id → 200
  {"sameInRequest":true,"number":2}
== 6. 同樣的功能用 Controller 寫 ==
GET /api/drinks/1 → 200
  {"id":1,"name":"紅茶","price":35}
GET /api/drinks/99 → 404
  {"type":"https://tools.ietf.org/html/rfc9110#section-15.5.5","title":"Not Found","status":404,"traceId":"(每次不同)"}
POST /api/drinks → 400
  {"type":"https://tools.ietf.org/html/rfc9110#section-15.5.1","title":"One or more validation errors occurred.","status":400,"errors":{"Name":["The Name field is required."]},"traceId":"(每次不同)"}
```

`traceId` 每次不同，範例把它換成固定的字。檢查輸入的訊息是英文，因為那是 .NET 內建的文字；可以在標記上用 `ErrorMessage` 指定，或依官方文件設定本地化。

### 常見錯誤

- **`UseExceptionHandler` 放在後面**：前面的中介軟體丟出例外時接不到。
- **以為寫了 `[Required]` 就會檢查**：Minimal API 還要 `AddValidation()`，Controller 要 `[ApiController]`。
- **在中介軟體的建構函式注入 `Scoped` 服務**：中介軟體只建立一次。Development 啟動時就會失敗，Production 不檢查，所有請求會共用同一個。改寫成 `InvokeAsync` 的參數。
- **把例外訊息放進回應**：可能洩漏連線字串、路徑或 SQL。
- **不管什麼錯都回 200，再用欄位表示失敗**：客戶端、快取和監控都看狀態碼。
- **在端點裡用 `.Result` 或 `.Wait()`**：請求一多就耗盡執行緒，見[第 23 章](../../05-asynchronous-programming/23-advanced-async/README.zh-TW.md)。
- **沒有接 `CancellationToken`**：客戶端已經離開，查詢還在跑。把它加進參數並一路傳下去。
- **一次回傳整張資料表**：清單要分頁，並限制每頁的上限。
- **只在 Development 測試**：錯誤的回應和服務生命週期的檢查，兩個環境不同。

### 資料來源與延伸閱讀

- [Microsoft Learn：API 概觀](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/apis)（Minimal API 與 Controller 的選擇）
- [Microsoft Learn：ASP.NET Core 基本概念](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/)
- [Microsoft Learn：Minimal API 快速參考](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/minimal-apis)
- [Microsoft Learn：ASP.NET Core 中介軟體](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/middleware/)（順序、自動加入的中介軟體）、[撰寫自訂中介軟體](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/middleware/write)
- [Microsoft Learn：路由](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/routing)
- [Microsoft Learn：Minimal API 的參數繫結](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/minimal-apis/parameter-binding)（推斷的優先順序）
- [Microsoft Learn：Minimal API 的回應](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/minimal-apis/responses)（`TypedResults`）、[端點篩選器](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/minimal-apis/min-api-filters)
- [Microsoft Learn：ASP.NET Core 中的驗證](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/validation)（`AddValidation`、非同步檢查、本地化）
- [Microsoft Learn：處理 API 的錯誤](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/error-handling-api)（`ProblemDetails`）、[錯誤處理](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/error-handling)（`IExceptionHandler`）
- [Microsoft Learn：使用 Controller 建立 Web API](https://learn.microsoft.com/zh-tw/aspnet/core/web-api/)（`[ApiController]` 的作用）
- [Microsoft Learn：OpenAPI 支援概觀](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/openapi/overview)（產生 API 的說明文件，這一章沒有示範）

以上連結皆於 2026-12-31 實際開啟確認。文中寫「實測」的行為，以及路由優先順序、重複的端點、回應開始後改標頭、`return null`、中介軟體注入 `Scoped` 服務，都在 repo 外的暫存專案（.NET 11）執行確認過。常見的中介軟體順序、自動加入的中介軟體、非同步檢查與本地化依官方文件。「負擔較小」也是官方的說法，沒有另外量測，所以沒有量測專案。

### 執行範例

這個資料夾是一個 Web 專案（`Microsoft.NET.Sdk.Web`），範例程式放在 [`Program.cs`](Program.cs)。它只在 `127.0.0.1` 開一個由系統挑選的連接埠，跑完會自己結束。

```
cd 07-advanced-topics/39-aspnet-core-web-api
dotnet run
```

想看一個會持續執行、接資料庫的 API，見[第 46 章](../46-integration-testing/README.zh-TW.md)。

---

[← 上一章](../38-generic-host/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../40-authentication-and-authorization/README.zh-TW.md)
