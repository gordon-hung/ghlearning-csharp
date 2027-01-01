# 第 45 章：驗證與授權：你是誰、你能做什麼

[English](README.md) ｜ 繁體中文

[第 44 章](../44-aspnet-core-web-api/README.zh-TW.md)的 API 誰都能呼叫。這一章替它加上兩道檢查：**驗證**（authentication）確認你是誰，**授權**（authorization）決定你能做什麼。範例用 JWT 登入，依角色、Claim 和「這是不是你的訂單」決定結果，再看密鑰、CORS、Data Protection 與密碼該怎麼處理。

前置知識：[第 44 章 ASP.NET Core Web API](../44-aspnet-core-web-api/README.zh-TW.md)（中介軟體的順序）、[第 43 章 Generic Host](../43-generic-host/README.zh-TW.md)（設定來源）。

### 重點摘要

- 驗證失敗是 401（不知道你是誰），授權失敗是 403（知道你是誰，但不行）
- JWT 的內容任何人都讀得到，簽章只保證沒被改過；不要放密碼或個人資料
- 用 fallback policy 讓**沒寫規則的端點一律要登入**，要公開的才寫 `AllowAnonymous()`
- 「能不能看訂單」和「能不能看**這一筆**訂單」是兩件事，後者要用資源型授權
- 密鑰不進 Git：開發用 User Secrets，正式環境用金鑰保存服務
- CORS 只管瀏覽器裡的網頁能不能讀回應，不能代替授權

### 觀念講解

**比喻：** 驗證像在飯店櫃檯出示證件，換到一張房卡。房卡（token）上印著姓名、房號和退房時間，誰撿到都讀得到，但改不了，因為有飯店的防偽標記（簽章）。授權是每一道門自己的判斷：健身房看你是不是住客，總統套房看房號對不對。房卡被別人拿走，門一樣會開，所以效期要短，也不能隨便亂放。

#### JWT Bearer 驗證

JWT（JSON Web Token）有三段，用 `.` 隔開：標頭、內容、簽章。前兩段只是編碼，範例第 1 段沒有用金鑰就讀出內容。內容裡的每一項叫做 **Claim**，例如 `sub`（使用者）、`iss`（誰發的）、`aud`（發給誰用）、`exp`（到期時間）。

客戶端把它放在 `Authorization: Bearer ...` 標頭。伺服器檢查簽章、發行者、對象和到期時間，全部通過才相信裡面的 Claim，並放進 `HttpContext.User`（端點可以直接用 `ClaimsPrincipal` 參數接收）。範例第 2 段分別試了過期、發給別的 API、內容被改過，三種都是 401。

- **不要自己發行正式環境的 token**。官方建議使用 OpenID Connect 或 OAuth 標準的登入服務，例如 Microsoft Entra ID、Keycloak。這時 API 只要設定 `Authority`（登入服務的網址）和 `Audience`，會自動下載公鑰來驗證。範例自己發行，是為了不連外就能執行。
- **開發時要測試用的 token**，可以用 `dotnet user-jwts create`。
- **預設允許 5 分鐘的時間誤差**（`ClockSkew`）。實測過期 1 分鐘的 token 仍然通過，過期 6 分鐘的才被拒絕。
- **Claim 的名稱會被改掉**：預設 `sub`、`role` 會換成很長的網址格式。範例設定 `MapInboundClaims = false` 保留原名，這時要一併設定 `RoleClaimType = "role"`；忘了設定，`RequireRole` 永遠不會通過（實測是 403）。
- **token 發出去就很難收回**，到期前都有效。所以存取用的 token 效期要短，再搭配登入服務的 refresh token 換新的。

瀏覽器裡的網站常用 **Cookie** 驗證。瀏覽器會自動帶上 Cookie，不用自己保管 token，但也因此要防範 CSRF：別的網站可以讓使用者的瀏覽器在不知情時送出請求。用標頭帶 JWT 沒有這個問題，因為瀏覽器不會自動加上。

#### 授權：從預設拒絕開始

端點沒有寫任何授權規則時，**預設是公開的**，忘記寫就等於開放。`SetFallbackPolicy` 把預設反過來：什麼都沒寫的端點要登入，公開的端點明確寫 `AllowAnonymous()`。範例的 `/me` 沒有寫規則，沒帶 token 就是 401。設定之後，不存在的網址對沒登入的人也回 401，不是 404。

`AllowAnonymous()` 的優先順序最高：實測寫在群組上時，群組裡個別端點的 `RequireAuthorization()` 會失效。

規則的寫法由簡單到複雜：

| 寫法 | 適合 |
| --- | --- |
| `RequireAuthorization()` | 只要有登入 |
| `RequireRole("manager")` | 依角色，角色少而且固定時 |
| `RequireClaim("employee_id")` | 要有某個 Claim，也可以指定允許的值 |
| 具名的 policy | 組合好幾個條件，取一個有意義的名稱，例如 `"ManageMenu"` |
| 自訂 `IAuthorizationRequirement` 與處理常式 | 要計算、要查資料，或要看是哪一筆資料 |

- **同一個 policy 裡的條件要全部符合**。範例的 `temp` 有 `manager` 角色但沒有員工編號，所以是 403。
- **同一個 requirement 有好幾個處理常式時，一個同意就通過**。範例的訂單，本人或店長都能看。處理常式不同意時什麼都不要做；呼叫 `context.Fail()` 會讓其他人同意也沒用。
- **policy 寫「能做什麼」，不要寫「是誰」**：端點用 `"ManageMenu"`，之後規則改變只要改一個地方。
- **policy 名稱打錯**，啟動時不會發現，有人呼叫才回 500。

#### 資源型授權：這一筆是不是你的

端點上的規則在讀取資料**之前**執行，不知道訂單是誰的。只檢查「有登入」，`amy` 把網址的 1 改成 2 就能看到 `bob` 的訂單。這種漏洞叫 IDOR，也是 OWASP API 安全風險的第一名（物件層級授權失效）。

做法是先讀出資料，再呼叫 `IAuthorizationService.AuthorizeAsync(user, order, "ReadOrder")`。範例對別人的訂單回 404 而不是 403，這樣不會透露編號 2 存在；官方文件也說明可以這樣做。查清單時更簡單：查詢條件直接加上「屬於這個使用者」。

使用者是誰一定要從 token 讀，不要相信網址或 JSON 裡的 `userId`。

#### 密鑰放在哪裡

密鑰進了 Git 就等於公開，刪掉也還在歷史紀錄裡，只能換一把新的。

| 地方 | 用在 | 注意 |
| --- | --- | --- |
| User Secrets（`dotnet user-secrets`） | 自己電腦上開發 | 存在使用者資料夾，不會進 Git，但**沒有加密** |
| 環境變數 | 部署時由平台提供 | 通常是明文，同一台機器上的其他程式或錯誤報告可能看得到 |
| 金鑰保存服務（例如 Azure Key Vault） | 正式環境 | 有權限控管、存取紀錄，也方便換新 |

最好的密鑰是不需要的密鑰：在雲端上用受控識別（managed identity），程式不必保存任何密碼。三種都是一般的設定來源，讀取的程式碼不用改。

#### Data Protection 與密碼雜湊

三種做法看起來很像，用途不同：

| 做法 | 能不能還原 | 用在 |
| --- | --- | --- |
| 簽章（JWT） | 內容本來就看得到 | 證明是誰發的、沒被改過 |
| 加密（Data Protection） | 有金鑰就能 | 自己產生、之後自己讀回來的資料，例如 Cookie、取消訂閱連結 |
| 雜湊（密碼） | 不能 | 只需要比對、永遠不需要知道原文 |

**Data Protection** 是 ASP.NET Core 內建的加密功能，金鑰的產生、保存和更換都由它處理，不必自己選演算法。`CreateProtector("用途")` 讓不同用途互相隔開：範例把取消訂閱的資料拿去重設密碼，解不開。部署到容器或多台機器時，**金鑰要存到共用的地方**，否則重新啟動或換一台後，所有人都會被登出。範例用只存在記憶體的金鑰，是為了不在你的電腦留下檔案。

**密碼**要用專門的慢速雜湊。`PasswordHasher<T>` 每次加入不同的隨機值，所以同一個密碼的結果不同，只能用 `VerifyHashedPassword` 比對。不要用 SHA-256，它太快，攻擊者可以大量嘗試。需要註冊、登入、忘記密碼等整套功能時，用 ASP.NET Core Identity 或外部登入服務，不要自己做。

#### HTTPS 與 CORS

**HTTPS**：Bearer token 誰拿到都能用，用 HTTP 傳送等於公開。網站加上 `UseHttpsRedirection()` 與 `UseHsts()`；只提供 API 的服務，官方建議直接不要接受 HTTP，因為轉址之前 token 已經用明文送出一次了。範例為了簡單，只在本機用 HTTP。

**CORS** 決定「別的網站上的 JavaScript 能不能讀我的回應」，由瀏覽器執行。範例第 5 段中，不在名單上的網站一樣收到 200 和完整內容，只是少了一個標頭，瀏覽器因此不讓網頁讀取；`curl` 或任何程式都不受影響。所以：

- CORS 擋不住攻擊者直接呼叫 API，保護資料要靠授權。
- 用 `WithOrigins(...)` 列出自己的前端網址，結尾不要加斜線（實測加了就對不上）。
- `AllowAnyOrigin()` 加上 `AllowCredentials()` 會丟例外。不要改用 `SetIsOriginAllowed(_ => true)` 繞過：實測它會放行所有網站，等於讓任何網站都能用使用者的登入身分讀資料。

#### 套件的已知弱點

安全也包括你用的套件，以及**套件自己依賴的套件**。`dotnet restore` 會檢查並警告（NU1901–NU1904），也可以執行 `dotnet list package --vulnerable --include-transitive`。這一章就遇到一個：`JwtBearer` 11.0.1 間接用到的 `Microsoft.Bcl.Cryptography` 10.0.2 有高風險的阻斷服務弱點（CVE-2026-128145）。解法是在專案檔直接參考修正過的 11.0.1，警告就消失了。不要用 `NoWarn` 關掉這類警告。怎麼找出是誰帶進來的、還有哪些修法，見[第 53 章](../53-nuget-and-dependencies/README.zh-TW.md)。

### 範例程式

`45-authentication-and-authorization.csproj` 除了 `JwtBearer`，也直接參考修正版的 `Microsoft.Bcl.Cryptography`，原因見上一段。

```csharp
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

const string Issuer = "https://login.example";             // 誰發的 token
const string Audience = "drink-shop-api";                  // 發給誰用的

WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    EnvironmentName = Environments.Production,             // 示範用：固定環境，輸出才不會隨電腦改變
});
builder.WebHost.UseUrls("http://127.0.0.1:0");             // 示範用：只給本機連線；正式環境一定要用 HTTPS
builder.Logging.ClearProviders();

// 示範用：每次啟動隨機產生金鑰。真正的金鑰由登入服務保管，不要寫在程式碼裡
var signingKey = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));

// ===== 驗證：你是誰 =====
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;                  // 保留 token 裡原本的名稱（sub、role）
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = Issuer,
            ValidAudience = Audience,
            IssuerSigningKey = signingKey,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            NameClaimType = "sub",
            RoleClaimType = "role",
        };
    });

// ===== 授權：你能做什麼 =====
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())  // 沒寫的端點一律要登入
    .AddPolicy("ManageMenu", p => p.RequireRole("manager").RequireClaim("employee_id"))      // 兩個條件都要符合
    .AddPolicy("ReadOrder", p => p.AddRequirements(new ReadOrderRequirement()));
builder.Services.AddSingleton<IAuthorizationHandler, OrderOwnerHandler>();                   // 兩個處理常式，一個同意就通過
builder.Services.AddSingleton<IAuthorizationHandler, ManagerHandler>();

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins("https://shop.example")                   // 只列出自己的前端網址
    .WithMethods("GET", "DELETE")
    .WithHeaders("Authorization")));
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();   // 示範用：金鑰只放在記憶體
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All));

await using WebApplication app = builder.Build();
app.UseExceptionHandler();
app.UseCors();                                             // 在驗證之前
app.UseAuthentication();                                   // 先知道是誰
app.UseAuthorization();                                    // 再決定能不能做

Order[] orders = [new(1, "amy", "紅茶"), new(2, "bob", "綠茶")];

app.MapGet("/menu", () => new[] { "紅茶", "綠茶" }).AllowAnonymous();         // 明確寫出不用登入
app.MapGet("/me", (ClaimsPrincipal user) =>                                   // 什麼都沒寫：套用 fallback policy
    new { name = user.Identity!.Name, roles = user.FindAll("role").Select(c => c.Value) });
app.MapDelete("/menu/{name}", (string name) => TypedResults.NoContent()).RequireAuthorization("ManageMenu");

app.MapGet("/orders/{id:int}", async Task<Results<Ok<Order>, NotFound>>
    (int id, ClaimsPrincipal user, IAuthorizationService authorization) =>
{
    Order? order = orders.FirstOrDefault(o => o.Id == id);
    if (order is null || !(await authorization.AuthorizeAsync(user, order, "ReadOrder")).Succeeded)
    {
        return TypedResults.NotFound();                    // 別人的訂單也回 404，不透露它存在
    }
    return TypedResults.Ok(order);
});

await app.StartAsync();
using HttpClient client = new() { BaseAddress = new Uri(app.Urls.First()) };

string amy = CreateToken("amy");
string boss = CreateToken("boss", role: "manager", employeeId: "E001");
string temp = CreateToken("temp", role: "manager");        // 有角色，沒有員工編號

Console.WriteLine("== 1. JWT 只是編碼，不是加密 ==");
Console.WriteLine(HideTime(Base64UrlEncoder.Decode(amy.Split('.')[1])));   // 沒有金鑰也讀得到

Console.WriteLine("== 2. 驗證：你是誰（失敗是 401） ==");
await Show("GET", "/menu", null, "沒有 token");
await Show("GET", "/me", null, "沒有 token");
await Show("GET", "/me", amy, "amy");
await Show("GET", "/me", CreateToken("amy", expires: DateTime.UtcNow.AddMinutes(-10)), "過期 10 分鐘");
await Show("GET", "/me", CreateToken("amy", audience: "other-api"), "發給別的 API");
await Show("GET", "/me", Tamper(amy, "amy", "bob"), "內容被改過");

Console.WriteLine("== 3. 授權：你能做什麼（失敗是 403） ==");
await Show("DELETE", "/menu/紅茶", amy, "amy");
await Show("DELETE", "/menu/紅茶", temp, "temp");
await Show("DELETE", "/menu/紅茶", boss, "boss");

Console.WriteLine("== 4. 資源型授權：看是誰的訂單 ==");
await Show("GET", "/orders/1", amy, "amy");
await Show("GET", "/orders/2", amy, "amy");
await Show("GET", "/orders/2", boss, "boss");

Console.WriteLine("== 5. CORS 是給瀏覽器看的，不是權限 ==");
await ShowCors("https://shop.example");
await ShowCors("https://evil.example");

Console.WriteLine("== 6. Data Protection：保護自己之後要讀回來的資料 ==");
IDataProtectionProvider protection = app.Services.GetRequiredService<IDataProtectionProvider>();
IDataProtector unsubscribe = protection.CreateProtector("Shop.Unsubscribe");
string secret = unsubscribe.Protect("amy");
Console.WriteLine($"看得到原文：{secret.Contains("amy")}，解開：{unsubscribe.Unprotect(secret)}");
Console.WriteLine($"用途不同：{ErrorOf(() => protection.CreateProtector("Shop.ResetPassword").Unprotect(secret))}");
ITimeLimitedDataProtector limited = unsubscribe.ToTimeLimitedDataProtector();
Console.WriteLine($"過期：{ErrorOf(() => limited.Unprotect(limited.Protect("amy", DateTimeOffset.UtcNow.AddMinutes(-1))))}");

Console.WriteLine("== 7. 密碼：雜湊，不是加密 ==");
var hasher = new PasswordHasher<string>();
string hash1 = hasher.HashPassword("amy", "p@ssw0rd");
string hash2 = hasher.HashPassword("amy", "p@ssw0rd");
Console.WriteLine($"同一個密碼的兩個雜湊相同：{hash1 == hash2}");
Console.WriteLine($"對的密碼：{hasher.VerifyHashedPassword("amy", hash1, "p@ssw0rd")}，錯的密碼：{hasher.VerifyHashedPassword("amy", hash1, "123456")}");

await app.StopAsync();

// ---- 方法定義區 ----

// 示範用：正式環境的 token 由登入服務（OpenID Connect）發行，不要自己做
string CreateToken(string name, string? role = null, string? employeeId = null, string audience = Audience, DateTime? expires = null)
{
    DateTime end = expires ?? DateTime.UtcNow.AddMinutes(15);
    Dictionary<string, object> claims = new() { ["sub"] = name };
    if (role is not null)
    {
        claims["role"] = role;
    }
    if (employeeId is not null)
    {
        claims["employee_id"] = employeeId;
    }
    return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = Issuer,
        Audience = audience,
        Claims = claims,
        NotBefore = end.AddMinutes(-15),
        IssuedAt = end.AddMinutes(-15),
        Expires = end,
        SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256),
    });
}

// 改掉內容但沒有金鑰，所以簽章對不上
static string Tamper(string token, string from, string to)
{
    string[] parts = token.Split('.');
    parts[1] = Base64UrlEncoder.Encode(Base64UrlEncoder.Decode(parts[1]).Replace(from, to));
    return string.Join('.', parts);
}

async Task Show(string method, string url, string? token, string who)
{
    using HttpRequestMessage request = new(new HttpMethod(method), url);
    if (token is not null)
    {
        request.Headers.Authorization = new("Bearer", token);
    }
    using HttpResponseMessage response = await client.SendAsync(request);
    string detail = response.IsSuccessStatusCode
        ? await response.Content.ReadAsStringAsync()
        : HideTime(response.Headers.WwwAuthenticate.ToString());
    Console.WriteLine($"{method} {url}（{who}）→ {(int)response.StatusCode} {detail}".TrimEnd());
}

async Task ShowCors(string origin)
{
    using HttpRequestMessage request = new(HttpMethod.Get, "/menu");
    request.Headers.Add("Origin", origin);                 // 瀏覽器會自動加上這個標頭
    using HttpResponseMessage response = await client.SendAsync(request);
    bool allowed = response.Headers.Contains("Access-Control-Allow-Origin");
    Console.WriteLine($"{origin} → {(int)response.StatusCode}，伺服器送出內容：{await response.Content.ReadAsStringAsync()}，允許瀏覽器讀取：{allowed}");
}

// 時間每次不同，換成固定的字
static string HideTime(string text) =>
    Regex.Replace(Regex.Replace(text, "'\\d\\d/.+?'", "'(時間)'"), "(\"(?:exp|nbf|iat)\"):\\d+", "$1:(時間)");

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

// ---- 型別定義區 ----

record Order(int Id, string Owner, string Drink);

class ReadOrderRequirement : IAuthorizationRequirement;

class OrderOwnerHandler : AuthorizationHandler<ReadOrderRequirement, Order>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ReadOrderRequirement requirement, Order order)
    {
        if (context.User.Identity?.Name == order.Owner)
        {
            context.Succeed(requirement);                  // 不符合時什麼都不做，讓其他處理常式判斷
        }
        return Task.CompletedTask;
    }
}

class ManagerHandler : AuthorizationHandler<ReadOrderRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ReadOrderRequirement requirement)
    {
        if (context.User.IsInRole("manager"))
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}
```

執行結果：

```
== 1. JWT 只是編碼，不是加密 ==
{"aud":"drink-shop-api","iss":"https://login.example","exp":(時間),"iat":(時間),"nbf":(時間),"sub":"amy"}
== 2. 驗證：你是誰（失敗是 401） ==
GET /menu（沒有 token）→ 200 ["紅茶","綠茶"]
GET /me（沒有 token）→ 401 Bearer
GET /me（amy）→ 200 {"name":"amy","roles":[]}
GET /me（過期 10 分鐘）→ 401 Bearer error="invalid_token", error_description="The token expired at '(時間)'"
GET /me（發給別的 API）→ 401 Bearer error="invalid_token", error_description="The audience '(null)' is invalid"
GET /me（內容被改過）→ 401 Bearer error="invalid_token", error_description="The signature key was not found"
== 3. 授權：你能做什麼（失敗是 403） ==
DELETE /menu/紅茶（amy）→ 403
DELETE /menu/紅茶（temp）→ 403
DELETE /menu/紅茶（boss）→ 204
== 4. 資源型授權：看是誰的訂單 ==
GET /orders/1（amy）→ 200 {"id":1,"owner":"amy","drink":"紅茶"}
GET /orders/2（amy）→ 404
GET /orders/2（boss）→ 200 {"id":2,"owner":"bob","drink":"綠茶"}
== 5. CORS 是給瀏覽器看的，不是權限 ==
https://shop.example → 200，伺服器送出內容：["紅茶","綠茶"]，允許瀏覽器讀取：True
https://evil.example → 200，伺服器送出內容：["紅茶","綠茶"]，允許瀏覽器讀取：False
== 6. Data Protection：保護自己之後要讀回來的資料 ==
看得到原文：False，解開：amy
用途不同：CryptographicException
過期：CryptographicException
== 7. 密碼：雜湊，不是加密 ==
同一個密碼的兩個雜湊相同：False
對的密碼：Success，錯的密碼：Failed
```

JWT 裡的時間每次不同，範例把它換成固定的字。這些 401 帶有失敗原因，方便除錯；不想讓外面看到，可以設定 `IncludeErrorDetails = false`。

### 常見錯誤

- **把密鑰寫進程式碼或 `appsettings.json`**：已經提交過的，要換掉，不是刪掉而已。
- **`UseAuthorization` 放在 `UseAuthentication` 前面**：檢查權限時還不知道是誰。
- **只檢查有沒有登入，沒檢查資料是誰的**：見「資源型授權」。
- **只在前端隱藏按鈕**：API 還是可以直接呼叫，規則一定要在伺服器檢查。
- **關掉檢查讓 token 通過**：`ValidateIssuer = false`、`ValidateAudience = false` 會接受發給別的系統的 token。先看 `WWW-Authenticate` 標頭寫的原因。
- **用 `RequireClaim("scope", "menu.write")` 檢查 scope**：OAuth 的 `scope` 常是用空白隔開的一整個字串，例如 `"menu.read menu.write"`，直接比對不會相符（實測是 403），要先拆開。
- **把 token 或密碼寫進日誌**：日誌通常很多人看得到。
- **用 ID token 呼叫 API**：ID token 是給登入的網站確認身分用的，API 要用 access token。

權限規則很適合寫整合測試（見[第 51 章](../51-integration-testing/README.zh-TW.md)）：每個端點至少測「沒登入」「登入但沒有權限」「別人的資料」三種。

### 資料來源與延伸閱讀

- [Microsoft Learn：ASP.NET Core 安全性](https://learn.microsoft.com/zh-tw/aspnet/core/security/)
- [Microsoft Learn：設定 JWT bearer 驗證](https://learn.microsoft.com/zh-tw/aspnet/core/security/authentication/configure-jwt-bearer-authentication)（token 的種類、401 與 403、不要自己發行）
- [Microsoft Learn：用 dotnet user-jwts 產生開發用的 token](https://learn.microsoft.com/zh-tw/aspnet/core/security/authentication/jwt-authn)
- [Microsoft Learn：Minimal API 的驗證與授權](https://learn.microsoft.com/zh-tw/aspnet/core/fundamentals/minimal-apis/security)
- [Microsoft Learn：以原則為基礎的授權](https://learn.microsoft.com/zh-tw/aspnet/core/security/authorization/policies)（fallback policy、處理常式）、[角色](https://learn.microsoft.com/zh-tw/aspnet/core/security/authorization/roles)、[Claim](https://learn.microsoft.com/zh-tw/aspnet/core/security/authorization/claims)
- [Microsoft Learn：以資源為基礎的授權](https://learn.microsoft.com/zh-tw/aspnet/core/security/authorization/resource-based)
- [Microsoft Learn：開發時安全儲存密鑰](https://learn.microsoft.com/zh-tw/aspnet/core/security/app-secrets)、[Azure Key Vault 設定提供者](https://learn.microsoft.com/zh-tw/aspnet/core/security/key-vault-configuration)
- [Microsoft Learn：Data Protection 簡介](https://learn.microsoft.com/zh-tw/aspnet/core/security/data-protection/introduction)、[設定（金鑰的保存位置）](https://learn.microsoft.com/zh-tw/aspnet/core/security/data-protection/configuration/overview)
- [Microsoft Learn：強制使用 HTTPS](https://learn.microsoft.com/zh-tw/aspnet/core/security/enforcing-ssl)、[CORS](https://learn.microsoft.com/zh-tw/aspnet/core/security/cors)、[防止 CSRF 攻擊](https://learn.microsoft.com/zh-tw/aspnet/core/security/anti-request-forgery)
- [Microsoft Learn：稽核套件的已知弱點](https://learn.microsoft.com/zh-tw/nuget/concepts/auditing-packages)
- [GitHub Advisory：CVE-2026-128145](https://github.com/advisories/GHSA-jhxf-6qff-p2jg)（英文）
- [OWASP API Security：API1:2023 Broken Object Level Authorization](https://owasp.org/API-Security/editions/2023/en/0xa1-broken-object-level-authorization/)（英文）

以上連結皆於 2026-12-31 實際開啟確認。文中寫「實測」的行為，以及 policy 名稱打錯、不存在的網址回 401、`AllowAnyOrigin` 加 `AllowCredentials` 的例外，都在 repo 外的暫存專案（.NET 11）執行確認過。登入服務、`Authority`、User Secrets、Key Vault、受控識別、HTTPS 設定與 Data Protection 的金鑰共用沒有實際執行，依官方文件整理。

### 執行範例

這個資料夾是一個 Web 專案，範例程式放在 [`Program.cs`](Program.cs)。第一次建置時會從 NuGet 下載套件。它只在 `127.0.0.1` 開一個由系統挑選的連接埠，金鑰每次隨機產生，跑完會自己結束，不連外也不留下檔案。

```
cd 07-advanced-topics/45-authentication-and-authorization
dotnet run
```

---

[← 上一章](../44-aspnet-core-web-api/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../46-ef-core/README.zh-TW.md)
