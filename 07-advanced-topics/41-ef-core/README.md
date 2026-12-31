# Chapter 41: Data access with EF Core: tracking, N+1, transactions and concurrency conflicts

English ｜ [繁體中文](README.zh-TW.md)

Entity Framework Core (EF Core) lets you read and write a database with C# objects and LINQ, without writing most of the SQL yourself. It's easy to pick up, which also makes it easy to forget that a line of LINQ can be a round trip to the database. This chapter uses an in-memory SQLite database and prints the SQL that EF Core really sends, to show when it queries, what it asks for, and what happens when two people change the same data at once.

Background: [Chapter 21 LINQ in depth](../../04-linq/21-linq-in-depth/README.md), [Chapter 23 Advanced async](../../05-asynchronous-programming/23-advanced-async/README.md), [Chapter 29 Expression trees](../29-expression-trees/README.md) (how an `IQueryable<T>` becomes SQL). The lifetime of a `DbContext` builds on [Chapter 38 The Generic Host](../38-generic-host/README.md).

### At a glance

- A `DbContext` covers one piece of work: short-lived, thrown away afterwards, and never used by two threads at once
- Objects returned by a query are **tracked** by default: change a property, call `SaveChangesAsync()`, and it's updated; use `AsNoTracking()` when you only read
- **N+1**: querying related data inside a loop adds one SQL statement per item; `Include` or a projection needs only one
- Use `Select` to fetch only the columns you need; filters after `AsEnumerable()` or `ToList()` run in memory
- A single `SaveChanges` is already a transaction; open your own only to span several of them
- A **concurrency token** lets EF Core notice that someone changed the row after you read it and throw `DbUpdateConcurrencyException`, instead of silently overwriting it
- `ExecuteUpdateAsync` updates many rows with one SQL statement, but bypasses tracking and doesn't check concurrency tokens

### Concepts

**Analogy:** think of a `DbContext` as the basket and notebook you take to a warehouse. Everything you take out of the warehouse (the database) is written in the notebook (tracking), along with whatever you change, and you settle it all at the counter in one go (`SaveChanges`). If you're only looking, there's nothing to write down (`AsNoTracking`). To get ten items, you go once with a list; walking back to the warehouse each time you think of another item is N+1. A concurrency token is like a version label on the goods: if the label at the counter differs from the one in your notebook, someone has touched it, and you're asked to look again.

#### The model and the `DbContext`

`Customer`, `Order` and `Product` are ordinary classes, called **entities**; one object corresponds to one row. `ShopContext` inherits from `DbContext`, and each `DbSet<T>` corresponds to a table. By convention a property named `Id` is the primary key and `Order.CustomerId` is a foreign key. Other rules go in `OnModelCreating`: emails must be unique, and `Product.Version` is a concurrency token.

The example calls `EnsureCreatedAsync()` to create the tables straight from the model, which suits demos and tests. It doesn't update a database that already exists; real projects use **migrations**, which record each schema change as code kept under version control.

#### The lifetime of a `DbContext`

One `DbContext` matches one unit of work, such as one HTTP request. In practice you register it with the container rather than calling `new`:

- `AddDbContext<ShopContext>(...)` registers it as `Scoped`, so ASP.NET Core creates one per request
- a `Singleton` such as a background service can't take it directly (see [Chapter 38](../38-generic-host/README.md)); open a scope, or register a factory with `AddDbContextFactory<ShopContext>(...)`, inject `IDbContextFactory<ShopContext>`, and create and dispose contexts yourself when you need them

`DbContext` isn't thread-safe. You can't run two queries at once on the same `DbContext` with `Task.WhenAll`; each concurrent operation needs its own.

#### Change tracking

A tracking query keeps a copy of each object's original values. `SaveChangesAsync()` compares the two and updates only the columns that changed: the example changes only `Price`, so the `UPDATE` sets only `Price`. That's why changing a property after a query is enough, with no call to `Update()`; `Update()` would mark every column as modified.

| | Tracking (default) | `AsNoTracking()` |
| --- | --- | --- |
| Change a property, then `SaveChanges` | written | not written, and no error |
| Query the same row twice | the same object, keeping what was read first | a new object each time |
| Extra cost | storing and comparing original values | none |
| Good for | data you'll change | display only, or output as JSON |

The second row has a consequence that's easy to miss: if someone else changes the database, querying a tracked object again on the same `DbContext` still gives you the old contents. That's another reason to keep a `DbContext` short-lived.

#### N+1 queries

The example lists each customer's order total. It first queries the customers (1 statement), then queries the orders of each one inside a loop (N statements), so 3 customers take 4 statements, and 1,000 would take 1,001. With little data during development you won't notice; it gets slow in production.

| Approach | SQL statements | Data loaded |
| --- | --- | --- |
| query inside a loop | 1 + N | one round trip per customer |
| `Include(c => c.Orders)` | 1 | every column of the customers and orders |
| projection `Select(c => new { c.Name, Total = ... })` | 1 | only the name and total, summed by the database |

Use `Include` when you need the whole related objects to change them, and a projection when you only display them. N+1 also hides in **lazy loading**, where reading a navigation property queries the database automatically and nothing in the code shows it. It's off by default, and the official advice is to avoid it.

A navigation property you didn't `Include` isn't loaded for you: you get an empty list, not an error.

Including two collections at the same level returns their product: 10 orders and 10 addresses come back as 100 rows. In that case add `AsSplitQuery()`, which uses one SQL statement per collection. The price is that data can change between the statements; since EF Core 11, results that no longer match up cause an exception, where earlier versions silently gave you an empty collection.

#### Where the query runs

An `IQueryable<T>` only builds a query; the SQL is sent at `ToListAsync()`, `SingleAsync()`, `CountAsync()` or `await foreach`. Part 3 of the example prints the difference between two versions:

- `Where(...).Select(p => p.Name).ToListAsync()`: the SQL has a `WHERE` and fetches only `Name`
- `AsEnumerable().Where(...)`: the SQL has no `WHERE`; every column of the whole table is sent back first and filtered in memory

C# methods you write yourself can't be translated into SQL, and putting one in `Where` throws `InvalidOperationException` at run time. Write the condition directly in the lambda, or narrow the data down in the database first and process the rest in memory.

To see what EF Core sends, you can write an interceptor as the example does, but day to day use `query.ToQueryString()` or configure `LogTo(Console.WriteLine)`.

#### Bulk updates: `ExecuteUpdateAsync`

To raise every price by 10, loading everything and changing it would move a lot of data around. `ExecuteUpdateAsync` and `ExecuteDeleteAsync` run a single `UPDATE` or `DELETE` in the database and return the number of rows affected. Remember three things:

- they **run immediately**, without waiting for `SaveChanges`
- they **don't update objects already loaded**: in the example the database says 90 while the object loaded earlier still says 80
- they **don't check concurrency tokens**; add the condition to `Where` yourself if you need it

#### Transactions

All the changes in one `SaveChangesAsync()` either succeed together or are cancelled together. The example adds two customers at once; the second has a duplicate email, so the first isn't written either. In most cases, then, **putting the changes in a single `SaveChanges`** is enough, with no transaction of your own.

Use `BeginTransactionAsync()` only when you need to span several `SaveChanges` calls or mix in `ExecuteUpdate`. For demonstration, the example's `PlaceOrderAsync` deliberately saves twice: first the order, then the stock. When there isn't enough stock an exception is thrown, `CommitAsync()` is never reached, and leaving the `await using` rolls everything back, including the order already saved.

#### Concurrency conflicts

Alice and Bob both see a stock of 10. Alice sells 3 and writes 7; Bob sells 2 and writes 8, and Alice's change is gone. This is called a **lost update**.

EF Core uses **optimistic concurrency**: it doesn't lock the data up front, but checks when saving. With `Version` as a concurrency token, the `UPDATE` gets an extra condition, `WHERE "Id" = … AND "Version" = <the value that was read>`. After Alice saves, `Version` has changed, so Bob's `UPDATE` affects 0 rows and EF Core throws `DbUpdateConcurrencyException`.

What to do after catching it depends on the situation:

- **Reload and redo** (what the example does): `ReloadAsync()` gets the latest values and the stock is reduced again. This suits automatic processing with clear rules; limit the number of retries
- **Let the user decide**: show the latest contents and ask the user to confirm again. This suits edit forms

SQL Server has the `rowversion` type, which the database updates automatically once you mark a property with `[Timestamp]`. SQLite has no equivalent, so the example adds 1 to `Version` in code; if you forget to, there's no protection.

For simple rules such as reducing stock, you can also put the condition in a single `UPDATE` and let the database guarantee that it never goes below zero:

```csharp
int rows = await db.Products
    .Where(p => p.Id == id && p.Stock >= quantity)
    .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock - quantity));
// rows 是 0，表示庫存不足或沒有這項商品
```

If `rows` is 0, there isn't enough stock or no such product.

#### How this relates to the architecture chapters

[Chapter 12 Clean Architecture](../../02-fundamentals/12-clean-architecture/README.md) hides data access behind an interface, while [Chapter 14 Vertical Slice](../../02-fundamentals/14-vertical-slice-architecture/README.md) lets slices use the `DbContext` directly. A `DbContext` already collects changes and saves them together, so before wrapping it in a generic repository, be clear about which problem that solves, and make sure it doesn't put features such as `Include` and projections out of reach.

### Example code

The database lives in memory, so every run starts from the same data. `SqlRecorder` is an interceptor that only records the SQL.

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

Output:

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

In order, the output shows: the `UPDATE` that sets only `Price`, and whether a second query returns the same object (同一個物件); 4 SQL statements for the loop versus 1 for `Include` and 1 for the projection; filtering in the database versus after `AsEnumerable`, and the exception for a method that can't be translated; `ExecuteUpdate` changing the database to 90 while the loaded object stays at 80; the duplicate email cancelling the whole `SaveChanges`, one successful order (成功), and one rolled back (復原) for lack of stock; and Bob's conflicting update, followed by reloading and selling again.

The `RETURNING 1` in the SQL is how the SQLite provider finds out whether a row was updated. Other databases get different SQL.

### Common mistakes

- **`await`ing a query inside a loop**: the classic N+1. When you see `db.` inside a `foreach`, stop and consider whether one query could fetch everything.
- **Calling `ToList()` or `AsEnumerable()` too early**: every `Where` and `Count` after it runs in memory, and the database has to send the whole table first.
- **Changing an object from `AsNoTracking()` and saving**: nothing is written, and there's no error message.
- **Keeping a `DbContext` in a `Singleton` or `static` field**: it tracks more and more objects with older and older contents, and several threads end up using it at once.
- **Forgetting an `await`, or sharing one `DbContext` in a `Task.WhenAll`**: this throws an `InvalidOperationException` saying "A second operation was started on this context instance…"; if it goes undetected, data can be corrupted.
- **Continuing with the same `DbContext` after a failed save**: the failed changes are still tracked, so the next `SaveChanges` tries them again and fails again. Discard it and create a new one.
- **Checking for duplicates before inserting and assuming that's enough**: two requests can both find nothing. The real guarantee is a unique index in the database, and your code has to handle `DbUpdateException`.
- **Building SQL by joining strings**: `FromSqlRaw("... WHERE Name = '" + name + "'")` is open to SQL injection. Use `FromSql($"... WHERE Name = {name}")`, which turns the interpolated parts into parameters.
- **Assuming `DbUpdateConcurrencyException` always protects you**: without a concurrency token, an entity isn't checked for changed values, and the last one to save overwrites the others.
- **Opening your own transaction with automatic retries on (such as `EnableRetryOnFailure`)**: the two can't be combined directly; wrap the whole transaction with `CreateExecutionStrategy()` so that it's retried as a unit.
- **Testing with SQLite or the InMemory provider and assuming the production database will behave the same**: SQL, types and limits differ between databases, and the official documentation advises against testing with the InMemory provider. Test important queries against the database you really use (for how unit and integration tests divide the work, and for testing against a real PostgreSQL with Testcontainers, see [Chapter 45](../45-integration-testing/README.md)).

### Sources and further reading

- [Microsoft Learn: DbContext lifetime, configuration, and initialization](https://learn.microsoft.com/ef/core/dbcontext-configuration/) (lifetime, factories, thread safety)
- [Microsoft Learn: Tracking vs. no-tracking queries](https://learn.microsoft.com/ef/core/querying/tracking)
- [Microsoft Learn: Efficient querying](https://learn.microsoft.com/ef/core/performance/efficient-querying) (N+1, projections, and the warning about lazy loading)
- [Microsoft Learn: Single vs. split queries](https://learn.microsoft.com/ef/core/querying/single-split-queries)
- [Microsoft Learn: Client vs. server evaluation](https://learn.microsoft.com/ef/core/querying/client-eval) (methods that can't be translated)
- [Microsoft Learn: ExecuteUpdate and ExecuteDelete](https://learn.microsoft.com/ef/core/saving/execute-insert-update-delete)
- [Microsoft Learn: Using transactions](https://learn.microsoft.com/ef/core/saving/transactions)
- [Microsoft Learn: Handling concurrency conflicts](https://learn.microsoft.com/ef/core/saving/concurrency) (concurrency tokens, and the approach for SQLite)
- [Microsoft Learn: SQL queries](https://learn.microsoft.com/ef/core/querying/sql-queries) (`FromSql` and parameters)
- [Microsoft Learn: Create and drop APIs](https://learn.microsoft.com/ef/core/managing-schemas/ensure-created) (`EnsureCreated` versus migrations)
- [Microsoft Learn: SQLite provider limitations](https://learn.microsoft.com/ef/core/providers/sqlite/limitations)
- [Microsoft Learn: Breaking changes in EF Core 11](https://learn.microsoft.com/ef/core/what-is-new/ef-core-11.0/breaking-changes) (split queries throw when they detect concurrent changes)
- [Microsoft Learn: Overview of testing applications that use EF Core](https://learn.microsoft.com/ef/core/testing/)

All links were opened and checked on 2026-12-31. The tracking behavior, the number and content of the SQL statements, the rollback and the concurrency conflict were confirmed by running the example with EF Core 11.0.1 and SQLite; `IDbContextFactory`, `FromSql`, `AsSplitQuery` and the conditional `ExecuteUpdateAsync` were confirmed in a separate temporary project. SQL Server's `rowversion`, automatic retries, and split queries under concurrent changes follow the official documentation and weren't run.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs). The first build downloads the `Microsoft.EntityFrameworkCore.Sqlite` package (which includes SQLite) from NuGet; running it needs no network and no database installation.

```
cd 07-advanced-topics/41-ef-core
dotnet run
```

---

[← Previous](../40-authentication-and-authorization/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../42-ihttpclientfactory/README.md)
