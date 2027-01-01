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
