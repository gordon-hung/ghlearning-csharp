# 第 28 章：介面實作、預設介面方法與共變數／反變數

[English](README.md) ｜ 繁體中文

[第 9 章](../../02-fundamentals/09-inheritance-and-interfaces/README.zh-TW.md)把介面當成「不同型別共同遵守的規定」。這一章看介面更進階的寫法：兩個介面撞名時怎麼分別實作、介面發布後還想加方法怎麼辦（預設介面方法）、怎麼規定「型別本身」要有的成員（靜態抽象成員），以及泛型介面和委派什麼時候可以互相轉換（共變數與反變數，也稱共變性與反變性）。

前置知識：[第 27 章 泛型深入（約束）](../27-generics-in-depth/README.zh-TW.md)、[第 9 章 繼承與介面](../../02-fundamentals/09-inheritance-and-interfaces/README.zh-TW.md)、[第 25 章 委派與事件（`Func`、`Action`）](../../06-csharp-concepts/25-delegates-and-events/README.zh-TW.md)。

### 重點摘要

- 明確介面實作：`string ISpeaker.Greet()`，只有透過介面型別的變數才呼叫得到，用來處理兩個介面撞名，或把不想公開的介面成員藏起來
- 預設介面方法（C# 8）：介面裡直接寫方法本體，已經實作這個介面的類別不用改；預設方法只能透過介面型別呼叫
- 靜態抽象成員（C# 11）：介面規定實作的型別要有某個靜態成員，泛型方法可以直接呼叫 `T.Zero`、`TShape.Name`，泛型數學 `INumber<T>` 就建立在它上面
- 共變數 `out`：`IEnumerable<Apple>` 可以當成 `IEnumerable<Fruit>`；反變數 `in`：`Action<Fruit>` 可以當成 `Action<Apple>`
- 變異只適用於介面和委派的參考型別引數；`List<T>` 不變（invariant）；陣列的共變數不安全，錯誤要到執行時才發現

### 觀念講解

**比喻：** 介面像職務說明書。明確介面實作像一個人同時是「接待員」和「警衛」，兩份說明書都寫了「打招呼」，他依照對方是用哪個身分找他，給出不同的招呼。預設介面方法像公司後來在說明書加了一條「遇到錯誤要回報」，附上預設做法，舊員工不用重新受訓就照預設做，想做得更好的人可以自己的方式取代。

#### 明確介面實作

`Android` 同時實作 `ISpeaker` 和 `IRobot`，兩個介面都有 `string Greet()`。寫成 `string ISpeaker.Greet()`、`string IRobot.Greet()`（不加 `public`），就能各自給不同的做法。代價是這兩個方法不屬於 `Android` 的公開成員：`android.Greet()` 會編譯失敗（CS1061），一定要先轉成 `ISpeaker` 或 `IRobot` 型別的變數。

#### 預設介面方法（C# 8）

介面一旦公開給別人實作，加一個新方法就會讓所有實作的類別編譯失敗。預設介面方法讓你在介面裡直接寫方法本體：範例的 `ILogger` 後來加了 `LogError`，預設做法是呼叫 `Log` 並加上「[錯誤]」。`ConsoleLogger` 沒改也能編譯，`AlertLogger` 自己寫了 `LogError`，就用自己的做法。

預設方法屬於介面，不屬於類別：用 `ConsoleLogger` 型別的變數呼叫 `LogError` 會編譯失敗（CS1061），要用 `ILogger` 型別的變數。

#### 靜態抽象成員（C# 11）

一般介面成員屬於「物件」，靜態抽象成員則規定「型別本身」要有的成員，例如 `static abstract string Name { get; }`。泛型方法加上 `where TShape : IShapeInfo` 之後，可以直接寫 `TShape.Name`，不需要任何物件。

.NET 的泛型數學就是這樣做的：`int`、`decimal`、`double` 都實作 `INumber<T>`，它規定了 `T.Zero` 和 `+` 運算子，所以一份 `Sum<T>` 就能加總所有數字型別。[第 19 章](../../03-whats-new/19-csharp-versions-11-to-15/README.zh-TW.md)也有一個 `Sum<T>` 的例子；型別轉換、除法和自己的型別怎麼參加見[第 27 章](../27-generics-in-depth/README.zh-TW.md)。

#### 共變數與反變數

先想一個問題：`Apple` 是一種 `Fruit`，那「一籃蘋果」可以當成「一籃水果」嗎？

- **只拿出來不放進去，就可以（共變數，`out`）**：`IEnumerable<T>` 只會把元素交給你，從一籃蘋果拿出來的一定是水果，所以 `IEnumerable<Apple>` 可以指派給 `IEnumerable<Fruit>`。`Func<Apple>` 也可以當成 `Func<Fruit>`。
- **只放進去不拿出來，方向反過來（反變數，`in`）**：`Action<Fruit>` 能處理任何水果，當然也能處理蘋果，所以可以指派給 `Action<Apple>`。`IComparer<Fruit>` 也能當成 `IComparer<Apple>`，範例就用水果的比較器排了蘋果。
- **又拿又放，就不行（不變）**：`List<T>` 能 `Add` 也能讀，如果 `List<Apple>` 能當成 `List<Fruit>`，就能往裡面加香蕉。所以 `List<Apple>` 不能指派給 `List<Fruit>`（CS0029）。

自己宣告泛型介面時，`T` 只出現在回傳值，就能標 `out`（範例的 `IBasket<out T>`）；只出現在參數，就能標 `in`。標了 `out` 卻把 `T` 當參數，會編譯失敗（CS1961）。

變異只對介面和委派有效，而且型別引數要是參考型別：`IEnumerable<int>` 不能當成 `IEnumerable<object>`（CS0266），因為 `int` 是值型別。

**陣列是例外**：陣列本身支援共變數，但官方文件明說這個轉換不是型別安全的：`Fruit[] fruits = new Apple[1];` 能編譯，但往裡面放 `Banana` 會在執行時丟出 `ArrayTypeMismatchException`。這就是「又拿又放」不安全的實例。

### 範例程式

```csharp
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
```

執行後依序是：

- **第 1、2 段**：同一個 `Android` 透過兩個介面給出兩種招呼；`ConsoleLogger` 印出「記錄：系統啟動」和預設做法的「記錄：[錯誤] 找不到設定檔」，`AlertLogger` 用自己的「警報！磁碟空間不足」。
- **第 3 段**：`int` 加總是 6，`decimal` 加總是 3.75；圓形 0 個角、正方形 4 個角。
- **第 4、5、6 段**：蘋果清單當成水果清單走訪；`Action<Fruit>` 拿來秤富士；用水果的比較器把蘋果依名稱排成「富士、青蘋果」（依字元碼排序）；自訂的 `IBasket<Apple>` 當成 `IBasket<Fruit>`。
- **第 7 段**：`Apple` 陣列放 `Banana`，執行時丟出 `ArrayTypeMismatchException`。

### 常見錯誤

- **用類別型別的變數呼叫明確實作或預設介面方法**：`android.Greet()`、`new ConsoleLogger().LogError(...)` 都會編譯失敗（CS1061）。先轉成介面型別。
- **以為 `List<Apple>` 能當成 `List<Fruit>`**：`List<T>` 不變（CS0029）。只需要讀的話，改用 `IEnumerable<Fruit>` 或 `IReadOnlyList<Fruit>`，它們是共變的。
- **以為值型別也能變異**：`IEnumerable<int>` 不能當成 `IEnumerable<object>`（CS0266）。
- **在 `out T` 的介面裡把 `T` 當參數**：編譯失敗（CS1961）。
- **把陣列當成共變的集合寫入**：編譯會過，執行時才丟出 `ArrayTypeMismatchException`。需要共變時用唯讀介面。
- **把預設介面方法當成多重繼承來用**：介面不能有執行個體欄位（CS0525），預設方法只能用介面上的其他成員完成工作。共用的狀態仍然放在類別裡。
- **把介面越寫越大**：預設介面方法讓介面容易加成員，但介面該照使用端的需要切小，不要逼實作者扛用不到的方法，見[第 10 章](../../02-fundamentals/10-solid-principles/README.zh-TW.md)的介面隔離原則。

### 資料來源與延伸閱讀

- [Microsoft Learn：明確介面實作](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/interfaces/explicit-interface-implementation)
- [Microsoft Learn：interface 關鍵字](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/keywords/interface)
- [Microsoft Learn：使用預設介面方法安全地更新介面](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/interface-implementation/default-interface-methods-versions)
- [Microsoft Learn：使用預設介面方法建立 mixin 型別](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/interface-implementation/mixins-with-default-interface-methods)
- [Microsoft Learn：探索 C# 介面中的靜態虛擬成員](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/interface-implementation/static-virtual-interface-members)
- [Microsoft Learn：泛型數學](https://learn.microsoft.com/zh-tw/dotnet/standard/generics/math)
- [Microsoft Learn：共變性和反變性（C#）](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/concepts/covariance-contravariance/)
- [Microsoft Learn：建立變異泛型介面](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/concepts/covariance-contravariance/creating-variant-generic-interfaces)
- [Microsoft Learn：泛型中的共變數和反變數](https://learn.microsoft.com/zh-tw/dotnet/standard/generics/covariance-and-contravariance)（變異只適用於參考型別）
- [Microsoft Learn：out 泛型修飾詞](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/keywords/out-generic-modifier)
- [Microsoft Learn：in 泛型修飾詞](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/keywords/in-generic-modifier)
- [Microsoft Learn：ArrayTypeMismatchException 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.arraytypemismatchexception)

以上連結皆於 2026-12-21 實際開啟確認。編譯錯誤 CS1061、CS0029、CS0266、CS1961、CS0525 在 repo 外的暫存專案實際編譯確認過。這一章沒有效能比較，所以沒有量測專案。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 07-advanced-topics/28-interfaces-and-variance
dotnet run
```

---

[← 上一章](../27-generics-in-depth/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../29-expression-trees/README.zh-TW.md)
