# 第 30 章：反射與屬性標記（attribute）

[English](README.md) ｜ 繁體中文

程式平常是「寫死」的：要讀 `Price` 就寫 `product.Price`。反射（reflection）讓程式在執行時才去查「這個型別有哪些屬性、哪些方法」，再依名字讀值、呼叫方法、建立物件。屬性標記（attribute）則是貼在類別、方法、屬性上的「附加說明」，本身什麼都不做，要有程式用反射把它讀出來才有作用。ASP.NET Core 的路由、驗證、JSON 序列化、單元測試框架，都建立在這兩件事上。

前置知識：[第 6 章 陣列與清單（泛型）](../../01-get-started/06-arrays-and-lists/README.zh-TW.md)、[第 7 章 類別與物件](../../02-fundamentals/07-classes-and-objects/README.zh-TW.md)、[第 9 章 繼承與介面](../../02-fundamentals/09-inheritance-and-interfaces/README.zh-TW.md)。

### 重點摘要

- `typeof(Product)` 和 `product.GetType()` 拿到描述型別的 `Type` 物件，同一個型別只有一個 `Type` 物件
- 用 `GetProperties`、`GetMethod`、`GetField` 找成員，再用 `GetValue`、`Invoke` 讀值和呼叫；`Activator.CreateInstance` 依型別建立物件
- 自訂屬性標記：繼承 `Attribute`、名稱以 `Attribute` 結尾、用 `[AttributeUsage]` 限制能貼在哪裡；靠 `GetCustomAttribute<T>()` 讀出來
- 泛型與反射：`typeof(List<>)` 是開放的泛型型別，`MakeGenericType` 補上型別引數
- 反射看得到 `private` 成員，但這是繞過封裝
- 反射比直接呼叫慢，每次都重新查更慢，最貴的是每次讀屬性標記；要重複使用就把查到的結果存起來，或把方法變成委派。大量使用反射的程式碼不適合修剪（trimming）與原生 AOT

### 觀念講解

**比喻：** 一般的程式像熟客點餐，直接說「一杯紅茶」。反射像拿到一本菜單（`Type`），翻開來看有哪些品項（屬性、方法），再照著名字點。屬性標記則像菜單上的小標籤「辣」「素食」：標籤本身不會讓菜變辣，是廚房（讀取它的程式）看到標籤才照著做。

#### `Type`：描述型別的物件

`typeof(Product)` 在編譯時就知道型別；`tea.GetType()` 則是在執行時問「這個物件實際上是什麼型別」，兩者拿到的是同一個 `Type` 物件，所以 `ReferenceEquals` 是 `True`。[第 9 章](../../02-fundamentals/09-inheritance-and-interfaces/README.zh-TW.md)的 `GetType().Name` 用的就是反射。`Type` 上有 `Name`、`IsClass`、`BaseType` 等資訊。

#### 讀成員、呼叫方法、建立物件

- `GetProperties()` 列出公開的屬性，每個是一個 `PropertyInfo`，`GetValue(obj)` 讀出值（回傳 `object?`，數字會被裝箱）。
- `GetMethod("Describe")` 找到方法，`Invoke(obj, 參數陣列)` 呼叫它。
- `Activator.CreateInstance(type)` 用型別建立物件，需要有公開的無參數建構函式。

這就是「程式裡沒寫死屬性名稱也能讀」：通用的工具（序列化、對照表、驗證）就是這樣處理任何型別的。

#### 自訂屬性標記

屬性標記是一個繼承 `Attribute` 的類別，名稱慣例以 `Attribute` 結尾，貼上去時可以省略字尾（`BetweenAttribute` 寫成 `[Between(0, 10000)]`）。`[AttributeUsage(AttributeTargets.Property)]` 限制它只能貼在屬性上。建構函式的引數必須是編譯時期的常數，而且型別有限制：`decimal` 不在允許的型別裡，所以範例的 `Between` 用 `double`。

範例的 `Validator` 示範屬性標記怎麼「生效」：走過每個屬性，用 `GetCustomAttribute<NotEmptyAttribute>()` 檢查有沒有貼標籤，有的話才檢查值。.NET 內建的 `System.ComponentModel.DataAnnotations`（`[Required]`、`[Range]`）和 ASP.NET Core 的模型驗證就是同樣的想法。

#### 內建的屬性標記

有些屬性標記是給編譯器看的，例如 `[Obsolete("請改用 Describe")]`：呼叫這個方法時，編譯器會給 CS0618 警告。它們同樣能用反射讀出來，範例就讀出了 `[Obsolete]` 的訊息。

#### 泛型與反射

`typeof(List<>)` 是「還沒決定型別引數」的開放泛型型別（`IsGenericTypeDefinition` 是 `True`），`MakeGenericType(typeof(int))` 補上型別引數，得到封閉的 `List<int>`，就能用 `Activator` 建立。反射看到的名稱是 `` List`1 ``，反引號後面的數字是型別參數的個數。

#### 反射看得到 private 成員

加上 `BindingFlags.NonPublic | BindingFlags.Instance` 就能讀到 `private` 欄位，範例讀出了 `_viewCount`。這等於繞過封裝：類別作者隨時可能改名或刪掉私有成員，程式不會在編譯時發現。只在序列化、測試工具這類「本來就要看內部」的程式碼裡用。

#### 用 BenchmarkDotNet 量測的結果

量測環境：Intel Core i7-12700、Windows 11、.NET 11.0.1，完整報告見[量測專案](../../benchmarks/30-reflection-benchmarks/README.zh-TW.md)。

讀一次 `decimal` 屬性，以直接讀為基準（屬性的 getter 設成不內嵌，讓直接讀也是一次真正的方法呼叫，比較才公平）：

| 做法 | 平均時間 | 倍數 | 每次配置 |
| --- | ---: | ---: | ---: |
| 直接讀 `product.Price` | 2.16 ns | 1.00 | 0 |
| 用 `CreateDelegate` 建立、存起來的委派 | 3.09 ns | 1.43 | 0 |
| 存起來的 `MethodInfo` 呼叫 `Invoke` | 7.91 ns | 3.66 | 32 B |
| 存起來的 `PropertyInfo` 呼叫 `GetValue` | 8.21 ns | 3.80 | 32 B |
| 每次都 `GetType().GetProperty(...)` 再 `GetValue` | 15.46 ns | 7.15 | 32 B |

讀屬性上的屬性標記，以「查一次就存起來的屬性標記物件」為基準：

| 做法 | 平均時間 | 倍數 | 每次配置 |
| --- | ---: | ---: | ---: |
| 存起來的屬性標記物件 | 1.11 ns | 1.00 | 0 |
| 每次 `IsDefined` | 147.91 ns | 約 133 | 96 B |
| 每次 `GetCustomAttribute<T>()` | 425.47 ns | 約 382 | 208 B |

從這兩張表可以看出：

- 透過存起來的 `PropertyInfo` 或 `MethodInfo` 讀值，在 .NET 11 上只比直接讀慢幾倍，但回傳型別是 `object`，`decimal` 會被裝箱，每次配置 32 B。
- 每次都重新找 `PropertyInfo`，又再慢一倍左右。
- 最貴的是讀屬性標記：每次 `GetCustomAttribute` 比讀存起來的物件慢數百倍，而且每次都配置記憶體。驗證、序列化這類工具都會把查到的結果快取起來，就是這個原因。
- 委派幾乎和直接呼叫一樣快，也沒有配置，同一個成員要呼叫很多次時最划算。

#### 修剪與原生 AOT

發佈時開啟修剪（trimming）或原生 AOT，建置工具會刪掉「看起來沒用到」的程式碼。反射是在執行時才用字串找成員，建置工具不一定看得出來，可能把要用的成員刪掉。官方文件把「大量使用反射的序列化程式」列為和修剪不相容的模式，建議改用原始碼產生器（source generator），例如 `System.Text.Json` 的原始碼產生模式（見[第 42 章](../42-system-text-json/README.zh-TW.md)）。原生 AOT 也不支援執行時產生程式碼（`System.Reflection.Emit`）和動態載入組件。實際發佈一次的過程與結果見[第 52 章](../52-publishing-and-deployment/README.zh-TW.md)。

#### 什麼時候用

| 情境 | 建議 |
| --- | --- |
| 一般的商業邏輯 | 不用反射，直接寫 `product.Price` |
| 寫通用的工具（驗證、對照、外掛載入） | 用反射，查到的 `PropertyInfo`、屬性標記存起來重複用 |
| 同一個成員要呼叫很多次 | 用 `CreateDelegate` 變成委派 |
| 要修剪或原生 AOT | 盡量改用原始碼產生器 |

### 範例程式

```csharp
using System.Reflection;

// 1. 型別資訊：typeof 與 GetType() 拿到的是同一個 Type 物件
Product tea = new Product { Name = "紅茶", Price = 35, Stock = 120 };
Type type = tea.GetType();
Console.WriteLine($"型別：{type.Name}，是類別嗎？{type.IsClass}，父類別：{type.BaseType?.Name}");
Console.WriteLine($"typeof(Product) 和 tea.GetType() 是同一個物件：{ReferenceEquals(typeof(Product), type)}");

// 2. 列出公開屬性並讀取值：程式裡沒有寫死屬性名稱
foreach (PropertyInfo property in type.GetProperties())
{
    Console.WriteLine($"  {property.Name}（{property.PropertyType.Name}）= {property.GetValue(tea)}");
}

// 3. 用名字找到方法再呼叫，用型別建立物件
MethodInfo? describe = type.GetMethod(nameof(Product.Describe));
Console.WriteLine($"Invoke：{describe?.Invoke(tea, null)}");
Product created = (Product)Activator.CreateInstance(typeof(Product))!;
Console.WriteLine($"Activator 建立的物件：{created.Describe()}");

// 4. 自訂屬性標記：本身什麼都不做，要有程式用反射讀出來才有作用
Product broken = new Product { Name = "", Price = -5, Stock = 99999 };
foreach (string error in Validator.Validate(broken))
{
    Console.WriteLine($"  驗證失敗：{error}");
}
Console.WriteLine($"紅茶通過驗證嗎？{Validator.Validate(tea).Count == 0}");

// 5. 內建的屬性標記也能讀：[Obsolete] 的訊息
MethodInfo oldMethod = type.GetMethod(nameof(Product.OldDescribe))!;
ObsoleteAttribute? obsolete = oldMethod.GetCustomAttribute<ObsoleteAttribute>();
Console.WriteLine($"{oldMethod.Name} 已過時：{obsolete?.Message}");

// 6. 泛型與反射：開放的 List<> 加上型別引數，變成封閉的 List<int>
Type openList = typeof(List<>);
Type intList = openList.MakeGenericType(typeof(int));
Console.WriteLine($"{openList.Name} 是開放的泛型型別嗎？{openList.IsGenericTypeDefinition}");
Console.WriteLine($"{intList.Name} 的型別引數：{intList.GetGenericArguments()[0].Name}");
var numbers = (List<int>)Activator.CreateInstance(intList)!;
numbers.Add(42);
Console.WriteLine($"用反射建立的 List<int>：{numbers[0]}");

// 7. 反射看得到 private 成員：等於繞過封裝，只適合工具類的程式碼
FieldInfo viewCount = type.GetField("_viewCount", BindingFlags.NonPublic | BindingFlags.Instance)!;
Console.WriteLine($"私有欄位 _viewCount = {viewCount.GetValue(tea)}");

// 8. 要重複呼叫時，把找到的方法變成委派，之後呼叫就和一般方法差不多快
MethodInfo getPrice = type.GetProperty(nameof(Product.Price))!.GetMethod!;
Func<Product, decimal> readPrice = getPrice.CreateDelegate<Func<Product, decimal>>();
Console.WriteLine($"用委派讀價格：{readPrice(tea)}");

class Product
{
    private int _viewCount;

    [NotEmpty]
    public string Name { get; set; } = "";

    [Between(0, 10000)]
    public decimal Price { get; set; }

    [Between(0, 1000)]
    public int Stock { get; set; }

    public string Describe()
    {
        _viewCount++;
        return $"{(Name.Length == 0 ? "（未命名）" : Name)} {Price} 元，庫存 {Stock}";
    }

    [Obsolete("請改用 Describe")]
    public string OldDescribe() => Describe();
}

// 自訂屬性標記：繼承 Attribute，名稱以 Attribute 結尾，使用時可以省略這個字尾
[AttributeUsage(AttributeTargets.Property)]
sealed class NotEmptyAttribute : Attribute
{
}

[AttributeUsage(AttributeTargets.Property)]
sealed class BetweenAttribute : Attribute
{
    public double Min { get; }
    public double Max { get; }

    // 屬性標記的引數必須是常數，decimal 不行，所以用 double
    public BetweenAttribute(double min, double max)
    {
        Min = min;
        Max = max;
    }
}

static class Validator
{
    public static List<string> Validate(object target)
    {
        List<string> errors = [];
        foreach (PropertyInfo property in target.GetType().GetProperties())
        {
            object? value = property.GetValue(target);

            if (property.GetCustomAttribute<NotEmptyAttribute>() is not null && value is string { Length: 0 })
                errors.Add($"{property.Name} 不能是空的");

            if (property.GetCustomAttribute<BetweenAttribute>() is { } range)
            {
                double number = Convert.ToDouble(value);
                if (number < range.Min || number > range.Max)
                    errors.Add($"{property.Name} = {number}，要在 {range.Min} 到 {range.Max} 之間");
            }
        }
        return errors;
    }
}
```

執行後依序是：

- **第 1、2 段**：型別是 `Product`、父類別 `Object`，`typeof` 和 `GetType()` 是同一個物件；列出 `Name`、`Price`、`Stock` 三個屬性和值。
- **第 3 段**：`Invoke` 呼叫 `Describe` 得到「紅茶 35 元，庫存 120」；`Activator` 建立的物件印出「（未命名） 0 元，庫存 0」。
- **第 4 段**：`broken` 有三個驗證錯誤（名稱是空的、價格 -5、庫存 99999），紅茶通過驗證。
- **第 5、6 段**：讀出 `[Obsolete]` 的訊息「請改用 Describe」；`` List`1 `` 是開放的泛型型別，補上 `Int32` 後建立的 `List<int>` 放進了 42。
- **第 7、8 段**：私有欄位 `_viewCount` 是 1（第 3 段呼叫過一次 `Describe`）；用委派讀到價格 35。

### 常見錯誤

- **每次都重新查 `PropertyInfo` 或屬性標記**：查詢本身就很花時間，見上面的量測結果。查一次存起來。
- **依賴 `GetProperties` 回傳的順序**：官方文件說明 .NET 6 以前的順序不固定、程式不能依賴它；.NET 7 起才依組件中繼資料的順序決定。需要特定順序時，自己排序，或用屬性標記標出順序。
- **用 `decimal` 當屬性標記的參數**：編譯錯誤 CS0181，屬性標記的參數只接受特定的常數型別。
- **以為貼了屬性標記就會生效**：屬性標記只是資料，沒有程式去讀就什麼都不會發生。
- **用反射存取 `private` 成員當成一般做法**：類別改版時程式會在執行時才壞掉，而且編譯器幫不上忙。
- **在要修剪或原生 AOT 的專案大量使用反射**：成員可能被修剪掉，執行時才出錯。留意建置時的修剪警告，改用原始碼產生器。

### 資料來源與延伸閱讀

- [Microsoft Learn：屬性和反射](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/reflection-and-attributes/)（這一章的主要來源）
- [Microsoft Learn：定義和讀取自訂屬性](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/reflection-and-attributes/attribute-tutorial)
- [Microsoft Learn：使用反射存取屬性](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/reflection-and-attributes/accessing-attributes-by-using-reflection)
- [Microsoft Learn：泛型和反射](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/reflection-and-attributes/generics-and-reflection)
- [Microsoft Learn：撰寫自訂屬性](https://learn.microsoft.com/zh-tw/dotnet/standard/attributes/writing-custom-attributes)
- [Microsoft Learn：編譯器解譯的屬性：其他（Obsolete 等）](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/attributes/general)
- [Microsoft Learn：Type.GetProperties 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.type.getproperties)（回傳順序）
- [Microsoft Learn：MethodInfo.CreateDelegate 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.reflection.methodinfo.createdelegate)
- [Microsoft Learn：Activator.CreateInstance 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.activator.createinstance)
- [Microsoft Learn：已知的修剪不相容](https://learn.microsoft.com/zh-tw/dotnet/core/deploying/trimming/incompatibilities)
- [Microsoft Learn：原生 AOT 部署概觀](https://learn.microsoft.com/zh-tw/dotnet/core/deploying/native-aot/)

以上連結皆於 2026-12-21 實際開啟確認。編譯錯誤 CS0181、警告 CS0618 在 repo 外的暫存專案實際編譯確認過。這一章的效能數據出自本 repo 的 [BenchmarkDotNet 報告](../../benchmarks/30-reflection-benchmarks/README.zh-TW.md)，量測環境記錄在報告開頭。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 07-advanced-topics/30-reflection-and-attributes
dotnet run
```

---

[← 上一章](../../06-csharp-concepts/29-delegates-and-events/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../31-generics-in-depth/README.zh-TW.md)
