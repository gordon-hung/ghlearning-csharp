using System.Reflection;
using System.Runtime.CompilerServices;
using CleanArchitecture.Application;
using CleanArchitecture.Domain;
using CleanArchitecture.Infrastructure;
using CleanArchitecture.Presentation;

// ===== 組合根（composition root）：整個程式唯一知道「介面要配哪個實作」的地方 =====
IOrderRepository repository = new InMemoryOrderRepository();
INotifier notifier = new ConsoleNotifier();
CreateOrderHandler handler = new CreateOrderHandler(repository, notifier);
OrdersController controller = new OrdersController(handler);

// 模擬外面送進來的請求
Console.WriteLine(controller.Post("小明", "鍵盤", 2, 1500m));
Console.WriteLine(controller.Post("小華", "滑鼠", 0, 500m));   // 數量 0：Domain 的規則擋下來

// 換掉基礎設施：測試時用假的通知器，Application 和 Domain 一行都不用改
FakeNotifier fake = new FakeNotifier();
OrdersController testController = new OrdersController(new CreateOrderHandler(new InMemoryOrderRepository(), fake));
testController.Post("測試", "螢幕", 1, 4200m);
Console.WriteLine($"假通知器收到：{fake.Messages[0]}");

// 依賴方向檢查：用反射列出每一層的型別用到了哪些層
Console.WriteLine("== 各層依賴的其他層 ==");
foreach (string layer in new[] { "Domain", "Application", "Infrastructure", "Presentation" })
{
    IEnumerable<string> uses = DependencyChecker.LayersUsedBy("CleanArchitecture", layer);
    Console.WriteLine($"{layer,-14} → {(uses.Any() ? string.Join(", ", uses) : "（無）")}");
}

// ===== 最內層：Domain，只有商業規則，不認得任何外層 =====
namespace CleanArchitecture.Domain
{
    public class Order
    {
        public Guid Id { get; } = Guid.NewGuid();
        public string CustomerName { get; }
        public string ProductName { get; }
        public int Quantity { get; }
        public decimal UnitPrice { get; }
        public decimal Total => Quantity * UnitPrice;

        public Order(string customerName, string productName, int quantity, decimal unitPrice)
        {
            if (quantity <= 0)
            {
                throw new ArgumentException("數量必須大於 0");   // 規則寫在 Domain，誰建立訂單都逃不掉
            }
            CustomerName = customerName;
            ProductName = productName;
            Quantity = quantity;
            UnitPrice = unitPrice;
        }
    }
}

// ===== Application：使用案例（use case），定義需要外面提供的介面 =====
namespace CleanArchitecture.Application
{
    using CleanArchitecture.Domain;

    public interface IOrderRepository       // 介面放在內層，實作放在外層：依賴反轉
    {
        void Add(Order order);
    }

    public interface INotifier
    {
        void Notify(string message);
    }

    public record CreateOrderCommand(string CustomerName, string ProductName, int Quantity, decimal UnitPrice);

    public class CreateOrderHandler(IOrderRepository repository, INotifier notifier)
    {
        public Guid Handle(CreateOrderCommand command)
        {
            Order order = new Order(command.CustomerName, command.ProductName, command.Quantity, command.UnitPrice);
            repository.Add(order);
            notifier.Notify($"{order.CustomerName} 的訂單成立，金額 {order.Total:N0}");
            return order.Id;
        }
    }
}

// ===== Infrastructure：資料庫、寄信等技術細節，實作 Application 定義的介面 =====
namespace CleanArchitecture.Infrastructure
{
    using CleanArchitecture.Application;
    using CleanArchitecture.Domain;

    public class InMemoryOrderRepository : IOrderRepository
    {
        private readonly Dictionary<Guid, Order> _orders = [];   // 真實專案會換成 EF Core 的 DbContext

        public void Add(Order order) => _orders[order.Id] = order;
    }

    public class ConsoleNotifier : INotifier
    {
        public void Notify(string message) => Console.WriteLine($"[通知] {message}");
    }

    public class FakeNotifier : INotifier
    {
        public List<string> Messages { get; } = [];
        public void Notify(string message) => Messages.Add(message);
    }
}

// ===== Presentation：把外面的輸入轉成命令，再把結果轉成回應 =====
namespace CleanArchitecture.Presentation
{
    using CleanArchitecture.Application;

    public class OrdersController(CreateOrderHandler handler)
    {
        public string Post(string customer, string product, int quantity, decimal unitPrice)
        {
            try
            {
                handler.Handle(new CreateOrderCommand(customer, product, quantity, unitPrice));
                return $"201 Created：{customer} 的訂單已建立";
            }
            catch (ArgumentException ex)
            {
                return $"400 Bad Request：{ex.Message}";
            }
        }
    }
}

// ===== 只是輔助工具，不屬於任何一層 =====
static class DependencyChecker
{
    // 找出某一層的型別在欄位、屬性、建構函式與方法上用到了哪些其他層
    public static IEnumerable<string> LayersUsedBy(string root, string layer)
    {
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
                               | BindingFlags.Static | BindingFlags.DeclaredOnly;

        IEnumerable<Type> types = typeof(DependencyChecker).Assembly.GetTypes()
            .Where(t => t.Namespace == $"{root}.{layer}" && !t.IsDefined(typeof(CompilerGeneratedAttribute)));

        IEnumerable<Type> used = types.SelectMany(t =>
            t.GetInterfaces()                                           // 實作的介面也算依賴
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

    // List<Order> 這種泛型型別，也要算進 Order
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
