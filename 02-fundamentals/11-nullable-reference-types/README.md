# Chapter 11: Nullable reference types

English ｜ [繁體中文](README.zh-TW.md)

`NullReferenceException` is one of the most common run-time errors in C#: you expected something and got `null`. With nullable reference types turned on, a type says whether null is possible, and the compiler warns when you forget to check, so the mistake shows up while you're writing the code.

### At a glance

- `string` means it shouldn't be null; `string?` means it may be, so check before using it
- The compiler follows the flow: after an `is null` check it knows the rest isn't null
- These are only compile-time **warnings**; nothing is checked at run time
- `!` only tells the compiler not to warn; it doesn't turn null into a value
- Attributes such as `[NotNullWhen(true)]` tell the compiler what a method promises
- Turn it on file by file in an old project, rather than all at once and then covering everything with `!`

### Concepts

**Analogy:** the `?` on a type is like a "may be empty" sticker on a parcel. Shake those before opening; open the others without worry. The compiler is the colleague who reads the stickers and says "you haven't checked this one". But it only reads stickers and never opens a box, so it can't tell when a sticker is wrong.

#### How the compiler decides

```csharp
string? name = FindName();
Console.WriteLine(name.Length);      // warning CS8602: may be null

if (name is not null)
{
    Console.WriteLine(name.Length);  // no warning: it has been checked
}
```

This is **flow analysis**. It understands `is null`, `is not null`, `??`, and returning or throwing early. It also has limits:

- **It doesn't look inside other methods.** If your own `HasName()` does the check, the compiler doesn't know unless you add an attribute.
- **After you check a property, a method called in between may set it back to null.** The compiler doesn't warn, and it fails at run time. Storing the value in a local variable and checking that is safest.

#### Common warnings and what to do

| Warning | Meaning | Consider first |
| --- | --- | --- |
| CS8602 | using a member of something that may be null | check first, or use `?.` |
| CS8600, CS8601 | putting a possibly null value in a non-nullable variable | make the variable `?`, or give a default with `??` |
| CS8603 | may return null | make the return type `?`, or never return null |
| CS8604 | passing a possibly null value to a parameter | check before calling |
| CS8618 | a property has no value when the constructor ends | add `required`, give a default, or use `?` if it really is optional |
| CS8625 | giving `null` to a non-nullable type directly | make the type `?` |

When you fix a warning, ask: **"can there really be no value here?"** If so, mark it `?` and handle it; if not, find a way for the compiler to know too. Putting `?` everywhere says nothing, and putting `!` on every warning is the same as leaving the feature off.

**When `!` is fine:** you're certain there's a value and the compiler can't possibly know, or a test passes null on purpose. Add a comment saying why.

#### Describing promises with attributes

| Attribute | Meaning | Example |
| --- | --- | --- |
| `[NotNullWhen(true)]` | when the method returns `true`, this `out` parameter isn't null | `TryFind(id, out var found)` |
| `[NotNullIfNotNull("text")]` | if the argument isn't null, neither is the result | methods that trim or convert text |
| `[NotNull]` | after the method returns normally, this parameter isn't null | `ArgumentNullException.ThrowIfNull` |
| `[MemberNotNull("Title")]` | after the call, this property isn't null | an initialization method called by the constructor |
| `[DoesNotReturn]` | this method always throws | methods that throw in one place |

An attribute is your promise, and it saves callers a check. The methods built into .NET already have them.

#### Where the compiler can't protect you

None of the code in section 5 gives a warning, yet the result is null:

- **Elements of a new array**: everything in `new string[2]` is null.
- **The `default` of a `struct`**: see [Chapter 10](../10-records-and-structs/README.md).
- **Data from outside**: if the JSON says `"Name": null`, `required string Name` still receives null. `System.Text.Json` only rejects it with `RespectNullableAnnotations` (see [Chapter 41](../../07-advanced-topics/41-system-text-json/README.md)).
- **Values from code that hasn't turned the feature on.**

So public methods that others use should still check with `ArgumentNullException.ThrowIfNull`. The earlier it's found, the clearer the error.

#### `int?` and `string?` are different

`int?` is another type, `Nullable<int>`, with `HasValue` and `Value`. `string?` and `string` are the same type at run time; the `?` is only recorded in metadata for the compiler and frameworks to read. EF Core uses it to decide whether a database column can be NULL, and ASP.NET Core uses it to decide whether a field is required.

Generics are where the difference bites: with an unconstrained `T?`, if `T` is `int` it's still `int`, so `FirstOrNothing<int>` in the example gives 0, not null. For a real null, add `where T : struct`.

#### Turning it on in an old project

Templates for new projects already turn it on (`<Nullable>enable</Nullable>`). Turning it on everywhere in an old project may produce thousands of warnings, so do it in parts:

1. Leave the project off. Start with files that are used in many places but depend on little, and add `#nullable enable` on the first line.
2. Fix that file's warnings before the next one. The parts already done make later files easier to judge.
3. When most are done, set the project to `enable`, add `#nullable disable` to the files that remain, and remove those one by one.
4. At the end, add `<WarningsAsErrors>nullable</WarningsAsErrors>` so that new warnings become errors and can't pile up again.

You can also use `<Nullable>warnings</Nullable>` to see only the warnings and estimate the work; you can't write `string?` yet in that mode (it gives warning CS8632).

### Example code

```csharp
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;

// ===== 1. 流程分析：檢查過之後，編譯器就知道不是 null =====
Console.WriteLine("== 1. 流程分析 ==");
Console.WriteLine(Greet("小明"));
Console.WriteLine(Greet(null));

static string Greet(string? name)          // string?：可能是 null；string：不應該是 null
{
    // 這裡直接寫 name.Length 會得到警告 CS8602
    if (name is null)
    {
        return "你好，訪客";
    }

    return $"你好，{name}（{name.Length} 個字）";   // 走到這裡，name 一定有值，沒有警告
}

// ===== 2. null 的運算子 =====
Console.WriteLine("\n== 2. null 的運算子 ==");
Customer? nobody = FindCustomer(0);
Customer? ming = FindCustomer(1);
Console.WriteLine($"?.：{nobody?.Name ?? "（沒有這個人）"}，{ming?.Name}");
nobody?.Nickname = "不會執行";              // C# 14：左邊是 null 時，整個指派都跳過
ming?.Nickname = "阿明";
Console.WriteLine($"?. 指派：{ming?.Nickname}");
string? cache = null;
cache ??= "第一次才計算";
Console.WriteLine($"??=：{cache}");

// ===== 3. ! 只是叫編譯器閉嘴，執行時沒有任何保護 =====
Console.WriteLine("\n== 3. ! 不會檢查 ==");
try
{
    Console.WriteLine(FindCustomer(0)!.Name);
}
catch (NullReferenceException)
{
    Console.WriteLine("FindCustomer(0)!.Name：NullReferenceException");
}

// ===== 4. 屬性標記：告訴編譯器方法的約定 =====
Console.WriteLine("\n== 4. 屬性標記 ==");
if (TryFind(1, out Customer? found))
{
    Console.WriteLine($"[NotNullWhen(true)]：{found.Name}");       // 回傳 true 時不是 null，不用再檢查
}

string? input = "紅茶";
string? trimmed = TrimOrNull(input);
Console.WriteLine($"[NotNullIfNotNull]：{TrimOrNull(" 綠茶 ").Length} 個字，{trimmed ?? "null"}");

string? token = Environment.GetEnvironmentVariable("PATH");
ArgumentException.ThrowIfNullOrEmpty(token);                        // 參數標了 [NotNull]：沒丟例外就不是 null
Console.WriteLine($"[NotNull]：之後可以直接用 token.Length（{token.Length > 0}）");

Report report = new();
Console.WriteLine($"[MemberNotNull]：{report.Title}");

// ===== 5. 編譯器看不到的地方，null 還是會跑進來 =====
Console.WriteLine("\n== 5. 沒有警告，卻是 null ==");
string[] names = new string[2];                                     // 型別說不是 null，元素其實都是 null
Console.WriteLine($"新陣列的元素：{(names[0] is null ? "null" : names[0])}");
Customer parsed = JsonSerializer.Deserialize<Customer>("""{"Id":7,"Name":null}""")!;
Console.WriteLine($"JSON 給 null：Name 是 {(parsed.Name is null ? "null" : parsed.Name)}");
JsonSerializerOptions strict = new() { RespectNullableAnnotations = true };
try
{
    JsonSerializer.Deserialize<Customer>("""{"Id":7,"Name":null}""", strict);
}
catch (JsonException)
{
    Console.WriteLine("開啟 RespectNullableAnnotations：JsonException");
}

// ===== 6. 對外的方法仍然要檢查參數 =====
Console.WriteLine("\n== 6. 公開方法的參數檢查 ==");
try
{
    string? fromOldCode = null;
    PrintLabel(fromOldCode!);                                       // 沒開啟檢查的舊程式碼就像這樣傳進來
}
catch (ArgumentNullException ex)
{
    Console.WriteLine($"馬上發現：{ex.ParamName} 是 null");
}

// ===== 7. T? 在值型別和參考型別的意思不同 =====
Console.WriteLine("\n== 7. 泛型的 T? ==");
Console.WriteLine($"FirstOrNothing<string>：{FirstOrNothing<string>([]) ?? "null"}");
Console.WriteLine($"FirstOrNothing<int>：{FirstOrNothing<int>([])}");            // 沒有約束的 T? 對 int 來說還是 int
Console.WriteLine($"FirstOrNull<int>：{FirstOrNull<int>([])?.ToString() ?? "null"}");

// ===== 8. string? 和 string 在執行時是同一個型別 =====
Console.WriteLine("\n== 8. 執行時 ==");
PropertyInfo name8 = typeof(Customer).GetProperty(nameof(Customer.Name))!;
PropertyInfo nick8 = typeof(Customer).GetProperty(nameof(Customer.Nickname))!;
Console.WriteLine($"型別相同：{name8.PropertyType == nick8.PropertyType}");
NullabilityInfoContext nullability = new();                         // ? 記在中繼資料裡，框架用反射讀得到
Console.WriteLine($"Name：{nullability.Create(name8).ReadState}，Nickname：{nullability.Create(nick8).ReadState}");
Console.WriteLine($"int? 是另一個型別：{typeof(int?) == typeof(Nullable<int>)}");

// ---- 方法 ----
static Customer? FindCustomer(int id) => id == 1 ? new Customer { Id = 1, Name = "小明" } : null;

static bool TryFind(int id, [NotNullWhen(true)] out Customer? customer)
{
    customer = FindCustomer(id);
    return customer is not null;
}

[return: NotNullIfNotNull(nameof(text))]                            // 傳進來的不是 null，回傳的就不是 null
static string? TrimOrNull(string? text) => text?.Trim();

static void PrintLabel(string text)
{
    ArgumentNullException.ThrowIfNull(text);
    Console.WriteLine($"標籤：{text}");
}

static T? FirstOrNothing<T>(List<T> items) => items.Count > 0 ? items[0] : default;

static T? FirstOrNull<T>(List<T> items) where T : struct => items.Count > 0 ? items[0] : null;

// ---- 型別 ----
class Customer
{
    public int Id { get; init; }
    public required string Name { get; init; }                      // required：建立時一定要給，就不會有 CS8618
    public string? Nickname { get; set; }                           // 真的可以沒有，才寫 ?
}

class Report
{
    public string Title { get; private set; }

    public Report() => Reset();                                     // Reset 標了 [MemberNotNull]，建構函式就不會有警告

    [MemberNotNull(nameof(Title))]
    public void Reset() => Title = "未命名報表";
}
```

Output:

```
== 1. 流程分析 ==
你好，小明（2 個字）
你好，訪客

== 2. null 的運算子 ==
?.：（沒有這個人），小明
?. 指派：阿明
??=：第一次才計算

== 3. ! 不會檢查 ==
FindCustomer(0)!.Name：NullReferenceException

== 4. 屬性標記 ==
[NotNullWhen(true)]：小明
[NotNullIfNotNull]：2 個字，紅茶
[NotNull]：之後可以直接用 token.Length（True）
[MemberNotNull]：未命名報表

== 5. 沒有警告，卻是 null ==
新陣列的元素：null
JSON 給 null：Name 是 null
開啟 RespectNullableAnnotations：JsonException

== 6. 公開方法的參數檢查 ==
馬上發現：text 是 null

== 7. 泛型的 T? ==
FirstOrNothing<string>：null
FirstOrNothing<int>：0
FirstOrNull<int>：null

== 8. 執行時 ==
型別相同：True
Name：NotNull，Nickname：Nullable
int? 是另一個型別：True
```

What the output shows, section by section:

- **Section 1**: with a name the length is used safely; with null the method returns early.
- **Section 2**: `?.` and `??` give a fallback for the missing customer; assigning through `?.` works only when the object exists; `??=` fills in a missing value.
- **Section 3**: `!` silences the warning, and a `NullReferenceException` still happens.
- **Section 4**: after each marked method, the value can be used without another check or warning.
- **Section 5**: array elements and a JSON `null` get past the compiler; the strict JSON setting throws.
- **Section 6**: the parameter check reports which argument is null right away.
- **Section 7**: the unconstrained `T?` gives null for `string` but 0 for `int`; with `where T : struct` it gives null.
- **Section 8**: `string` and `string?` are the same type at run time, but the nullability can be read from metadata; `int?` is a different type from `int`.

### C# version notes

- **`int?` and `??` (C# 2.0)**, **`?.` (C# 6.0)**.
- **Nullable reference types, `??=`, `!` (C# 8)**: on by default in new project templates since .NET 6.
- **`T?` for unconstrained generics (C# 9)**, **`required` (C# 11)**.
- **`?.` on the left of an assignment (C# 14)**: `customer?.Name = "Ming";`.

For an introduction to `?.` and `??`, see [Chapter 3](../../01-get-started/03-input-output/README.md); for an overview by version, see [Chapter 22](../../03-whats-new/22-csharp-versions-7-to-10/README.md) and [Chapter 23](../../03-whats-new/23-csharp-versions-11-to-15/README.md).

### Common mistakes

- **Adding `!` whenever there's a warning**: the warning goes, the bug stays, and it's harder to find.
- **Using `= null!` to get rid of CS8618**: if you forget to set it, it's null. Use `required`.
- **Using an empty string for "nothing"**: callers can't tell "not filled in" from "filled in blank". If it's optional, use `string?`.
- **Returning null for a collection**: return an empty collection, `[]`, and callers can use `foreach` directly.
- **Thinking `NullReferenceException` can no longer happen**: there are far fewer, but it isn't a guarantee.

### Sources and further reading

- [Microsoft Learn: Null safety](https://learn.microsoft.com/dotnet/csharp/fundamentals/null-safety/), [Nullable reference types](https://learn.microsoft.com/dotnet/csharp/fundamentals/null-safety/nullable-reference-types)
- [Microsoft Learn: Resolve nullable warnings](https://learn.microsoft.com/dotnet/csharp/language-reference/compiler-messages/nullable-warnings) (an explanation of each warning)
- [Microsoft Learn: Attributes for null-state static analysis](https://learn.microsoft.com/dotnet/csharp/language-reference/attributes/nullable-analysis)
- [Microsoft Learn: Update a codebase with nullable reference types](https://learn.microsoft.com/dotnet/csharp/nullable-migration-strategies)

All links were opened and checked on 2027-01-01. The warning numbers in the table, `WarningsAsErrors`, `<Nullable>warnings</Nullable>` and the missing warning when a checked value becomes null again were confirmed by compiling or running scratch projects outside the repository. No large old project was really migrated; those steps follow the official documentation and common practice.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 02-fundamentals/11-nullable-reference-types
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../10-records-and-structs/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../12-pattern-matching/README.md)
