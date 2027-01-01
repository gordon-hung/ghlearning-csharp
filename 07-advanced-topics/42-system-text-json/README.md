# Chapter 42: System.Text.Json: converting between objects and JSON

English ｜ [繁體中文](README.zh-TW.md)

Settings files, web APIs and message queues all carry data as JSON. Turning an object into JSON is **serialization**; turning JSON back into an object is **deserialization**. The built-in `System.Text.Json` does each in one line, but it's strict about JSON syntax, and yet when the data doesn't match it often reports nothing and just leaves properties empty. This chapter covers how to configure it, how to make errors show up, and how to handle special formats, polymorphism and environments where reflection isn't available.

Background: [Chapter 7 Classes and objects (`record`)](../../02-fundamentals/07-classes-and-objects/README.md), [Chapter 9 Inheritance and interfaces](../../02-fundamentals/09-inheritance-and-interfaces/README.md), [Chapter 20 Exception handling](../../02-fundamentals/20-exception-handling/README.md), [Chapter 30 Reflection and attributes](../30-reflection-and-attributes/README.md).

### At a glance

- Names are **case-sensitive** by default, and fields that don't match are silently skipped: use `JsonSerializerDefaults.Web` to read JSON from the web
- Create a `JsonSerializerOptions` once and reuse it; after its first use it's locked and can't be changed
- Missing fields, extra fields and a `null` where none belongs are all accepted by default; `required` and a few strict options turn them into exceptions
- Options apply to everything, attributes to one type or property, and converters handle special formats
- For polymorphism, list the allowed derived classes with `[JsonDerivedType]`
- For trimming or Native AOT, use the source generator (`JsonSerializerContext`)

### Concepts

**Analogy:** serialization is like taking furniture apart for a move and labeling the boxes; deserialization is putting it back together from the labels. Both sides have to agree on how labels are written (the naming policy). When a label doesn't match, the movers don't call you by default; they just leave that spot empty. The strict options tell them to call.

#### The defaults differ from the web defaults

JSON names usually start in lowercase (`price`), while C# properties start in uppercase (`Price`). By default `System.Text.Json` writes the property names as they are, and requires an exact match, including case, when reading. The example reads `{"name":"綠茶","price":30}` with the default options: neither field matches, and the result is an object whose name is `null` and whose price is 0, with **no exception at all**.

`new JsonSerializerOptions(JsonSerializerDefaults.Web)` changes three things at once: it writes camel case, ignores case when reading, and accepts numbers in quotes (`"30"`). ASP.NET Core and `HttpClient` methods such as `GetFromJsonAsync` use these values by default. If you don't need any other settings, use the ready-made `JsonSerializerOptions.Web` (.NET 9 and later).

Other common settings:

- **`Encoder`**: by default, Chinese characters are written as `\u7D05` and so on. That's valid JSON and reads back the same, but people can't read it. `JavaScriptEncoder.Create(UnicodeRanges.All)` writes them as they are, while still escaping characters with a special meaning in HTML, such as `<`, and emoji. `UnsafeRelaxedJsonEscaping` doesn't even escape `<`, so never put its output straight into a web page.
- **`DefaultIgnoreCondition`**: `WhenWritingNull` leaves out fields whose value is `null`.
- **`PropertyNamingPolicy`**: besides camel case, there are other ready-made policies such as `JsonNamingPolicy.SnakeCaseLower` (`order_id`).

#### Reuse the options object

Each options object holds the conversion information for the types it has seen, and preparing a type the first time takes work. If you create a new one for every call, that work may be repeated over and over; analysis rule CA1869 warns about it. Keep the options in a `static readonly` field, or create them once and pass them where they're needed.

To make sharing safe, an options object **becomes read-only after its first use**, and changing it throws `InvalidOperationException`. When you need slightly different settings, copy it with `new JsonSerializerOptions(existing) { ... }`.

#### Attributes: adjusting one place

| Attribute | Effect |
| --- | --- |
| `[JsonPropertyName("order_id")]` | sets the name used in JSON; overrides the naming policy |
| `[JsonIgnore]` | neither written nor read; add `Condition` to skip it only in some cases |
| `[JsonInclude]` | includes a field, or a property whose `set` isn't public |
| `[JsonConverter(typeof(...))]` | chooses the converter for this type or property |

Enums are written as numbers by default, so inserting a new member in the middle later changes the meaning of old data. The example uses `JsonStringEnumConverter<CupSize>` to write names instead.

`[JsonIgnore]` is fine for keeping one or two properties out. If a class holds data such as passwords, it's safer to define a separate type with only the fields you want to expose, so a newly added property can't slip through.

#### Custom converters

When the built-in conversion doesn't fit, derive from `JsonConverter<T>` and write `Read` and `Write`. The example writes `Money` as the single string `"65 TWD"` rather than an object with two fields.

- Throw `JsonException` when the format is wrong. If you don't give a message, the serializer fills in the message and the location (`$.total`).
- Specify `CultureInfo.InvariantCulture` when parsing and writing numbers, so the result doesn't depend on the computer's regional settings.
- A converter can be attached in three places: an attribute on the property wins, then the `Converters` collection in the options, then an attribute on the type.

Dates don't need a converter: `DateTime` and `DateTimeOffset` use the ISO 8601 format, such as `2026-12-31T09:00:00+08:00`.

#### Making bad data show up

Data from outside isn't always right, yet the default behavior is lenient:

| Situation | Default | To throw `JsonException` instead |
| --- | --- | --- |
| a field is missing from the JSON | the property keeps its default value | mark the property `required`; for constructor parameters, `RespectRequiredConstructorParameters` |
| the JSON has an unknown field | skipped | `UnmappedMemberHandling = Disallow` |
| a non-nullable property receives `null` | stored anyway | `RespectNullableAnnotations = true` |
| the same field appears twice | the last one wins | `AllowDuplicateProperties = false` (.NET 10 and later) |

The third row is the most misleading: the "non-nullable" in `string Name` is only for the compiler and isn't checked at run time, so you have to turn the check on. It also has limits: it can't check the elements of a collection, so reading `[null]` as a `List<string>` still succeeds.

`JsonSerializerOptions.Strict` (.NET 10 and later) turns on every option in the table, but it's case-sensitive and doesn't use camel case, so reading web JSON needs further settings. Strictness suits settings files and data passed between internal systems. Public APIs often add fields, so don't forbid unknown fields when reading someone else's responses.

These checks only cover the shape of the data. Rules such as "a price can't be negative" are yours to check after reading.

#### Polymorphism

A `List<Payment>` holds card and cash payments. Without attributes, the serializer looks only at the declared type `Payment`, and the extra properties of derived classes aren't written. Put `[JsonDerivedType(typeof(CardPayment), "card")]` on the base class, and the output gains a discriminator field (`$type` by default, renamed to `kind` in the example), which decides which class to create when reading.

- **Derived classes that aren't listed can't be used**; serializing one throws `NotSupportedException`. That's deliberate: if JSON could name any type to create, attackers could exploit it.
- **The discriminator must come first by default.** Other systems may put it later; in that case set `AllowOutOfOrderMetadataProperties = true`.
- **There's no discriminator when you serialize as the derived type.** `Serialize(cardPayment)` uses the type `CardPayment` and doesn't write `kind`; write `Serialize<Payment>(cardPayment)`.

From .NET 11, C# 15 union types (`union`, see [Chapter 9](../../02-fundamentals/09-inheritance-and-interfaces/README.md)) can be converted directly too, without a discriminator: `union Reading(int, string)` writes `5` or `"hi"`, and reading decides by whether the JSON is a number or a string. So each case needs a different kind of JSON value; two cases that are both objects need extra configuration. With the web defaults a string may also be a number, so `int` and `string` can no longer be told apart.

#### Without defining a type: `JsonNode` and `JsonDocument`

When you only need a value or two, or the structure varies, you don't have to write a class first:

| | `JsonNode` | `JsonDocument` |
| --- | --- | --- |
| Can be modified | yes | read-only |
| Needs `Dispose` | no | yes; it borrows memory from a shared pool |
| Missing field | `node["x"]` gives `null` | `GetProperty` throws `KeyNotFoundException`; use `TryGetProperty` when unsure |
| Good for | building or changing JSON | reading a lot of data when allocations matter |

When the structure is fixed, defining a type is still better: the compiler tells you when you misspell a field name.

#### The source generator

By default, the serializer uses reflection at run time to find out which properties a type has. That's unreliable when you publish with trimming or Native AOT (see [Chapter 30](../30-reflection-and-attributes/README.md)). The solution is a `partial` class that derives from `JsonSerializerContext` and registers the types to convert with `[JsonSerializable(typeof(Drink))]`; the compiler then generates the code needed (for how source generators work, see [Chapter 53](../../08-roslyn-sdk/53-roslyn-sdk/README.md)).

- Pass `ShopJsonContext.Default.Drink` in the call, or set `TypeInfoResolver = ShopJsonContext.Default` in the options, which lets you combine it with your own `Encoder` and other settings.
- **Types that aren't registered can't be converted**, and the exception only comes at run time. Types used by properties are included automatically, so you only register the outermost type.
- In a project with `PublishAot`, calls that still use reflection get the build warnings IL2026 and IL3050. Reflection is also turned off by default at run time, so they throw `InvalidOperationException`. Don't ignore those two warnings.

Without a need for trimming or AOT, the reflection-based calls are fine. The official documentation says source generation can also shorten startup and reduce memory use; if that matters to you, measure it in your own program.

#### Differences from Newtonsoft.Json

Older projects mostly use the Newtonsoft.Json (Json.NET) package. For new projects the built-in library is enough; when you move an old one, the differences are mainly in the defaults. This table shows actual results for the same input:

| Situation | System.Text.Json default | Newtonsoft.Json 13 default |
| --- | --- | --- |
| field name in a different case | no match, skipped | matches |
| Chinese characters | `\u8336` | as they are |
| comments, a trailing comma | exception; enable with `ReadCommentHandling`, `AllowTrailingCommas` | accepted |
| single quotes | exception, with no option to allow them | accepted |
| `"3"` into an `int` | exception; enable with `NumberHandling` | accepted |
| `5` into a `string` | exception; write your own converter | accepted |
| public fields (not properties) | not written; enable with `IncludeFields` | written |
| a derived object written as its base type | only the base class's properties | all properties |
| dictionary values of type `object` | `JsonElement` | `long`, `string` and so on |

The attributes differ as well: Newtonsoft's `[JsonProperty]` has no effect on `System.Text.Json`, so replace it with `[JsonPropertyName]`. Both have an attribute called `[JsonIgnore]` in different namespaces; with the wrong `using` there's no compiler error, it just doesn't work.

### Example code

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

Output:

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

What the output shows, section by section:

- **Section 1**: with the default options, Chinese is escaped and `null` is written; the example's own options give camel case, readable Chinese and no `null`. Reading web JSON gives an empty object with the default options and the green tea at 30 with its own.
- **Section 2**: the options are locked after use, and changing them throws; a copy with `WriteIndented` prints on several lines.
- **Section 3**: the name `order_id`, the enum as `"Large"`, `Money` as one string, and no `Note`.
- **Section 4**: the string is read back as 65 and TWD; `"abc"` throws `JsonException` at `$.total`.
- **Section 5**: a missing `required` field throws; a missing ordinary field leaves the price at 0; the misspelled `prcie` is skipped, or reported when unknown fields are disallowed; `null` gets into a non-nullable property unless the check is on.
- **Section 6**: each payment carries `kind`, and is read back as the right class.
- **Section 7**: the first price is 35; a second item is added; a field that doesn't exist gives `null`.
- **Section 8**: the generated code writes and reads a `Drink`; `Order` isn't registered, so it throws `InvalidOperationException`. The Chinese is escaped again because this context doesn't set an `Encoder`.

In section 6 the derived class's own properties come before those of the base class. The order of fields in a JSON object has no meaning, so don't rely on it; if you really need a fixed order, use `[JsonPropertyOrder]`.

### Common mistakes

- **The object comes back empty, without an exception**: usually the case doesn't match; use the web defaults.
- **Writing `new JsonSerializerOptions()` in every call**: the preparation may be repeated each time; share one instance (CA1869).
- **Assuming a `string` property is never `null`**: turn on `RespectNullableAnnotations`, or check after reading.
- **A read-only collection property comes back empty**: `List<int> Items { get; } = [];` has no `set` and isn't filled by default. Add `init`, or use `JsonObjectCreationHandling.Populate`.
- **Objects that refer to each other**: an order that points to a customer that points back to the order throws `JsonException`. It's best to define a separate type for the output; `ReferenceHandler.IgnoreCycles` writes `null` where the cycle would repeat.
- **Writing database entity classes straight to JSON**: you easily run into cycles, and easily send out fields that shouldn't be public.
- **Building JSON by joining strings**: it breaks as soon as a value contains a quote; use the serializer or `JsonObject`.
- **Adding `!` to the result of `Deserialize` without thinking**: when the content is the word `null`, the result is `null`. Check it when the data comes from outside.

### Sources and further reading

- [Microsoft Learn: JSON serialization and deserialization in .NET - overview](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/overview)
- [Microsoft Learn: Configure JsonSerializerOptions](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/configure-options) (web defaults, reuse)
- [Microsoft Learn: CA1869: Cache and reuse JsonSerializerOptions instances](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1869)
- [Microsoft Learn: Customize property names and values](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/customize-properties)
- [Microsoft Learn: Customize character encoding](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/character-encoding)
- [Microsoft Learn: Write custom converters](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/converters-how-to) (converter precedence)
- [Microsoft Learn: Required properties](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/required-properties), [Handle unmapped members](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/missing-members), [Nullable annotations](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/nullable-annotations)
- [Microsoft Learn: JsonSerializerOptions.Strict](https://learn.microsoft.com/dotnet/api/system.text.json.jsonserializeroptions.strict)
- [Microsoft Learn: Serialize properties of derived classes (polymorphism)](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/polymorphism)
- [Microsoft Learn: Serialize union types](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/union-types)
- [Microsoft Learn: Use the JSON document object model](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/use-dom) (`JsonNode` and `JsonDocument`)
- [Microsoft Learn: Reflection versus source generation](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/reflection-vs-source-generation), [Use source generation](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/source-generation)
- [Microsoft Learn: Migrate from Newtonsoft.Json](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/migrate-from-newtonsoft) (the full table of differences)

All links were opened and checked on 2026-12-31. The comparison with Newtonsoft.Json, the union types, converter precedence, the build warnings in a `PublishAot` project and the exception with reflection turned off were all run in scratch projects outside the repository (.NET 11, Newtonsoft.Json 13); for the results of really publishing with Native AOT, see [Chapter 52](../52-publishing-and-deployment/README.md). The cost of preparing options and the effect of source generation on startup come from the official documentation and weren't measured, so this chapter has no benchmark project.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs). `System.Text.Json` is part of .NET, so there's no package to install.

```
cd 07-advanced-topics/42-system-text-json
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../41-lazy-and-thread-local/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../43-generic-host/README.md)
