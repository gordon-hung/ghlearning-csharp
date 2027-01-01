# 第 46 章：EF Core 資料存取：追蹤、N+1、交易與並行衝突

[English](README.md) ｜ 繁體中文

Entity Framework Core（EF Core）讓你用 C# 物件和 LINQ 讀寫資料庫，不必自己寫大部分的 SQL。它很好上手，也因此容易忘記每一行 LINQ 背後都是一趟資料庫往返。這一章用 SQLite 的記憶體資料庫，把 EF Core 實際送出的 SQL 印出來，看懂它什麼時候查詢、查了什麼，以及兩個人同時修改時會發生什麼事。

前置知識：[第 25 章 LINQ 深入](../../04-linq/25-linq-in-depth/README.zh-TW.md)、[第 27 章 非同步進階](../../05-asynchronous-programming/27-advanced-async/README.zh-TW.md)、[第 33 章 表達式樹](../33-expression-trees/README.zh-TW.md)（`IQueryable<T>` 怎麼變成 SQL）。`DbContext` 的生命週期會用到[第 43 章 Generic Host](../43-generic-host/README.zh-TW.md)。

### 重點摘要

- `DbContext` 是一次工作的範圍：短命、用完就丟，不能同時給兩個執行緒用
- 查出來的物件預設會被**追蹤**，改屬性再 `SaveChangesAsync()` 就會更新；只讀不改時用 `AsNoTracking()`
- **N+1**：在迴圈裡查關聯資料，N 筆就多 N 句 SQL；改用 `Include` 或投影，一句就好
- 用 `Select` 只取需要的欄位；`AsEnumerable()`、`ToList()` 之後的篩選是在記憶體裡做的
- 一次 `SaveChanges` 本身就是一個交易；跨多次 `SaveChanges` 才需要自己開交易
- **並行權杖**（concurrency token）讓 EF Core 發現「讀取之後被別人改過」，丟出 `DbUpdateConcurrencyException`，而不是默默蓋掉
- `ExecuteUpdateAsync` 用一句 SQL 更新很多筆，但不經過追蹤，也不檢查並行權杖

### 觀念講解

**比喻：** 把 `DbContext` 想成去倉庫辦事時帶的購物籃和筆記本。你從倉庫（資料庫）拿出來的東西都記在筆記本上（追蹤），改了什麼也記下來，最後到櫃台一次結清（`SaveChanges`）。只是看看不買，就不用記（`AsNoTracking`）。要買十樣東西，拿一張清單去一次就好；每想到一樣就跑一趟倉庫，就是 N+1。並行權杖則像商品上的版本標籤：結帳時標籤和你記的不一樣，表示有人動過，櫃台會請你重看一次。

#### 模型與 `DbContext`

`Customer`、`Order`、`Product` 是普通的類別，稱為**實體**（entity），一個物件對應一列資料。`ShopContext` 繼承 `DbContext`，每個 `DbSet<T>` 對應一張資料表。名為 `Id` 的屬性依慣例是主鍵，`Order.CustomerId` 依慣例是外鍵，其他規則寫在 `OnModelCreating`：Email 不可重複，`Product.Version` 是並行權杖。

範例用 `EnsureCreatedAsync()` 依模型直接建立資料表，適合示範和測試。它不會更新已經存在的資料庫，正式專案要用 **migrations**，把每次的結構變更記成程式碼，跟著版本控制走。

#### `DbContext` 的生命週期

一個 `DbContext` 對應一次「工作單位」，例如一個 HTTP 請求。實務上不自己 `new`，而是登記到容器：

- `AddDbContext<ShopContext>(...)` 登記為 `Scoped`，ASP.NET Core 每個請求一個
- 背景服務等 `Singleton` 不能直接注入它（見[第 43 章](../43-generic-host/README.zh-TW.md)），可以自己開 scope，或用 `AddDbContextFactory<ShopContext>(...)` 登記工廠，注入 `IDbContextFactory<ShopContext>`，要用時才建立並自己釋放

`DbContext` 不是執行緒安全的。用同一個 `DbContext` 以 `Task.WhenAll` 同時跑兩個查詢是不行的，每個並行的工作要有自己的 `DbContext`。

#### 變更追蹤

追蹤查詢會替每個物件留一份原始值。`SaveChangesAsync()` 比對兩者，只更新有變的欄位：範例只改了 `Price`，送出的 `UPDATE` 就只有 `Price`。所以查出來之後改屬性就好，不用再呼叫 `Update()`；`Update()` 反而會把所有欄位都標成已修改。

| | 追蹤（預設） | `AsNoTracking()` |
| --- | --- | --- |
| 改屬性後 `SaveChanges` | 會寫入 | 不會寫入，也沒有錯誤 |
| 同一筆資料查兩次 | 同一個物件，保留第一次的內容 | 各自是新物件 |
| 額外成本 | 要保存原始值與比對 | 沒有 |
| 適合 | 讀出來要改 | 只顯示、輸出成 JSON |

第二列有個容易忽略的影響：同一個 `DbContext` 裡，資料庫已經被別人改了，再查一次追蹤中的物件，拿到的還是舊的內容。這也是 `DbContext` 要短命的原因。

#### N+1 查詢

範例要列出每位顧客的訂單總額。先查顧客（1 句），再於迴圈裡替每位查訂單（N 句），3 位顧客就送出 4 句；1,000 位就是 1,001 句。開發時資料少，看不出來，上線後才變慢。

| 寫法 | SQL 句數 | 載入的資料 |
| --- | --- | --- |
| 迴圈裡查詢 | 1 + N | 每位顧客往返一次 |
| `Include(c => c.Orders)` | 1 | 顧客與訂單的所有欄位 |
| 投影 `Select(c => new { c.Name, Total = ... })` | 1 | 只有名字和總額，加總由資料庫做 |

需要完整的關聯物件來修改時用 `Include`，只是要顯示就用投影。N+1 也常藏在**延遲載入**（lazy loading）裡：讀取導覽屬性時自動去查資料庫，程式碼完全看不出來。它預設關閉，官方建議避免使用。

`Include` 沒有寫的導覽屬性不會自動載入，拿到的是空清單，不是錯誤。

同時 `Include` 兩個同層的集合，結果會是兩邊的乘積：10 筆訂單和 10 個地址會傳回 100 列。這種情況加上 `AsSplitQuery()`，每個集合改用一句 SQL。代價是幾句 SQL 之間資料可能被改掉；EF Core 11 起發現結果對不起來時會丟出例外，以前則是默默給你空的集合。

#### 查詢在哪裡執行

`IQueryable<T>` 只是在組查詢，直到 `ToListAsync()`、`SingleAsync()`、`CountAsync()` 或 `await foreach` 才送出 SQL。範例第 3 段印出兩種寫法的差別：

- `Where(...).Select(p => p.Name).ToListAsync()`：SQL 有 `WHERE`，而且只取 `Name`
- `AsEnumerable().Where(...)`：SQL 沒有 `WHERE`，整張表的所有欄位先傳回來，再於記憶體裡篩選

自己寫的 C# 方法沒辦法翻譯成 SQL，放進 `Where` 會在執行時丟出 `InvalidOperationException`。把條件直接寫在 Lambda 裡，或先在資料庫把範圍縮小再到記憶體處理。

想知道 EF Core 送了什麼，除了像範例寫攔截器（interceptor），平常可以用 `query.ToQueryString()`，或設定 `LogTo(Console.WriteLine)`。

#### 批次更新：`ExecuteUpdateAsync`

「全部商品漲 10 元」如果先全部載入再改，會搬動大量資料。`ExecuteUpdateAsync` 和 `ExecuteDeleteAsync` 直接在資料庫執行一句 `UPDATE` 或 `DELETE`，並回傳影響的筆數。要記得三件事：

- **立刻執行**，不等 `SaveChanges`
- **不更新已經載入的物件**：範例裡資料庫是 90，先前載入的物件還是 80
- **不檢查並行權杖**，需要的話自己寫在 `Where` 裡

#### 交易

一次 `SaveChangesAsync()` 裡的所有變更，要嘛全部成功，要嘛全部取消。範例一次新增兩位顧客，第二位的 Email 重複，第一位也沒有寫入。所以大多數情況**把變更集中在一次 `SaveChanges`** 就好，不用自己開交易。

需要跨越多次 `SaveChanges`，或混用 `ExecuteUpdate` 時，才用 `BeginTransactionAsync()`。範例的 `PlaceOrderAsync` 為了示範，故意分兩次存檔：先存訂單，再扣庫存。庫存不足丟出例外時，因為沒走到 `CommitAsync()`，離開 `await using` 就自動復原，已經存進去的訂單也一起取消。

#### 並行衝突

Alice 和 Bob 同時看到庫存 10。Alice 賣出 3 杯寫入 7，Bob 賣出 2 杯寫入 8，Alice 的修改就不見了，這叫**更新遺失**（lost update）。

EF Core 採用**樂觀並行控制**（optimistic concurrency）：不先鎖住資料，存檔時才檢查。`Version` 設成並行權杖後，`UPDATE` 會多一個條件 `WHERE "Id" = … AND "Version" = 讀取時的值`。Alice 存檔後 `Version` 已經改變，Bob 的 `UPDATE` 更新到 0 筆，EF Core 就丟出 `DbUpdateConcurrencyException`。

接住之後怎麼做，取決於情境：

- **重新載入再重做**（範例的做法）：`ReloadAsync()` 取得最新值，重新扣一次。適合規則明確的自動處理，要限制重試次數
- **請使用者決定**：顯示最新的內容，讓使用者重新確認。適合編輯表單

SQL Server 有 `rowversion` 型別，標記 `[Timestamp]` 後由資料庫自動更新。SQLite 沒有，所以範例由程式自己把 `Version` 加 1；忘了加，就等於沒有保護。

像扣庫存這種簡單的規則，也可以把條件寫進一句 `UPDATE`，由資料庫保證不會扣成負數：

```csharp
int rows = await db.Products
    .Where(p => p.Id == id && p.Stock >= quantity)
    .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock - quantity));
// rows 是 0，表示庫存不足或沒有這項商品
```

#### 和架構章節的關係

[第 16 章 Clean Architecture](../../02-fundamentals/16-clean-architecture/README.zh-TW.md) 把資料存取藏在介面後面，[第 18 章 Vertical Slice](../../02-fundamentals/18-vertical-slice-architecture/README.zh-TW.md) 則讓切片直接用 `DbContext`。`DbContext` 本身已經有「收集變更、一次存檔」的功能，再包一層通用的 repository 之前，先想清楚它解決了什麼問題，也要小心別讓 `Include`、投影這些功能用不到。

### 範例程式

資料庫在記憶體裡，每次執行都從同樣的資料開始。`SqlRecorder` 是攔截器，只負責記下 SQL。

```csharp
using System.Data.Common;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;

// SQLite 的記憶體資料庫：連線開著就在，關掉就消失，不用安裝任何資料庫
using var connection = new SqliteConnection("Data Source=:memory:");
connection.Open();
var sql = new SqlRecorder();                                       // 記下 EF Core 送出的每一句 SQL
DbContextOptions<ShopContext> options = new DbContextOptionsBuilder<ShopContext>()
    .UseSqlite(connection)
    .AddInterceptors(sql)
    .Options;

await using (var db = new ShopContext(options))
{
    await db.Database.EnsureCreatedAsync();                        // 依模型建立資料表（正式專案用 migrations）
    db.Products.AddRange(
        new Product { Name = "拿鐵", Price = 120, Stock = 10 },
        new Product { Name = "美式", Price = 80, Stock = 10 });
    db.Customers.AddRange(
        NewCustomer("小明", "ming@example.com", 120, 80, 200),
        NewCustomer("小華", "hua@example.com", 80),
        NewCustomer("小美", "mei@example.com", 200, 120));
    await db.SaveChangesAsync();
}

// ==== 1. 變更追蹤 ====
Console.WriteLine("== 1. 變更追蹤 ==");
await using (var db = new ShopContext(options))
{
    Product latte = await db.Products.SingleAsync(p => p.Name == "拿鐵");
    latte.Price += 10;                                             // 只改屬性，不用呼叫 Update
    Console.WriteLine($"改完屬性：{db.Entry(latte).State}");
    sql.Clear();
    await db.SaveChangesAsync();
    Console.WriteLine($"SaveChanges 送出：{sql.Last}");

    Product again = await db.Products.SingleAsync(p => p.Name == "拿鐵");
    Product untracked = await db.Products.AsNoTracking().SingleAsync(p => p.Name == "拿鐵");
    Console.WriteLine($"再查一次是同一個物件：{ReferenceEquals(latte, again)}，"
        + $"AsNoTracking 是同一個物件：{ReferenceEquals(latte, untracked)}");
    untracked.Stock = 999;
    Console.WriteLine($"修改沒有追蹤的物件，SaveChanges 寫入 {await db.SaveChangesAsync()} 筆");
}

// ==== 2. N+1 查詢 ====
Console.WriteLine();
Console.WriteLine("== 2. N+1 查詢 ==");
await using (var db = new ShopContext(options))
{
    sql.Clear();
    List<Customer> customers = await db.Customers.AsNoTracking().ToListAsync();
    foreach (Customer customer in customers)
    {
        int total = await db.Orders.Where(o => o.CustomerId == customer.Id).SumAsync(o => o.Amount); // 每位顧客多查一次
    }
    Console.WriteLine($"迴圈裡逐一查詢：{customers.Count} 位顧客，送出 {sql.Count} 句 SQL");

    sql.Clear();
    customers = await db.Customers.AsNoTracking().Include(c => c.Orders).ToListAsync();
    Console.WriteLine($"Include：送出 {sql.Count} 句 SQL，載入 {customers.Sum(c => c.Orders.Count)} 筆訂單的所有欄位");

    sql.Clear();
    var totals = await db.Customers
        .OrderBy(c => c.Id)
        .Select(c => new { c.Name, Total = c.Orders.Sum(o => o.Amount) })
        .ToListAsync();
    Console.WriteLine($"投影：送出 {sql.Count} 句 SQL，{string.Join("、", totals.Select(t => $"{t.Name} {t.Total}"))}");
}

// ==== 3. 查詢在哪裡執行 ====
Console.WriteLine();
Console.WriteLine("== 3. 查詢在哪裡執行 ==");
await using (var db = new ShopContext(options))
{
    sql.Clear();
    _ = await db.Products.AsNoTracking().Where(p => p.Price > 100).Select(p => p.Name).ToListAsync();
    Console.WriteLine($"資料庫篩選：{sql.Last}");

    sql.Clear();
    _ = db.Products.AsNoTracking().AsEnumerable().Where(p => p.Price > 100).Select(p => p.Name).ToList();
    Console.WriteLine($"AsEnumerable 之後才篩選：{sql.Last}");

    try
    {
        _ = await db.Products.Where(p => p.IsExpensive()).ToListAsync();
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine($"呼叫自己的方法：{ex.GetType().Name}，無法翻譯成 SQL");
    }
}

// ==== 4. 批次更新 ====
Console.WriteLine();
Console.WriteLine("== 4. ExecuteUpdate ==");
await using (var db = new ShopContext(options))
{
    Product americano = await db.Products.SingleAsync(p => p.Name == "美式");
    sql.Clear();
    int rows = await db.Products.ExecuteUpdateAsync(s => s.SetProperty(p => p.Price, p => p.Price + 10));
    Console.WriteLine($"更新 {rows} 筆：{sql.Last}");
    int stored = await db.Products.Where(p => p.Name == "美式").Select(p => p.Price).SingleAsync();
    Console.WriteLine($"資料庫是 {stored}，先前載入的物件還是 {americano.Price}");
}

// ==== 5. 交易 ====
Console.WriteLine();
Console.WriteLine("== 5. 交易 ==");
await using (var db = new ShopContext(options))
{
    db.Customers.Add(NewCustomer("小強", "qiang@example.com"));
    db.Customers.Add(NewCustomer("冒牌小明", "ming@example.com"));  // Email 重複，違反唯一索引
    try
    {
        await db.SaveChangesAsync();
    }
    catch (DbUpdateException ex)
    {
        Console.WriteLine($"SaveChanges 失敗：{ex.InnerException?.Message}");
    }
}
await using (var db = new ShopContext(options))
{
    Console.WriteLine($"一次 SaveChanges 全部成功或全部取消：顧客還是 {await db.Customers.CountAsync()} 位");
}

foreach (int quantity in new[] { 2, 99 })
{
    await using var db = new ShopContext(options);
    try
    {
        await PlaceOrderAsync(db, customerId: 1, productId: 1, quantity);
        Console.WriteLine($"買 {quantity} 杯拿鐵：成功");
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine($"買 {quantity} 杯拿鐵：{ex.Message}，整筆復原");
    }
    await using var check = new ShopContext(options);
    Console.WriteLine($"  訂單 {await check.Orders.CountAsync()} 筆，拿鐵庫存 {(await check.Products.FindAsync(1))!.Stock}");
}

// ==== 6. 並行衝突 ====
Console.WriteLine();
Console.WriteLine("== 6. 並行衝突 ==");
await using (var alice = new ShopContext(options))
await using (var bob = new ShopContext(options))
{
    Product seenByAlice = await alice.Products.SingleAsync(p => p.Id == 2);
    Product seenByBob = await bob.Products.SingleAsync(p => p.Id == 2);
    Console.WriteLine($"兩人都看到庫存 {seenByAlice.Stock}");

    seenByAlice.Take(3);
    await alice.SaveChangesAsync();
    Console.WriteLine($"Alice 賣出 3 杯，庫存 {seenByAlice.Stock}");

    seenByBob.Take(2);
    sql.Clear();
    try
    {
        await bob.SaveChangesAsync();
    }
    catch (DbUpdateConcurrencyException ex)
    {
        Console.WriteLine($"Bob 送出：{sql.Last}");
        Console.WriteLine("Bob 的 Version 是舊的，更新 0 筆，丟出 DbUpdateConcurrencyException");
        EntityEntry entry = ex.Entries.Single();
        await entry.ReloadAsync();                                 // 放棄自己的修改，改用資料庫的最新值
        seenByBob.Take(2);                                         // 依最新值重做一次
        await bob.SaveChangesAsync();
        Console.WriteLine($"Bob 重新載入後再賣出 2 杯，庫存 {seenByBob.Stock}");
    }
}

static Customer NewCustomer(string name, string email, params int[] amounts) => new()
{
    Name = name,
    Email = email,
    Orders = [.. amounts.Select(a => new Order { Amount = a })],
};

// 兩次 SaveChanges 要一起成功或一起取消，所以自己開交易
static async Task PlaceOrderAsync(ShopContext db, int customerId, int productId, int quantity)
{
    await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync();
    Product product = await db.Products.SingleAsync(p => p.Id == productId);
    db.Orders.Add(new Order { CustomerId = customerId, Amount = product.Price * quantity });
    await db.SaveChangesAsync();                                   // 訂單已寫入，但還沒確認

    product.Take(quantity);                                        // 庫存不夠會丟出例外
    await db.SaveChangesAsync();
    await transaction.CommitAsync();                               // 沒走到這裡，離開 await using 時就會復原
}

class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>().HasIndex(c => c.Email).IsUnique();
        modelBuilder.Entity<Product>().Property(p => p.Version).IsConcurrencyToken();
    }
}

class Customer
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Email { get; set; }
    public List<Order> Orders { get; set; } = [];
}

class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int Amount { get; set; }
}

class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int Price { get; set; }
    public int Stock { get; set; }
    public int Version { get; set; }                               // 並行權杖：每次改庫存就加 1

    public bool IsExpensive() => Price > 100;

    public void Take(int quantity)
    {
        if (quantity > Stock)
        {
            throw new InvalidOperationException($"庫存只剩 {Stock}，不夠 {quantity}");
        }
        Stock -= quantity;
        Version++;
    }
}

// 攔截器：EF Core 執行 SQL 之前會呼叫，這裡只記錄，不改內容
partial class SqlRecorder : DbCommandInterceptor
{
    private readonly List<string> _commands = [];

    public int Count => _commands.Count;
    public string Last => _commands[^1];
    public void Clear() => _commands.Clear();

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Record(command);
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Record(command);
        return ValueTask.FromResult(result);
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Record(command);
        return ValueTask.FromResult(result);
    }

    private void Record(DbCommand command) => _commands.Add(Whitespace().Replace(command.CommandText, " ").Trim());

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
```

執行結果：

```
== 1. 變更追蹤 ==
改完屬性：Modified
SaveChanges 送出：UPDATE "Products" SET "Price" = @p0 WHERE "Id" = @p1 AND "Version" = @p2 RETURNING 1;
再查一次是同一個物件：True，AsNoTracking 是同一個物件：False
修改沒有追蹤的物件，SaveChanges 寫入 0 筆

== 2. N+1 查詢 ==
迴圈裡逐一查詢：3 位顧客，送出 4 句 SQL
Include：送出 1 句 SQL，載入 6 筆訂單的所有欄位
投影：送出 1 句 SQL，小明 400、小華 80、小美 320

== 3. 查詢在哪裡執行 ==
資料庫篩選：SELECT "p"."Name" FROM "Products" AS "p" WHERE "p"."Price" > 100
AsEnumerable 之後才篩選：SELECT "p"."Id", "p"."Name", "p"."Price", "p"."Stock", "p"."Version" FROM "Products" AS "p"
呼叫自己的方法：InvalidOperationException，無法翻譯成 SQL

== 4. ExecuteUpdate ==
更新 2 筆：UPDATE "Products" AS "p" SET "Price" = "p"."Price" + 10
資料庫是 90，先前載入的物件還是 80

== 5. 交易 ==
SaveChanges 失敗：SQLite Error 19: 'UNIQUE constraint failed: Customers.Email'.
一次 SaveChanges 全部成功或全部取消：顧客還是 3 位
買 2 杯拿鐵：成功
  訂單 7 筆，拿鐵庫存 8
買 99 杯拿鐵：庫存只剩 8，不夠 99，整筆復原
  訂單 7 筆，拿鐵庫存 8

== 6. 並行衝突 ==
兩人都看到庫存 10
Alice 賣出 3 杯，庫存 7
Bob 送出：UPDATE "Products" SET "Stock" = @p0, "Version" = @p1 WHERE "Id" = @p2 AND "Version" = @p3 RETURNING 1;
Bob 的 Version 是舊的，更新 0 筆，丟出 DbUpdateConcurrencyException
Bob 重新載入後再賣出 2 杯，庫存 5
```

SQL 裡的 `RETURNING 1` 是 SQLite 用來回報有沒有更新到資料的寫法，換成別的資料庫，產生的 SQL 會不同。

### 常見錯誤

- **迴圈裡 `await` 查詢**：典型的 N+1。看到 `foreach` 裡有 `db.` 就停下來想一想能不能一次查完。
- **太早 `ToList()` 或 `AsEnumerable()`**：後面的 `Where`、`Count` 都在記憶體裡做，資料庫得先傳回整張表。
- **對 `AsNoTracking()` 的物件改值後存檔**：什麼都不會寫入，也沒有錯誤訊息。
- **把 `DbContext` 放進 `Singleton` 或 `static`**：追蹤的物件越來越多、內容越來越舊，還會被多個執行緒同時使用。
- **漏了 `await`，或用 `Task.WhenAll` 共用同一個 `DbContext`**：會丟出「A second operation was started on this context instance…」的 `InvalidOperationException`，沒被偵測到時資料可能損壞。
- **存檔失敗後繼續用同一個 `DbContext`**：失敗的變更還在追蹤中，下一次 `SaveChanges` 會再試一次並再次失敗。丟掉它，換一個新的。
- **先查「有沒有重複」再新增，就以為不會重複**：兩個請求可能同時查到沒有。真正的保證是資料庫的唯一索引，程式要處理 `DbUpdateException`。
- **用字串拼接 SQL**：`FromSqlRaw("... WHERE Name = '" + name + "'")` 會有 SQL 注入的問題。改用 `FromSql($"... WHERE Name = {name}")`，EF Core 會把插值的部分轉成參數。
- **以為有 `DbUpdateConcurrencyException` 就安全了**：沒有設定並行權杖的實體不會檢查值有沒有被改過，後存的人直接蓋掉前面的人。
- **在開了自動重試（例如 `EnableRetryOnFailure`）時自己開交易**：兩者不能直接混用，要透過 `CreateExecutionStrategy()` 把整個交易包起來重試。
- **用 SQLite 或 InMemory 提供者測試，就以為正式資料庫也沒問題**：不同資料庫的 SQL、型別和限制不一樣，官方也不建議用 InMemory 提供者測試。重要的查詢要對真正使用的資料庫測（單元測試與整合測試的分工，以及用 Testcontainers 對真的 PostgreSQL 測試，見[第 51 章](../51-integration-testing/README.zh-TW.md)）。

### 資料來源與延伸閱讀

- [Microsoft Learn：DbContext 的存留期、設定與初始化](https://learn.microsoft.com/zh-tw/ef/core/dbcontext-configuration/)（生命週期、工廠、執行緒安全）
- [Microsoft Learn：追蹤與 No-Tracking 查詢](https://learn.microsoft.com/zh-tw/ef/core/querying/tracking)
- [Microsoft Learn：有效率的查詢](https://learn.microsoft.com/zh-tw/ef/core/performance/efficient-querying)（N+1、投影、延遲載入的警告）
- [Microsoft Learn：單一查詢與分割查詢](https://learn.microsoft.com/zh-tw/ef/core/querying/single-split-queries)
- [Microsoft Learn：用戶端與伺服器評估](https://learn.microsoft.com/zh-tw/ef/core/querying/client-eval)（無法翻譯的方法）
- [Microsoft Learn：ExecuteUpdate 和 ExecuteDelete](https://learn.microsoft.com/zh-tw/ef/core/saving/execute-insert-update-delete)
- [Microsoft Learn：交易](https://learn.microsoft.com/zh-tw/ef/core/saving/transactions)
- [Microsoft Learn：處理並行存取衝突](https://learn.microsoft.com/zh-tw/ef/core/saving/concurrency)（並行權杖、SQLite 的做法）
- [Microsoft Learn：SQL 查詢](https://learn.microsoft.com/zh-tw/ef/core/querying/sql-queries)（`FromSql` 與參數化）
- [Microsoft Learn：建立和刪除 API](https://learn.microsoft.com/zh-tw/ef/core/managing-schemas/ensure-created)（`EnsureCreated` 與 migrations 的差別）
- [Microsoft Learn：SQLite 資料庫提供者的限制](https://learn.microsoft.com/zh-tw/ef/core/providers/sqlite/limitations)
- [Microsoft Learn：EF Core 11 的重大變更](https://learn.microsoft.com/zh-tw/ef/core/what-is-new/ef-core-11.0/breaking-changes)（分割查詢偵測到並行修改時會丟出例外）
- [Microsoft Learn：使用 EF Core 的測試概觀](https://learn.microsoft.com/zh-tw/ef/core/testing/)

以上連結皆於 2026-12-31 實際開啟確認。追蹤行為、SQL 句數與內容、交易復原和並行衝突，都用範例程式在 EF Core 11.0.1 與 SQLite 上實際執行確認；`IDbContextFactory`、`FromSql`、`AsSplitQuery` 與帶條件的 `ExecuteUpdateAsync` 另以暫存專案執行確認。SQL Server 的 `rowversion`、自動重試，以及分割查詢遇到並行修改的行為依官方文件，沒有實際執行。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。第一次建置時會從 NuGet 下載 `Microsoft.EntityFrameworkCore.Sqlite` 套件（內含 SQLite）；執行時不需要網路，也不用安裝資料庫。

```
cd 07-advanced-topics/46-ef-core
dotnet run
```

---

[← 上一章](../45-authentication-and-authorization/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../47-ihttpclientfactory/README.zh-TW.md)
