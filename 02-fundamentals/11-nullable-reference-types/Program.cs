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
