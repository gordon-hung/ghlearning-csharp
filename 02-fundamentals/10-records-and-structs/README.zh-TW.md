# 第 10 章：record、struct 與值型別

[English](README.md) ｜ 繁體中文

同樣是「把幾個資料放在一起」，C# 有 `class`、`struct`、`record` 和 `record struct`。它們的差別在兩件事：指派時是**共用還是複製**，比較時是比**同一個還是內容一樣**。

### 重點摘要

- `class` 是參考型別，指派後兩個變數是同一個物件；`struct` 是值型別，指派就複製一份
- `class` 預設比「是不是同一個」，`record` 比「型別和內容是否都一樣」
- `record` 自動產生建構函式、`==`、`ToString`、解構，並可以用 `with` 複製後改掉幾個值
- `with` 是淺層複製，裡面的清單仍然是同一個
- 小而不會變的值用 `readonly record struct`；可變的 `struct` 很容易改到複本
- `default` 和陣列元素不會執行 `struct` 的建構函式

### 觀念講解

**比喻：** `class` 的變數像雲端文件的連結，把連結傳給別人，大家改的是同一份。`struct` 像印出來的紙本，給別人的是影本，對方在上面塗改，你手上的不會變。`record` 則是在意「寫了什麼」的文件：兩份內容一字不差，就當成相同。

#### 選哪一個

| 宣告 | 指派時 | `==` 比較 | 適合 |
| --- | --- | --- | --- |
| `class` | 共用 | 是不是同一個物件 | 有身分、有行為、會改變的東西，例如訂單、帳戶 |
| `record`（＝`record class`） | 共用 | 型別與內容 | 只裝資料，例如 API 的請求與回應、訊息 |
| `struct` | 複製 | 沒有 `==`，要自己寫；`Equals` 比內容 | 需要完全自己控制的小型值 |
| `readonly record struct` | 複製 | 內容 | 小而不會變的值，例如座標、金額 |

沒有特別理由就用 `class` 或 `record`。官方文件建議 `struct` 大約在 16 bytes 以內、代表單一的值、不需要繼承；範例的 `Money` 是 24 bytes，稍微超過，仍然可以接受。EF Core 靠「是不是同一個物件」追蹤實體，所以實體用 `class`，不要用 `record`（見[第 46 章](../../07-advanced-topics/46-ef-core/README.zh-TW.md)）。

#### record 的相等

範例第 2、4 段有三個結果值得記住：

- **逐一比較每個成員，用的是那個成員自己的比較方式。** `List<T>` 和陣列比的是「是不是同一個」，所以兩台內容相同的購物車不相等。需要比內容時，自己寫 `Equals` 與 `GetHashCode`。
- **實際的型別也要相同。** `Member` 和繼承它的 `VipMember`，就算共同的資料都一樣也不相等。
- **相等不代表同一個物件**，要確認是不是同一個，用 `ReferenceEquals`。

**`with` 只複製最外層。** 複製出來的購物車和原本的共用同一個 `List`，改一邊兩邊都變。裝在 `record` 裡的集合，最好用不可變的（見[第 13 章](../13-iterators-and-collections/README.zh-TW.md)）。

**`record` 不等於不可變。** 寫在括號裡的參數，在 `record class` 與 `readonly record struct` 會變成只能在建立時設定的屬性；但沒有 `readonly` 的 `record struct` 產生的屬性可以改，自己寫的 `set` 也可以改。可變的物件不要放進 `HashSet` 或當成 `Dictionary` 的鍵，範例第 5 段改了內容後就再也找不到。

#### struct 的三個陷阱

- **`default` 繞過建構函式。** `new Money[1]` 裡的金額，幣別是 `null`；自己寫了無參數建構函式，`default` 也不會執行它。設計時要讓「全部是 0 和 `null`」也說得通，或在使用時檢查。
- **改到複本。** 從 `List` 取出來的是複本，改了不影響清單裡的。直接寫 `list[0].X = 1` 編譯器會擋下（CS1612），但先存進變數再改就不會提醒。
- **`readonly` 欄位的保護性複製。** 欄位是 `readonly`，型別卻可以改，編譯器呼叫方法前會先複製一份，所以範例的 `Fixed` 一直是 0，也沒有警告。

三個陷阱有兩個來自「可變」，所以 `struct` 一律宣告成 `readonly`，由編譯器保證不會改（違反時是 CS8341）。

#### 效能：不是 struct 就比較快

`struct` 的好處是不用另外在堆積上配置物件，少了垃圾回收的工作；代價是每次傳遞都要複製整份。下表是 1,000 次的時間，取自[量測專案](../../benchmarks/10-records-and-structs-benchmarks/README.zh-TW.md)（i7-12700、.NET 11.0.1）：

| 在 `HashSet` 裡查詢，鍵的型別 | 時間 | 配置的記憶體 |
| --- | --- | --- |
| 一般的 `struct`（沒寫 `Equals`） | 118 μs（12.51 倍） | 184,010 bytes |
| `readonly record struct` | 9.4 μs（1.00 倍） | 0 |
| `sealed record`（class） | 17.3 μs（1.84 倍） | 32,000 bytes |

| 傳給方法 | 時間 |
| --- | --- |
| 16 bytes 的 `struct` | 1.4 μs（1.00 倍） |
| 128 bytes 的 `struct` | 2.3 μs（1.69 倍） |
| 128 bytes 的 `struct`，參數加上 `in` | 1.3 μs（0.93 倍） |
| 同樣內容的 `class` | 1.3 μs（0.92 倍） |

- **一般的 `struct` 當鍵很慢**：預設的 `Equals` 與 `GetHashCode` 是通用的版本，過程中還要裝箱。寫成 `record struct`，編譯器就會產生專用的版本。
- **大的 `struct` 傳遞時要複製**，用 `in` 傳參考可以避免；要搭配 `readonly struct`，否則又會出現保護性複製。
- **轉成 `object` 或介面會裝箱**，範例的 1,000 次配置了 24,000 bytes。泛型可以避免，見[第 31 章](../../07-advanced-topics/31-generics-in-depth/README.zh-TW.md)。

### 範例程式

```csharp
using System.Runtime.CompilerServices;

// ===== 1. 指派：class 共用同一個物件，struct 複製一份 =====
Console.WriteLine("== 1. 指派：共用，還是複製 ==");
PointClass c1 = new() { X = 1 };
PointClass c2 = c1;                       // 兩個變數指向同一個物件
c2.X = 99;
Console.WriteLine($"class：改 c2 之後，c1.X = {c1.X}");

PointStruct s1 = new() { X = 1 };
PointStruct s2 = s1;                      // 整份複製
s2.X = 99;
Console.WriteLine($"struct：改 s2 之後，s1.X = {s1.X}");

// ===== 2. 相等：比的是「同一個」還是「內容一樣」 =====
Console.WriteLine("\n== 2. 相等 ==");
Console.WriteLine($"class：{new PointClass { X = 1 } == new PointClass { X = 1 }}");
Console.WriteLine($"struct（Equals）：{new PointStruct { X = 1 }.Equals(new PointStruct { X = 1 })}");   // struct 沒有 ==，要自己寫
Console.WriteLine($"record：{new Member("小明", 20) == new Member("小明", 20)}");
Console.WriteLine($"record 是不是同一個物件：{ReferenceEquals(new Member("小明", 20), new Member("小明", 20))}");

// ===== 3. record 自動產生的東西 =====
Console.WriteLine("\n== 3. record：一行得到這些 ==");
Member ming = new("小明", 20);
Console.WriteLine(ming);                  // 好讀的 ToString
(string name, int age) = ming;            // 解構
Console.WriteLine($"解構：{name}、{age}");
Member older = ming with { Age = 21 };    // 複製一份，只改一個值
Console.WriteLine($"with：{older}，原本的還是 {ming.Age}");

// ===== 4. record 的相等有兩個容易忽略的地方 =====
Console.WriteLine("\n== 4. record 相等的陷阱 ==");
Cart cartA = new("小明", ["紅茶"]);
Cart cartB = new("小明", ["紅茶"]);
Console.WriteLine($"內容相同但各有一個 List：{cartA == cartB}");       // List 用參考比較
Cart copy = cartA with { Owner = "小華" };
copy.Items.Add("綠茶");                                                // with 只複製外層，List 是同一個
Console.WriteLine($"改複本的清單，原本的變成 {cartA.Items.Count} 項");
Member member = new("小明", 20);
Member vip = new VipMember("小明", 20, 500);
Console.WriteLine($"父 record 與子 record：{member == vip}");          // 型別不同就不相等

// ===== 5. 可變的 record 當成鍵：放進去之後就找不到 =====
Console.WriteLine("\n== 5. 不要拿可變的物件當鍵 ==");
MutableTag tag = new() { Text = "熱門" };
HashSet<MutableTag> tags = [tag];
tag.Text = "新品";                        // 雜湊碼跟著變了，但 HashSet 還是照舊的位置放
Console.WriteLine($"改過之後還找得到嗎：{tags.Contains(tag)}，但裡面還有 {tags.Count} 個");

// ===== 6. record struct：一樣好用，但要記得 readonly =====
Console.WriteLine("\n== 6. record struct ==");
Money price = new(100, "TWD");
Console.WriteLine($"{price}，打九折 {price with { Amount = 90 }}");
LoosePoint loose = new(1, 2);
loose.X = 50;                             // 沒有 readonly 的 record struct 預設可以改
Console.WriteLine($"沒有 readonly：{loose}");

// ===== 7. default 會繞過建構函式 =====
Console.WriteLine("\n== 7. struct 的 default ==");
Money[] wallet = new Money[1];            // 陣列元素全部是 default，沒有執行建構函式
Console.WriteLine($"幣別是 null：{wallet[0].Currency is null}");
Percentage viaNew = new();                // 自己寫的無參數建構函式，new 才會執行
Percentage viaDefault = default;
Console.WriteLine($"new() = {viaNew.Value}，default = {viaDefault.Value}");

// ===== 8. 改不到的 struct：改到的是複本 =====
Console.WriteLine("\n== 8. 可變 struct 的陷阱 ==");
Shelf shelf = new();
shelf.Fixed.Increase();                   // readonly 欄位：編譯器先複製一份再呼叫
shelf.Changeable.Increase();
Console.WriteLine($"readonly 欄位：{shelf.Fixed.Value}，一般欄位：{shelf.Changeable.Value}");
List<Counter> counters = [new Counter()];
Counter taken = counters[0];              // 從 List 取出來的是複本
taken.Increase();
Console.WriteLine($"改取出來的：{taken.Value}，List 裡的：{counters[0].Value}");

// ===== 9. 大小與裝箱 =====
Console.WriteLine("\n== 9. 大小與裝箱 ==");
Console.WriteLine($"Money {Unsafe.SizeOf<Money>()} bytes（整份資料），class 的變數 {Unsafe.SizeOf<Member>()} bytes（只是參考）");
Console.WriteLine($"建立 1,000 個 struct：{AllocatedBytes(() => MakeStructs(1_000)):N0} bytes");
Console.WriteLine($"轉成 object（裝箱）1,000 次：{AllocatedBytes(() => BoxStructs(1_000)):N0} bytes");

// ---- 量配置的小工具：先執行一次暖身，再量第二次 ----
static long AllocatedBytes(Action action)
{
    action();
    long before = GC.GetAllocatedBytesForCurrentThread();
    action();
    return GC.GetAllocatedBytesForCurrentThread() - before;
}

static void MakeStructs(int count)
{
    for (int i = 0; i < count; i++)
    {
        Use(new PointStruct { X = i });
    }
}

static void BoxStructs(int count)
{
    for (int i = 0; i < count; i++)
    {
        UseObject(new PointStruct { X = i });      // 參數是 object，所以要裝箱
    }
}

[MethodImpl(MethodImplOptions.NoInlining)]
static void Use(PointStruct point) { }

[MethodImpl(MethodImplOptions.NoInlining)]
static void UseObject(object value) { }

// ---- 型別 ----
class PointClass
{
    public int X { get; set; }
    public int Y { get; set; }
}

struct PointStruct
{
    public int X { get; set; }
    public int Y { get; set; }
}

record Member(string Name, int Age);                          // 也可以寫成 record class
record VipMember(string Name, int Age, int Points) : Member(Name, Age);
record Cart(string Owner, List<string> Items);

record MutableTag
{
    public string Text { get; set; } = "";
}

readonly record struct Money(decimal Amount, string Currency);   // 小而不可變的值：首選
record struct LoosePoint(int X, int Y);

readonly struct Percentage
{
    public int Value { get; }
    public Percentage() => Value = 100;
}

struct Counter
{
    public int Value { get; private set; }
    public void Increase() => Value++;
}

class Shelf
{
    public readonly Counter Fixed;
    public Counter Changeable;
}
```

執行結果：

```
== 1. 指派：共用，還是複製 ==
class：改 c2 之後，c1.X = 99
struct：改 s2 之後，s1.X = 1

== 2. 相等 ==
class：False
struct（Equals）：True
record：True
record 是不是同一個物件：False

== 3. record：一行得到這些 ==
Member { Name = 小明, Age = 20 }
解構：小明、20
with：Member { Name = 小明, Age = 21 }，原本的還是 20

== 4. record 相等的陷阱 ==
內容相同但各有一個 List：False
改複本的清單，原本的變成 2 項
父 record 與子 record：False

== 5. 不要拿可變的物件當鍵 ==
改過之後還找得到嗎：False，但裡面還有 1 個

== 6. record struct ==
Money { Amount = 100, Currency = TWD }，打九折 Money { Amount = 90, Currency = TWD }
沒有 readonly：LoosePoint { X = 50, Y = 2 }

== 7. struct 的 default ==
幣別是 null：True
new() = 100，default = 0

== 8. 可變 struct 的陷阱 ==
readonly 欄位：0，一般欄位：1
改取出來的：1，List 裡的：0

== 9. 大小與裝箱 ==
Money 24 bytes（整份資料），class 的變數 8 bytes（只是參考）
建立 1,000 個 struct：0 bytes
轉成 object（裝箱）1,000 次：24,000 bytes
```

配置的位元組數以 64 位元的 .NET 11 為準，其他環境可能不同。

### C# 版本小知識

- **`struct`（C# 1.0）**：最早就有。
- **`readonly struct`、`in` 參數（C# 7.2）**、**唯讀成員（C# 8）**。
- **`record`、`with`、`init`（C# 9）**。
- **`record struct`、`struct` 的無參數建構函式、`struct` 也能用 `with`（C# 10）**。

版本介紹見[第 22 章](../../03-whats-new/22-csharp-versions-7-to-10/README.zh-TW.md)。

### 常見錯誤

- **以為 `with` 會連裡面的清單一起複製**：它是淺層複製。
- **以為 `record` 一定不可變**：看每個屬性是 `init` 還是 `set`。
- **為了效能把大的類別改成 `struct`**：每次傳遞都複製，可能更慢。先量測。
- **兩個 `struct` 用 `==` 比較**：編譯失敗（CS0019），改用 `record struct`，或自己定義運算子。
- **把密碼放進 `record`**：自動產生的 `ToString` 會印出所有公開的成員，寫進日誌就外洩了。

### 資料來源與延伸閱讀

- [Microsoft Learn：結構](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/types/structs)（16 bytes 的建議、唯讀成員）
- [Microsoft Learn：記錄](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/types/records)（相等、淺層複製、不要用在 EF Core 的實體）
- [Microsoft Learn：在元組、記錄、結構與類別之間選擇](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/tutorials/choosing-types)
- [Microsoft Learn：結構型別（語言參考）](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/builtin-types/struct)、[記錄（語言參考）](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/builtin-types/record)
- [Microsoft Learn：with 運算式](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/with-expression)

以上連結皆於 2027-01-01 實際開啟確認。編譯錯誤 CS0019、CS1612、CS8341 在 repo 外的暫存專案實際編譯確認過；效能數字出自本 repo 的 BenchmarkDotNet 報告。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 02-fundamentals/10-records-and-structs
dotnet run
```

---

[← 上一章](../09-inheritance-and-interfaces/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../11-nullable-reference-types/README.zh-TW.md)
