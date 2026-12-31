using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;

// ===== 1. 泛型型別：每一種型別引數都是一個獨立的型別 =====
Console.WriteLine("== 1. 泛型型別 ==");
var viewed = new RecentList<string>(2);
viewed.Add("紅茶");
viewed.Add("綠茶");
viewed.Add("奶茶");                              // 超過容量，最舊的紅茶被擠掉
Console.WriteLine($"最近看過：{string.Join("、", viewed.Items)}");
_ = new RecentList<int>(3);
_ = new RecentList<int>(3);
Console.WriteLine($"RecentList<string> 建立過 {RecentList<string>.Created} 個，RecentList<int> 建立過 {RecentList<int>.Created} 個");
Console.WriteLine($"是同一個型別嗎？{typeof(RecentList<string>) == typeof(RecentList<int>)}");

// ===== 2. 型別推斷與 default =====
Console.WriteLine("== 2. 型別推斷與 default ==");
int[] numbers = [3, 8, 5];
Console.WriteLine($"推斷出 T 是 {TypeNameOf(numbers[0])}");   // 不必寫 TypeNameOf<int>
Console.WriteLine($"找不到字串：{FindOrDefault(["a", "b"], s => s == "z") ?? "null"}");
Console.WriteLine($"找不到整數：{FindOrDefault(numbers, n => n > 100)}");   // T? 對 int 仍是 int，所以是 0

// ===== 3. 約束：先說好 T 要有什麼能力，才能使用那些能力 =====
Console.WriteLine("== 3. 約束 ==");
Console.WriteLine($"IComparable<T>：最大的是 {Largest(numbers)}、{Largest(["b", "c", "a"])}");
Console.WriteLine($"new()：{CreateMany<Coupon>(3).Count} 張折價券");
Console.WriteLine($"struct, Enum：{string.Join("、", NamesOf<CupSize>())}");
Console.WriteLine($"unmanaged：int 有 {ToBytes(1).Length} 個位元組，decimal 有 {ToBytes(1m).Length} 個");

string left = "tea";
string right = string.Concat("te", "a");         // 內容相同，但不是同一個物件
Console.WriteLine($"class 約束下的 ==：{SameReference(left, right)}");
Console.WriteLine($"EqualityComparer<T>.Default：{SameValue(left, right)}");

// ===== 4. 泛型與裝箱：值型別放進 object 要配置一個新物件 =====
Console.WriteLine("== 4. 泛型與裝箱 ==");
object[] objects = new object[1_000];
int[] ints = new int[1_000];
Console.WriteLine($"1,000 個 int 放進 object[]：配置 {AllocatedBy(() => FillObjects(objects)):N0} 位元組");
Console.WriteLine($"1,000 個 int 放進 T[]：配置 {AllocatedBy(() => Fill(ints, 7)):N0} 位元組");

var counter = new Counter();
IncreaseBoxed(counter);                          // 轉成介面時裝箱，改到的是箱子裡的複本
Console.WriteLine($"參數是介面：{counter.Value}");
Increase(ref counter);                           // T 就是 Counter，沒有裝箱
Console.WriteLine($"參數是有約束的 T：{counter.Value}");

// ===== 5. 泛型數學：一份程式適用所有數字型別 =====
Console.WriteLine("== 5. 泛型數學 ==");
Console.WriteLine($"int 平均：{Average<int, int>([1, 2])}（小數被捨去）");
Console.WriteLine($"int 平均，用 double 計算：{Average<int, double>([1, 2])}");
Console.WriteLine($"decimal 平均：{Average<decimal, decimal>([1.5m, 2.5m])}");
Console.WriteLine($"300 轉成 byte：Saturating {byte.CreateSaturating(300)}、Truncating {byte.CreateTruncating(300)}");
try
{
    byte.CreateChecked(300);
}
catch (OverflowException)
{
    Console.WriteLine("300 轉成 byte：Checked 丟出 OverflowException");
}

// 自己的型別只要實作需要的介面，也能用
Console.WriteLine($"Money 加總：{Total([new Money(50), new Money(65)])}");
Console.WriteLine($"int 加總：{Total([50, 65])}");
Console.WriteLine($"解析：int {ParseAll<int>("1,2,3").Length} 個，decimal 合計 {Total(ParseAll<decimal>("1.5,2.5"))}");

// ---- 方法定義區 ----

static string TypeNameOf<T>(T value) => typeof(T).Name;

// 沒有約束的 T?：參考型別可以是 null，值型別則沒有變成 Nullable<T>
static T? FindOrDefault<T>(IEnumerable<T> source, Func<T, bool> match)
{
    foreach (T item in source)
    {
        if (match(item))
        {
            return item;
        }
    }
    return default;
}

static T Largest<T>(IReadOnlyList<T> items) where T : IComparable<T>
{
    T best = items[0];
    foreach (T item in items)
    {
        if (item.CompareTo(best) > 0)            // 有 IComparable<T> 約束才能呼叫
        {
            best = item;
        }
    }
    return best;
}

static List<T> CreateMany<T>(int count) where T : class, new()
{
    List<T> result = [];
    for (int i = 0; i < count; i++)
    {
        result.Add(new T());                     // 有 new() 約束才能寫
    }
    return result;
}

static string[] NamesOf<TEnum>() where TEnum : struct, Enum => Enum.GetNames<TEnum>();

// unmanaged：整個值就是一塊記憶體，裡面沒有參考，可以直接當成位元組讀
static byte[] ToBytes<T>(T value) where T : unmanaged =>
    MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in value)).ToArray();

static bool SameReference<T>(T a, T b) where T : class => a == b;

static bool SameValue<T>(T a, T b) => EqualityComparer<T>.Default.Equals(a, b);

static void FillObjects(object[] target)
{
    for (int i = 0; i < target.Length; i++)
    {
        target[i] = i;                           // int 轉成 object：每次都裝箱
    }
}

static void Fill<T>(T[] target, T value)
{
    for (int i = 0; i < target.Length; i++)
    {
        target[i] = value;
    }
}

static long AllocatedBy(Action work)
{
    work();                                      // 先跑一次，排除第一次執行的額外配置
    long before = GC.GetAllocatedBytesForCurrentThread();
    work();
    return GC.GetAllocatedBytesForCurrentThread() - before;
}

static void IncreaseBoxed(ICounter counter) => counter.Increase();

static void Increase<T>(ref T counter) where T : ICounter => counter.Increase();

// 兩個型別參數：T 是資料的型別，TResult 是計算用的型別
static TResult Average<T, TResult>(IReadOnlyCollection<T> values)
    where T : INumber<T>
    where TResult : INumber<TResult>
{
    TResult sum = TResult.Zero;
    foreach (T value in values)
    {
        sum += TResult.CreateChecked(value);     // 放不下就丟出 OverflowException
    }
    return sum / TResult.CreateChecked(values.Count);
}

// 只要求「有零、能相加」，不要求整個 INumber<T>
static T Total<T>(IEnumerable<T> items)
    where T : IAdditionOperators<T, T, T>, IAdditiveIdentity<T, T>
{
    T sum = T.AdditiveIdentity;
    foreach (T item in items)
    {
        sum += item;
    }
    return sum;
}

static T[] ParseAll<T>(string text) where T : IParsable<T> =>
    [.. text.Split(',').Select(part => T.Parse(part, CultureInfo.InvariantCulture))];

// ---- 型別定義區 ----

enum CupSize { Small, Medium, Large }

class Coupon;

interface ICounter
{
    void Increase();
}

struct Counter : ICounter
{
    public int Value { get; private set; }
    public void Increase() => Value++;
}

readonly record struct Money(decimal Amount) : IAdditionOperators<Money, Money, Money>, IAdditiveIdentity<Money, Money>
{
    public static Money AdditiveIdentity => new(0);
    public static Money operator +(Money a, Money b) => new(a.Amount + b.Amount);
    public override string ToString() => $"{Amount} 元";
}

// 只保留最近幾筆的清單
class RecentList<T>
{
    private readonly Queue<T> _items = new();
    private readonly int _capacity;

    // 靜態欄位屬於「封閉型別」：RecentList<string> 和 RecentList<int> 各有一份
    public static int Created { get; private set; }

    public RecentList(int capacity)
    {
        _capacity = capacity;
        Created++;
    }

    public IEnumerable<T> Items => _items;

    public void Add(T item)
    {
        if (_items.Count == _capacity)
        {
            _items.Dequeue();
        }
        _items.Enqueue(item);
    }
}
