# 第 31 章：泛型深入：約束、裝箱與泛型數學

[English](README.md) ｜ 繁體中文

[第 6 章](../../01-get-started/06-arrays-and-lists/README.zh-TW.md)用過 `List<T>`，也寫過一個簡單的泛型方法。這一章看自己設計泛型型別與方法時會遇到的事：怎麼用約束規定 `T` 的能力、泛型為什麼能避開裝箱，以及怎麼寫一份適用所有數字型別的程式。

前置知識：[第 6 章 陣列與清單（泛型）](../../01-get-started/06-arrays-and-lists/README.zh-TW.md)、[第 10 章 record 與 struct](../../02-fundamentals/10-records-and-structs/README.zh-TW.md)、[第 7 章 類別與物件（值型別與參考型別）](../../02-fundamentals/07-classes-and-objects/README.zh-TW.md)、[第 9 章 繼承與介面](../../02-fundamentals/09-inheritance-and-interfaces/README.zh-TW.md)、[第 29 章 委派與事件（`Func`）](../../06-csharp-concepts/29-delegates-and-events/README.zh-TW.md)。

### 重點摘要

- 每一種型別引數都產生獨立的型別：`RecentList<string>` 和 `RecentList<int>` 不能互換，靜態欄位也各有一份
- 沒有約束的 `T` 只能當成 `object` 用；`where` 先規定 `T` 的能力，換來在方法裡使用那些能力
- 沒有約束的 `T?` 對值型別沒有作用：`T` 是 `int` 時，`default` 是 0，不是 `null`
- 值型別轉成 `object` 或介面會裝箱，配置一個新物件，拿到的還是複本；泛型不用裝箱
- 泛型數學：`where T : INumber<T>` 讓一份程式適用 `int`、`double`、`decimal` 等數字型別

### 觀念講解

**比喻：** 泛型像可以換標籤的收納盒設計圖。圖上寫著「裝 `T`」，照圖做出來的「裝襪子的盒子」和「裝餐具的盒子」是兩種不同的盒子，不會裝錯。約束像徵才條件：條件開得越多，符合的人越少，但你能放心交代的工作也越多。

#### 泛型型別：每一種都是獨立的型別

`RecentList<T>` 是設計圖（開放型別），`RecentList<string>` 才是能建立物件的型別（封閉型別）。型別引數不同，就是不同的型別：

- `RecentList<object>` 不能指派給 `RecentList<int>`（CS0029）。介面和委派在某些條件下可以轉換，那是[第 32 章](../32-interfaces-and-variance/README.zh-TW.md)的共變數與反變數。
- **靜態欄位每個封閉型別各有一份**。範例的 `Created` 在 `RecentList<string>` 是 1，在 `RecentList<int>` 是 2。想要全部共用一份，就把欄位放在另一個非泛型的類別裡。

型別資訊在執行時仍然存在，所以 `typeof(T)` 問得到真正的型別，用反射也查得到（見[第 30 章](../30-reflection-and-attributes/README.zh-TW.md)）。依官方文件，執行階段會為每一種值型別各產生一份專用的程式碼，所有參考型別則共用一份。

#### 型別推斷與 `default`

呼叫泛型方法時，編譯器會從引數推斷 `T`，所以 `TypeNameOf(numbers[0])` 不用寫 `<int>`。它只看引數，不看回傳值要指派給誰：`T Make<T>()` 沒有參數可以推斷，一定要寫成 `Make<int>()`，否則是 CS0411。只要有一個型別參數推斷不出來，就要全部寫出來，範例的 `Average<int, double>` 就是這樣。

`default` 是「這個型別的預設值」：參考型別是 `null`，數字是 0，`bool` 是 `false`。容易誤會的是 `T?`：沒有約束時，`T?` 只表示「如果 `T` 是參考型別，可能是 `null`」。`T` 是 `int` 時它還是 `int`，所以範例找不到整數時得到 0，看起來像真的找到了 0。需要分辨時，用 `where T : struct` 讓 `T?` 變成 `Nullable<T>`，或改用 `bool TryFind(..., out T result)` 的形式。

#### 約束：規定 `T` 要有什麼能力

沒有約束時，編譯器只知道 `T` 是某種 `object`，連 `==` 都不能用（CS0019）。加上 `where` 之後，能傳進來的型別變少，方法裡能做的事變多：

| 約束 | 意思 | 換來的能力 | 不符合時 |
| --- | --- | --- | --- |
| `where T : IComparable<T>` | 要實作這個介面，可以寫好幾個介面 | 呼叫介面的成員 | CS0311、CS0315 |
| `where T : 某個類別` | 是這個類別或它的衍生類別 | 使用類別的成員 | CS0311 |
| `where T : class` | 參考型別 | 可以是 `null`、可以比較是不是同一個物件 | CS0452 |
| `where T : struct` | 不可為 null 的值型別 | `T?` 就是 `Nullable<T>` | CS0453 |
| `where T : new()` | 有公開的無參數建構函式 | 寫 `new T()` | CS0310 |
| `where T : notnull` | 不可為 null | 適合當字典的鍵 | 警告 CS8714 |
| `where T : unmanaged` | 值型別，而且裡面完全沒有參考 | 當成一塊記憶體讀寫 | CS8377 |
| `where T : struct, Enum` | 列舉 | 用 `Enum.GetNames<T>()` 等方法 | CS0453、CS0315 |

- 可以組合，例如 `where T : class, new()`。`class`、`struct`、`notnull`、`unmanaged` 只能選一個而且寫在最前面，`new()` 寫在一般約束的最後（放錯位置是 CS0401）。
- 不能用約束區分多載：兩個方法只有 `where` 不同，會是重複定義（CS0111）。
- `where T : allows ref struct`（C# 13）方向相反，是**放寬**限制，讓 `Span<T>` 這類 `ref struct` 也能當型別引數。`ref struct` 的限制見[第 36 章](../36-span-and-stackalloc/README.zh-TW.md)。
- 只加真的用得到的約束。範例的 `Total` 只需要「有零、能相加」，所以沒有要求整個 `INumber<T>`，自己寫的 `Money` 才能用。

**`class` 約束下的 `==` 比的是同一個物件**，就算 `T` 是 `string` 也一樣：編譯器在這裡只知道 `T` 是參考型別，不會用 `string` 自己的 `==`。範例的兩個字串內容相同，結果是 `False`。要比較內容就用 `EqualityComparer<T>.Default.Equals(a, b)`，或加上 `IEquatable<T>` 約束。

#### 泛型與裝箱

值型別（`int`、`struct`）轉成 `object` 或介面型別時，執行階段要在受控堆積上配置一個物件，把值複製進去，這叫**裝箱**（boxing）；轉回來叫拆箱。範例把 1,000 個 `int` 放進 `object[]`，配置了 24,000 個位元組，每個 24 個位元組；放進 `T[]` 則是 0。這些物件之後都要由 GC 回收（見[第 34 章](../34-garbage-collection/README.zh-TW.md)）。這也是要用 `List<int>`、不用舊的 `ArrayList` 的原因之一。

裝箱還會造成邏輯錯誤，因為箱子裡是**複本**。範例的 `IncreaseBoxed(ICounter counter)` 收介面，`struct` 傳進去時裝箱，加 1 加在箱子裡，原本的值還是 0。`Increase<T>(ref T counter) where T : ICounter` 的 `T` 就是 `Counter` 本身，沒有裝箱，再搭配 `ref`，原本的值就變成 1。

所以要接受「任何實作某介面的型別」時有兩種寫法：參數直接寫介面，簡單，適合大多數情況；寫成有約束的 `T`，值型別不用裝箱，而且方法裡知道確切的型別，可以回傳同樣的 `T`。

#### 泛型數學

以前沒辦法寫「能相加的型別」，所以每種數字都要各寫一份多載。C# 11 讓介面可以規定靜態成員與運算子（靜態抽象成員，語法見[第 32 章](../32-interfaces-and-variance/README.zh-TW.md)），.NET 7 起的數字型別都實作了 `INumber<T>` 等介面。加上 `where T : INumber<T>` 就能用 `T.Zero`、`+`、`/` 和比較運算子。

- **除法照 `T` 的規則算**。`Average<int, int>([1, 2])` 是 1，因為整數除法會捨去小數。所以範例多一個 `TResult`，讓呼叫的人選擇用 `double` 計算，得到 1.5。
- **不同型別之間要明確轉換**，而且要選放不下時怎麼辦。把 300 轉成最大只到 255 的 `byte`：`CreateChecked` 丟出 `OverflowException`、`CreateSaturating` 停在最大值 255、`CreateTruncating` 只留下低位元得到 44。
- **自己的型別也能參加**。`Money` 只實作 `IAdditionOperators` 和 `IAdditiveIdentity`，就能用 `Total` 加總。
- **`IParsable<T>` 也是同樣的做法**：`T.Parse(...)` 讓一個 `ParseAll<T>` 能解析 `int`、`decimal` 等型別。解析數字時指定 `CultureInfo.InvariantCulture`，結果才不會隨電腦的地區設定改變。

`T : INumber<T>` 這種「約束裡又出現自己」的寫法，意思是「`T` 要能和自己做運算」。`INumber<int>` 這個介面本身不能當型別引數（CS8920），因為它的靜態成員沒有實作。

### 範例程式

```csharp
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
```

執行結果：

```
== 1. 泛型型別 ==
最近看過：綠茶、奶茶
RecentList<string> 建立過 1 個，RecentList<int> 建立過 2 個
是同一個型別嗎？False
== 2. 型別推斷與 default ==
推斷出 T 是 Int32
找不到字串：null
找不到整數：0
== 3. 約束 ==
IComparable<T>：最大的是 8、c
new()：3 張折價券
struct, Enum：Small、Medium、Large
unmanaged：int 有 4 個位元組，decimal 有 16 個
class 約束下的 ==：False
EqualityComparer<T>.Default：True
== 4. 泛型與裝箱 ==
1,000 個 int 放進 object[]：配置 24,000 位元組
1,000 個 int 放進 T[]：配置 0 位元組
參數是介面：0
參數是有約束的 T：1
== 5. 泛型數學 ==
int 平均：1（小數被捨去）
int 平均，用 double 計算：1.5
decimal 平均：2.0
300 轉成 byte：Saturating 255、Truncating 44
300 轉成 byte：Checked 丟出 OverflowException
Money 加總：115 元
int 加總：115
解析：int 3 個，decimal 合計 4.0
```

第 4 段的 24,000 是在 64 位元的 .NET 11 上量到的，Debug 與 Release 一樣；32 位元環境每個箱子比較小。

### 常見錯誤

- **以為 `T?` 找不到時一定是 `null`**：`T` 是 `int` 就會得到 0，見上面的「型別推斷與 `default`」。
- **把泛型類別的靜態欄位當成全部共用**：每個封閉型別各有一份，計數或快取會分散在各處。
- **在有 `class` 約束的方法裡用 `==` 比較內容**：比的是同一個物件，用 `EqualityComparer<T>.Default`。
- **沒有約束就寫 `new T()`**：編譯失敗（CS0304），要加上 `new()`。
- **把可變的 `struct` 傳給介面參數**：改到的是裝箱後的複本。`struct` 最好設計成 `readonly`。
- **在泛型方法裡用 `typeof(T) == typeof(int)` 分別處理每種型別**：代表這件事不是真的「對任何型別都一樣」，改用多載或介面約束。
- **只有一種型別會用到，也寫成泛型**：多出來的 `<T>` 只會讓程式難讀，等到真的有第二種型別再改。

### 資料來源與延伸閱讀

- [Microsoft Learn：泛型型別和方法](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/types/generics)
- [Microsoft Learn：型別參數的條件約束](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/generics/constraints-on-type-parameters)（約束的完整清單、`class` 約束下的 `==`）
- [Microsoft Learn：where（泛型型別條件約束）](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/keywords/where-generic-type-constraint)
- [Microsoft Learn：執行階段中的泛型](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/generics/generics-in-the-run-time)（值型別與參考型別的差別）
- [Microsoft Learn：Boxing 和 Unboxing](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/types/boxing-and-unboxing)
- [Microsoft Learn：default 值運算式](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/default)
- [Microsoft Learn：非受控型別](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/builtin-types/unmanaged-types)
- [Microsoft Learn：泛型數學](https://learn.microsoft.com/zh-tw/dotnet/standard/generics/math)
- [Microsoft Learn：探索 C# 介面中的靜態虛擬成員](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/interface-implementation/static-virtual-interface-members)
- [Microsoft Learn：INumber<TSelf> 介面](https://learn.microsoft.com/zh-tw/dotnet/api/system.numerics.inumber-1)

以上連結皆於 2026-12-31 實際開啟確認。文中的編譯錯誤與警告代碼在 repo 外的暫存專案實際編譯確認過。「參考型別共用一份程式碼」依官方文件，沒有另外實測。這一章只列出配置量，沒有比較執行速度，所以沒有量測專案。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 07-advanced-topics/31-generics-in-depth
dotnet run
```

---

[← 上一章](../30-reflection-and-attributes/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../32-interfaces-and-variance/README.zh-TW.md)
