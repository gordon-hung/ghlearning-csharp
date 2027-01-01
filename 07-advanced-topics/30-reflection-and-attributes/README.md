# Chapter 30: Reflection and attributes

English ｜ [繁體中文](README.zh-TW.md)

Code is normally "hard-wired": to read `Price`, you write `product.Price`. Reflection lets a program find out at run time which properties and methods a type has, then read values, call methods and create objects by name. Attributes are "extra notes" attached to classes, methods and properties. They do nothing by themselves; they only take effect when some code reads them through reflection. ASP.NET Core routing and validation, JSON serialization and unit test frameworks are all built on these two ideas.

Background: [Chapter 6 Arrays and lists (generics)](../../01-get-started/06-arrays-and-lists/README.md), [Chapter 7 Classes and objects](../../02-fundamentals/07-classes-and-objects/README.md), [Chapter 9 Inheritance and interfaces](../../02-fundamentals/09-inheritance-and-interfaces/README.md).

### At a glance

- `typeof(Product)` and `product.GetType()` return the `Type` object that describes a type; each type has exactly one `Type` object
- Find members with `GetProperties`, `GetMethod` and `GetField`, then read values and call methods with `GetValue` and `Invoke`; `Activator.CreateInstance` creates an object from a type
- Custom attributes: derive from `Attribute`, end the name with `Attribute`, restrict where they can go with `[AttributeUsage]`, and read them with `GetCustomAttribute<T>()`
- Generics and reflection: `typeof(List<>)` is an open generic type, and `MakeGenericType` supplies the type arguments
- Reflection can see `private` members, but that bypasses encapsulation
- Reflection is slower than a direct call, looking members up every time is slower still, and reading attributes every time is the most expensive. To reuse something, cache what you looked up or turn the method into a delegate. Reflection-heavy code doesn't suit trimming or Native AOT

### Concepts

**Analogy:** ordinary code is like a regular customer who just says "a black tea". Reflection is like being handed the menu (`Type`), reading what's on it (properties, methods) and ordering by name. Attributes are like the little labels on a menu, "spicy" or "vegetarian": the label doesn't make the dish spicy; the kitchen (the code that reads it) sees the label and acts on it.

#### `Type`: the object that describes a type

`typeof(Product)` names the type at compile time; `tea.GetType()` asks at run time "what type is this object really". Both return the same `Type` object, so `ReferenceEquals` is `True`. The `GetType().Name` in [Chapter 9](../../02-fundamentals/09-inheritance-and-interfaces/README.md) is reflection too. A `Type` carries information such as `Name`, `IsClass` and `BaseType`.

#### Reading members, calling methods, creating objects

- `GetProperties()` lists the public properties, each a `PropertyInfo`; `GetValue(obj)` reads the value (it returns `object?`, so numbers get boxed).
- `GetMethod("Describe")` finds a method, and `Invoke(obj, argument array)` calls it.
- `Activator.CreateInstance(type)` creates an object from a type; it needs a public parameterless constructor.

This is how code can read properties without hard-coding their names: general-purpose tools (serializers, mappers, validators) handle any type this way.

#### Custom attributes

An attribute is a class that derives from `Attribute`. By convention its name ends with `Attribute`, and you can drop that suffix when applying it (`BetweenAttribute` is written `[Between(0, 10000)]`). `[AttributeUsage(AttributeTargets.Property)]` restricts it to properties. Constructor arguments must be compile-time constants of a limited set of types; `decimal` isn't one of them, so the example's `Between` uses `double`.

The example's `Validator` shows how an attribute "takes effect": it walks every property, checks for the label with `GetCustomAttribute<NotEmptyAttribute>()`, and only then checks the value. The built-in `System.ComponentModel.DataAnnotations` (`[Required]`, `[Range]`) and ASP.NET Core model validation work on the same idea.

#### Built-in attributes

Some attributes are meant for the compiler, such as `[Obsolete("請改用 Describe")]`: calling that method makes the compiler warn CS0618. They can be read with reflection too; the example reads the `[Obsolete]` message.

#### Generics and reflection

`typeof(List<>)` is an open generic type whose type argument isn't decided yet (`IsGenericTypeDefinition` is `True`). `MakeGenericType(typeof(int))` supplies the type argument and gives the closed type `List<int>`, which `Activator` can then create. Reflection shows the name as `` List`1 ``; the number after the backtick is how many type parameters there are.

#### Reflection can see private members

With `BindingFlags.NonPublic | BindingFlags.Instance` you can read `private` fields; the example reads `_viewCount`. This bypasses encapsulation: the class author can rename or remove a private member at any time, and nothing catches it at compile time. Use it only in code that genuinely needs to look inside, such as serializers and test tools.

#### Results measured with BenchmarkDotNet

Measured on an Intel Core i7-12700, Windows 11, .NET 11.0.1; the full reports are in the [benchmark project](../../benchmarks/30-reflection-benchmarks/README.md).

Reading a `decimal` property once, with a direct read as the baseline (the property getter is marked not to be inlined, so the direct read is a real method call and the comparison is fair):

| Approach | Mean | Ratio | Allocated per call |
| --- | ---: | ---: | ---: |
| Direct read `product.Price` | 2.16 ns | 1.00 | 0 |
| A cached delegate created with `CreateDelegate` | 3.09 ns | 1.43 | 0 |
| `Invoke` on a cached `MethodInfo` | 7.91 ns | 3.66 | 32 B |
| `GetValue` on a cached `PropertyInfo` | 8.21 ns | 3.80 | 32 B |
| `GetType().GetProperty(...)` then `GetValue`, every time | 15.46 ns | 7.15 | 32 B |

Reading an attribute on a property, with "look it up once and keep the attribute object" as the baseline:

| Approach | Mean | Ratio | Allocated per call |
| --- | ---: | ---: | ---: |
| A cached attribute object | 1.11 ns | 1.00 | 0 |
| `IsDefined` every time | 147.91 ns | about 133 | 96 B |
| `GetCustomAttribute<T>()` every time | 425.47 ns | about 382 | 208 B |

What the two tables show:

- Reading through a cached `PropertyInfo` or `MethodInfo` is only a few times slower than a direct read on .NET 11, but the return type is `object`, so the `decimal` gets boxed and 32 B are allocated per call.
- Looking up the `PropertyInfo` every time roughly doubles the cost again.
- Reading attributes is the expensive part: `GetCustomAttribute` every time is hundreds of times slower than reading a cached object, and it allocates on every call. That's why tools such as validators and serializers cache what they look up.
- A delegate is nearly as fast as a direct call and allocates nothing, so it pays off when you call the same member many times.

#### Trimming and Native AOT

When you publish with trimming or Native AOT, the build tools remove code that looks unused. Reflection looks members up by string at run time, which the tools can't always see, so members you need might be removed. The official documentation lists reflection-heavy serializers as a pattern incompatible with trimming and recommends source generators instead, such as the source generation mode of `System.Text.Json` (see [Chapter 42](../42-system-text-json/README.md)). Native AOT also doesn't support run-time code generation (`System.Reflection.Emit`) or dynamic assembly loading. [Chapter 52](../52-publishing-and-deployment/README.md) publishes a program this way and shows the results.

#### When to use it

| Situation | Suggestion |
| --- | --- |
| Everyday business logic | Don't use reflection; just write `product.Price` |
| General-purpose tools (validation, mapping, plug-in loading) | Use reflection, and cache the `PropertyInfo` objects and attributes you find |
| Calling the same member many times | Turn it into a delegate with `CreateDelegate` |
| Trimming or Native AOT | Prefer source generators |

### Example code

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

The output, in order:

- **Parts 1 and 2**: the type is `Product` with base class `Object`, and `typeof` and `GetType()` are the same object; it lists the three properties `Name`, `Price` and `Stock` with their values.
- **Part 3**: `Invoke` calls `Describe` and gets "紅茶 35 元，庫存 120" (black tea, 35 dollars, 120 in stock); the object `Activator` created prints "（未命名） 0 元，庫存 0" (unnamed, 0 dollars, 0 in stock).
- **Part 4**: `broken` has three validation errors (empty name, price -5, stock 99999), and the black tea passes.
- **Parts 5 and 6**: it reads the `[Obsolete]` message "請改用 Describe" (use Describe instead); `` List`1 `` is an open generic type, and the `List<int>` created after supplying `Int32` holds 42.
- **Parts 7 and 8**: the private field `_viewCount` is 1 (part 3 called `Describe` once); the delegate reads the price 35.

### Common mistakes

- **Looking up the `PropertyInfo` or attribute every time**: the lookup itself is expensive; see the measurements above. Look it up once and keep it.
- **Relying on the order `GetProperties` returns**: the official documentation says the order isn't fixed in .NET 6 and earlier and code must not rely on it; from .NET 7 it follows the metadata order in the assembly. If you need a specific order, sort the properties yourself or mark the order with an attribute.
- **Using `decimal` as an attribute parameter**: compile error CS0181; attribute parameters only accept certain constant types.
- **Expecting an attribute to work just by applying it**: an attribute is only data; nothing happens unless some code reads it.
- **Accessing `private` members through reflection as a normal practice**: when the class changes, the code breaks at run time and the compiler can't help.
- **Heavy reflection in projects that use trimming or Native AOT**: members may be trimmed away and fail only at run time. Watch for trim warnings during the build and switch to source generators.

### Sources and further reading

- [Microsoft Learn: Attributes and reflection](https://learn.microsoft.com/dotnet/csharp/advanced-topics/reflection-and-attributes/) (the main source for this note)
- [Microsoft Learn: Define and read custom attributes](https://learn.microsoft.com/dotnet/csharp/advanced-topics/reflection-and-attributes/attribute-tutorial)
- [Microsoft Learn: Access attributes using reflection](https://learn.microsoft.com/dotnet/csharp/advanced-topics/reflection-and-attributes/accessing-attributes-by-using-reflection)
- [Microsoft Learn: Generics and reflection](https://learn.microsoft.com/dotnet/csharp/advanced-topics/reflection-and-attributes/generics-and-reflection)
- [Microsoft Learn: Writing custom attributes](https://learn.microsoft.com/dotnet/standard/attributes/writing-custom-attributes)
- [Microsoft Learn: Attributes interpreted by the compiler: Miscellaneous (Obsolete and others)](https://learn.microsoft.com/dotnet/csharp/language-reference/attributes/general)
- [Microsoft Learn: Type.GetProperties method](https://learn.microsoft.com/dotnet/api/system.type.getproperties) (order of results)
- [Microsoft Learn: MethodInfo.CreateDelegate method](https://learn.microsoft.com/dotnet/api/system.reflection.methodinfo.createdelegate)
- [Microsoft Learn: Activator.CreateInstance method](https://learn.microsoft.com/dotnet/api/system.activator.createinstance)
- [Microsoft Learn: Known trimming incompatibilities](https://learn.microsoft.com/dotnet/core/deploying/trimming/incompatibilities)
- [Microsoft Learn: Native AOT deployment overview](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)

All links were opened and checked on 2026-12-21. Compile error CS0181 and warning CS0618 were confirmed by compiling a scratch project outside the repository. The performance figures in this note come from this repository's [BenchmarkDotNet reports](../../benchmarks/30-reflection-benchmarks/README.md), which record the machine they were measured on.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 07-advanced-topics/30-reflection-and-attributes
dotnet run
```

---

[← Previous](../../06-csharp-concepts/29-delegates-and-events/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../31-generics-in-depth/README.md)
