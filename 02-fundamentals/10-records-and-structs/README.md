# Chapter 10: Records, structs and value types

English ｜ [繁體中文](README.zh-TW.md)

C# has `class`, `struct`, `record` and `record struct` for putting a few pieces of data together. They differ in two things: whether assignment **shares or copies**, and whether comparison asks for **the same object or the same contents**.

### At a glance

- A `class` is a reference type, so after assignment two variables are the same object; a `struct` is a value type, so assignment makes a copy
- A `class` compares "is it the same one?" by default; a `record` compares type and contents
- A `record` generates a constructor, `==`, `ToString` and deconstruction, and `with` copies it while changing a few values
- `with` makes a shallow copy: a list inside is still the same list
- Use `readonly record struct` for small values that don't change; with a mutable `struct` it's easy to change a copy by mistake
- `default` and array elements don't run a `struct`'s constructor

### Concepts

**Analogy:** a `class` variable is like a link to an online document: share the link and everyone edits the same one. A `struct` is a printout: others get a photocopy, and scribbling on it doesn't change yours. A `record` is a document where what matters is what it says: two with exactly the same words count as equal.

#### Which one to choose

| Declaration | On assignment | `==` compares | Good for |
| --- | --- | --- | --- |
| `class` | shared | whether it's the same object | things with identity, behavior and changing state, such as orders and accounts |
| `record` (= `record class`) | shared | type and contents | pure data, such as API requests and responses, messages |
| `struct` | copied | no `==` unless you write it; `Equals` compares contents | small values you want to control completely |
| `readonly record struct` | copied | contents | small values that don't change, such as coordinates and amounts |

Without a particular reason, use `class` or `record`. The official documentation suggests a `struct` for roughly 16 bytes or less that represents a single value and needs no inheritance; `Money` in the example is 24 bytes, slightly over but still acceptable. EF Core tracks entities by object identity, so make entities a `class`, not a `record` (see [Chapter 46](../../07-advanced-topics/46-ef-core/README.md)).

#### Equality of records

Three results in sections 2 and 4 are worth remembering:

- **Each member is compared in that member's own way.** `List<T>` and arrays compare "is it the same one?", so two carts with the same contents aren't equal. Write `Equals` and `GetHashCode` yourself if contents should count.
- **The actual type must match too.** A `Member` and a `VipMember` derived from it aren't equal even when the data they share is the same.
- **Equal doesn't mean the same object**; use `ReferenceEquals` to find out.

**`with` copies only the outer level.** The copied cart shares one `List` with the original, so a change shows up in both. Collections inside a `record` are best immutable (see [Chapter 13](../13-iterators-and-collections/README.md)).

**A `record` isn't necessarily immutable.** Parameters in the parentheses become properties that can only be set during creation in a `record class` and a `readonly record struct`, but in a `record struct` without `readonly` they can be changed, and so can any property you write with `set`. Don't put mutable objects in a `HashSet` or use them as `Dictionary` keys: in section 5, the object can't be found again after its contents change.

#### Three traps with structs

- **`default` bypasses the constructor.** The amount in `new Money[1]` has a currency of `null`, and even if you write a parameterless constructor, `default` doesn't run it. Design the type so that "all zeros and `null`" makes sense, or check when using it.
- **Changing a copy.** What you take out of a `List` is a copy, and changing it doesn't affect the list. The compiler stops `list[0].X = 1` (CS1612), but says nothing if you store it in a variable first.
- **Defensive copies of `readonly` fields.** When a field is `readonly` but its type can change, the compiler copies it before calling a method, so `Fixed` in the example stays 0, without a warning.

Two of the three come from mutability, so always declare a `struct` as `readonly` and let the compiler guarantee that it doesn't change (breaking that is CS8341).

#### Performance: a struct isn't automatically faster

A `struct` doesn't need its own object on the heap, which means less work for the garbage collector. The price is copying all of it every time it's passed. The tables show the time for 1,000 operations, from the [benchmark project](../../benchmarks/10-records-and-structs-benchmarks/README.md) (i7-12700, .NET 11.0.1):

| Looking up in a `HashSet`, by key type | Time | Memory allocated |
| --- | --- | --- |
| plain `struct` (no `Equals` written) | 118 μs (12.51×) | 184,010 bytes |
| `readonly record struct` | 9.4 μs (1.00×) | 0 |
| `sealed record` (class) | 17.3 μs (1.84×) | 32,000 bytes |

| Passing to a method | Time |
| --- | --- |
| a 16-byte `struct` | 1.4 μs (1.00×) |
| a 128-byte `struct` | 2.3 μs (1.69×) |
| a 128-byte `struct` with an `in` parameter | 1.3 μs (0.93×) |
| a `class` with the same contents | 1.3 μs (0.92×) |

- **A plain `struct` is slow as a key**: the default `Equals` and `GetHashCode` are general-purpose versions that also box. With `record struct` the compiler generates versions for that type.
- **A large `struct` is copied when passed.** Passing a reference with `in` avoids that; combine it with a `readonly struct`, or defensive copies come back.
- **Converting to `object` or an interface boxes**: 1,000 times allocates 24,000 bytes in the example. Generics avoid it; see [Chapter 31](../../07-advanced-topics/31-generics-in-depth/README.md).

### Example code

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

Output:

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

What the output shows, section by section:

- **Section 1**: changing `c2` also changes `c1` (a class), but changing `s2` leaves `s1` alone (a struct).
- **Section 2**: with the same contents, class is False, a struct's `Equals` is True and record `==` is True, though the two records aren't the same object.
- **Section 3**: a record prints readably, can be deconstructed, and `with` makes a copy with a new age.
- **Section 4**: carts with separate lists aren't equal; changing the copy's list also changes the original's; a parent record and a derived one aren't equal.
- **Section 5**: after the object changes, the set can't find it, though it still holds one item.
- **Section 6**: a `record struct` without `readonly` can be changed.
- **Section 7**: an array element's currency is null; `new()` gives 100 but `default` gives 0.
- **Section 8**: the `readonly` field stays 0, and changing the value taken out doesn't change the one in the list.
- **Section 9**: `Money` takes 24 bytes and a class variable 8; creating 1,000 structs allocates nothing, boxing them 24,000 bytes.

Allocation sizes are for 64-bit .NET 11 and may differ elsewhere.

### C# version notes

- **`struct` (C# 1.0)**: there from the start.
- **`readonly struct` and `in` parameters (C# 7.2)**, **readonly members (C# 8)**.
- **`record`, `with`, `init` (C# 9)**.
- **`record struct`, parameterless constructors in structs, `with` for structs (C# 10)**.

For an overview by version, see [Chapter 22](../../03-whats-new/22-csharp-versions-7-to-10/README.md).

### Common mistakes

- **Thinking `with` also copies the lists inside**: it's a shallow copy.
- **Thinking a `record` is always immutable**: check whether each property is `init` or `set`.
- **Turning a large class into a `struct` for speed**: it's copied on every pass and may be slower. Measure first.
- **Comparing two `struct`s with `==`**: it doesn't compile (CS0019); use a `record struct` or define the operator.
- **Putting passwords in a `record`**: the generated `ToString` prints every public member, and a log entry leaks it.

### Sources and further reading

- [Microsoft Learn: Structs](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/structs) (the 16-byte suggestion, readonly members)
- [Microsoft Learn: Records](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/records) (equality, shallow copies, not for EF Core entities)
- [Microsoft Learn: Choosing between tuples, records, structs, and classes](https://learn.microsoft.com/dotnet/csharp/fundamentals/tutorials/choosing-types)
- [Microsoft Learn: Structure types (language reference)](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/struct), [Records (language reference)](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/record)
- [Microsoft Learn: The with expression](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/with-expression)

All links were opened and checked on 2027-01-01. The compile errors CS0019, CS1612 and CS8341 were confirmed in a scratch project outside the repository; the performance figures come from this repository's BenchmarkDotNet reports.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 02-fundamentals/10-records-and-structs
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../09-inheritance-and-interfaces/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../11-nullable-reference-types/README.md)
