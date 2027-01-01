# 第 11 章：可為 Null 參考型別

[English](README.md) ｜ 繁體中文

`NullReferenceException` 是 C# 最常見的執行時錯誤之一：以為有東西，其實是 `null`。開啟可為 Null 參考型別之後，型別上會寫明「這裡可不可能是 null」，編譯器在你忘記檢查時提出警告，把錯誤提早到寫程式的時候發現。

### 重點摘要

- `string` 表示不應該是 null，`string?` 表示可能是 null，使用前要檢查
- 編譯器會跟著流程走：檢查過 `is null` 之後，就知道後面不是 null
- 這只是編譯時的**警告**，執行時沒有任何檢查
- `!` 只是要編譯器不要警告，不會讓 null 變成有值
- 方法的約定用屬性標記告訴編譯器，例如 `[NotNullWhen(true)]`
- 舊專案一個檔案一個檔案開啟，不要一次全開再用 `!` 蓋掉

### 觀念講解

**比喻：** 型別上的 `?` 像包裹上的「可能是空箱」貼紙。有貼紙的，打開前先搖一搖；沒貼的，就放心打開。編譯器是負責看貼紙的同事，會提醒你「這箱還沒確認」。但它只看貼紙，不會真的打開箱子，所以貼錯了它也不會知道。

#### 編譯器怎麼判斷

```csharp
string? name = FindName();
Console.WriteLine(name.Length);      // 警告 CS8602：可能是 null

if (name is not null)
{
    Console.WriteLine(name.Length);  // 沒有警告：檢查過了
}
```

這叫**流程分析**。`is null`、`is not null`、`??`、提早 `return` 或丟例外，它都看得懂。它的能力也有界限：

- **不會看進別的方法裡。** 自己寫的 `HasName()` 就算檢查過，編譯器也不知道，除非加上屬性標記。
- **屬性檢查過之後，中間呼叫的方法可能又把它改成 null**，編譯器不會提醒，執行時就出錯。先存進區域變數再檢查，最安全。

#### 常見的警告與處理方式

| 警告 | 意思 | 先考慮怎麼改 |
| --- | --- | --- |
| CS8602 | 對可能是 null 的東西使用成員 | 先檢查，或用 `?.` |
| CS8600、CS8601 | 把可能是 null 的值放進不可為 null 的變數 | 變數改成 `?`，或用 `??` 給預設值 |
| CS8603 | 可能回傳 null | 回傳型別改成 `?`，或改成不會回傳 null |
| CS8604 | 把可能是 null 的值傳給參數 | 呼叫前先檢查 |
| CS8618 | 建構函式結束時，屬性還沒有值 | 加上 `required`、給預設值，或真的可以沒有才寫 `?` |
| CS8625 | 直接把 `null` 給不可為 null 的型別 | 型別改成 `?` |

修警告時問自己：**「這裡真的可能沒有值嗎？」** 可能，就標 `?` 並處理；不可能，就想辦法讓編譯器也知道。每個地方都加 `?`，等於什麼都沒說；每個警告都加 `!`，等於沒有開啟這個功能。

**什麼時候可以用 `!`：** 你確定有值，而編譯器不可能知道，例如測試裡故意傳 null。加的時候寫一行註解說明為什麼。

#### 用屬性標記說明約定

| 標記 | 意思 | 例子 |
| --- | --- | --- |
| `[NotNullWhen(true)]` | 回傳 `true` 時，這個 `out` 參數不是 null | `TryFind(id, out var found)` |
| `[NotNullIfNotNull("text")]` | 傳進來的不是 null，回傳的就不是 null | 修剪、轉換文字的方法 |
| `[NotNull]` | 方法正常結束後，這個參數不是 null | `ArgumentNullException.ThrowIfNull` |
| `[MemberNotNull("Title")]` | 呼叫後，這個屬性不是 null | 建構函式呼叫的初始化方法 |
| `[DoesNotReturn]` | 這個方法一定會丟例外 | 集中丟例外的方法 |

標記是你的承諾，可以讓呼叫的人少寫檢查。.NET 內建的方法都標好了。

#### 編譯器保護不到的地方

範例第 5 段的程式都沒有警告，結果卻是 null：

- **新陣列的元素**：`new string[2]` 裡全部是 null。
- **`struct` 的 `default`**：見[第 10 章](../10-records-and-structs/README.zh-TW.md)。
- **外面來的資料**：JSON 寫了 `"Name": null`，`required string Name` 照樣收到 null。`System.Text.Json` 要開啟 `RespectNullableAnnotations` 才會拒絕（見[第 41 章](../../07-advanced-topics/41-system-text-json/README.zh-TW.md)）。
- **沒有開啟這個功能的程式碼**傳進來的值。

所以給別人用的公開方法，仍然要用 `ArgumentNullException.ThrowIfNull` 檢查。越早發現，錯誤訊息越清楚。

#### `int?` 和 `string?` 不一樣

`int?` 是另一個型別 `Nullable<int>`，有 `HasValue` 和 `Value`。`string?` 和 `string` 在執行時是同一個型別，`?` 只記在中繼資料裡，給編譯器和框架讀。EF Core 靠它決定資料庫欄位能不能是 NULL，ASP.NET Core 也靠它判斷欄位是不是必填。

泛型的差別最容易踩到：沒有約束的 `T?`，`T` 是 `int` 時仍然是 `int`，所以範例的 `FirstOrNothing<int>` 得到 0，不是 null。需要真的 null，就加上 `where T : struct`。

#### 舊專案怎麼開啟

新專案的範本已經開啟（`<Nullable>enable</Nullable>`）。舊專案一次全開，可能跳出幾千個警告，可以分批：

1. 專案先維持關閉，從被最多地方使用、自己又不太依賴別人的檔案開始，在第一行加 `#nullable enable`。
2. 修完這個檔案的警告再做下一個。已經開啟的部分，會讓後面的檔案更容易判斷。
3. 大部分完成後，把專案設定改成 `enable`，還沒處理的檔案加上 `#nullable disable`，之後逐一拿掉。
4. 全部完成後，加上 `<WarningsAsErrors>nullable</WarningsAsErrors>`，讓新的警告直接變成錯誤，不會再慢慢累積。

也可以用 `<Nullable>warnings</Nullable>` 只看警告，先估計工作量，這時還不能寫 `string?`（會得到警告 CS8632）。

### 範例程式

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

執行結果：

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

### C# 版本小知識

- **`int?` 與 `??`（C# 2.0）**、**`?.`（C# 6.0）**。
- **可為 Null 參考型別、`??=`、`!`（C# 8）**：.NET 6 起，新專案的範本預設開啟。
- **沒有約束的泛型也能寫 `T?`（C# 9）**、**`required`（C# 11）**。
- **`?.` 可以放在指派的左邊（C# 14）**：`customer?.Name = "小明";`。

`?.` 與 `??` 的入門見[第 3 章](../../01-get-started/03-input-output/README.zh-TW.md)，版本介紹見[第 22 章](../../03-whats-new/22-csharp-versions-7-to-10/README.zh-TW.md)與[第 23 章](../../03-whats-new/23-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **看到警告就加 `!`**：警告不見了，錯誤還在，而且更難找。
- **用 `= null!` 消除 CS8618**：忘記設定時就是 null。改用 `required`。
- **用空字串代替「沒有」**：呼叫的人分不出是沒填還是填了空白。可以沒有就用 `string?`。
- **集合回傳 null**：沒有資料就回傳空的集合 `[]`，呼叫的人可以直接用 `foreach`。
- **以為開啟後就不會有 `NullReferenceException`**：它大幅減少，但不是保證。

### 資料來源與延伸閱讀

- [Microsoft Learn：Null 安全性](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/null-safety/)、[可為 Null 的參考型別](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/null-safety/nullable-reference-types)
- [Microsoft Learn：解決可為 Null 的警告](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/compiler-messages/nullable-warnings)（每個警告的說明）
- [Microsoft Learn：可為 Null 靜態分析的屬性](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/attributes/nullable-analysis)
- [Microsoft Learn：更新程式碼基底以使用可為 Null 的參考型別](https://learn.microsoft.com/zh-tw/dotnet/csharp/nullable-migration-strategies)

以上連結皆於 2027-01-01 實際開啟確認。表格裡的警告代號、`WarningsAsErrors`、`<Nullable>warnings</Nullable>`，以及「檢查後又被改成 null 沒有警告」，都在 repo 外的暫存專案實際編譯或執行確認過；沒有實際移轉過大型的舊專案，那一段的步驟依官方文件與常見做法整理。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 02-fundamentals/11-nullable-reference-types
dotnet run
```

---

[← 上一章](../10-records-and-structs/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../12-pattern-matching/README.zh-TW.md)
