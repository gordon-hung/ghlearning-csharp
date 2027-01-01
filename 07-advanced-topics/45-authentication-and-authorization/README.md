# Chapter 45: Authentication and authorization: who you are and what you can do

English ｜ [繁體中文](README.zh-TW.md)

Anyone can call the API of [Chapter 44](../44-aspnet-core-web-api/README.md). This chapter adds two checks to it: **authentication** establishes who you are, and **authorization** decides what you can do. The example signs in with JWTs and decides by role, by claim and by "is this your order?", and then looks at how to handle secrets, CORS, Data Protection and passwords.

Background: [Chapter 44 ASP.NET Core web APIs](../44-aspnet-core-web-api/README.md) (middleware order), [Chapter 43 The Generic Host](../43-generic-host/README.md) (configuration sources).

### At a glance

- A failed authentication is 401 (we don't know who you are); a failed authorization is 403 (we know, but you may not)
- Anyone can read the contents of a JWT; the signature only guarantees nobody changed them, so never put passwords or personal data inside
- Use a fallback policy so that **endpoints without a rule require sign-in**, and write `AllowAnonymous()` only where access is public
- "May you view orders?" and "may you view **this** order?" are different questions; the second needs resource-based authorization
- Keep secrets out of Git: User Secrets for development, a key vault service for production
- CORS only controls whether web pages in a browser can read a response; it doesn't replace authorization

### Concepts

**Analogy:** authentication is showing your ID at a hotel's front desk and getting a key card. The card (the token) has your name, room number and check-out time on it. Anyone who picks it up can read it, but can't alter it, because it carries the hotel's anti-forgery mark (the signature). Authorization is each door deciding for itself: the gym checks that you're a guest, the suite checks the room number. If someone else takes your card the doors still open, so its lifetime should be short, and you shouldn't leave it lying around.

#### JWT bearer authentication

A JWT (JSON Web Token) has three parts separated by `.`: header, payload and signature. The first two are only encoded; section 1 of the example reads the payload without any key. Each item in the payload is a **claim**, such as `sub` (the user), `iss` (who issued it), `aud` (who it's for) and `exp` (when it expires).

The client sends it in an `Authorization: Bearer ...` header. The server checks the signature, issuer, audience and expiry, and only if all pass does it trust the claims and put them in `HttpContext.User` (an endpoint can receive it as a `ClaimsPrincipal` parameter). Section 2 tries an expired token, one for another API and one that was altered; all three get 401.

- **Don't issue your own tokens in production.** The official advice is to use a sign-in service that follows the OpenID Connect or OAuth standards, such as Microsoft Entra ID or Keycloak. The API then only needs `Authority` (the service's URL) and `Audience`, and downloads the public keys by itself. The example issues its own so that it can run without connecting anywhere.
- **For test tokens during development**, use `dotnet user-jwts create`.
- **A clock difference of 5 minutes is allowed by default** (`ClockSkew`). In testing, a token that had expired 1 minute ago still passed, and one that had expired 6 minutes ago was rejected.
- **Claim names get changed**: by default `sub` and `role` are replaced by long names in URL form. The example sets `MapInboundClaims = false` to keep them, and then also needs `RoleClaimType = "role"`; without it `RequireRole` never passes (403 in testing).
- **An issued token is hard to take back**: it's valid until it expires. So keep access tokens short-lived and use the sign-in service's refresh tokens to get new ones.

Websites in a browser often use **cookie** authentication. The browser sends cookies automatically, so you don't have to store a token yourself, but for the same reason you must guard against CSRF: another website can make the user's browser send a request without the user knowing. A JWT in a header doesn't have this problem, because browsers don't add it automatically.

#### Authorization: start by denying

An endpoint without any authorization rule is **public by default**, so forgetting a rule means leaving it open. `SetFallbackPolicy` reverses that: endpoints with nothing written require sign-in, and public ones say `AllowAnonymous()`. `/me` in the example has no rule, and gives 401 without a token. Once it's set, URLs that don't exist also give 401 rather than 404 to people who aren't signed in.

`AllowAnonymous()` beats everything else: in testing, putting it on a group disabled `RequireAuthorization()` on the endpoints inside.

From simple to complex, a rule can be:

| Rule | Good for |
| --- | --- |
| `RequireAuthorization()` | signed in is enough |
| `RequireRole("manager")` | by role, when roles are few and fixed |
| `RequireClaim("employee_id")` | must have a claim; you can also list the allowed values |
| a named policy | combining conditions under a meaningful name, such as `"ManageMenu"` |
| a custom `IAuthorizationRequirement` and handler | when you need to calculate, look something up, or see which item it is |

- **All conditions in one policy must be met.** `temp` in the example has the `manager` role but no employee ID, so it gets 403.
- **When one requirement has several handlers, one agreeing is enough.** An order in the example can be viewed by its owner or by a manager. A handler that doesn't agree should do nothing; calling `context.Fail()` makes the check fail even if others agree.
- **Let a policy say what can be done, not who**: endpoints use `"ManageMenu"`, and a change of rule happens in one place.
- **A misspelled policy name** isn't noticed at startup; the caller gets a 500.

#### Resource-based authorization: is this one yours?

Rules on an endpoint run **before** the data is read, so they don't know whose order it is. If you only check for sign-in, `amy` can change the 1 in the URL to 2 and see `bob`'s order. This flaw is called IDOR, and it's first on OWASP's list of API security risks (broken object level authorization).

The way to do it is to read the data first and then call `IAuthorizationService.AuthorizeAsync(user, order, "ReadOrder")`. For someone else's order the example returns 404 rather than 403, so it doesn't reveal that number 2 exists; the official documentation also says this is allowed. For lists it's simpler still: put "belongs to this user" in the query.

Always read who the user is from the token; never trust a `userId` in the URL or the JSON.

#### Where secrets go

A secret that reaches Git is as good as public. Deleting it leaves it in the history, so the only fix is to replace it.

| Place | Used for | Note |
| --- | --- | --- |
| User Secrets (`dotnet user-secrets`) | development on your own computer | stored in your user folder, so it doesn't reach Git, but it's **not encrypted** |
| Environment variables | supplied by the platform at deployment | usually plain text; other programs on the machine or error reports may see them |
| A key vault service (such as Azure Key Vault) | production | access control, access logs and easy rotation |

The best secret is one you don't need: in the cloud, a managed identity means the program stores no password at all. All three are ordinary configuration sources, so the code that reads them doesn't change.

#### Data Protection and password hashing

Three techniques look alike but have different purposes:

| Technique | Can it be reversed | Used for |
| --- | --- | --- |
| Signing (JWT) | the contents were readable all along | proving who issued it and that it wasn't changed |
| Encryption (Data Protection) | yes, with the key | data you create and read back yourself, such as cookies and unsubscribe links |
| Hashing (passwords) | no | when you only compare and never need the original |

**Data Protection** is the encryption built into ASP.NET Core. It creates, stores and rotates the keys, so you don't choose algorithms yourself. `CreateProtector("purpose")` keeps purposes apart: the example can't use unsubscribe data to reset a password. When you deploy to containers or several machines, **store the keys somewhere shared**, or everyone is signed out after a restart or on another machine. The example keeps its keys in memory so as not to leave files on your computer.

**Passwords** need a dedicated slow hash. `PasswordHasher<T>` mixes in a different random value each time, so the same password gives different results and can only be compared with `VerifyHashedPassword`. Don't use SHA-256: it's so fast that attackers can try huge numbers of guesses. When you need registration, sign-in, forgotten passwords and the rest, use ASP.NET Core Identity or an external sign-in service rather than building your own.

#### HTTPS and CORS

**HTTPS**: whoever holds a bearer token can use it, so sending one over HTTP makes it public. Websites add `UseHttpsRedirection()` and `UseHsts()`. For services that only offer an API, the official advice is not to accept HTTP at all, because the token has already been sent once in plain text before the redirect. The example uses HTTP on the local machine only, for simplicity.

**CORS** decides whether JavaScript on another website can read your responses, and it's the browser that enforces it. In section 5 of the example, the site that isn't on the list still receives 200 and the full content; only one header is missing, and that makes the browser keep the content from the page. `curl` and other programs aren't affected. So:

- CORS doesn't stop attackers from calling the API directly; authorization is what protects the data.
- List your own front-end addresses with `WithOrigins(...)`, without a trailing slash (with one, nothing matched in testing).
- `AllowAnyOrigin()` with `AllowCredentials()` throws an exception. Don't get around it with `SetIsOriginAllowed(_ => true)`: in testing that let every site in, which lets any website read data as the signed-in user.

#### Known vulnerabilities in packages

Security includes the packages you use, and **the packages they depend on**. `dotnet restore` checks and warns (NU1901–NU1904), and you can run `dotnet list package --vulnerable --include-transitive`. This chapter ran into one: `Microsoft.Bcl.Cryptography` 10.0.2, used indirectly by `JwtBearer` 11.0.1, has a high-severity denial-of-service vulnerability (CVE-2026-128145). Referencing the fixed 11.0.1 directly in the project file made the warning go away. Don't silence this kind of warning with `NoWarn`. [Chapter 53](../53-nuget-and-dependencies/README.md) shows how to find who brought a package in, and the other ways to fix it.

### Example code

Besides `JwtBearer`, `45-authentication-and-authorization.csproj` directly references the fixed version of `Microsoft.Bcl.Cryptography`, for the reason given above.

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

Output:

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

What the output shows, section by section:

- **Section 1**: the payload of `amy`'s token, read without a key.
- **Section 2**: the public menu works without a token; `/me` needs one. Expired, issued for another API, and altered tokens all get 401, with the reason in the `WWW-Authenticate` header.
- **Section 3**: `amy` isn't a manager and `temp` has no employee ID, so both get 403; `boss` meets both conditions and gets 204.
- **Section 4**: `amy` can see the order that belongs to `amy` but gets 404 for `bob`'s; the manager can see it.
- **Section 5**: both origins get the content; only the listed one is allowed to be read by a browser.
- **Section 6**: the protected text doesn't contain the original; unprotecting it for another purpose, or after it expires, throws `CryptographicException`.
- **Section 7**: two hashes of the same password differ, yet the right password verifies and the wrong one fails.

The times in the JWT differ on every run, so the example replaces them with fixed text. These 401 responses include the reason, which helps with debugging; set `IncludeErrorDetails = false` if outsiders shouldn't see it.

### Common mistakes

- **Writing secrets in code or `appsettings.json`**: one that has been committed must be replaced, not just deleted.
- **Putting `UseAuthorization` before `UseAuthentication`**: permissions are checked before anyone knows who it is.
- **Checking only for sign-in, not whose data it is**: see "Resource-based authorization".
- **Only hiding the button in the front end**: the API can still be called directly, so the server must check the rule.
- **Turning checks off to get a token accepted**: `ValidateIssuer = false` and `ValidateAudience = false` accept tokens meant for other systems. Read the reason in the `WWW-Authenticate` header first.
- **Checking a scope with `RequireClaim("scope", "menu.write")`**: OAuth's `scope` is often one string separated by spaces, such as `"menu.read menu.write"`, so a direct comparison doesn't match (403 in testing). Split it first.
- **Writing tokens or passwords to the log**: many people can usually read the logs.
- **Calling an API with an ID token**: an ID token tells the website that signed you in who you are; an API needs an access token.

Permission rules are well suited to integration tests (see [Chapter 51](../51-integration-testing/README.md)): for each endpoint, test at least "not signed in", "signed in without permission" and "someone else's data".

### Sources and further reading

- [Microsoft Learn: ASP.NET Core security](https://learn.microsoft.com/aspnet/core/security/)
- [Microsoft Learn: Configure JWT bearer authentication](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication) (kinds of token, 401 and 403, not issuing your own)
- [Microsoft Learn: Generate tokens with dotnet user-jwts](https://learn.microsoft.com/aspnet/core/security/authentication/jwt-authn)
- [Microsoft Learn: Authentication and authorization in Minimal APIs](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/security)
- [Microsoft Learn: Policy-based authorization](https://learn.microsoft.com/aspnet/core/security/authorization/policies) (fallback policy, handlers), [Roles](https://learn.microsoft.com/aspnet/core/security/authorization/roles), [Claims](https://learn.microsoft.com/aspnet/core/security/authorization/claims)
- [Microsoft Learn: Resource-based authorization](https://learn.microsoft.com/aspnet/core/security/authorization/resource-based)
- [Microsoft Learn: Safe storage of app secrets in development](https://learn.microsoft.com/aspnet/core/security/app-secrets), [Azure Key Vault configuration provider](https://learn.microsoft.com/aspnet/core/security/key-vault-configuration)
- [Microsoft Learn: Data Protection introduction](https://learn.microsoft.com/aspnet/core/security/data-protection/introduction), [Configuration (where keys are stored)](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview)
- [Microsoft Learn: Enforce HTTPS](https://learn.microsoft.com/aspnet/core/security/enforcing-ssl), [CORS](https://learn.microsoft.com/aspnet/core/security/cors), [Prevent CSRF attacks](https://learn.microsoft.com/aspnet/core/security/anti-request-forgery)
- [Microsoft Learn: Auditing package dependencies for vulnerabilities](https://learn.microsoft.com/nuget/concepts/auditing-packages)
- [GitHub Advisory: CVE-2026-128145](https://github.com/advisories/GHSA-jhxf-6qff-p2jg)
- [OWASP API Security: API1:2023 Broken Object Level Authorization](https://owasp.org/API-Security/editions/2023/en/0xa1-broken-object-level-authorization/)

All links were opened and checked on 2026-12-31. The behavior described as tested, along with the misspelled policy name, 401 for URLs that don't exist and the exception for `AllowAnyOrigin` with `AllowCredentials`, was confirmed by running a scratch project (.NET 11) outside the repository. Sign-in services, `Authority`, User Secrets, Key Vault, managed identities, the HTTPS settings and sharing Data Protection keys weren't run; those parts follow the official documentation.

### Run the example

This folder is a web project; the example code is in [`Program.cs`](Program.cs). The first build downloads packages from NuGet. It only listens on `127.0.0.1`, on a port chosen by the system, generates its key at random each time, and ends by itself without connecting anywhere or leaving files behind.

```
cd 07-advanced-topics/45-authentication-and-authorization
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../44-aspnet-core-web-api/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../46-ef-core/README.md)
