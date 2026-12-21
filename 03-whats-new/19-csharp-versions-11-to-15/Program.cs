using System.Numerics;
using Point = (int X, int Y);   // C# 12：任何型別都能取別名，包括元組

// ===== C# 11：原始字串常值、清單模式、required、泛型數學、UTF-8 字串常值、file 型別 =====
Console.WriteLine("== C# 11 ==");
string json = """
    {
      "name": "小明",
      "note": "裡面的 "雙引號" 不用跳脫"
    }
    """;                                                  // 原始字串常值：三個雙引號
Console.WriteLine(json);

int[] nums = [1, 2, 3, 4];
Console.WriteLine(nums switch
{
    [] => "空的",
    [1, ..] => "以 1 開頭",                              // 清單模式：.. 代表「其餘任意個」
    _ => "其他"
});

var member = new Member { Name = "小美" };                // required：沒給 Name 會編譯錯誤
Console.WriteLine($"required：{member.Name}");

Console.WriteLine($"泛型數學：int 加總 {Sum([1, 2, 3])}，decimal 加總 {Sum([1.5m, 2.5m])}");

ReadOnlySpan<byte> utf8 = "C#"u8;                         // UTF-8 字串常值
Console.WriteLine($"\"C#\"u8 的位元組數：{utf8.Length}");

Console.WriteLine(Helper.Version);                        // file 型別：只在這個檔案看得到

// ===== C# 12：主要建構函式、集合運算式、Lambda 預設參數、任何型別別名 =====
Console.WriteLine("\n== C# 12 ==");
var account = new BankAccount("小明", 1000);              // 主要建構函式
account.Deposit(500);
Console.WriteLine($"主要建構函式：{account.Owner} 餘額 {account.Balance}");

int[] first = [1, 2];
int[] second = [3, 4];
List<int> all = [.. first, .. second, 5];                 // 集合運算式 + 展開 ..
Console.WriteLine($"集合運算式：{string.Join(", ", all)}");

var greet = (string who = "朋友") => $"嗨，{who}";        // Lambda 參數預設值
Console.WriteLine($"{greet()}／{greet("小華")}");

Point origin = (0, 0);                                    // 用別名 Point 代表 (int X, int Y)
Console.WriteLine($"型別別名：原點 ({origin.X}, {origin.Y})");

// ===== C# 13：params 集合、新的 Lock 型別、\e 跳脫字元、物件初始設定式裡的 ^ =====
Console.WriteLine("\n== C# 13 ==");
Console.WriteLine($"params 集合：{Total(1, 2, 3)}");     // params 不再限定陣列

var gate = new Lock();                                    // System.Threading.Lock
lock (gate)
{
    Console.WriteLine("lock 使用新的 Lock 型別");
}

Console.WriteLine($"\\e 是 ESC 字元，代碼 {(int)'\e'}");

var countdown = new Countdown { Slots = { [^1] = 1, [^2] = 2, [^3] = 3 } };   // 初始設定式裡用 ^ 從尾端算
Console.WriteLine($"物件初始設定式裡的 ^：{string.Join(", ", countdown.Slots)}");

// ===== C# 14：擴充成員、field 關鍵字、null 條件式指派、nameof 未繫結泛型、Lambda 參數修飾詞 =====
Console.WriteLine("\n== C# 14 ==");
List<int> empty = [];
Console.WriteLine($"擴充屬性：empty.IsEmpty = {empty.IsEmpty}，all.IsEmpty = {all.IsEmpty}");
Console.WriteLine($"靜態擴充成員：int.TypeLabel = {int.TypeLabel}");

var score = new StudentScore();
score.Score = 85;
score.Score = 120;                                         // field 關鍵字讓驗證寫起來更短
Console.WriteLine($"field 關鍵字：分數維持 {score.Score}");

Profile? profile = null;
profile?.Nickname = "不會執行";                            // null 條件式指派：左邊是 null 就整句略過
profile = new Profile();
profile?.Nickname = "小明";
Console.WriteLine($"null 條件式指派：{profile?.Nickname}");

Console.WriteLine($"nameof(List<>) = {nameof(List<>)}");   // 不用再寫 List<int>

TryParse<int> parse = (text, out result) => int.TryParse(text, out result);   // 參數不寫型別也能加 out
Console.WriteLine($"Lambda 參數修飾詞：{(parse("42", out int n) ? n : -1)}");

// ===== C# 15：集合運算式引數、聯集型別、封閉階層、擴充索引器、標籤 break／continue =====
Console.WriteLine("\n== C# 15 ==");
string[] words = ["one", "two", "three"];
List<string> names = [with(capacity: words.Length * 2), .. words];          // with(...) 把容量傳給建構函式
HashSet<string> set = [with(StringComparer.OrdinalIgnoreCase), "Hello", "HELLO", "hello"];
Console.WriteLine($"集合運算式引數：names 容量 {names.Capacity}，忽略大小寫的 set 只有 {set.Count} 個");

Pet pet = new Dog("Rex");                                   // 聯集型別：值只會是 Cat、Dog、Bird 之一
string petName = pet switch
{
    Dog d => d.Name,
    Cat c => c.Name,
    Bird b => b.Name,                                       // 三種都列出來就不需要 _
};
Console.WriteLine($"聯集型別：{petName}");

Console.WriteLine($"封閉階層：{DescribeGate(new Open(50))}、{DescribeGate(new Closed())}");

IEnumerable<int> sequence = Enumerable.Range(1, 10);
Console.WriteLine($"擴充索引器：sequence[2] = {sequence[2]}");

outer: for (int i = 1; i <= 9; i++)                         // 標籤 break：直接跳出外層迴圈
{
    for (int j = 1; j <= 9; j++)
    {
        if (i * j > 20)
        {
            Console.WriteLine($"標籤 break：第一個大於 20 的乘積是 {i} x {j} = {i * j}");
            break outer;
        }
    }
}

// ---- 區域函式 ----
T Sum<T>(T[] values) where T : INumber<T>                  // C# 11：泛型數學
{
    T total = T.Zero;
    foreach (T v in values)
    {
        total += v;
    }
    return total;
}

int Total(params List<int> values) => values.Sum();        // C# 13：params 搭配 List<int>

string DescribeGate(GateState state) => state switch        // C# 15：封閉階層讓 switch 能檢查是否列齊
{
    Closed => "關閉",
    Open(var percent) => $"開啟 {percent}%",
};

// ---- 型別定義 ----
class Member
{
    public required string Name { get; init; }             // C# 11：required
}

file static class Helper                                   // C# 11：file 型別
{
    public static string Version => "file 型別：Helper 只在 Program.cs 裡可用";
}

class BankAccount(string owner, decimal initialBalance)    // C# 12：主要建構函式
{
    public string Owner { get; } = owner;
    public decimal Balance { get; private set; } = initialBalance;

    public void Deposit(decimal amount) => Balance += amount;
}

class Countdown
{
    public int[] Slots { get; } = new int[3];
}

static class CollectionExtensions
{
    extension<T>(ICollection<T> source)                    // C# 14：擴充區塊
    {
        public bool IsEmpty => source.Count == 0;          // 擴充屬性
    }

    extension(int)                                         // 只寫型別：靜態擴充成員
    {
        public static string TypeLabel => "Int32";
    }
}

class StudentScore
{
    public int Score
    {
        get;
        set
        {
            if (value is < 0 or > 100)
            {
                Console.WriteLine($"分數 {value} 不合理，請輸入 0 到 100");
                return;
            }
            field = value;                                 // C# 14：field 代表編譯器產生的後援欄位
        }
    }
}

class Profile
{
    public string Nickname { get; set; } = "";
}

delegate bool TryParse<T>(string text, out T result);

record class Cat(string Name);                             // C# 15：聯集型別的成員
record class Dog(string Name);
record class Bird(string Name);
union Pet(Cat, Dog, Bird);

closed record class GateState;                             // C# 15：封閉階層，只能在同一個組件裡衍生
record class Closed : GateState;
record class Open(float Percent) : GateState;

static class SequenceIndexer
{
    extension(IEnumerable<int> sequence)                   // C# 15：擴充索引器
    {
        public int this[int index] => sequence.ElementAt(index);
    }
}
