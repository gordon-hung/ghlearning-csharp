# Chapter 31: Generics in depth: constraints, boxing and generic math

English ｜ [繁體中文](README.zh-TW.md)

[Chapter 6](../../01-get-started/06-arrays-and-lists/README.md) used `List<T>` and wrote a simple generic method. This chapter covers what comes up when you design generic types and methods yourself: using constraints to say what `T` must be able to do, why generics avoid boxing, and how to write one piece of code that works for every numeric type.

Background: [Chapter 6 Arrays and lists (generics)](../../01-get-started/06-arrays-and-lists/README.md), [Chapter 10 Records and structs](../../02-fundamentals/10-records-and-structs/README.md), [Chapter 7 Classes and objects (value and reference types)](../../02-fundamentals/07-classes-and-objects/README.md), [Chapter 9 Inheritance and interfaces](../../02-fundamentals/09-inheritance-and-interfaces/README.md), [Chapter 29 Delegates and events (`Func`)](../../06-csharp-concepts/29-delegates-and-events/README.md).

### At a glance

- Every type argument produces a separate type: `RecentList<string>` and `RecentList<int>` aren't interchangeable, and each has its own static fields
- An unconstrained `T` can only be used as an `object`; `where` states what `T` must be able to do, and in return you can use those abilities inside the method
- `T?` without a constraint has no effect on value types: when `T` is `int`, `default` is 0, not `null`
- Converting a value type to `object` or an interface boxes it: a new object is allocated, and it holds a copy; generics don't need to box
- Generic math: `where T : INumber<T>` lets one piece of code work for `int`, `double`, `decimal` and the other numeric types

### Concepts

**Analogy:** a generic type is like the blueprint for a storage box with a blank label. The blueprint says "holds `T`"; the "box for socks" and the "box for cutlery" built from it are two different kinds of box, so nothing goes in the wrong one. Constraints are like job requirements: the more you list, the fewer people qualify, but the more work you can safely give them.

#### Generic types: each one is a separate type

`RecentList<T>` is the blueprint (an open type); `RecentList<string>` is a type you can create objects from (a closed type). Different type arguments make different types:

- You can't assign a `RecentList<object>` to a `RecentList<int>` (CS0029). Interfaces and delegates can be converted under certain conditions; that's the covariance and contravariance of [Chapter 32](../32-interfaces-and-variance/README.md).
- **Each closed type has its own static fields.** `Created` in the example is 1 for `RecentList<string>` and 2 for `RecentList<int>`. To share one field across all of them, put it in a separate non-generic class.

Type information is still there at run time, so `typeof(T)` gives you the actual type, and reflection can find it too (see [Chapter 30](../30-reflection-and-attributes/README.md)). According to the official documentation, the runtime generates a specialized version of the code for each value type, while all reference types share one.

#### Type inference and `default`

When you call a generic method, the compiler infers `T` from the arguments, so `TypeNameOf(numbers[0])` doesn't need `<int>`. It only looks at the arguments, not at what the result is assigned to: `T Make<T>()` has no parameter to infer from, so you must write `Make<int>()`, or you get CS0411. If even one type parameter can't be inferred, you have to write them all, as with `Average<int, double>` in the example.

`default` is "the default value of this type": `null` for reference types, 0 for numbers, `false` for `bool`. The confusing part is `T?`. Without a constraint, `T?` only means "if `T` is a reference type, this may be `null`". When `T` is `int` it's still `int`, so the example gets 0 when no integer matches, which looks as if it had really found a 0. When you need to tell the difference, use `where T : struct`, which makes `T?` a `Nullable<T>`, or use the `bool TryFind(..., out T result)` form.

#### Constraints: what `T` must be able to do

Without constraints, the compiler only knows that `T` is some kind of `object`; you can't even use `==` (CS0019). Adding `where` narrows which types can be passed in and widens what the method can do:

| Constraint | Meaning | What you gain | If it isn't met |
| --- | --- | --- | --- |
| `where T : IComparable<T>` | must implement this interface; you can list several | calling the interface's members | CS0311, CS0315 |
| `where T : SomeClass` | is this class or derives from it | using the class's members | CS0311 |
| `where T : class` | a reference type | can be `null`; can be compared for being the same object | CS0452 |
| `where T : struct` | a non-nullable value type | `T?` is `Nullable<T>` | CS0453 |
| `where T : new()` | has a public parameterless constructor | writing `new T()` | CS0310 |
| `where T : notnull` | not nullable | suitable as a dictionary key | warning CS8714 |
| `where T : unmanaged` | a value type with no references anywhere inside | reading and writing it as a block of memory | CS8377 |
| `where T : struct, Enum` | an enum | methods such as `Enum.GetNames<T>()` | CS0453, CS0315 |

- You can combine them, as in `where T : class, new()`. Only one of `class`, `struct`, `notnull` and `unmanaged` is allowed, and it goes first; `new()` goes last among the ordinary constraints (the wrong position is CS0401).
- Constraints don't distinguish overloads: two methods that differ only in `where` are duplicates (CS0111).
- `where T : allows ref struct` (C# 13) works the other way round: it **relaxes** a restriction, so that `ref struct` types such as `Span<T>` can be type arguments. For the limits on `ref struct`, see [Chapter 36](../36-span-and-stackalloc/README.md).
- Only add constraints you really need. `Total` in the example only needs "has a zero and can be added", so it doesn't ask for all of `INumber<T>`, and that's why the hand-written `Money` can use it.

**Under a `class` constraint, `==` checks for the same object**, even when `T` is `string`: all the compiler knows here is that `T` is a reference type, so it doesn't use `string`'s own `==`. The two strings in the example have the same content, and the result is `False`. To compare content, use `EqualityComparer<T>.Default.Equals(a, b)` or add an `IEquatable<T>` constraint.

#### Generics and boxing

When a value type (`int`, a `struct`) is converted to `object` or an interface type, the runtime allocates an object on the managed heap and copies the value into it. That's **boxing**; converting back is unboxing. Putting 1,000 `int` values in an `object[]` in the example allocates 24,000 bytes, 24 for each; putting them in a `T[]` allocates 0. The GC has to reclaim all those objects later (see [Chapter 34](../34-garbage-collection/README.md)). This is one of the reasons to use `List<int>` rather than the old `ArrayList`.

Boxing can also cause logic errors, because the box holds a **copy**. `IncreaseBoxed(ICounter counter)` in the example takes an interface, so the `struct` is boxed on the way in; the 1 is added inside the box and the original is still 0. In `Increase<T>(ref T counter) where T : ICounter`, `T` is `Counter` itself, so nothing is boxed, and together with `ref` the original becomes 1.

So there are two ways to accept "any type that implements an interface". Using the interface as the parameter type is simple and right for most cases. Using a constrained `T` means value types aren't boxed, and the method knows the exact type, so it can return that same `T`.

#### Generic math

There used to be no way to say "a type that can be added", so every numeric type needed its own overload. C# 11 lets interfaces require static members and operators (static abstract members; for the syntax, see [Chapter 32](../32-interfaces-and-variance/README.md)), and since .NET 7 the numeric types implement interfaces such as `INumber<T>`. With `where T : INumber<T>` you can use `T.Zero`, `+`, `/` and the comparison operators.

- **Division follows the rules of `T`.** `Average<int, int>([1, 2])` is 1, because integer division drops the fraction. That's why the example has a second parameter, `TResult`: the caller can choose to calculate with `double` and get 1.5.
- **Converting between types is explicit**, and you choose what happens when a value doesn't fit. Converting 300 to `byte`, which only goes up to 255: `CreateChecked` throws an `OverflowException`, `CreateSaturating` stops at the maximum, 255, and `CreateTruncating` keeps only the low bits and gives 44.
- **Your own types can join in.** `Money` only implements `IAdditionOperators` and `IAdditiveIdentity`, and that's enough for `Total` to add it up.
- **`IParsable<T>` works the same way**: `T.Parse(...)` lets one `ParseAll<T>` parse `int`, `decimal` and other types. Pass `CultureInfo.InvariantCulture` when parsing numbers so the result doesn't change with the computer's regional settings.

A constraint that mentions the type itself, as in `T : INumber<T>`, means "`T` can do arithmetic with itself". The interface `INumber<int>` can't be a type argument (CS8920), because its static members have no implementation.

### Example code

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

Output:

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

What the output shows, section by section:

- **Section 1**: the list keeps the two most recent drinks (green tea and milk tea); one `RecentList<string>` and two `RecentList<int>` were created, counted separately; they aren't the same type (`False`).
- **Section 2**: `T` is inferred as `Int32`; a string that isn't found gives `null`, but an integer that isn't found gives 0.
- **Section 3**: the largest values are 8 and "c"; three coupons are created with `new()`; the names of the `CupSize` enum; an `int` takes 4 bytes and a `decimal` 16; `==` under a `class` constraint is `False`, and `EqualityComparer<T>.Default` is `True`.
- **Section 4**: 1,000 `int` values allocate 24,000 bytes in an `object[]` and 0 in a `T[]`; the counter is still 0 after the interface version and 1 after the constrained version.
- **Section 5**: the `int` average is 1 (the fraction is dropped), 1.5 when calculated with `double`, and 2.0 for `decimal`; 300 as a `byte` is 255 (saturating), 44 (truncating) or an `OverflowException` (checked); the `Money` total is 115 and so is the `int` total; parsing gives 3 integers and a `decimal` total of 4.0.

The 24,000 in section 4 was measured on 64-bit .NET 11 and is the same in Debug and Release; each box is smaller in a 32-bit process.

### Common mistakes

- **Expecting `T?` to be `null` when nothing is found**: when `T` is `int` you get 0; see "Type inference and `default`" above.
- **Treating a static field in a generic class as shared by all**: each closed type has its own, so counts and caches end up scattered.
- **Comparing content with `==` in a method with a `class` constraint**: it checks for the same object; use `EqualityComparer<T>.Default`.
- **Writing `new T()` without a constraint**: it doesn't compile (CS0304); add `new()`.
- **Passing a mutable `struct` to an interface parameter**: the change is made to the boxed copy. It's best to design a `struct` as `readonly`.
- **Using `typeof(T) == typeof(int)` in a generic method to treat each type differently**: it means the work isn't really "the same for any type"; use overloads or an interface constraint.
- **Making something generic when only one type will ever use it**: the extra `<T>` only makes the code harder to read; change it when a second type really turns up.

### Sources and further reading

- [Microsoft Learn: Generic types and methods](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/generics)
- [Microsoft Learn: Constraints on type parameters](https://learn.microsoft.com/dotnet/csharp/programming-guide/generics/constraints-on-type-parameters) (the full list of constraints, and `==` under a `class` constraint)
- [Microsoft Learn: where (generic type constraint)](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/where-generic-type-constraint)
- [Microsoft Learn: Generics in the runtime](https://learn.microsoft.com/dotnet/csharp/programming-guide/generics/generics-in-the-run-time) (how value types and reference types differ)
- [Microsoft Learn: Boxing and unboxing](https://learn.microsoft.com/dotnet/csharp/programming-guide/types/boxing-and-unboxing)
- [Microsoft Learn: default value expressions](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/default)
- [Microsoft Learn: Unmanaged types](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/unmanaged-types)
- [Microsoft Learn: Generic math](https://learn.microsoft.com/dotnet/standard/generics/math)
- [Microsoft Learn: Explore static virtual members in interfaces](https://learn.microsoft.com/dotnet/csharp/advanced-topics/interface-implementation/static-virtual-interface-members)
- [Microsoft Learn: INumber<TSelf> interface](https://learn.microsoft.com/dotnet/api/system.numerics.inumber-1)

All links were opened and checked on 2026-12-31. The compiler error and warning codes were confirmed by compiling a scratch project outside the repository. "Reference types share one version of the code" comes from the official documentation and wasn't tested separately. This chapter only reports allocations and doesn't compare speed, so it has no benchmark project.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 07-advanced-topics/31-generics-in-depth
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../30-reflection-and-attributes/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../32-interfaces-and-variance/README.md)
