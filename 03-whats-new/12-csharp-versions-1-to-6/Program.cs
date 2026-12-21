using System.Runtime.CompilerServices;
using static System.Math;   // C# 6：靜態匯入，之後可以直接寫 Sqrt(...)

// ===== C# 1.0：類別、結構、介面、屬性、委派、事件 =====
Console.WriteLine("== C# 1.0 ==");
Point p = new Point(3, 4);                 // struct：小而輕的值
Console.WriteLine($"點 ({p.X}, {p.Y}) 距離原點 {p.Length()}");

Counter counter = new Counter(3);
counter.Reached += OnReached;              // 事件：訂閱「達標」通知
for (int i = 0; i < 3; i++)
{
    counter.Add();
}

// ===== C# 2.0：泛型、可為 null 的實值型別、迭代器、匿名方法 =====
Console.WriteLine("\n== C# 2.0 ==");
List<int> numbers = new List<int>();       // 泛型：List<int> 只能放 int
numbers.Add(10);
numbers.Add(20);
Console.WriteLine($"numbers 共 {numbers.Count} 個");

int? maybe = null;                         // int? 可以是 null
Console.WriteLine($"maybe 有值嗎？{maybe.HasValue}，用 ?? 給預設值：{maybe ?? 0}");

foreach (int n in CountTo(3))              // 迭代器：yield return 一次給一個
{
    Console.Write($"{n} ");
}
Console.WriteLine();

Func<int, int> doubleIt = delegate (int x) { return x * 2; };   // 匿名方法
Console.WriteLine($"匿名方法：{doubleIt(21)}");

// ===== C# 3.0：var、自動屬性、物件初始設定式、匿名型別、Lambda、擴充方法、LINQ =====
Console.WriteLine("\n== C# 3.0 ==");
var book = new Book { Title = "C# 入門", Price = 450 };          // var + 物件初始設定式
var summary = new { book.Title, Discounted = book.Price * 0.9m }; // 匿名型別
Console.WriteLine($"{summary.Title}：折扣價 {summary.Discounted}");

int[] scores = { 85, 42, 92, 58 };
var passedQuery = from s in scores
                  where s >= 60
                  orderby s descending
                  select s;                                        // 查詢運算式
var passedMethod = scores.Where(s => s >= 60).OrderByDescending(s => s);   // Lambda + 擴充方法
Console.WriteLine($"及格（查詢語法）：{string.Join(", ", passedQuery)}");
Console.WriteLine($"及格（方法語法）：{string.Join(", ", passedMethod)}");
Console.WriteLine($"自訂擴充方法：{"hello".Shout()}");

// ===== C# 4.0：具名引數、選擇性參數、dynamic =====
Console.WriteLine("\n== C# 4.0 ==");
Console.WriteLine($"只給原價：{GetDiscountPrice(1000)}");                       // 選擇性參數
Console.WriteLine($"具名引數：{GetDiscountPrice(discount: 0.8, original: 1000)}"); // 順序可以換
dynamic anything = "a string";
Console.WriteLine($"dynamic 是字串時：Length = {anything.Length}");
anything = 6;
Console.WriteLine($"dynamic 換成數字：{anything + 1}");

// ===== C# 5.0：async/await、呼叫端資訊屬性 =====
Console.WriteLine("\n== C# 5.0 ==");
string weather = await GetWeatherAsync("台北");
Console.WriteLine(weather);
new OrderService().Submit();               // Logger 會自動知道是誰呼叫它

// ===== C# 6.0：字串插值、nameof、?.、運算式主體、自動屬性初始設定式、例外篩選、索引初始設定式 =====
Console.WriteLine("\n== C# 6.0 ==");
Book? nothing = null;
Console.WriteLine($"?. 遇到 null 不會當掉：{nothing?.Title.Length ?? 0}");
Console.WriteLine($"nameof：{nameof(book.Price)}");
Console.WriteLine($"運算式主體屬性：{book.Label}");
Console.WriteLine($"自動屬性初始設定式：{new Book().Title}");

var stock = new Dictionary<string, int>
{
    ["蘋果"] = 10,                         // 索引初始設定式
    ["香蕉"] = 5
};
Console.WriteLine($"蘋果庫存 {stock["蘋果"]}");
Console.WriteLine($"靜態匯入：Sqrt(16) = {Sqrt(16)}");

try
{
    SetAge(-5);
}
catch (ArgumentException ex) when (ex.ParamName == "age")   // 例外篩選：條件成立才接
{
    Console.WriteLine($"接到 age 參數錯誤：{ex.Message}");
}

// ---- 區域函式（C# 7 才有，這裡用來收納範例用的小工具） ----
void OnReached(object? sender, EventArgs e) => Console.WriteLine("事件觸發：達到目標次數！");

IEnumerable<int> CountTo(int max)
{
    for (int i = 1; i <= max; i++)
    {
        yield return i;
    }
}

double GetDiscountPrice(double original, double discount = 0.9) => original * discount;

async Task<string> GetWeatherAsync(string city)
{
    await Task.Delay(500);
    return $"{city}：晴，24 度";
}

void SetAge(int age)
{
    if (age < 0)
        throw new ArgumentException("年齡不能是負數", nameof(age));
}

// ---- 型別定義 ----
struct Point
{
    public int X;
    public int Y;

    public Point(int x, int y)
    {
        X = x;
        Y = y;
    }

    public double Length()
    {
        return Math.Sqrt(X * X + Y * Y);
    }
}

class Counter
{
    private int _count;
    private readonly int _target;

    public event EventHandler? Reached;    // 事件

    public Counter(int target)
    {
        _target = target;
    }

    public void Add()
    {
        _count++;
        if (_count == _target)
            Reached?.Invoke(this, EventArgs.Empty);
    }
}

class Book
{
    public string Title { get; set; } = "（未命名）";           // C# 6：自動屬性初始設定式
    public decimal Price { get; set; }                          // C# 3：自動實作屬性
    public string Label => $"{Title}（{Price} 元）";            // C# 6：運算式主體成員
}

static class StringExtensions
{
    public static string Shout(this string text)              // C# 3：擴充方法
    {
        return text.ToUpper() + "!";
    }
}

class OrderService
{
    public void Submit() => Logger.Log("送出訂單");
}

static class Logger
{
    public static void Log(string message, [CallerMemberName] string caller = "")   // C# 5：呼叫端資訊
    {
        Console.WriteLine($"[{caller}] {message}");
    }
}
