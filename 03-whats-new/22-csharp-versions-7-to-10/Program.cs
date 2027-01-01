// ===== C# 7.0：out 變數、元組與解構、模式比對、區域函式、捨棄、數字常值、throw 運算式 =====
Console.WriteLine("== C# 7.0 ==");
if (int.TryParse("123", out int parsed))           // out 變數：直接在呼叫處宣告
{
    Console.WriteLine($"out 變數：{parsed}");
}

int[] data = { 3, 9, 1 };
(int min, int max) = MinMax(data);                  // 元組 + 解構：一次拿回兩個值
Console.WriteLine($"最小 {min}，最大 {max}");

object value = 42;
if (value is int number && number > 40)             // 型別模式：判斷型別並同時取出值
{
    Console.WriteLine($"value 是大於 40 的整數：{number}");
}

int Square(int x) => x * x;                         // 區域函式 + 運算式主體
Console.WriteLine($"區域函式：Square(5) = {Square(5)}");

int million = 1_000_000;                            // 數字分隔符號
int flags = 0b1010_1010;                            // 二進位常值
Console.WriteLine($"數字常值：{million}、{flags}");

_ = int.TryParse("abc", out _);                     // 捨棄：不需要的值用 _ 丟掉

string? input = "小明";
string name = input ?? throw new ArgumentNullException(nameof(input));   // throw 運算式
Console.WriteLine($"throw 運算式：{name}");

// ===== C# 7.1：default 常值、推斷元組名稱 =====
Console.WriteLine("\n== C# 7.1 ==");
int zero = default;                                 // 目標型別推斷出 default(int)
var pair = (min, max);                              // 元素名稱自動推斷為 min、max
Console.WriteLine($"default = {zero}，pair.max = {pair.max}");

// ===== C# 7.2：非尾端具名引數、數字常值前導底線 =====
Console.WriteLine("\n== C# 7.2 ==");
Console.WriteLine(Describe(name: "小明", 20));      // 具名引數後面還能接位置引數
int hex = 0x_FF;                                    // 0x 後面可以接底線
Console.WriteLine($"0x_FF = {hex}");

// ===== C# 7.3：元組比較 =====
Console.WriteLine("\n== C# 7.3 ==");
Console.WriteLine($"(1, 2) == (1, 2)：{(1, 2) == (1, 2)}");

// ===== C# 8.0：switch 運算式、屬性模式、元組模式、using 宣告、可為 null 的參考型別、索引與範圍、??=、預設介面成員、非同步串流 =====
Console.WriteLine("\n== C# 8.0 ==");
Console.WriteLine(Grade(85));                                        // switch 運算式
Console.WriteLine(Shipping(new Order("台北", 1200)));               // 屬性模式
Console.WriteLine(RockPaperScissors("剪刀", "布"));                  // 元組模式

string? nickname = null;                                             // ? 表示「可能是 null」
nickname ??= "無名氏";                                               // null 時才指派
Console.WriteLine($"??= ：{nickname}");

int[] week = { 1, 2, 3, 4, 5, 6, 7 };
Console.WriteLine($"最後一天 week[^1] = {week[^1]}");               // 索引：^1 是倒數第一個
Console.WriteLine($"週間 week[0..5] = {string.Join(",", week[0..5])}");   // 範圍：0 到 5（不含 5）

IGreeter greeter = new EnglishGreeter();
Console.WriteLine(greeter.Greet("Amy"));                            // 預設介面成員

using (var writer = new StringWriter())                             // 傳統 using 區塊
{
    writer.Write("using 區塊");
    Console.WriteLine(writer);
}
using var sw = new StringWriter();                                   // C# 8：using 宣告，離開範圍自動 Dispose
sw.Write("using 宣告");
Console.WriteLine(sw);

await foreach (int tick in TicksAsync(3))                           // 非同步串流
{
    Console.Write($"tick{tick} ");
}
Console.WriteLine();

// ===== C# 9：record、init、with、頂層陳述式、關聯與邏輯模式、目標型別 new =====
Console.WriteLine("\n== C# 9 ==");
Person a = new("小明", 20);                                          // 目標型別 new：右邊省略型別
Person b = new("小明", 20);
Console.WriteLine($"record 用值比較：a == b 是 {a == b}");
Person older = a with { Age = 21 };                                  // with：複製一份並改一個屬性
Console.WriteLine($"with：{older}");

var product = new Product { Name = "筆記本" };                       // init：只能在建立時設定
// product.Name = "鉛筆";   // 打開這行會編譯錯誤：init 屬性建立後不能改
Console.WriteLine($"init：{product.Name}");

Console.WriteLine(Temperature(28));                                  // 關聯模式 + and
object? maybe = null;
if (maybe is not null)                                               // not 模式
    Console.WriteLine("有值");
else
    Console.WriteLine("is not null 檢查：沒有值");

// ===== C# 10：record struct、擴充屬性模式、Lambda 自然型別、常數插值字串 =====
Console.WriteLine("\n== C# 10 ==");
Money price = new(100, "TWD");                                       // record struct
Console.WriteLine($"record struct：{price}，打九折 {price with { Amount = 90 }}");

var customer = new Customer("小華", new Address("台中"));
if (customer is { Address.City: "台中" })                             // 擴充屬性模式：直接用 . 往下比
    Console.WriteLine("擴充屬性模式：住在台中");

var greet = (string who) => $"嗨，{who}";                            // Lambda 自然型別：可以用 var
Console.WriteLine(greet("小美"));

const string App = "記帳本";
const string Title = $"{App} v1";                                     // 常數也能用插值（內容都是常數時）
Console.WriteLine(Title);

// ---- 區域函式 ----
(int Min, int Max) MinMax(int[] values)
{
    int lo = values[0], hi = values[0];
    foreach (int v in values)
    {
        if (v < lo) lo = v;
        if (v > hi) hi = v;
    }
    return (lo, hi);
}

string Describe(string name, int age) => $"{name} {age} 歲";

string Grade(int score) => score switch
{
    >= 90 => "A",
    >= 80 => "B",
    _ => "C"
};

string Shipping(Order order) => order switch
{
    { City: "台北", Total: >= 1000 } => "台北滿千免運",
    { City: "台北" } => "台北運費 60",
    _ => "其他地區運費 100"
};

string RockPaperScissors(string first, string second) => (first, second) switch
{
    ("剪刀", "布") or ("石頭", "剪刀") or ("布", "石頭") => "前者贏",
    var (x, y) when x == y => "平手",
    _ => "後者贏"
};

string Temperature(int degrees) => degrees switch
{
    < 15 => "冷",
    >= 15 and < 26 => "舒適",
    _ => "熱"
};

async IAsyncEnumerable<int> TicksAsync(int count)
{
    for (int i = 1; i <= count; i++)
    {
        await Task.Delay(100);
        yield return i;
    }
}

// ---- 型別定義 ----
record Order(string City, decimal Total);

record Person(string Name, int Age);                    // C# 9：record

class Product
{
    public string Name { get; init; } = "";             // C# 9：init
}

record struct Money(decimal Amount, string Currency);   // C# 10：record struct

record Address(string City);
record Customer(string Name, Address Address);

interface IGreeter
{
    string Name { get; }
    string Greet(string who) => $"Hello, {who}! I'm {Name}.";   // C# 8：預設介面成員
}

class EnglishGreeter : IGreeter
{
    public string Name => "Bot";
}
