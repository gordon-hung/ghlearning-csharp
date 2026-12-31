# 第 17 章：C# 版本演進（一）：C# 1.0–6.0

[English](README.md) ｜ 繁體中文

C# 從 2002 年的 1.0 版一路長成今天的樣子。這一章看前六個主要版本：每個版本加了什麼、解決了什麼麻煩，以及現在的寫法是從哪一版開始的。

### 重點摘要

- C# 1.0：類別、結構、介面、屬性、委派、事件等物件導向基礎
- C# 2.0：泛型、可為 null 的實值型別、迭代器、匿名方法
- C# 3.0：`var`、自動屬性、物件初始設定式、匿名型別、Lambda、擴充方法、LINQ
- C# 4.0：具名引數、選擇性參數、`dynamic`
- C# 5.0：`async`／`await`、呼叫端資訊屬性
- C# 6.0：字串插值、`nameof`、`?.`、運算式主體成員、例外篩選等語法簡化
- C# 怎麼決定加什麼功能：官方的語言策略與公開的設計流程

### 觀念講解

**比喻：** 語言版本像手機系統更新。舊的功能幾乎都保留，每次更新多幾個「更省事的寫法」。網路上看到的程式碼長得不一樣，常常只是寫的年代不同。

#### C# 1.0（2002 年 1 月，Visual Studio .NET）

目標是「簡單、現代、通用的物件導向語言」，當時看起來很像 Java。主要功能：類別、結構、介面、事件、屬性、委派、運算子與運算式、陳述式、屬性標記（attribute，見[第 26 章](../../07-advanced-topics/26-reflection-and-attributes/README.zh-TW.md)）。這時還沒有泛型、LINQ，也沒有內建的非同步寫法。

- **結構 `struct`**：和類別很像，但是「值」，適合小而輕的資料，例如座標點。值型別和參考型別的差別見 [第 7 章](../../02-fundamentals/07-classes-and-objects/README.zh-TW.md)。
- **列舉 `enum`、抽象類別 `abstract`、`sealed`**：也都是第一版就有，見 [第 4 章](../../01-get-started/04-conditionals/README.zh-TW.md)（列舉）和 [第 9 章](../../02-fundamentals/09-inheritance-and-interfaces/README.zh-TW.md)（抽象類別與 `sealed`）。
- **`try`／`catch`／`finally` 與 `using` 陳述式**：例外處理和「用完自動釋放資源」也是第一版就有，見 [第 16 章](../../02-fundamentals/16-exception-handling/README.zh-TW.md)。
- **委派與事件**：委派是「可以存起來、之後再呼叫的方法」；事件建立在委派之上，用來發出「某件事發生了」的通知，見[第 25 章](../../06-csharp-concepts/25-delegates-and-events/README.zh-TW.md)。

C# 1.2（2003 年 4 月）只有小幅改進：`foreach` 結束時，如果列舉器實作了 `IDisposable`，會自動呼叫 `Dispose`。

#### C# 2.0（2005 年 11 月，Visual Studio 2005）

| 功能 | 一句話說明 | 相關章節 |
| --- | --- | --- |
| 泛型 | `List<int>` 只能放 `int`，型別安全又不用轉型 | [第 6 章](../../01-get-started/06-arrays-and-lists/README.zh-TW.md)、[第 20 章](../../04-linq/20-dictionary-and-linq/README.zh-TW.md)、[第 27 章](../../07-advanced-topics/27-generics-in-depth/README.zh-TW.md) |
| 可為 null 的實值型別 | `int?` 可以是 null，搭配 `??` 給預設值 | [第 3 章](../../01-get-started/03-input-output/README.zh-TW.md) |
| 迭代器 | 用 `yield return` 寫出能被 `foreach` 走訪的序列 | [第 5 章](../../01-get-started/05-loops/README.zh-TW.md)、[第 21 章](../../04-linq/21-linq-in-depth/README.zh-TW.md) |
| 匿名方法 | `delegate (int x) { return x * 2; }`，Lambda 的前身 | [第 25 章](../../06-csharp-concepts/25-delegates-and-events/README.zh-TW.md) |
| 部分型別 | `partial` 讓一個類別分散在多個檔案 | |
| `get`／`set` 不同存取權限 | 例如 `{ get; private set; }` 的基礎 | [第 8 章](../../02-fundamentals/08-encapsulation/README.zh-TW.md) |
| 其他 | 靜態類別、方法群組轉換、共變與反變 | [第 28 章](../../07-advanced-topics/28-interfaces-and-variance/README.zh-TW.md) |

泛型是這一版的重點。以前的集合（例如 `ArrayList`）什麼都能放，取出來要自己轉型，放錯型別要到執行時才會出錯。

#### C# 3.0（2007 年 11 月，Visual Studio 2008）

這一版的明星是 **LINQ**，而 Lambda、擴充方法、匿名型別、運算式樹都是為了撐起 LINQ 一起加入的。

| 功能 | 一句話說明 | 相關章節 |
| --- | --- | --- |
| 隱含型別區域變數 `var` | 讓編譯器從右邊推斷型別 | [第 2 章](../../01-get-started/02-variables-and-types/README.zh-TW.md) |
| 自動實作屬性 | `{ get; set; }`，不用自己寫欄位 | [第 8 章](../../02-fundamentals/08-encapsulation/README.zh-TW.md) |
| 物件與集合初始設定式 | `new Book { Title = "C# 入門" }` | [第 7 章](../../02-fundamentals/07-classes-and-objects/README.zh-TW.md) |
| 匿名型別 | `new { book.Title, Discounted = ... }`，臨時組一個物件 | 本章範例 |
| Lambda 運算式 | `s => s >= 60` | [第 20 章](../../04-linq/20-dictionary-and-linq/README.zh-TW.md)、[第 25 章](../../06-csharp-concepts/25-delegates-and-events/README.zh-TW.md) |
| 擴充方法 | 替現有型別「加」方法，例如 `"hello".Shout()` | [第 20 章](../../04-linq/20-dictionary-and-linq/README.zh-TW.md)、[第 21 章](../../04-linq/21-linq-in-depth/README.zh-TW.md) |
| 查詢運算式 | `from s in scores where s >= 60 select s` | [第 20 章](../../04-linq/20-dictionary-and-linq/README.zh-TW.md)、[第 21 章](../../04-linq/21-linq-in-depth/README.zh-TW.md) |
| 其他 | 運算式樹（表達式樹）、部分方法 | [第 29 章](../../07-advanced-topics/29-expression-trees/README.zh-TW.md) |

有了 LINQ，算平均不必再寫 `for` 迴圈，`list.Average()` 一行就好。

#### C# 4.0（2010 年 4 月，Visual Studio 2010）

| 功能 | 一句話說明 | 相關章節 |
| --- | --- | --- |
| 具名引數與選擇性參數 | 參數可以有預設值，呼叫時可以寫出參數名稱 | [第 24 章](../../06-csharp-concepts/24-methods/README.zh-TW.md) |
| `dynamic` | 型別到執行時才決定 | |
| 其他 | 泛型共變與反變、內嵌 Interop 型別 | [第 28 章](../../07-advanced-topics/28-interfaces-and-variance/README.zh-TW.md) |

`dynamic` 讓 C# 能寫出類似 JavaScript 的寫法：`dynamic x = "a string";` 之後還能改放數字。它很有彈性，但打錯字要到執行時才會發現，一般程式碼很少用。

#### C# 5.0（2012 年 8 月，Visual Studio 2012）

| 功能 | 一句話說明 | 相關章節 |
| --- | --- | --- |
| `async`／`await` | 等待時不佔住程式的非同步寫法 | [第 22 章](../../05-asynchronous-programming/22-async-await/README.zh-TW.md) |
| `foreach` 變數每一圈都是新的 | Lambda 捕捉它時不會再共用同一個變數 | [第 25 章](../../06-csharp-concepts/25-delegates-and-events/README.zh-TW.md) |
| 呼叫端資訊屬性 | `[CallerMemberName]` 自動取得「是誰呼叫我」 | |

這一版幾乎所有心力都放在 `async`／`await`，把非同步變成語言的一部分。

#### C# 6.0（2015 年 7 月，Visual Studio 2015）

這一版加了很多小功能，共同方向是「少寫樣板程式碼」。同一年，C# 編譯器 Roslyn 也開源，而且改用 C# 自己寫成。Roslyn 把編譯的每個步驟開放成 API，分析器和原始碼產生器都建立在它上面，見[第 47 章](../../08-roslyn-sdk/47-roslyn-sdk/README.zh-TW.md)。

| 功能 | 一句話說明 | 相關章節 |
| --- | --- | --- |
| 字串插值 | `$"姓名：{name}"` | [第 2 章](../../01-get-started/02-variables-and-types/README.zh-TW.md) |
| `nameof` | `nameof(age)` 得到 `"age"` | [第 16 章](../../02-fundamentals/16-exception-handling/README.zh-TW.md) |
| Null 條件運算子 `?.` | 遇到 null 直接得到 null，不會當掉 | [第 3 章](../../01-get-started/03-input-output/README.zh-TW.md)、[第 25 章](../../06-csharp-concepts/25-delegates-and-events/README.zh-TW.md)（`?.Invoke`） |
| 運算式主體成員 | `public string Label => ...;` | [第 24 章](../../06-csharp-concepts/24-methods/README.zh-TW.md) |
| 自動屬性初始設定式、唯讀自動屬性 | `public string Title { get; set; } = "（未命名）";` | [第 8 章](../../02-fundamentals/08-encapsulation/README.zh-TW.md) |
| 例外篩選 | `catch (...) when (條件)` | [第 16 章](../../02-fundamentals/16-exception-handling/README.zh-TW.md)、[第 23 章](../../05-asynchronous-programming/23-advanced-async/README.zh-TW.md) |
| 索引初始設定式 | `new Dictionary<string, int> { ["蘋果"] = 10 }` | [第 20 章](../../04-linq/20-dictionary-and-linq/README.zh-TW.md) |
| 靜態匯入 | `using static System.Math;` 後直接寫 `Sqrt(16)` | |
| 其他 | `catch`／`finally` 裡可以 `await` | [第 22 章](../../05-asynchronous-programming/22-async-await/README.zh-TW.md) |

#### C# 怎麼決定加什麼功能（語言策略）

看完這麼多版本，自然會想問：新功能是怎麼選出來的？Microsoft 公開了 C# 的語言策略，重點有四個：

- **積極而廣泛地創新，但保持語言原本的精神**：新功能要讓大多數現有的 C# 開發者覺得合理。
- **優先做對所有或大多數開發者都有幫助的改進**：C# 用在網站、雲端、桌面等各種地方，影響面最大的功能優先。
- **高度重視回溯相容性**：世上已經有大量 C# 程式碼，任何可能讓舊程式碼壞掉的改變都要謹慎評估。這就是為什麼舊寫法幾乎都還能用，新舊寫法常常並存。
- **公開設計、最後由團隊決定**：語言設計在 GitHub 的 dotnet/csharplang 公開進行，任何人都能提案，語言設計團隊參考社群意見後做最後決定。

### 範例程式

範例依版本分段，每段開頭的註解標出版本。程式最下方的小工具寫成區域函式（C# 7 才有的寫法），只是為了把範例集中在一個檔案。

```csharp
using System.Runtime.CompilerServices;
using static System.Math;   // C# 6：靜態匯入，之後可以直接寫 Sqrt(...)

// ===== C# 1.0：類別、結構、介面、屬性、委派、事件 =====
Console.WriteLine("== C# 1.0 ==");
Point p = new Point(3, 4);                 // struct：小而輕的值
Console.WriteLine($"點 ({p.X}, {p.Y}) 距離原點 {p.Length()}");

Counter counter = new Counter(3);
counter.Reached += OnReached;              // 事件：訂閱「達標」通知
for (int i = 0; i < 3; i++)
{
    counter.Add();
}

// ===== C# 2.0：泛型、可為 null 的實值型別、迭代器、匿名方法 =====
Console.WriteLine("\n== C# 2.0 ==");
List<int> numbers = new List<int>();       // 泛型：List<int> 只能放 int
numbers.Add(10);
numbers.Add(20);
Console.WriteLine($"numbers 共 {numbers.Count} 個");

int? maybe = null;                         // int? 可以是 null
Console.WriteLine($"maybe 有值嗎？{maybe.HasValue}，用 ?? 給預設值：{maybe ?? 0}");

foreach (int n in CountTo(3))              // 迭代器：yield return 一次給一個
{
    Console.Write($"{n} ");
}
Console.WriteLine();

Func<int, int> doubleIt = delegate (int x) { return x * 2; };   // 匿名方法
Console.WriteLine($"匿名方法：{doubleIt(21)}");

// ===== C# 3.0：var、自動屬性、物件初始設定式、匿名型別、Lambda、擴充方法、LINQ =====
Console.WriteLine("\n== C# 3.0 ==");
var book = new Book { Title = "C# 入門", Price = 450 };          // var + 物件初始設定式
var summary = new { book.Title, Discounted = book.Price * 0.9m }; // 匿名型別
Console.WriteLine($"{summary.Title}：折扣價 {summary.Discounted}");

int[] scores = { 85, 42, 92, 58 };
var passedQuery = from s in scores
                  where s >= 60
                  orderby s descending
                  select s;                                        // 查詢運算式
var passedMethod = scores.Where(s => s >= 60).OrderByDescending(s => s);   // Lambda + 擴充方法
Console.WriteLine($"及格（查詢語法）：{string.Join(", ", passedQuery)}");
Console.WriteLine($"及格（方法語法）：{string.Join(", ", passedMethod)}");
Console.WriteLine($"自訂擴充方法：{"hello".Shout()}");

// ===== C# 4.0：具名引數、選擇性參數、dynamic =====
Console.WriteLine("\n== C# 4.0 ==");
Console.WriteLine($"只給原價：{GetDiscountPrice(1000)}");                       // 選擇性參數
Console.WriteLine($"具名引數：{GetDiscountPrice(discount: 0.8, original: 1000)}"); // 順序可以換
dynamic anything = "a string";
Console.WriteLine($"dynamic 是字串時：Length = {anything.Length}");
anything = 6;
Console.WriteLine($"dynamic 換成數字：{anything + 1}");

// ===== C# 5.0：async/await、呼叫端資訊屬性 =====
Console.WriteLine("\n== C# 5.0 ==");
string weather = await GetWeatherAsync("台北");
Console.WriteLine(weather);
new OrderService().Submit();               // Logger 會自動知道是誰呼叫它

// ===== C# 6.0：字串插值、nameof、?.、運算式主體、自動屬性初始設定式、例外篩選、索引初始設定式 =====
Console.WriteLine("\n== C# 6.0 ==");
Book? nothing = null;
Console.WriteLine($"?. 遇到 null 不會當掉：{nothing?.Title.Length ?? 0}");
Console.WriteLine($"nameof：{nameof(book.Price)}");
Console.WriteLine($"運算式主體屬性：{book.Label}");
Console.WriteLine($"自動屬性初始設定式：{new Book().Title}");

var stock = new Dictionary<string, int>
{
    ["蘋果"] = 10,                         // 索引初始設定式
    ["香蕉"] = 5
};
Console.WriteLine($"蘋果庫存 {stock["蘋果"]}");
Console.WriteLine($"靜態匯入：Sqrt(16) = {Sqrt(16)}");

try
{
    SetAge(-5);
}
catch (ArgumentException ex) when (ex.ParamName == "age")   // 例外篩選：條件成立才接
{
    Console.WriteLine($"接到 age 參數錯誤：{ex.Message}");
}

// ---- 區域函式（C# 7 才有，這裡用來收納範例用的小工具） ----
void OnReached(object? sender, EventArgs e) => Console.WriteLine("事件觸發：達到目標次數！");

IEnumerable<int> CountTo(int max)
{
    for (int i = 1; i <= max; i++)
    {
        yield return i;
    }
}

double GetDiscountPrice(double original, double discount = 0.9) => original * discount;

async Task<string> GetWeatherAsync(string city)
{
    await Task.Delay(500);
    return $"{city}：晴，24 度";
}

void SetAge(int age)
{
    if (age < 0)
        throw new ArgumentException("年齡不能是負數", nameof(age));
}

// ---- 型別定義 ----
struct Point
{
    public int X;
    public int Y;

    public Point(int x, int y)
    {
        X = x;
        Y = y;
    }

    public double Length()
    {
        return Math.Sqrt(X * X + Y * Y);
    }
}

class Counter
{
    private int _count;
    private readonly int _target;

    public event EventHandler? Reached;    // 事件

    public Counter(int target)
    {
        _target = target;
    }

    public void Add()
    {
        _count++;
        if (_count == _target)
            Reached?.Invoke(this, EventArgs.Empty);
    }
}

class Book
{
    public string Title { get; set; } = "（未命名）";           // C# 6：自動屬性初始設定式
    public decimal Price { get; set; }                          // C# 3：自動實作屬性
    public string Label => $"{Title}（{Price} 元）";            // C# 6：運算式主體成員
}

static class StringExtensions
{
    public static string Shout(this string text)              // C# 3：擴充方法
    {
        return text.ToUpper() + "!";
    }
}

class OrderService
{
    public void Submit() => Logger.Log("送出訂單");
}

static class Logger
{
    public static void Log(string message, [CallerMemberName] string caller = "")   // C# 5：呼叫端資訊
    {
        Console.WriteLine($"[{caller}] {message}");
    }
}
```

幾個值得看的輸出：

- C# 1.0 段落：點 (3, 4) 距離原點 5；計數到 3 次時觸發事件。
- C# 3.0 段落：查詢語法和方法語法都得到「92, 85」，兩種寫法結果相同。
- C# 4.0 段落：具名引數把 `discount` 寫在前面，仍然算出 800。
- C# 5.0 段落：`Logger.Log` 印出 `[Submit] 送出訂單`，呼叫者名稱是自動取得的。
- C# 6.0 段落：例外篩選只接住 `ParamName` 是 `age` 的錯誤。

### 常見錯誤

- **以為舊寫法是錯的**：`string.Format("{0}", name)`、`new List<int>()` 等舊寫法現在仍然能用，只是有更短的寫法。看到舊資料不必懷疑自己。
- **到處用 `dynamic`**：`dynamic` 會讓編譯器停止檢查型別，打錯屬性名稱要到執行時才當掉。能用一般型別就用一般型別。
- **把 `var` 當成「沒有型別」**：`var` 只是讓編譯器推斷，型別在編譯時就決定了，之後不能換成別的型別。
- **用 `?.` 卻忘了後面可能是 null**：`nothing?.Title.Length` 的結果是 `int?`，要搭配 `?? 0` 才能當一般整數用。
- **以為升級到新版本就要改寫舊程式**：因為重視回溯相容，舊寫法幾乎都還能編譯。新寫法通常是「更省事的選項」，不是「必須改」。

### 資料來源與延伸閱讀

- [Microsoft Learn：C# 的歷史](https://learn.microsoft.com/zh-tw/dotnet/csharp/whats-new/csharp-version-history)
- [dotnet/csharplang（GitHub）：Language Version History（英文）](https://github.com/dotnet/csharplang/blob/main/Language-Version-History.md)
- [Microsoft Learn：語言策略](https://learn.microsoft.com/zh-tw/dotnet/csharp/tour-of-csharp/strategy)
- [dotnet/csharplang（GitHub）：C# 語言設計儲存庫（英文）](https://github.com/dotnet/csharplang)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 03-whats-new/17-csharp-versions-1-to-6
dotnet run
```

---

[← 上一章](../../02-fundamentals/16-exception-handling/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../18-csharp-versions-7-to-10/README.zh-TW.md)
