# 第 22 章：C# 版本演進（二）：C# 7.0–10

[English](README.md) ｜ 繁體中文

C# 7 起開始有小版本更新（7.1、7.2、7.3），C# 8 以後每年 11 月隨 .NET 一起推出新版。這一章看 C# 7.0 到 C# 10：元組、模式比對、可為 null 的參考型別、record 和頂層陳述式都在這段時間加入。

### 重點摘要

- C# 7.0–7.3：`out` 變數、元組與解構、型別模式、區域函式、捨棄、數字常值、throw 運算式
- C# 8：`switch` 運算式、屬性與元組模式、可為 null 的參考型別、索引與範圍、`??=`、`using` 宣告、預設介面成員、非同步串流
- C# 9：record、`init`、`with`、頂層陳述式、關聯與邏輯模式、目標型別 `new`
- C# 10：record struct、`global using`、檔案範圍命名空間、擴充屬性模式、Lambda 改進

### 觀念講解

**比喻：** 如果前六版是在蓋房子，這四版比較像裝修：房子的結構沒變，但每個角落都變得更順手，同樣的意思可以用更少的程式碼說清楚。

#### C# 7.0（2017 年 3 月，Visual Studio 2017）

| 功能 | 一句話說明 | 相關章節 |
| --- | --- | --- |
| `out` 變數 | `int.TryParse("123", out int parsed)`，在呼叫處宣告 | [第 24 章](../../04-linq/24-dictionary-and-linq/README.zh-TW.md)、[第 20 章](../../02-fundamentals/20-exception-handling/README.zh-TW.md) |
| 元組與解構 | `(int min, int max) = MinMax(data);` 一次拿回兩個值 | [第 28 章](../../06-csharp-concepts/28-methods/README.zh-TW.md) |
| 模式比對 | `value is int number`：判斷型別並同時取出值；`x is null` 檢查 null | [第 4 章](../../01-get-started/04-conditionals/README.zh-TW.md)、[第 9 章](../../02-fundamentals/09-inheritance-and-interfaces/README.zh-TW.md)、[第 12 章](../../02-fundamentals/12-pattern-matching/README.zh-TW.md) |
| 區域函式 | 寫在方法（或主程式）裡面的方法 | [第 28 章](../../06-csharp-concepts/28-methods/README.zh-TW.md) |
| 擴充的運算式主體成員 | 建構函式、存取子也能用 `=>` | |
| 捨棄 `_` | 不需要的值丟掉，例如 `out _` | [第 4 章](../../01-get-started/04-conditionals/README.zh-TW.md) |
| 二進位常值、數字分隔符號 | `0b1010_1010`、`1_000_000` | [第 2 章](../../01-get-started/02-variables-and-types/README.zh-TW.md) |
| throw 運算式 | `input ?? throw new ArgumentNullException(...)` | [第 20 章](../../02-fundamentals/20-exception-handling/README.zh-TW.md) |
| 一般化的非同步傳回型別 | `async` 方法可以回傳 `ValueTask<T>` 等 `Task` 以外的型別 | [第 27 章](../../05-asynchronous-programming/27-advanced-async/README.zh-TW.md) |
| 其他 | `ref` 區域變數、`ref` 傳回 | |

#### C# 7.1、7.2、7.3（2017 年 8 月–2018 年 5 月）

- **7.1**：`async Main`（進入點可以是非同步）、`default` 常值（`int zero = default;`）、推斷元組元素名稱（`var pair = (min, max);` 之後可以寫 `pair.max`）。
- **7.2**：非尾端具名引數（`Describe(name: "小明", 20)`）、數字常值前導底線（`0x_FF`）、`private protected`、`in` 參數、`readonly struct`、`ref struct`。
- **7.3**：元組可以用 `==`、`!=` 比較，以及更多讓安全程式碼跑得跟不安全程式碼一樣快的改進；泛型約束可以寫 `Enum`、`Delegate` 與 `unmanaged`（見[第 31 章](../../07-advanced-topics/31-generics-in-depth/README.zh-TW.md)）。

`in`、`ref struct` 這類功能主要是為了效能，入門時知道有這些名字就夠了。`Span<T>`、`ref struct` 與 `stackalloc` 的用法和量測結果見[第 36 章](../../07-advanced-topics/36-span-and-stackalloc/README.zh-TW.md)。

#### C# 8（2019 年 9 月，.NET Core 3.0）

第一個專門以 .NET Core 為目標的主要版本，部分功能需要新的執行階段支援。

| 功能 | 一句話說明 | 相關章節 |
| --- | --- | --- |
| `switch` 運算式 | `score switch { >= 90 => "A", _ => "C" }` | [第 4 章](../../01-get-started/04-conditionals/README.zh-TW.md) |
| 屬性模式、元組模式、位置模式 | `{ City: "台北", Total: >= 1000 }`、`(first, second) switch { ... }` | [第 4 章](../../01-get-started/04-conditionals/README.zh-TW.md)、[第 12 章](../../02-fundamentals/12-pattern-matching/README.zh-TW.md) |
| 可為 null 的參考型別 | `string?` 表示可能是 null，編譯器幫忙追蹤 | [第 3 章](../../01-get-started/03-input-output/README.zh-TW.md)、[第 11 章](../../02-fundamentals/11-nullable-reference-types/README.zh-TW.md) |
| 索引與範圍 | `week[^1]` 最後一個，`week[0..5]` 前五個 | [第 6 章](../../01-get-started/06-arrays-and-lists/README.zh-TW.md) |
| Null 聯合指派 `??=` | null 時才指派 | [第 3 章](../../01-get-started/03-input-output/README.zh-TW.md) |
| `using` 宣告 | `using var sw = ...;` 離開範圍自動釋放 | [第 20 章](../../02-fundamentals/20-exception-handling/README.zh-TW.md) |
| 預設介面成員 | 介面裡可以寫預設做法 | [第 9 章](../../02-fundamentals/09-inheritance-and-interfaces/README.zh-TW.md)、[第 32 章](../../07-advanced-topics/32-interfaces-and-variance/README.zh-TW.md) |
| 非同步串流 | `IAsyncEnumerable<T>` 搭配 `await foreach` | [第 26 章](../../05-asynchronous-programming/26-async-await/README.zh-TW.md)、[第 27 章](../../05-asynchronous-programming/27-advanced-async/README.zh-TW.md) |
| 其他 | 唯讀成員、靜態區域函式、可處置的 `ref struct`、`notnull` 約束 | [第 36 章](../../07-advanced-topics/36-span-and-stackalloc/README.zh-TW.md)、[第 31 章](../../07-advanced-topics/31-generics-in-depth/README.zh-TW.md)（`notnull`） |

#### C# 9（2020 年 11 月，.NET 5）

三個方向：去除不必要的樣板程式碼、把資料和演算法分開、在更多地方使用模式。

| 功能 | 一句話說明 | 相關章節 |
| --- | --- | --- |
| record | `record Person(string Name, int Age);` 一行宣告資料型別，用值比較相等 | [第 7 章](../../02-fundamentals/07-classes-and-objects/README.zh-TW.md)、[第 9 章](../../02-fundamentals/09-inheritance-and-interfaces/README.zh-TW.md)、[第 10 章](../../02-fundamentals/10-records-and-structs/README.zh-TW.md)、[第 14 章](../../02-fundamentals/14-solid-principles/README.zh-TW.md)、[第 17 章](../../02-fundamentals/17-ddd-domain-model/README.zh-TW.md)、[第 24 章](../../04-linq/24-dictionary-and-linq/README.zh-TW.md) |
| `init` 存取子 | 只能在建立物件時設定 | [第 8 章](../../02-fundamentals/08-encapsulation/README.zh-TW.md) |
| `with` 運算式 | `a with { Age = 21 }` 複製一份並改一個值 | [第 9 章](../../02-fundamentals/09-inheritance-and-interfaces/README.zh-TW.md) |
| 頂層陳述式 | 不必寫 `namespace`、`class Program`、`static void Main` | [第 1 章](../../01-get-started/01-environment/README.zh-TW.md) |
| 關聯模式、邏輯模式 | `>= 15 and < 26`、`is not null` | [第 4 章](../../01-get-started/04-conditionals/README.zh-TW.md)、[第 12 章](../../02-fundamentals/12-pattern-matching/README.zh-TW.md)、[第 15 章](../../02-fundamentals/15-three-tier-architecture/README.zh-TW.md)、[第 18 章](../../02-fundamentals/18-vertical-slice-architecture/README.zh-TW.md) |
| 目標型別 `new` | `Person a = new("小明", 20);` | [第 7 章](../../02-fundamentals/07-classes-and-objects/README.zh-TW.md)、[第 19 章](../../02-fundamentals/19-architecture-comparison/README.zh-TW.md) |
| 其他 | 原生大小整數、函式指標、模組初始設定式、共變傳回型別、`static` 匿名函式、Lambda 捨棄參數、沒有約束的 `T?` | [第 35 章](../../07-advanced-topics/35-native-interop/README.zh-TW.md)（函式指標）、[第 29 章](../../06-csharp-concepts/29-delegates-and-events/README.zh-TW.md)（`static` 與捨棄參數）、[第 31 章](../../07-advanced-topics/31-generics-in-depth/README.zh-TW.md)（`T?`） |

#### C# 10（2021 年 11 月，.NET 6）

| 功能 | 一句話說明 | 相關章節 |
| --- | --- | --- |
| record struct | `record struct Money(decimal Amount, string Currency);` | [第 10 章](../../02-fundamentals/10-records-and-structs/README.zh-TW.md)、[第 41 章](../../07-advanced-topics/41-system-text-json/README.zh-TW.md) |
| `global using` | 整個專案共用的 `using`，`ImplicitUsings` 就是靠它 | [第 1 章](../../01-get-started/01-environment/README.zh-TW.md) |
| 檔案範圍命名空間 | `namespace Ledger.Models;` 少一層大括號 | |
| 擴充屬性模式 | `{ Address.City: "台中" }` | [第 4 章](../../01-get-started/04-conditionals/README.zh-TW.md) |
| Lambda 改進 | 自然型別（可以用 `var` 接）、明確傳回型別、可加屬性標記 | [第 29 章](../../06-csharp-concepts/29-delegates-and-events/README.zh-TW.md)、[第 43 章](../../07-advanced-topics/43-aspnet-core-web-api/README.zh-TW.md) |
| 常數插值字串 | 內容都是常數時，`const` 也能用 `$"..."` | [第 2 章](../../01-get-started/02-variables-and-types/README.zh-TW.md) |
| 其他 | 結構型別改進、插值字串處理常式、`CallerArgumentExpression`、同一個解構裡同時指派與宣告 | |

`global using` 和檔案範圍命名空間通常寫在獨立的檔案裡，這份筆記的範例都是單一 `Program.cs`，所以用片段示意：

```csharp
// GlobalUsings.cs
global using System.Text;

// Models.cs
namespace Ledger.Models;   // 檔案範圍命名空間：整個檔案都在這個命名空間裡，少一層大括號

public record Entry(string Note, decimal Amount);
```

### 範例程式

範例依版本分段，`Program.cs` 本身就是 C# 9 的頂層陳述式。

```csharp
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
```

幾個值得看的輸出：

- C# 7.0 段落：`MinMax` 用元組一次交回最小 1、最大 9。
- C# 8 段落：`week[^1]` 是 7，`week[0..5]` 是 1 到 5；`await foreach` 每隔 0.1 秒拿到一個 tick。
- C# 9 段落：兩個內容相同的 record 用 `==` 比較得到 True；`with` 印出 `Person { Name = 小明, Age = 21 }`，record 會自動產生好讀的 `ToString`。
- C# 10 段落：`customer is { Address.City: "台中" }` 直接比對到巢狀屬性。

### 常見錯誤

- **以為 record 和 class 一樣用參考比較**：兩個內容相同的 record 用 `==` 會得到 True；兩個內容相同的 class 物件則是 False（除非你自己改寫比較方式）。
- **範圍的結尾以為有包含**：`week[0..5]` 取的是索引 0 到 4，結尾 5 不包含。`^1` 則是倒數第一個，不是 `^0`。
- **對 `init` 屬性重新指派**：`product.Name = "鉛筆";` 在建立之後會編譯錯誤，`init` 只能在 `new` 的時候設定。
- **以為 `string?` 會在執行時擋下 null**：可為 null 的參考型別只會在編譯時給警告，執行時不會自動檢查。看到警告要認真處理。
- **元組模式裡漏了平手的情況**：`switch` 是由上往下比對，`var (x, y) when x == y` 要放在 `_` 之前才會生效。

### 資料來源與延伸閱讀

- [Microsoft Learn：C# 的歷史](https://learn.microsoft.com/zh-tw/dotnet/csharp/whats-new/csharp-version-history)
- [Microsoft Learn：元組型別](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/builtin-types/value-tuples)
- [Microsoft Learn：解構元組和其他型別](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/patterns/deconstruct)
- [Microsoft Learn：模式](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/patterns)
- [Microsoft Learn：可為 null 的參考型別](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/null-safety/nullable-reference-types)
- [Microsoft Learn：記錄](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/builtin-types/record)
- [dotnet/csharplang（GitHub）：Language Version History（英文）](https://github.com/dotnet/csharplang/blob/main/Language-Version-History.md)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 03-whats-new/22-csharp-versions-7-to-10
dotnet run
```

---

[← 上一章](../21-csharp-versions-1-to-6/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../23-csharp-versions-11-to-15/README.zh-TW.md)
