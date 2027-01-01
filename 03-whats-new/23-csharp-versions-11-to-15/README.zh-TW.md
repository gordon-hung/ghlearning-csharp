# 第 23 章：C# 版本演進（三）：C# 11–15

[English](README.md) ｜ 繁體中文

最後一段：C# 11 到 C# 15（.NET 7 到 .NET 11）。這段時間的重點是更好寫的字串與集合、更簡潔的類別宣告，以及擴充成員。

### 重點摘要

- C# 11：原始字串常值、清單模式、`required` 成員、泛型數學、UTF-8 字串常值、`file` 型別
- C# 12：主要建構函式、集合運算式、Lambda 參數預設值、任何型別都能取別名
- C# 13：`params` 集合、新的 `Lock` 型別、`\e` 跳脫字元、物件初始設定式裡的 `^`
- C# 14（.NET 10）：擴充成員、`field` 關鍵字、null 條件式指派、`nameof` 未繫結泛型、Lambda 參數修飾詞
- C# 15（.NET 11，這份筆記使用的版本）：集合運算式引數、聯集型別、封閉階層、擴充索引器、標籤 `break`／`continue`

### 觀念講解

**比喻：** 這幾年的更新像是把常用的工具放到桌面上。以前要繞幾步才做得到的事（宣告欄位再寫建構函式、`new List` 再一個個 `Add`），現在一個符號或一個關鍵字就做完。

#### C# 11（2022 年 11 月，.NET 7）

| 功能 | 一句話說明 | 相關章節 |
| --- | --- | --- |
| 原始字串常值 | `"""` 包住的文字，雙引號、換行都不用跳脫 | [第 2 章](../../01-get-started/02-variables-and-types/README.zh-TW.md) |
| 清單模式 | `[1, ..]` 比對「以 1 開頭」的陣列 | [第 4 章](../../01-get-started/04-conditionals/README.zh-TW.md)、[第 12 章](../../02-fundamentals/12-pattern-matching/README.zh-TW.md) |
| `required` 成員 | 建立物件時一定要給值，否則編譯錯誤 | [第 8 章](../../02-fundamentals/08-encapsulation/README.zh-TW.md)、[第 41 章](../../07-advanced-topics/41-system-text-json/README.zh-TW.md) |
| 泛型數學 | 一份 `Sum<T>` 同時適用 `int`、`decimal` 等所有數字型別 | [第 31 章](../../07-advanced-topics/31-generics-in-depth/README.zh-TW.md)、[第 32 章](../../07-advanced-topics/32-interfaces-and-variance/README.zh-TW.md) |
| UTF-8 字串常值 | `"C#"u8` 直接得到 UTF-8 位元組 | |
| `file` 型別 | 只在宣告它的檔案裡看得到 | |
| 其他 | 字串插值裡可以換行、泛型屬性標記、自動預設結構、`ref` 欄位、擴展 `nameof` 範圍 | |

#### C# 12（2023 年 11 月，.NET 8）

| 功能 | 一句話說明 | 相關章節 |
| --- | --- | --- |
| 主要建構函式 | `class BankAccount(string owner, decimal initialBalance)` | [第 8 章](../../02-fundamentals/08-encapsulation/README.zh-TW.md)、[第 14 章](../../02-fundamentals/14-solid-principles/README.zh-TW.md)、[第 16 章](../../02-fundamentals/16-clean-architecture/README.zh-TW.md) |
| 集合運算式 | `[1, 2, 3]`，搭配展開 `..` 接起其他集合 | [第 6 章](../../01-get-started/06-arrays-and-lists/README.zh-TW.md) |
| Lambda 參數預設值 | `(string who = "朋友") => ...` | [第 28 章](../../06-csharp-concepts/28-methods/README.zh-TW.md)、[第 29 章](../../06-csharp-concepts/29-delegates-and-events/README.zh-TW.md) |
| 任何型別都能取別名 | `using Point = (int X, int Y);` | |
| 其他 | 內嵌陣列、`ref readonly` 參數、實驗性屬性標記、攔截器（實驗性預覽） | |

#### C# 13（2024 年 11 月，.NET 9）

| 功能 | 一句話說明 | 相關章節 |
| --- | --- | --- |
| `params` 集合 | `params` 可以搭配 `List<int>`、`Span<T>` 等，不限陣列 | [第 6 章](../../01-get-started/06-arrays-and-lists/README.zh-TW.md) |
| 新的 `lock` 型別 | `lock` 的對象是 `System.Threading.Lock` 時，使用更有效率的鎖定方式 | [第 39 章](../../07-advanced-topics/39-locking-in-dotnet/README.zh-TW.md) |
| `\e` 跳脫字元 | 代表 ESC 字元（U+001B） | |
| 物件初始設定式裡的 `^` | `Slots = { [^1] = 1 }` 從尾端算位置 | |
| 其他 | 部分屬性與索引子、`ref struct` 可以實作介面、`allows ref struct` 約束、多載解析優先順序 | [第 36 章](../../07-advanced-topics/36-span-and-stackalloc/README.zh-TW.md)（`ref struct`）、[第 31 章](../../07-advanced-topics/31-generics-in-depth/README.zh-TW.md)（約束） |

#### C# 14（2025 年 11 月，.NET 10）

C# 14 是 .NET 10 的預設語言版本；這份筆記的範例專案使用 .NET 11，C# 14 的功能當然也都能用。

| 功能 | 一句話說明 | 相關章節 |
| --- | --- | --- |
| 擴充成員 | 用 `extension` 區塊替現有型別加上屬性、靜態成員，不只方法 | [第 24 章](../../04-linq/24-dictionary-and-linq/README.zh-TW.md)、[第 25 章](../../04-linq/25-linq-in-depth/README.zh-TW.md) |
| `field` 關鍵字 | 在屬性存取子裡用 `field` 代表編譯器產生的後援欄位 | [第 8 章](../../02-fundamentals/08-encapsulation/README.zh-TW.md) |
| null 條件式指派 | `profile?.Nickname = "小明";`，左邊是 null 就整句略過 | [第 3 章](../../01-get-started/03-input-output/README.zh-TW.md)、[第 29 章](../../06-csharp-concepts/29-delegates-and-events/README.zh-TW.md)（訂閱事件） |
| `nameof` 未繫結泛型 | `nameof(List<>)` 得到 `"List"` | |
| 簡單 Lambda 參數修飾詞 | `(text, out result) => ...`，不寫型別也能加 `out` | |
| 其他 | 更多 `Span<T>` 隱含轉換、部分建構函式與事件、使用者自訂複合指派運算子 | [第 36 章](../../07-advanced-topics/36-span-and-stackalloc/README.zh-TW.md)（`Span<T>`）、[第 29 章](../../06-csharp-concepts/29-delegates-and-events/README.zh-TW.md)（部分事件） |

擴充成員的寫法：在靜態類別裡寫 `extension(接收者)` 區塊，裡面的成員就像接收者型別本身的成員。只寫型別、不寫參數名稱時，裡面放的是靜態擴充成員：

```csharp
static class CollectionExtensions
{
    extension<T>(ICollection<T> source)
    {
        public bool IsEmpty => source.Count == 0;          // 呼叫方式：list.IsEmpty
    }

    extension(int)
    {
        public static string TypeLabel => "Int32";         // 呼叫方式：int.TypeLabel
    }
}
```

#### C# 15（2026 年 11 月，.NET 11）

這份筆記的範例專案都使用 .NET 11，所以預設就是 C# 15。

| 功能 | 一句話說明 | 相關章節 |
| --- | --- | --- |
| 集合運算式引數 | 在 `[...]` 第一個位置用 `with(...)` 傳入容量、比較子 | [第 6 章](../../01-get-started/06-arrays-and-lists/README.zh-TW.md)、[第 13 章](../../02-fundamentals/13-iterators-and-collections/README.zh-TW.md) |
| 聯集型別 | `union Pet(Cat, Dog, Bird);`：值只會是這幾種之一 | [第 9 章](../../02-fundamentals/09-inheritance-and-interfaces/README.zh-TW.md)、[第 41 章](../../07-advanced-topics/41-system-text-json/README.zh-TW.md) |
| 封閉階層 | `closed` 類別只能在同一個組件裡被繼承，`switch` 能檢查是否列完 | [第 9 章](../../02-fundamentals/09-inheritance-and-interfaces/README.zh-TW.md)、[第 12 章](../../02-fundamentals/12-pattern-matching/README.zh-TW.md) |
| 擴充索引器 | 在 `extension` 區塊裡宣告索引子 | [第 24 章](../../04-linq/24-dictionary-and-linq/README.zh-TW.md) |
| 標籤 `break`／`continue` | 直接跳出或繼續外層迴圈 | [第 5 章](../../01-get-started/05-loops/README.zh-TW.md) |
| 其他 | 舊執行階段上的非虛擬靜態介面成員、記憶體安全（預覽功能） | |

前五項都在下面的範例程式裡：

- **集合運算式引數**：`[with(capacity: words.Length * 2), .. words]` 把 `with(...)` 裡的引數交給集合的建構函式，所以 `names` 的容量是 6；`HashSet` 傳入忽略大小寫的比較子後，`"Hello"`、`"HELLO"`、`"hello"` 只算 1 個。
- **聯集型別**：`union Pet(Cat, Dog, Bird);` 宣告 `Pet` 的值只會是這三種之一。`switch` 列完三種情況後不需要 `_`，少列一種編譯器會提醒。
- **封閉階層**：`closed record class GateState` 的子類別只能寫在同一個組件裡，編譯器知道所有可能的子類別，所以 `switch` 列完 `Closed` 和 `Open` 就夠了。
- **擴充索引器**：在 `extension(IEnumerable<int> sequence)` 區塊裡宣告 `this[int index]`，任何 `IEnumerable<int>` 都能用 `sequence[2]` 取值。
- **標籤 `break`／`continue`**：在外層迴圈前加上 `outer:`，內層的 `break outer;` 就直接跳出兩層。沒有標籤時，`break` 和 `continue` 仍然只作用在最內層。

### 範例程式

範例依版本分段，涵蓋 C# 11 到 C# 15。

```csharp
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
```

幾個值得看的輸出：

- C# 11 段落：原始字串常值原樣印出含雙引號的 JSON；`Sum` 同一份程式碼算出 int 加總 6 與 decimal 加總 4.0。
- C# 12 段落：`[.. first, .. second, 5]` 得到 1, 2, 3, 4, 5。
- C# 13 段落：初始設定式 `[^1] = 1, [^2] = 2, [^3] = 3` 從尾端填入，印出 3, 2, 1。
- C# 14 段落：設定 120 分被 `set` 擋下，分數維持 85；`profile` 是 null 時那行指派完全不會執行。
- C# 15 段落：`names` 容量 6、忽略大小寫的 `set` 只有 1 個；`switch` 從聯集型別取出 Rex；`break outer` 在 3 x 7 = 21 時直接跳出兩層迴圈。

### 常見錯誤

- **在 .NET 10 專案裡用 C# 15 語法**：會出現語言版本不支援的編譯錯誤。C# 15 需要 .NET 11 SDK 與 `net11.0`。這份筆記的範例專案都已經是 `net11.0`，自己另外建立專案時要確認 `TargetFramework`。
- **原始字串的縮排對不齊**：結尾 `"""` 所在的欄位決定要去掉多少縮排，內容每一行都至少要縮排到那個位置，否則編譯錯誤。
- **忘了給 `required` 屬性**：`new Member()` 沒有設定 `Name` 會編譯失敗，必須寫成 `new Member { Name = "小美" }`。
- **以為主要建構函式的參數會自動變成屬性**：一般 class 的主要建構函式參數不會變成公開屬性（record 才會），要像範例一樣自己寫 `public string Owner { get; } = owner;`。
- **類別裡已經有名為 `field` 的成員**：C# 14 起 `field` 在屬性存取子裡是關鍵字，舊程式碼的同名欄位要改寫成 `this.field` 或 `@field`，或乾脆改名。

### 資料來源與延伸閱讀

- [Microsoft Learn：C# 的歷史](https://learn.microsoft.com/zh-tw/dotnet/csharp/whats-new/csharp-version-history)
- [Microsoft Learn：C# 13 的新功能](https://learn.microsoft.com/zh-tw/dotnet/csharp/whats-new/csharp-13)
- [Microsoft Learn：C# 14 的新功能](https://learn.microsoft.com/zh-tw/dotnet/csharp/whats-new/csharp-14)
- [Microsoft Learn：C# 15 的新功能](https://learn.microsoft.com/zh-tw/dotnet/csharp/whats-new/csharp-15)
- [dotnet/csharplang（GitHub）：Language Version History（英文）](https://github.com/dotnet/csharplang/blob/main/Language-Version-History.md)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 03-whats-new/23-csharp-versions-11-to-15
dotnet run
```

---

[← 上一章](../22-csharp-versions-7-to-10/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../../04-linq/24-dictionary-and-linq/README.zh-TW.md)
