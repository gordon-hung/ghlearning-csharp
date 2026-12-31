using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Services.AddValidation();                       // 依 NewOrder 上的標記檢查輸入，不合格就回 400
builder.Services.AddSingleton<IReceiptSender, LogReceiptSender>();

// 有設定連線字串就用 PostgreSQL；沒有就用記憶體裡的 SQLite，方便直接執行
string? postgres = builder.Configuration.GetConnectionString("Postgres");
string sqlite = $"Data Source=shop-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
builder.Services.AddDbContext<ShopDb>(options =>
{
    if (postgres is null)
    {
        options.UseSqlite(sqlite);
    }
    else
    {
        options.UseNpgsql(postgres);
    }
});

await using WebApplication app = builder.Build();

await using SqliteConnection keepAlive = new(sqlite);   // 記憶體資料庫在最後一條連線關閉時消失，所以留一條
await keepAlive.OpenAsync();
await using (AsyncServiceScope scope = app.Services.CreateAsyncScope())
{
    // 示範用：正式環境請改用 migrations 建立資料表
    await scope.ServiceProvider.GetRequiredService<ShopDb>().Database.EnsureCreatedAsync();
}

app.MapPost("/orders", async Task<Created<Order>> (NewOrder request, ShopDb db, IReceiptSender receipts) =>
{
    decimal total = request.Cups * 60m;
    Order order = new Order
    {
        Customer = request.Customer,
        Cups = request.Cups,
        Total = request.Cups >= 10 ? total * 0.9m : total, // 10 杯以上打九折
    };
    db.Orders.Add(order);
    await db.SaveChangesAsync();
    await receipts.SendAsync(order);
    return TypedResults.Created($"/orders/{order.Id}", order);
});

app.MapGet("/orders/{id:int}", async Task<Results<Ok<Order>, NotFound>> (int id, ShopDb db) =>
    await db.Orders.FindAsync(id) is { } order ? TypedResults.Ok(order) : TypedResults.NotFound());

await app.RunAsync();

public record NewOrder(
    [Required, StringLength(20)] string Customer,
    [Range(1, 100)] int Cups);

public class Order
{
    public int Id { get; set; }
    public required string Customer { get; set; }
    public int Cups { get; set; }
    public decimal Total { get; set; }
}

public class ShopDb(DbContextOptions<ShopDb> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<Order>(order =>
        {
            order.Property(o => o.Customer).HasMaxLength(20);
            order.Property(o => o.Total).HasPrecision(10, 2);
        });
}

// 寄收據會連到外部服務，測試時換成假的
public interface IReceiptSender
{
    Task SendAsync(Order order);
}

public class LogReceiptSender(ILogger<LogReceiptSender> logger) : IReceiptSender
{
    public Task SendAsync(Order order)
    {
        logger.LogInformation("寄出訂單 {OrderId} 的收據", order.Id);
        return Task.CompletedTask;
    }
}
