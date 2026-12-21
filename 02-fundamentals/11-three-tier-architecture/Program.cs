using System.Reflection;
using System.Runtime.CompilerServices;
using ThreeTier.BusinessLogic;
using ThreeTier.DataAccess;
using ThreeTier.Presentation;

// ---- 正常流程：展示層 → 商業邏輯層 → 資料存取層 ----
Console.WriteLine("== 建立訂單 ==");
OrderPage page = new OrderPage();
Console.WriteLine(page.Submit("小明", "鍵盤", 2, 1500m));
Console.WriteLine(page.Submit("小華", "滑鼠", 0, 500m));   // 商業規則擋下來，不會碰到資料庫

// ---- 好處：資料存取集中在一個地方，其他功能可以重複使用 ----
Console.WriteLine("== 訂單列表 ==");
page.ShowOrders();

// ---- 代價：商業邏輯直接依賴資料存取 ----
Console.WriteLine("== 資料庫連不上時 ==");
SqlOrderDal.Online = false;
try
{
    // 只是想確認「數量 3 是合法的」這條規則，卻因為資料庫掛了而失敗
    new OrderService().Create("小美", "螢幕", 3, 4200m);
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"商業邏輯層沒辦法單獨執行：{ex.Message}");
}

// ---- 依賴方向：上層依賴下層，而且資料存取層的型別一路漏到展示層 ----
Console.WriteLine("== 各層依賴的其他層 ==");
foreach (string layer in new[] { "Presentation", "BusinessLogic", "DataAccess" })
{
    IEnumerable<string> uses = DependencyChecker.LayersUsedBy("ThreeTier", layer);
    Console.WriteLine($"{layer,-14} → {(uses.Any() ? string.Join(", ", uses) : "（無）")}");
}

// ===== 最下層：資料存取層（DAL），負責和資料庫溝通 =====
namespace ThreeTier.DataAccess
{
    public record OrderRow(int Id, string Customer, string Product, int Quantity, decimal UnitPrice);

    public class SqlOrderDal
    {
        private static readonly List<OrderRow> Table = [];   // 模擬資料庫的 Orders 資料表
        public static bool Online { get; set; } = true;

        public int Insert(string customer, string product, int quantity, decimal unitPrice)
        {
            EnsureConnected();
            int id = Table.Count + 1;
            Table.Add(new OrderRow(id, customer, product, quantity, unitPrice));
            Console.WriteLine($"  [SQL] INSERT INTO Orders VALUES ({id}, '{customer}', '{product}', {quantity}, {unitPrice})");
            return id;
        }

        public List<OrderRow> SelectAll()
        {
            EnsureConnected();
            Console.WriteLine("  [SQL] SELECT * FROM Orders");
            return [.. Table];
        }

        private static void EnsureConnected()
        {
            if (!Online)
            {
                throw new InvalidOperationException("無法連線資料庫");
            }
        }
    }
}

// ===== 中間層：商業邏輯層（BLL），放規則與流程 =====
namespace ThreeTier.BusinessLogic
{
    using ThreeTier.DataAccess;

    public class OrderService
    {
        private readonly SqlOrderDal _dal = new SqlOrderDal();   // 直接 new 下層的具體類別

        public int Create(string customer, string product, int quantity, decimal unitPrice)
        {
            if (quantity is < 1 or > 10)
            {
                throw new ArgumentException("數量要在 1 到 10 之間");
            }
            return _dal.Insert(customer, product, quantity, unitPrice);
        }

        public List<OrderRow> GetOrders() => _dal.SelectAll();   // 直接把 DAL 的型別往上丟
    }
}

// ===== 最上層：展示層（UI），負責輸入和輸出 =====
namespace ThreeTier.Presentation
{
    using ThreeTier.BusinessLogic;
    using ThreeTier.DataAccess;

    public class OrderPage
    {
        private readonly OrderService _service = new OrderService();

        public string Submit(string customer, string product, int quantity, decimal unitPrice)
        {
            try
            {
                int id = _service.Create(customer, product, quantity, unitPrice);
                return $"訂單 #{id} 建立成功";
            }
            catch (ArgumentException ex)
            {
                return $"建立失敗：{ex.Message}";
            }
        }

        public void ShowOrders()
        {
            foreach (OrderRow row in _service.GetOrders())
            {
                Console.WriteLine(Format(row));
            }
        }

        private static string Format(OrderRow row) =>                 // 展示層也認得了 DAL 的 OrderRow
            $"#{row.Id} {row.Customer}：{row.Product} x{row.Quantity}";
    }
}

// ===== 只是輔助工具，不屬於任何一層（和第 12 章相同的依賴檢查）=====
static class DependencyChecker
{
    public static IEnumerable<string> LayersUsedBy(string root, string layer)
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
