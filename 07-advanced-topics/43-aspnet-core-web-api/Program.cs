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
