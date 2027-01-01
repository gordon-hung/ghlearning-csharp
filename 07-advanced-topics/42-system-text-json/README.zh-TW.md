# 第 42 章：System.Text.Json：物件與 JSON 的轉換

[English](README.md) ｜ 繁體中文

設定檔、Web API、訊息佇列都用 JSON 傳資料。把物件變成 JSON 叫**序列化**（serialization），把 JSON 變回物件叫**反序列化**（deserialization）。.NET 內建的 `System.Text.Json` 兩行就能做到，但它對 JSON 的格式很嚴格，資料對不上時卻常常不報錯，只留下空的屬性。這一章看怎麼設定、怎麼讓錯誤浮現，以及怎麼處理特殊格式、多型和不能用反射的環境。

前置知識：[第 7 章 類別與物件（`record`）](../../02-fundamentals/07-classes-and-objects/README.zh-TW.md)、[第 9 章 繼承與介面](../../02-fundamentals/09-inheritance-and-interfaces/README.zh-TW.md)、[第 20 章 例外處理](../../02-fundamentals/20-exception-handling/README.zh-TW.md)、[第 30 章 反射與屬性標記](../30-reflection-and-attributes/README.zh-TW.md)。

### 重點摘要

- 預設**區分大小寫**，而且對不上的欄位直接略過：讀 Web 的 JSON 要用 `JsonSerializerDefaults.Web`
- `JsonSerializerOptions` 建立一次、重複使用；用過之後就鎖定，不能再改
- 少欄位、多欄位、不該是 `null` 的 `null`，預設都不報錯；用 `required` 和幾個嚴格選項讓它們變成例外
- 選項管全部，屬性標記管一個型別或屬性，轉換器處理特殊格式
- 多型要用 `[JsonDerivedType]` 列出允許的衍生類別
- 要修剪或原生 AOT 時，改用原始碼產生器（`JsonSerializerContext`）

### 觀念講解

**比喻：** 序列化像搬家時把家具拆開裝箱並貼上標籤，反序列化是照標籤組回去。標籤的寫法要兩邊講好（命名原則）；標籤對不上時，搬家公司預設不會打電話問你，只是把那個位置空著。嚴格選項就是要求他們「對不上就打電話」。

#### 預設值和 Web 用的值不同

JSON 慣用小寫開頭（`price`），C# 的屬性用大寫開頭（`Price`）。`System.Text.Json` 預設照屬性的名稱輸出，讀的時候也要大小寫完全相同。範例用預設選項讀 `{"name":"綠茶","price":30}`，兩個欄位都對不上，得到一個名稱是 `null`、價格是 0 的物件，**沒有任何例外**。

`new JsonSerializerOptions(JsonSerializerDefaults.Web)` 一次改三件事：輸出小寫駝峰、讀取不分大小寫、接受寫在引號裡的數字（`"30"`）。ASP.NET Core 與 `HttpClient` 的 `GetFromJsonAsync` 等方法預設就用這組值。不需要其他設定時，直接用現成的 `JsonSerializerOptions.Web`（.NET 9 起）。

其他常用的設定：

- **`Encoder`**：預設把中文寫成 `\u7D05` 這種形式。這是合法的 JSON，讀回來一樣，只是人看不懂。`JavaScriptEncoder.Create(UnicodeRanges.All)` 讓中文照原樣輸出，`<` 等在 HTML 裡有特殊意義的字元仍會跳脫，表情符號也會。`UnsafeRelaxedJsonEscaping` 連 `<` 都不跳脫，不要把它的結果直接放進網頁。
- **`DefaultIgnoreCondition`**：設成 `WhenWritingNull` 就不輸出值是 `null` 的欄位。
- **`PropertyNamingPolicy`**：除了小寫駝峰，也有 `JsonNamingPolicy.SnakeCaseLower`（`order_id`）等現成的命名原則。

#### 選項物件要重複使用

每個選項物件都保存著各型別的轉換資訊，第一次用到某個型別時要花時間準備。每次呼叫都 `new` 一個，這些準備工作可能要一直重做，分析規則 CA1869 會提醒這件事。做法是放在 `static readonly` 欄位，或建立一次後傳給需要的地方。

為了能安全地共用，選項物件**第一次使用後就變成唯讀**，再修改會丟 `InvalidOperationException`。需要稍微不同的設定時，用 `new JsonSerializerOptions(原本的選項) { ... }` 複製一份再改。

#### 屬性標記：只調整一個地方

| 標記 | 作用 |
| --- | --- |
| `[JsonPropertyName("order_id")]` | 指定 JSON 裡的名稱，優先於命名原則 |
| `[JsonIgnore]` | 不輸出也不讀取；可以加 `Condition` 只在某些情況略過 |
| `[JsonInclude]` | 讓欄位，或 `set` 不是公開的屬性，也參加轉換 |
| `[JsonConverter(typeof(...))]` | 指定這個型別或屬性用哪個轉換器 |

列舉預設輸出成數字，之後在中間插入一個新成員，舊資料的意思就變了。範例用 `JsonStringEnumConverter<CupSize>` 改成輸出名稱。

`[JsonIgnore]` 適合擋掉一兩個屬性。如果類別裡有密碼這類資料，更安全的做法是另外定義一個只含要公開欄位的型別，新增屬性時才不會忘了擋。

#### 自訂轉換器

內建的轉換方式不合用時，繼承 `JsonConverter<T>`，寫 `Read` 和 `Write` 兩個方法。範例把 `Money` 寫成 `"65 TWD"` 一個字串，不是有兩個欄位的物件。

- 格式不對時丟 `JsonException`。沒有給訊息時，序列化程式會補上訊息和發生的位置（`$.total`）。
- 解析與輸出數字都指定 `CultureInfo.InvariantCulture`，結果才不會隨電腦的地區設定改變。
- 掛上轉換器有三種地方：屬性上的標記優先，其次是選項的 `Converters`，最後是型別上的標記。

日期不需要轉換器：`DateTime` 與 `DateTimeOffset` 內建使用 ISO 8601 格式，例如 `2026-12-31T09:00:00+08:00`。

#### 讓資料錯誤浮現

外面來的資料不一定正確，預設行為卻很寬鬆：

| 情況 | 預設 | 改成丟出 `JsonException` |
| --- | --- | --- |
| JSON 少了欄位 | 屬性保持原本的預設值 | 屬性加 `required`；建構函式的參數用 `RespectRequiredConstructorParameters` |
| JSON 多了不認識的欄位 | 略過 | `UnmappedMemberHandling = Disallow` |
| 不可為 null 的屬性收到 `null` | 照樣放進去 | `RespectNullableAnnotations = true` |
| 同一個欄位出現兩次 | 用最後一個 | `AllowDuplicateProperties = false`（.NET 10 起） |

第三列最容易誤會：`string Name` 的「不可為 null」只是給編譯器看的，執行時不會檢查，所以要另外開啟。它也有範圍限制，檢查不到集合裡的元素：`List<string>` 讀 `[null]` 仍然成功。

`JsonSerializerOptions.Strict`（.NET 10 起）把表中的選項一次全部打開，但它區分大小寫、也不轉成小寫駝峰，讀 Web 的 JSON 還要另外設定。讀設定檔、內部系統之間傳資料時適合嚴格；公開的 API 常會增加欄位，讀別人的回應時不適合禁止多出來的欄位。

這些檢查只管「形狀」。價格不能是負數這類規則，要在讀完之後自己檢查。

#### 多型

`List<Payment>` 裡有信用卡和現金兩種付款。沒有標記時，序列化程式只看宣告的型別 `Payment`，衍生類別多出來的屬性不會輸出。在基底類別加上 `[JsonDerivedType(typeof(CardPayment), "card")]`，輸出就會多一個識別欄位（預設叫 `$type`，範例改成 `kind`），讀回來時依它決定建立哪個類別。

- **沒有列出的衍生類別不能用**，序列化時就丟 `NotSupportedException`。這是刻意的：如果 JSON 可以隨意指定要建立哪個型別，攻擊者就能利用這一點。
- **識別欄位預設要在最前面**。別的系統可能把它放在後面，那就設定 `AllowOutOfOrderMetadataProperties = true`。
- **用衍生類別的型別序列化時沒有識別欄位**。`Serialize(cardPayment)` 的型別是 `CardPayment`，不會輸出 `kind`；要寫 `Serialize<Payment>(cardPayment)`。

C# 15 的聯集型別（`union`，見[第 9 章](../../02-fundamentals/09-inheritance-and-interfaces/README.zh-TW.md)）從 .NET 11 起也能直接轉換，不加識別欄位：`union Reading(int, string)` 輸出 `5` 或 `"hi"`，讀的時候依 JSON 是數字還是字串判斷。所以各種情況的 JSON 種類要不同；兩種都是物件時要另外設定。用 Web 預設值時，字串也可能是數字，`int` 和 `string` 就分不出來了。

#### 不先定義型別：`JsonNode` 與 `JsonDocument`

只要讀一兩個值，或結構不固定時，不必先寫類別：

| | `JsonNode` | `JsonDocument` |
| --- | --- | --- |
| 能不能修改 | 可以 | 唯讀 |
| 用完要 `Dispose` | 不用 | 要，它向共用的池子借記憶體 |
| 沒有的欄位 | `node["x"]` 得到 `null` | `GetProperty` 丟 `KeyNotFoundException`，不確定時用 `TryGetProperty` |
| 適合 | 組合或修改 JSON | 大量讀取，在意記憶體配置 |

結構固定時還是定義型別比較好：欄位名稱打錯，編譯器會告訴你。

#### 原始碼產生器

預設的做法是執行時用反射查出型別有哪些屬性。發佈時開啟修剪或原生 AOT，這種做法就不可靠了（見[第 30 章](../30-reflection-and-attributes/README.zh-TW.md)）。解法是寫一個繼承 `JsonSerializerContext` 的 `partial` 類別，用 `[JsonSerializable(typeof(Drink))]` 登記要轉換的型別，編譯器就會產生需要的程式碼（原始碼產生器的原理見[第 55 章](../../08-roslyn-sdk/55-roslyn-sdk/README.zh-TW.md)）。

- 呼叫時傳入 `ShopJsonContext.Default.Drink`，或在選項設定 `TypeInfoResolver = ShopJsonContext.Default`，後者可以同時使用自己的 `Encoder` 等設定。
- **沒有登記的型別不能轉換**，執行時才丟例外。屬性用到的型別會自動包含，只要登記最外層的型別。
- 專案設定 `PublishAot` 時，仍用反射的呼叫在建置時會得到警告 IL2026 與 IL3050，執行時反射功能也預設關閉，會丟 `InvalidOperationException`。不要忽略這兩個警告。

沒有修剪或 AOT 的需求時，用反射的寫法就好。官方文件說原始碼產生器也能縮短啟動時間、減少記憶體用量，在意這些時再依自己的程式量測。

#### 和 Newtonsoft.Json 的差別

較早的專案多半使用 Newtonsoft.Json（Json.NET）套件。新專案用內建的就夠了；舊專案要換時，差別主要在預設值。下表是同一份輸入的實際結果：

| 情況 | System.Text.Json 預設 | Newtonsoft.Json 13 預設 |
| --- | --- | --- |
| 欄位名稱大小寫不同 | 對不上，略過 | 對得上 |
| 中文 | `\u8336` | 照原樣 |
| 註解、結尾多一個逗號 | 例外；可以用 `ReadCommentHandling`、`AllowTrailingCommas` 開啟 | 接受 |
| 單引號 | 例外，沒有選項可以開啟 | 接受 |
| `"3"` 放進 `int` | 例外；可以用 `NumberHandling` 開啟 | 接受 |
| `5` 放進 `string` | 例外，要自己寫轉換器 | 接受 |
| 公開的欄位（不是屬性） | 不輸出；可以用 `IncludeFields` 開啟 | 輸出 |
| 以基底類別的型別輸出衍生類別的物件 | 只有基底類別的屬性 | 全部的屬性 |
| 字典的值是 `object` | 得到 `JsonElement` | 得到 `long`、`string` 等 |

兩者的標記也不同：Newtonsoft 的 `[JsonProperty]` 對 `System.Text.Json` 沒有作用，要換成 `[JsonPropertyName]`。兩邊都有叫 `[JsonIgnore]` 的標記，但命名空間不同，`using` 寫錯時不會有編譯錯誤，只是沒有效果。

### 範例程式

```csharp
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Unicode;

// 選項物件建立一次，整個程式重複使用
JsonSerializerOptions options = new(JsonSerializerDefaults.Web)       // 小寫駝峰、讀取時不分大小寫
{
    Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),            // 中文不轉成 \uXXXX
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,     // null 的欄位不輸出
};

// ===== 1. 物件和 JSON 互相轉換 =====
Console.WriteLine("== 1. 序列化與反序列化 ==");
var tea = new Drink("紅茶", 35, null);
Console.WriteLine($"預設：{JsonSerializer.Serialize(tea)}");
Console.WriteLine($"自己的選項：{JsonSerializer.Serialize(tea, options)}");

string fromWeb = """{ "name": "綠茶", "price": 30 }""";
Console.WriteLine($"用預設選項讀：{JsonSerializer.Deserialize<Drink>(fromWeb)}");          // 大小寫不同，全部對不上
Console.WriteLine($"用自己的選項讀：{JsonSerializer.Deserialize<Drink>(fromWeb, options)}");

// ===== 2. 選項用過一次之後就不能再改 =====
Console.WriteLine("== 2. 選項物件 ==");
Console.WriteLine($"已經鎖定：{options.IsReadOnly}");
Console.WriteLine($"再修改：{ErrorOf(() => options.WriteIndented = true)}");
var indented = new JsonSerializerOptions(options) { WriteIndented = true };   // 要不同的設定就複製一份
Console.WriteLine(JsonSerializer.Serialize(tea, indented));

// ===== 3. 屬性標記：只調整某個型別或某個屬性 =====
Console.WriteLine("== 3. 屬性標記 ==");
var order = new Order { Id = 7, Size = CupSize.Large, Total = new Money(65, "TWD"), Note = "內部備註" };
string orderJson = JsonSerializer.Serialize(order, options);
Console.WriteLine(orderJson);

// ===== 4. 自訂轉換器：Money 在 JSON 裡寫成一個字串 =====
Console.WriteLine("== 4. 自訂轉換器 ==");
Order again = JsonSerializer.Deserialize<Order>(orderJson, options)!;
Console.WriteLine($"讀回來：{again.Total.Amount} 和 {again.Total.Currency}，大小 {again.Size}");
Console.WriteLine($"格式不對：{ErrorOf(() => JsonSerializer.Deserialize<Order>("""{"order_id":7,"total":"abc"}""", options))}");

// ===== 5. 資料不符合預期時 =====
Console.WriteLine("== 5. 資料不符合預期 ==");
Console.WriteLine($"少了 required 的欄位：{ErrorOf(() => JsonSerializer.Deserialize<Order>("{}", options))}");
Console.WriteLine($"少了一般的欄位：{JsonSerializer.Deserialize<Drink>("""{"name":"奶茶"}""", options)}");
string extra = """{"name":"奶茶","price":50,"prcie":45}""";                   // 有一個欄位拼錯
Console.WriteLine($"多了不認識的欄位：{JsonSerializer.Deserialize<Drink>(extra, options)}");
var strict = new JsonSerializerOptions(options) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
Console.WriteLine($"改成不允許：{ErrorOf(() => JsonSerializer.Deserialize<Drink>(extra, strict))}");
string nullName = """{"name":null,"price":50}""";
Console.WriteLine($"不可為 null 的屬性收到 null：{JsonSerializer.Deserialize<Drink>(nullName, options)!.Name is null}");
var respectNull = new JsonSerializerOptions(options) { RespectNullableAnnotations = true };
Console.WriteLine($"改成檢查 null：{ErrorOf(() => JsonSerializer.Deserialize<Drink>(nullName, respectNull))}");

// ===== 6. 多型：用識別欄位記下是哪一種 =====
Console.WriteLine("== 6. 多型 ==");
List<Payment> payments = [new CardPayment(120, "1234"), new CashPayment(80, 20)];
string paymentsJson = JsonSerializer.Serialize(payments, options);
Console.WriteLine(paymentsJson);
foreach (Payment payment in JsonSerializer.Deserialize<List<Payment>>(paymentsJson, options)!)
{
    Console.WriteLine($"  {payment}");
}

// ===== 7. 不想先定義型別：JsonNode =====
Console.WriteLine("== 7. JsonNode ==");
JsonNode shop = JsonNode.Parse("""{ "shop": "茶店", "menu": [ { "name": "紅茶", "price": 35 } ] }""")!;
Console.WriteLine($"第一項的價格：{shop["menu"]![0]!["price"]!.GetValue<int>()}");
shop["menu"]!.AsArray().Add(new JsonObject { ["name"] = "綠茶", ["price"] = 30 });
Console.WriteLine($"修改之後：{shop.ToJsonString(options)}");
Console.WriteLine($"沒有的欄位：{shop["address"]?.ToString() ?? "null"}");

// ===== 8. 原始碼產生器：編譯時就產生轉換的程式，不靠反射 =====
Console.WriteLine("== 8. 原始碼產生器 ==");
Console.WriteLine($"序列化：{JsonSerializer.Serialize(tea, ShopJsonContext.Default.Drink)}");
Console.WriteLine($"反序列化：{JsonSerializer.Deserialize(fromWeb, ShopJsonContext.Default.Drink)}");
Console.WriteLine($"沒有登記的型別：{ErrorOf(() => JsonSerializer.Serialize(order, typeof(Order), ShopJsonContext.Default))}");

// ---- 方法定義區 ----

static string ErrorOf(Action action)
{
    try
    {
        action();
        return "沒有例外";
    }
    catch (JsonException ex)
    {
        return $"JsonException（位置 {ex.Path}）";
    }
    catch (Exception ex)
    {
        return ex.GetType().Name;
    }
}

// ---- 型別定義區 ----

record Drink(string Name, int Price, string? Description);

[JsonConverter(typeof(JsonStringEnumConverter<CupSize>))]             // 用名稱，不用數字
enum CupSize { Small, Medium, Large }

class Order
{
    [JsonPropertyName("order_id")]                                    // 指定 JSON 裡的名稱
    public required int Id { get; init; }                             // required：JSON 裡一定要有

    public CupSize Size { get; init; }
    public Money Total { get; init; }

    [JsonIgnore]                                                      // 不輸出也不讀取
    public string? Note { get; init; }
}

[JsonConverter(typeof(MoneyConverter))]
readonly record struct Money(decimal Amount, string Currency);

// 轉換器：Money 和 "65 TWD" 互相轉換
class MoneyConverter : JsonConverter<Money>
{
    public override Money Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        string[] parts = (reader.GetString() ?? "").Split(' ');
        return parts.Length == 2 && decimal.TryParse(parts[0], CultureInfo.InvariantCulture, out decimal amount)
            ? new Money(amount, parts[1])
            : throw new JsonException();                              // 位置由序列化程式補上
    }

    public override void Write(Utf8JsonWriter writer, Money value, JsonSerializerOptions options) =>
        writer.WriteStringValue(string.Create(CultureInfo.InvariantCulture, $"{value.Amount} {value.Currency}"));
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(CardPayment), "card")]
[JsonDerivedType(typeof(CashPayment), "cash")]
abstract record Payment(int Amount);
record CardPayment(int Amount, string LastDigits) : Payment(Amount);
record CashPayment(int Amount, int Change) : Payment(Amount);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Drink))]
partial class ShopJsonContext : JsonSerializerContext;
```

執行結果：

```
== 1. 序列化與反序列化 ==
預設：{"Name":"\u7D05\u8336","Price":35,"Description":null}
自己的選項：{"name":"紅茶","price":35}
用預設選項讀：Drink { Name = , Price = 0, Description =  }
用自己的選項讀：Drink { Name = 綠茶, Price = 30, Description =  }
== 2. 選項物件 ==
已經鎖定：True
再修改：InvalidOperationException
{
  "name": "紅茶",
  "price": 35
}
== 3. 屬性標記 ==
{"order_id":7,"size":"Large","total":"65 TWD"}
== 4. 自訂轉換器 ==
讀回來：65 和 TWD，大小 Large
格式不對：JsonException（位置 $.total）
== 5. 資料不符合預期 ==
少了 required 的欄位：JsonException（位置 $）
少了一般的欄位：Drink { Name = 奶茶, Price = 0, Description =  }
多了不認識的欄位：Drink { Name = 奶茶, Price = 50, Description =  }
改成不允許：JsonException（位置 $.prcie）
不可為 null 的屬性收到 null：True
改成檢查 null：JsonException（位置 $.name）
== 6. 多型 ==
[{"kind":"card","lastDigits":"1234","amount":120},{"kind":"cash","change":20,"amount":80}]
  CardPayment { Amount = 120, LastDigits = 1234 }
  CashPayment { Amount = 80, Change = 20 }
== 7. JsonNode ==
第一項的價格：35
修改之後：{"shop":"茶店","menu":[{"name":"紅茶","price":35},{"name":"綠茶","price":30}]}
沒有的欄位：null
== 8. 原始碼產生器 ==
序列化：{"name":"\u7D05\u8336","price":35,"description":null}
反序列化：Drink { Name = 綠茶, Price = 30, Description =  }
沒有登記的型別：InvalidOperationException
```

第 6 段的輸出把衍生類別自己的屬性排在基底類別的前面。JSON 物件的欄位順序沒有意義，不要依賴它；真的需要固定順序時用 `[JsonPropertyOrder]`。

### 常見錯誤

- **讀回來的物件全是空的，又沒有例外**：多半是大小寫不同，改用 Web 預設值。
- **每次呼叫都 `new JsonSerializerOptions()`**：準備工作可能一直重做，改成共用一個（CA1869）。
- **以為 `string` 屬性一定不是 `null`**：要開啟 `RespectNullableAnnotations`，或讀完自己檢查。
- **唯讀的集合屬性讀回來是空的**：`List<int> Items { get; } = [];` 沒有 `set`，預設不會填入。加上 `init`，或設定 `JsonObjectCreationHandling.Populate`。
- **物件互相參考**：訂單指向客戶、客戶又指回訂單，會丟 `JsonException`。最好另外定義要輸出的型別；`ReferenceHandler.IgnoreCycles` 會把重複的地方寫成 `null`。
- **直接把資料庫的實體類別輸出成 JSON**：容易遇到循環參考，也容易把不該公開的欄位送出去。
- **用字串相接組 JSON**：值裡有引號就壞了，用序列化或 `JsonObject`。
- **`Deserialize` 的結果直接加 `!`**：內容是 `null` 這四個字時，結果就是 `null`。資料來自外面時要檢查。

### 資料來源與延伸閱讀

- [Microsoft Learn：.NET 中的 JSON 序列化和還原序列化概觀](https://learn.microsoft.com/zh-tw/dotnet/standard/serialization/system-text-json/overview)
- [Microsoft Learn：JsonSerializerOptions 的設定](https://learn.microsoft.com/zh-tw/dotnet/standard/serialization/system-text-json/configure-options)（Web 預設值、重複使用）
- [Microsoft Learn：CA1869：快取並重複使用 JsonSerializerOptions 執行個體](https://learn.microsoft.com/zh-tw/dotnet/fundamentals/code-analysis/quality-rules/ca1869)
- [Microsoft Learn：自訂屬性名稱和值](https://learn.microsoft.com/zh-tw/dotnet/standard/serialization/system-text-json/customize-properties)
- [Microsoft Learn：自訂字元編碼](https://learn.microsoft.com/zh-tw/dotnet/standard/serialization/system-text-json/character-encoding)
- [Microsoft Learn：撰寫自訂轉換器](https://learn.microsoft.com/zh-tw/dotnet/standard/serialization/system-text-json/converters-how-to)（轉換器的優先順序）
- [Microsoft Learn：必要屬性](https://learn.microsoft.com/zh-tw/dotnet/standard/serialization/system-text-json/required-properties)、[處理多出來的欄位](https://learn.microsoft.com/zh-tw/dotnet/standard/serialization/system-text-json/missing-members)、[可為 null 的註釋](https://learn.microsoft.com/zh-tw/dotnet/standard/serialization/system-text-json/nullable-annotations)
- [Microsoft Learn：JsonSerializerOptions.Strict](https://learn.microsoft.com/zh-tw/dotnet/api/system.text.json.jsonserializeroptions.strict)
- [Microsoft Learn：衍生類別的序列化（多型）](https://learn.microsoft.com/zh-tw/dotnet/standard/serialization/system-text-json/polymorphism)
- [Microsoft Learn：聯集型別的序列化](https://learn.microsoft.com/zh-tw/dotnet/standard/serialization/system-text-json/union-types)
- [Microsoft Learn：使用 JSON 文件物件模型](https://learn.microsoft.com/zh-tw/dotnet/standard/serialization/system-text-json/use-dom)（`JsonNode` 與 `JsonDocument`）
- [Microsoft Learn：反射與原始碼產生的比較](https://learn.microsoft.com/zh-tw/dotnet/standard/serialization/system-text-json/reflection-vs-source-generation)、[使用原始碼產生](https://learn.microsoft.com/zh-tw/dotnet/standard/serialization/system-text-json/source-generation)
- [Microsoft Learn：從 Newtonsoft.Json 移轉](https://learn.microsoft.com/zh-tw/dotnet/standard/serialization/system-text-json/migrate-from-newtonsoft)（完整的差異表）

以上連結皆於 2026-12-31 實際開啟確認。和 Newtonsoft.Json 的比較、聯集型別、轉換器的優先順序、`PublishAot` 專案的建置警告與關閉反射後的例外，都在 repo 外的暫存專案（.NET 11、Newtonsoft.Json 13）實際執行過；實際發佈成原生 AOT 的結果見[第 54 章](../54-publishing-and-deployment/README.zh-TW.md)。選項的準備成本、原始碼產生器對啟動時間的影響都依官方文件，沒有另外量測，所以沒有量測專案。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。`System.Text.Json` 內建在 .NET 裡，不需要安裝套件。

```
cd 07-advanced-topics/42-system-text-json
dotnet run
```

---

[← 上一章](../41-lazy-and-thread-local/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../43-generic-host/README.zh-TW.md)
