using System.Numerics;

// 1. 明確介面實作：兩個介面有同名的方法，各自給不同的做法
Android android = new Android();
ISpeaker speaker = android;
IRobot robot = android;
Console.WriteLine($"當成 ISpeaker：{speaker.Greet()}");
Console.WriteLine($"當成 IRobot：{robot.Greet()}");
// android.Greet();   // 編譯錯誤 CS1061：明確實作的成員只能透過介面型別呼叫

// 2. 預設介面方法（C# 8）：介面後來加了 LogError，舊的實作類別不用改
ILogger plain = new ConsoleLogger();
plain.Log("系統啟動");
plain.LogError("找不到設定檔");        // ConsoleLogger 沒寫 LogError，用介面的預設做法
ILogger alert = new AlertLogger();
alert.LogError("磁碟空間不足");         // AlertLogger 自己實作，取代預設做法

// 3. 靜態抽象成員（C# 11）：介面規定「型別本身」要有的成員，泛型數學就建立在它上面
Console.WriteLine($"int 加總：{Sum([1, 2, 3])}，decimal 加總：{Sum([1.5m, 2.25m])}");
Console.WriteLine($"{Describe<Circle>()}；{Describe<Square>()}");

// 4. 共變數 out：「產出 Apple 的東西」可以當成「產出 Fruit 的東西」
IEnumerable<Apple> apples = [new Apple("青蘋果"), new Apple("富士")];
IEnumerable<Fruit> fruits = apples;              // IEnumerable<out T>
Func<Apple> pickApple = () => new Apple("蜜蘋果");
Func<Fruit> pickFruit = pickApple;               // Func<out TResult>
Console.WriteLine($"共變數：{string.Join("、", fruits.Select(f => f.Name))}，再拿一顆 {pickFruit().Name}");

// 5. 反變數 in：「能處理任何 Fruit 的東西」可以拿來處理 Apple
Action<Fruit> weigh = f => Console.WriteLine($"反變數：秤一下 {f.Name}");
Action<Apple> weighApple = weigh;                // Action<in T>
weighApple(new Apple("富士"));
IComparer<Fruit> byName = Comparer<Fruit>.Create((a, b) => string.CompareOrdinal(a.Name, b.Name));
IComparer<Apple> appleComparer = byName;          // IComparer<in T>
IEnumerable<Apple> sorted = apples.Order(appleComparer);
Console.WriteLine($"用 Fruit 的比較器排 Apple：{string.Join("、", sorted.Select(a => a.Name))}");

// 6. 自己宣告共變的泛型介面
IBasket<Apple> appleBasket = new Basket<Apple>(new Apple("富士"));
IBasket<Fruit> fruitBasket = appleBasket;        // IBasket<out T>
Console.WriteLine($"自訂共變介面：籃子裡是 {fruitBasket.Take().Name}");

// 7. 陣列的共變數不安全：編譯會過，執行時才出錯
Fruit[] fruitArray = new Apple[1];
try
{
    fruitArray[0] = new Banana();
}
catch (ArrayTypeMismatchException)
{
    Console.WriteLine("陣列共變數：Apple 陣列放不進 Banana，執行時丟出 ArrayTypeMismatchException");
}

static T Sum<T>(T[] values) where T : INumber<T>
{
    T total = T.Zero;
    foreach (T value in values)
    {
        total += value;
    }
    return total;
}

static string Describe<TShape>() where TShape : IShapeInfo => $"{TShape.Name} 有 {TShape.Corners} 個角";

interface ISpeaker
{
    string Greet();
}

interface IRobot
{
    string Greet();
}

class Android : ISpeaker, IRobot
{
    string ISpeaker.Greet() => "你好，很高興見到你";
    string IRobot.Greet() => "嗶嗶，系統就緒";
}

interface ILogger
{
    void Log(string message);

    // 預設介面方法：實作的類別沒寫，就用這個做法
    void LogError(string message) => Log($"[錯誤] {message}");
}

class ConsoleLogger : ILogger
{
    public void Log(string message) => Console.WriteLine($"記錄：{message}");
}

class AlertLogger : ILogger
{
    public void Log(string message) => Console.WriteLine($"通知：{message}");
    public void LogError(string message) => Console.WriteLine($"警報！{message}");
}

interface IShapeInfo
{
    static abstract string Name { get; }
    static abstract int Corners { get; }
}

class Circle : IShapeInfo
{
    public static string Name => "圓形";
    public static int Corners => 0;
}

class Square : IShapeInfo
{
    public static string Name => "正方形";
    public static int Corners => 4;
}

class Fruit(string name)
{
    public string Name { get; } = name;
}

class Apple(string name) : Fruit(name);

class Banana() : Fruit("香蕉");

// out：T 只出現在回傳值，所以可以共變
interface IBasket<out T>
{
    T Take();
}

class Basket<T>(T item) : IBasket<T>
{
    public T Take() => item;
}
