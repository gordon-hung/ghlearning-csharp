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
