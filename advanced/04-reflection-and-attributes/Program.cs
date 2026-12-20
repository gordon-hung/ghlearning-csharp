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
