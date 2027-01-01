# Chapter 43: ASP.NET Core Web APIs: from request to response

English ｜ [繁體中文](README.zh-TW.md)

ASP.NET Core is the .NET framework for websites and web APIs. An incoming HTTP request first passes through a series of middleware; routing then finds the matching endpoint, the URL and JSON become method parameters, and the return value becomes the response. This chapter follows that whole path with a drink shop API, and looks at what comes back when the order is wrong, the input is invalid or the code throws. Sign-in and permissions are in [Chapter 44](../44-authentication-and-authorization/README.md), and caching is in [Chapter 47](../47-caching-and-resilience/README.md).

Background: [Chapter 42 The Generic Host](../42-generic-host/README.md) (dependency injection, configuration, `Scoped`), [Chapter 41 System.Text.Json](../41-system-text-json/README.md), [Chapter 20 Exception handling](../../02-fundamentals/20-exception-handling/README.md), [Chapter 26 async/await](../../05-asynchronous-programming/26-async-await/README.md).

### At a glance

- `Program.cs` has three parts: register services → arrange middleware → map endpoints
- Middleware runs **in the order you write it** on the way in, and in reverse on the way out; `UseExceptionHandler`, which catches exceptions, goes first
- Use Minimal APIs for new projects (the official recommendation); use controllers when the team knows MVC or you need MVC features
- Where a parameter comes from is inferred: the route if the name matches, the query string for simple types, the container for registered types, and otherwise the JSON body
- Minimal APIs only validate input if you call `AddValidation()`, and **nothing warns you** when you haven't
- Return errors in the standard `ProblemDetails` format, and don't send exception messages to the outside

### Concepts

**Analogy:** a request is like a visitor to an office building. Middleware is the series of checkpoints: the guard at the door, the reception desk, the elevator control. Visitors pass them in order going in and in reverse going out, and any checkpoint can turn a visitor away on the spot (short-circuiting). Routing is the floor directory that says which counter to go to; the endpoint is the counter that does the work. The guard at the door handles accidents inside, so they have to stand at the outermost point; from further in, they can't deal with anything that happens outside them.

#### Built on the Generic Host

`WebApplication.CreateBuilder(args)` is the host from [Chapter 42](../42-generic-host/README.md) plus the Kestrel web server. Dependency injection, the order of configuration sources, `IOptions`, logging and background services all work the same way; the difference is that each HTTP request automatically gets its own scope. Section 5 of the example asks for `RequestId` twice in the same request and gets the same object; the next request gets a different one.

- **Register services** (`builder.Services...`) before `Build()`; after that the container is fixed.
- **A `Singleton` is used by many requests at once**, so its data must be safe for multithreaded access. That's why `DrinkStore` in the example uses `ConcurrentDictionary` (see [Chapter 37](../37-dictionary-vs-concurrent-dictionary/README.md)). It's only for the demonstration; real data belongs in a database (see [Chapter 45](../45-ef-core/README.md)).

#### The middleware pipeline

`app.Use(async (context, next) => ...)` adds a middleware. Code before `await next(context)` runs on the way in, and code after it on the way out. Not calling `next` is **short-circuiting**: no later middleware or endpoint runs. `/closed` in the example is answered with 503 directly by the inner middleware.

The order is the order you write. A wrong position usually gives no error message; the middleware just has no effect. A common order:

| Order | Middleware | Why here |
| --- | --- | --- |
| 1 | `UseExceptionHandler` | it only catches exceptions thrown after it |
| 2 | `UseHttpsRedirection` | the sooner you switch to HTTPS, the better |
| 3 | `UseStaticFiles` | if a file is found it responds, and the rest needn't run |
| 4 | `UseCors` | must come before authentication |
| 5 | `UseAuthentication` | first find out who it is |
| 6 | `UseAuthorization` | then decide what they may do (see [Chapter 44](../44-authentication-and-authorization/README.md)) |
| 7 | your own middleware and the endpoints | |

In a test with a throwing middleware placed before `UseExceptionHandler`, the client got a 500 with no content; placed after it, the client got `ProblemDetails`.

`WebApplication` adds a few automatically: the developer exception page comes first when the environment is Development, then `UseRouting`, with `UseEndpoints` at the end. If authentication and authorization services are registered, their middleware is added too.

**Once the response has started, headers and the status code can't change.** Setting a header after `await next(context)` throws `InvalidOperationException`; to add one at the last moment before sending, use `context.Response.OnStarting(...)`.

Middleware is for work that **every request** needs. When only some endpoints need it, use an endpoint filter with `AddEndpointFilter`, which runs after parameter binding and can see the converted parameters.

#### Routing

Routing picks one endpoint by HTTP method and URL.

- **The constraint** `{id:int}`: if it isn't an integer, the route doesn't exist, so `/drinks/abc` is a 404. Without the constraint the route would match but converting the parameter would fail, giving a 400. Constraints tell routes apart; they aren't for validating input.
- **Literal text beats parameters**: `/drinks/new` selects `"/drinks/new"`, not `"/drinks/{name}"`, whichever is written first. URLs aren't case-sensitive.
- **A matching URL with the wrong method** is 405, not 404.
- **If two endpoints can't be told apart**, nothing fails at startup; the caller gets a 500.
- **`MapGroup("/drinks")`** gives a set of endpoints a shared prefix; you can also apply a filter or authorization to the whole group.

#### Where parameters come from

Minimal APIs infer the source in this order:

1. If there's an attribute such as `[FromRoute]`, `[FromQuery]`, `[FromHeader]`, `[FromBody]` or `[FromServices]`, it decides
2. Special types: `HttpContext`, `CancellationToken` (canceled when the client disconnects) and others
3. `string`, or a type that can be parsed from a string (`int`, `DateOnly`, `Guid`...): the route if it has that name, otherwise the query string
4. A type registered in the container: from the container
5. Anything else: the request body, converted from JSON; only one per endpoint

Points 4 and 5 hide a trap: **if you forget to register a service, that parameter is treated as the JSON body**, and the error message doesn't look related to dependency injection. When a message says a parameter was inferred as the body, check the registration first.

A parameter that's nullable (`int? maxPrice`) or has a default value is optional; otherwise leaving it out gives a 400. The JSON rules are those of Chapter 41 with the web defaults, so extra fields are skipped. Change them with `ConfigureHttpJsonOptions`. That only affects Minimal APIs; for controllers, use `AddControllers().AddJsonOptions(...)`.

#### Responses: the status code states the result

| Status code | Meaning | How |
| --- | --- | --- |
| 200 OK | succeeded, with content | return the object, or `TypedResults.Ok(...)` |
| 201 Created | something was created; the `Location` header is its URL | `TypedResults.Created(url, value)` |
| 204 No Content | succeeded, nothing to return | `TypedResults.NoContent()` |
| 400 Bad Request | the request's content is invalid | automatic validation, or `TypedResults.ValidationProblem(...)` |
| 404 Not Found | no such data | `TypedResults.NotFound()` |
| 409 Conflict | well-formed, but conflicts with the current state | `TypedResults.Conflict(...)` |
| 500 | the server's own fault | don't return it yourself; leave it to exception handling |

When a method can return several kinds of result, put them in the return type with `Results<Ok<Drink>, NotFound>`: returning a kind that isn't listed doesn't compile, and tools that generate OpenAPI documents can read it too.

`return null` doesn't become a 404: when the return type is an object, the caller gets 200 with the content `null`.

#### Validating input

Write the rules on the type with attributes such as `[Required]`, `[StringLength]` and `[Range]`. After you call `AddValidation()` (.NET 10 and later), an invalid request gets a 400 listing the problem with each field before it reaches the endpoint. The checking code is generated at compile time by a source generator.

- **Without `AddValidation()` the attributes do nothing at all.** In testing, an empty name and a price of 0 went straight through, with no warning and no log entry. That makes an integration test that sends bad data well worth writing (see [Chapter 50](../50-integration-testing/README.md)).
- **"Non-nullable" in C# doesn't mean required**: when the JSON has no `name`, `string Name` is `null`, so add `[Required]`. A missing `int` is 0 and `[Required]` can't catch it; use `[Range]`, the `required` keyword, or `int?` with `[Required]`.
- **Rules that need the database**: from .NET 11 you can derive from `AsyncValidationAttribute` to check asynchronously. Rules about the current state (stock, duplicates) can still change after the check, so the final word belongs to a database constraint.
- **Give input its own type**: `NewDrink` has no `Id`, so callers can't choose one. Accepting your database entity class directly lets outsiders set any field.

#### Errors always use `ProblemDetails`

`ProblemDetails` is the standard format for HTTP API errors (RFC 9457), with fields such as `type`, `title`, `status` and `detail`. Use it everywhere and callers only need one kind of error handling. Three parts work together:

- **`AddProblemDetails()`** registers the service that produces the format.
- **`UseExceptionHandler()`** catches unhandled exceptions and returns 500. The content **doesn't include the exception message**, so "the database password is 1234" in the example isn't sent out; the details go to the log, and `traceId` links the two (see [Chapter 48](../48-observability/README.md)).
- **`UseStatusCodePages()`** adds `ProblemDetails` to 4xx and 5xx responses that have no content. Without it, a 404 is empty.

For exceptions you expect, implement `IExceptionHandler` to turn them into a suitable status code. The example turns `SoldOutException` into a 409 and returns `false` for the others, leaving them to the default. For results you can foresee, it's better to return them directly (`NotFound()` when nothing is found) and keep exceptions for cases that interrupt the flow.

The Development environment shows exception details automatically to help debugging, so check the real responses in the Production environment.

#### Minimal APIs or controllers

| | Minimal APIs | Controllers |
| --- | --- | --- |
| Written as | `app.MapGet(url, method)` | a class derived from `ControllerBase`, with routes in attributes |
| Registration | none | `AddControllers()` and `MapControllers()` |
| Input validation | `AddValidation()` | automatic with `[ApiController]` |
| Applying to some endpoints | endpoint filters, groups | action filters |
| Good for | new projects (officially recommended), less overhead | teams that know MVC, large existing projects, features only MVC has |

Both can live in one project and share the middleware, routing and container. Section 6 of the example does the same job with a controller and gives the same responses. Don't leave out `[ApiController]`: in testing, invalid input then reached the method, and you'd have to check `ModelState.IsValid` yourself.

With many endpoints, `Program.cs` gets long. Move each group of mappings into an extension method such as `app.MapDrinks()`, with one file per feature (a good match for the slices of [Chapter 18](../../02-fundamentals/18-vertical-slice-architecture/README.md)). Keep business rules in ordinary classes and let endpoints only translate HTTP into method calls, so the rules can be checked with the unit tests of [Chapter 49](../49-unit-testing/README.md).

### Example code

So that it ends by itself and prints results, the example starts the site, sends requests to itself with `HttpClient`, and shuts down. An ordinary site replaces that part with one line, `app.Run()`.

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

Output:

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

What the output shows, section by section:

- **Section 1**: the steps each request passed through: outer in → inner in → inner out → outer out, with the status code. `/closed` never gets past the inner middleware; the order endpoint also runs its filter.
- **Section 2**: drinks up to 30; 404 for an ID that isn't an integer; 400 for a `maxPrice` that isn't one; 405 for the wrong method.
- **Section 3**: 201 with the `Location` `/drinks/3`; 400 listing both invalid fields; the new drink can be read back, because `DrinkStore` is a singleton.
- **Section 4**: 409 with "at most 20 cups at a time", where 20 comes from configuration; the 500 contains nothing of the exception message.
- **Section 5**: the same object within a request, and a new number for the next request.
- **Section 6**: the controller gives the same 200, 404 and 400.

`traceId` differs every time, so the example replaces it with fixed text (meaning "different each time"). To change the validation messages, set `ErrorMessage` on the attribute or configure localization as described in the official documentation.

### Common mistakes

- **Putting `UseExceptionHandler` late**: it can't catch exceptions from the middleware before it.
- **Expecting `[Required]` alone to validate**: Minimal APIs also need `AddValidation()`, and controllers need `[ApiController]`.
- **Injecting a `Scoped` service into a middleware's constructor**: the middleware is created only once. Development fails at startup; Production doesn't check, and every request shares the same instance. Make it a parameter of `InvokeAsync` instead.
- **Putting exception messages in responses**: they can leak connection strings, paths or SQL.
- **Returning 200 for every error, with a field to say it failed**: clients, caches and monitoring all look at the status code.
- **Using `.Result` or `.Wait()` in an endpoint**: under load it runs out of threads; see [Chapter 27](../../05-asynchronous-programming/27-advanced-async/README.md).
- **Not accepting a `CancellationToken`**: the client has gone but the query is still running. Add it as a parameter and pass it all the way down.
- **Returning a whole table at once**: page your lists, and cap the page size.
- **Testing only in Development**: error responses and service lifetime checks differ between the two environments.

### Sources and further reading

- [Microsoft Learn: APIs overview](https://learn.microsoft.com/aspnet/core/fundamentals/apis) (choosing between Minimal APIs and controllers)
- [Microsoft Learn: ASP.NET Core fundamentals](https://learn.microsoft.com/aspnet/core/fundamentals/)
- [Microsoft Learn: Minimal APIs quick reference](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis)
- [Microsoft Learn: ASP.NET Core middleware](https://learn.microsoft.com/aspnet/core/fundamentals/middleware/) (order, and middleware added automatically), [Write custom middleware](https://learn.microsoft.com/aspnet/core/fundamentals/middleware/write)
- [Microsoft Learn: Routing](https://learn.microsoft.com/aspnet/core/fundamentals/routing)
- [Microsoft Learn: Parameter binding in Minimal APIs](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/parameter-binding) (binding precedence)
- [Microsoft Learn: Responses in Minimal APIs](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/responses) (`TypedResults`), [Endpoint filters](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/min-api-filters)
- [Microsoft Learn: Validation in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/validation) (`AddValidation`, asynchronous validation, localization)
- [Microsoft Learn: Handle errors in APIs](https://learn.microsoft.com/aspnet/core/fundamentals/error-handling-api) (`ProblemDetails`), [Error handling](https://learn.microsoft.com/aspnet/core/fundamentals/error-handling) (`IExceptionHandler`)
- [Microsoft Learn: Create web APIs with controllers](https://learn.microsoft.com/aspnet/core/web-api/) (what `[ApiController]` does)
- [Microsoft Learn: OpenAPI support overview](https://learn.microsoft.com/aspnet/core/fundamentals/openapi/overview) (generating API documentation; not shown in this chapter)

All links were opened and checked on 2026-12-31. The behavior described as tested, along with route precedence, duplicate endpoints, changing headers after the response has started, `return null` and injecting `Scoped` services into middleware, was confirmed by running a scratch project (.NET 11) outside the repository. The common middleware order, the automatically added middleware, asynchronous validation and localization come from the official documentation. "Less overhead" is also the official claim and wasn't measured, so this chapter has no benchmark project.

### Run the example

This folder is a web project (`Microsoft.NET.Sdk.Web`); the example code is in [`Program.cs`](Program.cs). It only listens on `127.0.0.1`, on a port chosen by the system, and ends by itself.

```
cd 07-advanced-topics/43-aspnet-core-web-api
dotnet run
```

For an API that keeps running and uses a database, see [Chapter 50](../50-integration-testing/README.md).

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../42-generic-host/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../44-authentication-and-authorization/README.md)
