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
