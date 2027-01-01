using System.Runtime.CompilerServices;

// ===== 1. 把各種模式組合起來 =====
Console.WriteLine("== 1. 組合模式：運費 ==");
Order[] orders =
[
    new("台北", 1500, new Member("小明", IsVip: false)),
    new("台北", 300, new Member("小華", IsVip: true)),
    new("花蓮", 300, null),
    new("台北", 300, null),
];
foreach (Order order in orders)
{
    Console.WriteLine($"{order.City} {order.Total} 元：運費 {ShippingFee(order)}");
}

static int ShippingFee(Order order) => order switch
{
    { Total: >= 1000 } => 0,                                // 屬性模式 + 關聯模式
    { Buyer: { IsVip: true } } => 0,                        // 巢狀；也可以寫成 { Buyer.IsVip: true }
    { City: "花蓮" or "台東" } => 150,                      // 常數模式 + 邏輯模式
    _ => 80,
};

// ===== 2. 型別模式：不同型別，不同處理 =====
Console.WriteLine("\n== 2. 型別模式 ==");
object?[] values = [42, -5, "你好", "", new List<int> { 1, 2 }, 3.5, null];
foreach (object? value in values)
{
    Console.WriteLine(Describe(value));
}

static string Describe(object? value) => value switch
{
    int and < 0 => "負整數",                                // 型別 + 條件，不需要變數
    int n => $"整數 {n}",                                   // 宣告模式：順便取出來
    string { Length: 0 } => "空字串",
    string s => $"字串「{s}」",
    IEnumerable<int> numbers => $"一串整數，總和 {numbers.Sum()}",
    null => "null",
    _ => $"其他：{value.GetType().Name}",
};

// ===== 3. 位置模式與元組：同時看好幾個值 =====
Console.WriteLine("\n== 3. 位置模式與元組 ==");
Console.WriteLine($"{Where(new Point(0, 0))}、{Where(new Point(0, 5))}、{Where(new Point(3, 3))}、{Where(new Point(2, -1))}");

static string Where(Point point) => point switch
{
    (0, 0) => "原點",                                       // record 自動有 Deconstruct，所以可以用位置比對
    (0, _) or (_, 0) => "在軸上",
    var (x, y) when x == y => "在對角線上",                  // 模式只能和常數比；兩個變數互比要用 when
    _ => "其他",
};

State state = State.Idle;
foreach (Input step in new[] { Input.Coin, Input.Coin, Input.Push, Input.Push })
{
    State next = (state, step) switch                       // 狀態機：一行就是一條規則
    {
        (State.Idle, Input.Coin) => State.Paid,
        (State.Paid, Input.Push) => State.Idle,
        (var current, _) => current,                        // 其他組合：維持原狀
    };
    Console.WriteLine($"{state} + {step} → {next}");
    state = next;
}

// ===== 4. 清單模式：比對整串的形狀 =====
Console.WriteLine("\n== 4. 清單模式：解析指令 ==");
foreach (string line in new[] { "add 紅茶 3", "add 紅茶", "remove 紅茶 綠茶", "add 紅茶 三", "" })
{
    Console.WriteLine($"「{line}」→ {Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries))}");
}

static string Parse(string[] parts) => parts switch
{
    [] => "沒有輸入",
    ["add", var item] => $"加 1 個{item}",
    ["add", var item, var text] when int.TryParse(text, out int count) => $"加 {count} 個{item}",
    ["remove", .. var items] => $"移除 {items.Length} 種",   // .. 是其餘的部分，可以取出來
    [var command, ..] => $"看不懂 {command}",
};

Console.WriteLine($"頭尾相同：{IsSameEnds([1, 2, 1])}、{IsSameEnds([1, 2])}");
static bool IsSameEnds(int[] numbers) => numbers is [var first, .., var last] && first == last;

// ===== 5. 完整性：漏掉的情況，編譯器會提醒 =====
Console.WriteLine("\n== 5. 完整性檢查 ==");
Payment[] payments = [new Cash(100), new Card("1234"), new Transfer("822")];
foreach (Payment payment in payments)
{
    Console.WriteLine(Pay(payment));
}

// Payment 是 closed，編譯器知道只有三種；少寫一種會得到警告 CS8509，所以不要用 _ 蓋過去
static string Pay(Payment payment) => payment switch
{
    Cash { Amount: var amount } => $"現金 {amount} 元",
    Card { LastFour: var digits } => $"信用卡末四碼 {digits}",
    Transfer(var bank) => $"從 {bank} 銀行轉帳",
};

try
{
    Console.WriteLine(NameOf((State)99));
}
catch (SwitchExpressionException ex)
{
    Console.WriteLine($"enum 收到沒有定義的值：{ex.GetType().Name}");
}

#pragma warning disable CS8524                                // 沒有處理「未定義的 enum 值」，這裡故意示範會怎樣
static string NameOf(State state) => state switch
{
    State.Idle => "等待投幣",
    State.Paid => "已付款",
};
#pragma warning restore CS8524

// ===== 6. 三個容易寫錯的地方 =====
Console.WriteLine("\n== 6. 容易寫錯的地方 ==");
int number = 2;
Console.WriteLine($"2 不是 1 也不是 2？not (1 or 2)：{number is not (1 or 2)}");
#pragma warning disable CS9336                                // 編譯器會提醒 or 後面是多餘的，這裡故意示範
Console.WriteLine($"漏了括號，not 1 or 2：{number is not 1 or 2}");
#pragma warning restore CS9336
string? text = null;
Console.WriteLine($"null is var x：{text is var x}，null is {{ }}：{text is { }}，null is string：{text is string}");
double result = Math.Sqrt(-1);                                // 負數開根號得到 NaN
Console.WriteLine($"NaN 用 is 比：{result is double.NaN}，用 == 比：{result == double.NaN}");

// ---- 型別 ----
record Member(string Name, bool IsVip);
record Order(string City, decimal Total, Member? Buyer);
record Point(int X, int Y);

enum State { Idle, Paid }
enum Input { Coin, Push }

closed record class Payment;                                  // C# 15：只能在這個組件裡衍生
record class Cash(decimal Amount) : Payment;
record class Card(string LastFour) : Payment;
record class Transfer(string BankCode) : Payment;
