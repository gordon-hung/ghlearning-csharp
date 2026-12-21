using System.Reflection;
using System.Runtime.CompilerServices;

// 同一個需求「建立訂單（數量 1 到 10）」，用兩種切法各寫一次

// ---- 傳統分層：UI → 商業邏輯層（BLL）→ 資料存取層（DAL）----
Console.WriteLine("== 傳統分層 ==");
Layered.Ui.OrderPage page = new Layered.Ui.OrderPage();
Console.WriteLine(page.Submit("小明", 2));
Console.WriteLine(page.Submit("小華", 0));

// ---- 組合：Vertical Slice 切功能 + Clean Architecture 的依賴方向 + DDD 的聚合 ----
Console.WriteLine("== Vertical Slice + Clean + DDD ==");
Combined.Infrastructure.InMemoryOrderRepository repository = new Combined.Infrastructure.InMemoryOrderRepository();
Console.WriteLine(Combined.Features.CreateOrder.Endpoint(repository, new("小明", 2)));
Console.WriteLine(Combined.Features.CreateOrder.Endpoint(repository, new("小華", 0)));

// ---- 依賴方向：用反射列出每一層用到了哪些層 ----
Console.WriteLine("== 依賴方向 ==");
foreach (string layer in new[] { "Ui", "Bll", "Dal" })
{
    DependencyChecker.Print("Layered", layer);
}
foreach (string layer in new[] { "Domain", "Features", "Infrastructure" })
{
    DependencyChecker.Print("Combined", layer);
}

// ===== 傳統分層：依賴由上往下，商業邏輯依賴資料存取 =====
namespace Layered.Dal
{
    public record OrderRow(string Customer, int Quantity);

    public class SqlOrderDal
    {
        public void Insert(OrderRow row) => Console.WriteLine($"  [SQL] INSERT 訂單：{row.Customer} x{row.Quantity}");
    }
}

namespace Layered.Bll
{
    using Layered.Dal;

    public class OrderBll
    {
        private readonly SqlOrderDal _dal = new SqlOrderDal();   // 直接依賴具體的資料存取類別

        public bool Create(string customer, int quantity)
        {
            if (quantity is < 1 or > 10)
            {
                return false;
            }
            _dal.Insert(new OrderRow(customer, quantity));        // 要測這段規則，就得連資料庫一起測
            return true;
        }
    }
}

namespace Layered.Ui
{
    using Layered.Bll;

    public class OrderPage
    {
        private readonly OrderBll _bll = new OrderBll();

        public string Submit(string customer, int quantity) =>
            _bll.Create(customer, quantity) ? $"{customer} 下單成功" : $"{customer} 下單失敗：數量不對";
    }
}

// ===== 組合：Domain 在最內層，什麼都不依賴 =====
namespace Combined.Domain
{
    public class Order
    {
        public string Customer { get; }
        public int Quantity { get; }

        private Order(string customer, int quantity)
        {
            Customer = customer;
            Quantity = quantity;
        }

        public static Order Create(string customer, int quantity)   // DDD：規則寫在物件裡
        {
            if (quantity is < 1 or > 10)
            {
                throw new ArgumentException("數量要在 1 到 10 之間");
            }
            return new Order(customer, quantity);
        }
    }

    public interface IOrderRepository                              // Clean：介面在內層
    {
        void Add(Order order);
    }
}

// 功能切片：一個功能的請求、驗證、處理放在一起，只依賴 Domain
namespace Combined.Features
{
    using Combined.Domain;

    public static class CreateOrder
    {
        public record Request(string Customer, int Quantity);

        public static string Endpoint(IOrderRepository repository, Request request)
        {
            try
            {
                Order order = Order.Create(request.Customer, request.Quantity);
                repository.Add(order);
                return $"{order.Customer} 下單成功";
            }
            catch (ArgumentException ex)
            {
                return $"{request.Customer} 下單失敗：{ex.Message}";
            }
        }
    }
}

// 基礎設施：實作內層的介面，可以隨時換掉
namespace Combined.Infrastructure
{
    using Combined.Domain;

    public class InMemoryOrderRepository : IOrderRepository
    {
        private readonly List<Order> _orders = [];

        public void Add(Order order)
        {
            _orders.Add(order);
            Console.WriteLine($"  [儲存庫] 新增訂單：{order.Customer} x{order.Quantity}");
        }
    }
}

// ===== 輔助工具：和第 12 章相同的依賴檢查 =====
static class DependencyChecker
{
    public static void Print(string root, string layer)
    {
        IEnumerable<string> uses = LayersUsedBy(root, layer);
        Console.WriteLine($"{root + "." + layer,-24} → {(uses.Any() ? string.Join(", ", uses) : "（無）")}");
    }

    private static IEnumerable<string> LayersUsedBy(string root, string layer)
    {
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
                               | BindingFlags.Static | BindingFlags.DeclaredOnly;

        IEnumerable<Type> types = typeof(DependencyChecker).Assembly.GetTypes()
            .Where(t => t.Namespace == $"{root}.{layer}" && !t.IsDefined(typeof(CompilerGeneratedAttribute)));

        IEnumerable<Type> used = types.SelectMany(t =>
            t.GetInterfaces()
             .Concat(t.GetFields(all).Select(f => f.FieldType))
             .Concat(t.GetProperties(all).Select(p => p.PropertyType))
             .Concat(t.GetConstructors(all).SelectMany(c => c.GetParameters()).Select(p => p.ParameterType))
             .Concat(t.GetMethods(all).SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType))));

        return used.SelectMany(Expand)
            .Select(t => t.Namespace ?? "")
            .Where(ns => ns.StartsWith(root + ".") && ns != $"{root}.{layer}")
            .Select(ns => ns[(root.Length + 1)..])
            .Distinct()
            .Order();
    }

    private static IEnumerable<Type> Expand(Type type)
    {
        yield return type;
        foreach (Type arg in type.GetGenericArguments())
        {
            foreach (Type inner in Expand(arg))
            {
                yield return inner;
            }
        }
    }
}
