# 第 25 章：LINQ 深入

[English](README.md) ｜ 繁體中文

[第 24 章](../24-dictionary-and-linq/README.zh-TW.md)學會用 LINQ 篩選、排序、分組。這一章看查詢實際上怎麼執行：什麼時候讀資料、讀幾次、在哪裡執行，以及常用運算子容易弄錯的地方，最後自己寫一個運算子。

### 重點摘要

- 延遲執行分兩種：`Where`、`Select` 一筆一筆處理；`OrderBy`、`GroupBy` 要先讀完全部
- 同一個查詢走訪兩次，來源就重讀兩次；要重複使用就先 `ToList()`
- `IEnumerable<T>` 在記憶體裡執行，`IQueryable<T>` 把條件記下來交給資料庫；變數宣告成哪一種，決定用哪一個 `Where`
- `First` 是「第一個」，`Single` 是「應該只有一個，否則丟出例外」
- `Join` 會丟掉對不上的資料，鍵重複時筆數會變多；要保留左邊全部就用 `LeftJoin`
- `SelectMany` 把清單裡的清單攤平成一層
- 自己的運算子：擴充方法加上 `yield return`，參數檢查要和 `yield` 分開寫

### 觀念講解

**比喻：** LINQ 查詢像工廠的輸送帶。寫查詢只是把機器排好，還沒開機；有人在末端拿成品，輸送帶才開始動。`Where` 是旁邊的檢查員，東西經過時看一眼就放行或拿掉；`OrderBy` 像要等整批到齊才能排隊的工作站，後面的人只能先等。

#### 執行時機：三種運算子

| 種類 | 什麼時候讀來源 | 例子 |
| --- | --- | --- |
| 立刻執行 | 呼叫當下就讀 | `ToList`、`ToArray`、`Count`、`Sum`、`First`、`Any` |
| 延遲、一筆一筆（streaming） | 走訪時，要一筆讀一筆 | `Where`、`Select`、`SelectMany`、`Take` |
| 延遲、先讀完（nonstreaming） | 走訪時，第一筆出來之前就讀完全部 | `OrderBy`、`GroupBy`、`Reverse` |

範例第 1 段在來源每交出一筆時印一行：`Where` 加 `Select` 是讀一筆、處理一筆；`OrderBy` 則是三筆都讀完才得到第一個結果；`Take(1)` 拿夠了就停，後面兩筆根本沒讀。

延遲執行也代表 Lambda 捕捉的變數用的是**走訪當時**的值，和[第 29 章](../../06-csharp-concepts/29-delegates-and-events/README.zh-TW.md)的閉包是同一件事。

#### 多次列舉

查詢變數存的是做法，不是結果，所以每走訪一次就從頭執行一次。範例第 2 段對同一個查詢呼叫 `Count()` 再呼叫 `Sum()`，3 筆的來源讀了 6 筆。來源如果是檔案、網路或資料庫，就是真的多做一次；如果來源中途變了，兩次的答案還可能對不起來。

需要用兩次以上，就先 `ToList()` 存起來。但也不要每一步都 `ToList()`，那會多配置好幾份用不到的清單；在最後要重複使用的地方做一次就好。方法的參數是 `IEnumerable<T>` 時，也要假設對方傳進來的可能是還沒執行的查詢。

#### `IEnumerable<T>` 與 `IQueryable<T>`

兩者都有 `Where`，寫起來一模一樣，做的事不同：

| | `IEnumerable<T>` | `IQueryable<T>` |
| --- | --- | --- |
| Lambda 變成 | 委派（可以執行的方法） | 表達式樹（條件的描述） |
| 在哪裡執行 | 程式的記憶體裡 | 由提供者決定，例如 EF Core 翻譯成 SQL 給資料庫 |
| 能用什麼方法 | 任何 C# 方法 | 只有提供者翻譯得了的 |

用哪一個 `Where` 由**變數宣告的型別**決定，不看裡面實際是什麼物件。範例第 3 段只是把同一個 `table` 放進 `IEnumerable<int>` 變數，之後的 `Where` 就不再是查詢的一部分。換成 EF Core，`IQueryable` 的寫法會送出 `WHERE "Price" > 60`；先變成 `IEnumerable` 再篩選，SQL 就沒有 `WHERE`，整張表都會搬到程式裡再挑。所以查資料庫時，篩選、排序、分頁要在變成 `IEnumerable` 或 `ToList()` 之前做完。表達式樹見[第 33 章](../../07-advanced-topics/33-expression-trees/README.zh-TW.md)，EF Core 見[第 45 章](../../07-advanced-topics/45-ef-core/README.zh-TW.md)。

#### `First`、`Single` 與它們的 `OrDefault`

| 方法 | 0 筆 | 1 筆 | 2 筆以上 |
| --- | --- | --- | --- |
| `First` | 例外 | 回傳 | 回傳第一筆 |
| `FirstOrDefault` | 預設值 | 回傳 | 回傳第一筆 |
| `Single` | 例外 | 回傳 | 例外 |
| `SingleOrDefault` | 預設值 | 回傳 | **例外** |

例外都是 `InvalidOperationException`。用編號查資料、「照理只有一筆」時用 `Single`，資料有問題會馬上發現；只要任何一筆就用 `First`，而且通常要先排序，「第一筆」才有意義。

`FirstOrDefault` 對數字的預設值是 0，分不出「沒找到」和「找到 0」。可以像範例一樣指定預設值 `-1`，或先用 `Any` 檢查。

#### `GroupBy`

`GroupBy` 的每一組（`IGrouping`）有 `Key`，本身也可以走訪。常用的幾個變化：

- **用多個欄位分組**：把鍵寫成元組 `(o.City, o.Customer)`。
- **只要數量**：`CountBy` 直接得到每個鍵的筆數，不用先建立每一組的清單。
- **要重複查詢**：`ToLookup` 立刻分好並存起來，查不到的鍵得到空的序列，不會丟出例外。

記憶體裡的 `GroupBy` 每組都帶著全部元素；EF Core 要能翻譯成 SQL，通常得接上 `Count()`、`Sum()` 這類統計。

#### `Join`

範例第 6 段的兩個現象，都不會有錯誤訊息：

- **對不上的消失了**：阿傑沒有會員資料，`Join` 的結果就沒有他。
- **重複的鍵讓筆數變多**：小華有兩筆會員福利，一張訂單變成兩列。這時再加總訂單金額，就會重複計算。

要保留左邊的全部資料用 `LeftJoin`，對不上時右邊是預設值：參考型別是 `null`，所以要寫 `m?.Benefit`；`int` 這類值型別則是 0。鍵的比較用型別自己的相等規則，字串會分大小寫；要忽略大小寫，就傳入 `StringComparer.OrdinalIgnoreCase`。

#### `SelectMany`

每張訂單有一個品項清單。`Select(o => o.Items)` 得到「4 個清單」，`SelectMany(o => o.Items)` 把它們接成一個有 5 個品項的序列。第二個參數 `(o, item) => ...` 可以同時拿到外層的訂單，否則攤平之後就不知道品項是誰點的。查詢語法裡連寫兩個 `from`，就是 `SelectMany`。

#### 自己寫運算子

LINQ 的運算子就是「收 `IEnumerable<T>`、回傳 `IEnumerable<T>` 的擴充方法」。範例的 `Pairwise` 把相鄰的兩個元素交給 `selector`，用 `yield return` 一次交出一個，自然就是延遲執行，也能和內建的運算子串在一起（`yield` 的基本用法見[第 5 章](../../01-get-started/05-loops/README.zh-TW.md)，背後的運作見[第 13 章](../../02-fundamentals/13-iterators-and-collections/README.zh-TW.md)）。寫的時候注意：

- **參數檢查和 `yield` 分開**。有 `yield` 的方法在呼叫時一行都不會執行，要到走訪才開始。`PairwiseLateCheck` 收到 `null` 時沒有任何反應，錯誤會在很遠的地方才出現；`Pairwise` 先檢查，再呼叫另一個有 `yield` 的方法，就會當場丟出例外。
- **來源只走訪一次**。用一個列舉器走到底，不要先 `Count()` 再 `foreach`。
- **先找內建的**。內建方法一直在增加，下面「C# 版本小知識」有清單。

#### 效能：先少做白工

- **問「有沒有」用 `Any`，不用 `Count() > 0`**：範例裡 `Any` 讀 11 筆就有答案，`Count` 讀完 1,000 筆。`List<T>` 和陣列本來就知道長度，直接用 `Count`、`Length` 屬性。
- **先篩選再轉換**：把 `Where` 放在 `Select` 前面，範例的計算從 1,000 次變成 10 次。
- **不要在 `Where` 裡反覆查清單**：`a.Where(x => list.Contains(x))` 每一筆都從頭找一遍 `list`，兩邊都大時很慢；先做成 `HashSet<T>`，或用 `Join`、`Intersect`。
- **只要最大或最小的那一筆，用 `MaxBy`、`MinBy`**，不用先排序再 `First()`。

這些都是「少讀、少算」，不影響可讀性。LINQ 本身比手寫迴圈多一點委派呼叫和物件配置，一般程式感覺不到；真的在意時先量測再決定。

### 範例程式

```csharp
// ===== 1. 執行時機：一筆一筆流過去，或先讀完全部 =====
Console.WriteLine("== 1. 執行時機 ==");
Console.WriteLine("Where + Select（一次處理一筆）：");
foreach (int n in Read(3, 1, 2).Where(n => n != 1).Select(n => n * 10))
{
    Console.WriteLine($"  得到 {n}");
}
Console.WriteLine("OrderBy（要先讀完才能排）：");
foreach (int n in Read(3, 1, 2).OrderBy(n => n))
{
    Console.WriteLine($"  得到 {n}");
}
Console.WriteLine("Take(1)（拿夠就停）：");
Console.WriteLine($"  得到 {string.Join("、", Read(3, 1, 2).Take(1))}");

// ===== 2. 多次列舉：每走訪一次，來源就重讀一次 =====
Console.WriteLine("== 2. 多次列舉 ==");
int reads = 0;
IEnumerable<int> query = CountReads([50, 120, 80]).Where(n => n > 60);
Console.WriteLine($"查詢寫好時，讀了 {reads} 筆");
int count = query.Count();
int sum = query.Sum();
Console.WriteLine($"{count} 筆共 {sum}，來源讀了 {reads} 筆");      // 3 筆讀了兩遍

reads = 0;
List<int> saved = CountReads([50, 120, 80]).Where(n => n > 60).ToList();
Console.WriteLine($"{saved.Count} 筆共 {saved.Sum()}，先 ToList() 只讀了 {reads} 筆");

// ===== 3. IEnumerable 與 IQueryable：變數的型別決定用哪一個 Where =====
Console.WriteLine("== 3. IEnumerable 與 IQueryable ==");
IQueryable<int> table = new[] { 50, 120, 80 }.AsQueryable();   // 用陣列代替資料庫的資料表
IQueryable<int> stillQuery = table.Where(n => n > 60);
IEnumerable<int> asSequence = table;                           // 同一個物件，只換了變數的型別
IEnumerable<int> inMemory = asSequence.Where(n => n > 60);
Console.WriteLine($"IQueryable 的 Where 記下條件：{stillQuery.Expression.ToString().Split(']').Last()}");
Console.WriteLine($"換成 IEnumerable 之後還是查詢嗎？{inMemory is IQueryable}");

// ===== 4. First 與 Single：要「第一個」還是「唯一一個」 =====
Console.WriteLine("== 4. First 與 Single ==");
int[] scores = [70, 95, 95];
Console.WriteLine($"First：{scores.First(s => s > 90)}");
Console.WriteLine($"Single 遇到兩筆：{ErrorOf(() => scores.Single(s => s > 90))}");
Console.WriteLine($"SingleOrDefault 遇到兩筆：{ErrorOf(() => scores.SingleOrDefault(s => s > 90))}");
Console.WriteLine($"First 找不到：{ErrorOf(() => scores.First(s => s > 100))}");
Console.WriteLine($"FirstOrDefault 找不到：{scores.FirstOrDefault(s => s > 100)}");         // 分不出是「沒有」還是「0 分」
Console.WriteLine($"FirstOrDefault 指定預設值：{scores.FirstOrDefault(s => s > 100, -1)}");

// ===== 5. GroupBy：每一組是一個鍵加上它的元素 =====
Console.WriteLine("== 5. GroupBy ==");
List<Order> orders =
[
    new("小明", "台北", ["紅茶", "便當"]),
    new("小華", "台中", ["綠茶"]),
    new("小明", "台北", ["奶茶"]),
    new("阿傑", "台北", ["紅茶"]),
];
foreach (var g in orders.GroupBy(o => (o.City, o.Customer)))   // 兩個欄位一起當鍵
{
    Console.WriteLine($"  {g.Key.City} {g.Key.Customer}：{g.Count()} 張訂單");
}
Console.WriteLine($"CountBy：{string.Join("、", orders.CountBy(o => o.City).Select(p => $"{p.Key} {p.Value}"))}");
ILookup<string, Order> byCity = orders.ToLookup(o => o.City);  // 立刻分好，可以重複查
Console.WriteLine($"ToLookup 查台北 {byCity["台北"].Count()} 張，查高雄 {byCity["高雄"].Count()} 張");

// ===== 6. Join：對不上的會消失，重複的鍵會變多 =====
Console.WriteLine("== 6. Join ==");
List<Member> members = [new("小明", "金卡"), new("小華", "銀卡"), new("小華", "生日券")];
var inner = orders.Join(members, o => o.Customer, m => m.Name, (o, m) => $"{o.Customer}/{m.Benefit}");
Console.WriteLine($"Join：{string.Join("、", inner)}");        // 阿傑不見了，小華變成兩筆
var left = orders.LeftJoin(members, o => o.Customer, m => m.Name, (o, m) => $"{o.Customer}/{m?.Benefit ?? "無"}");
Console.WriteLine($"LeftJoin：{string.Join("、", left)}");

// ===== 7. SelectMany：把「清單裡的清單」攤平 =====
Console.WriteLine("== 7. SelectMany ==");
Console.WriteLine($"Select 得到 {orders.Select(o => o.Items).Count()} 個清單");
Console.WriteLine($"SelectMany 得到 {orders.SelectMany(o => o.Items).Count()} 個品項");
var lines = orders.SelectMany(o => o.Items, (o, item) => $"{o.Customer}的{item}");   // 同時留住外層
Console.WriteLine($"  {string.Join("、", lines)}");

// ===== 8. 自己寫運算子：擴充方法加上 yield return =====
Console.WriteLine("== 8. 自己寫運算子 ==");
int[] temperatures = [20, 23, 22, 27];
Console.WriteLine($"相鄰的差：{string.Join("、", temperatures.Pairwise((a, b) => b - a))}");
Console.WriteLine($"也能接在其他運算子後面：{temperatures.Where(t => t > 20).Pairwise((a, b) => b - a).Max()}");
int[] nothing = null!;
Console.WriteLine($"參數檢查寫在 yield 方法裡：{ErrorOf(() => nothing.PairwiseLateCheck((a, b) => b - a))}");
Console.WriteLine($"檢查和 yield 分開寫：{ErrorOf(() => nothing.Pairwise((a, b) => b - a))}");

// ===== 9. 少做白工：同樣的答案，讀的筆數不同 =====
Console.WriteLine("== 9. 少做白工 ==");
int[] thousand = [.. Enumerable.Range(1, 1_000)];
reads = 0;
_ = CountReads(thousand).Count(n => n > 10) > 0;
Console.WriteLine($"Count(...) > 0：讀了 {reads:N0} 筆");
reads = 0;
_ = CountReads(thousand).Any(n => n > 10);
Console.WriteLine($"Any(...)：讀了 {reads:N0} 筆");

int calls = 0;
_ = thousand.Select(Slow).Where(n => n <= 10).ToList();
Console.WriteLine($"先 Select 再 Where：Slow 執行 {calls:N0} 次");
calls = 0;
_ = thousand.Where(n => n <= 10).Select(Slow).ToList();
Console.WriteLine($"先 Where 再 Select：Slow 執行 {calls:N0} 次");

// ---- 方法定義區 ----

// 每交出一筆就印一行，看得到讀取的順序
static IEnumerable<int> Read(params int[] source)
{
    foreach (int n in source)
    {
        Console.WriteLine($"  讀取 {n}");
        yield return n;
    }
}

IEnumerable<int> CountReads(int[] source)
{
    foreach (int n in source)
    {
        reads++;
        yield return n;
    }
}

int Slow(int n)                                  // 假裝是很花時間的計算
{
    calls++;
    return n;
}

static string ErrorOf<T>(Func<T> action)
{
    try
    {
        action();
        return "沒有例外";
    }
    catch (Exception ex)
    {
        return ex.GetType().Name;
    }
}

// ---- 型別定義區 ----

record Order(string Customer, string City, List<string> Items);
record Member(string Name, string Benefit);

static class SequenceExtensions
{
    extension<T>(IEnumerable<T> source)          // C# 14 的擴充區塊
    {
        // 把相鄰的兩個元素交給 selector：先檢查參數，再交給用 yield 的方法
        public IEnumerable<TResult> Pairwise<TResult>(Func<T, T, TResult> selector)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(selector);
            return Iterate(source, selector);
        }

        // 有 yield 的方法，要等到走訪時才會執行第一行，包括參數檢查
        public IEnumerable<TResult> PairwiseLateCheck<TResult>(Func<T, T, TResult> selector)
        {
            ArgumentNullException.ThrowIfNull(source);
            foreach (TResult result in Iterate(source, selector))
            {
                yield return result;
            }
        }
    }

    private static IEnumerable<TResult> Iterate<T, TResult>(IEnumerable<T> source, Func<T, T, TResult> selector)
    {
        using IEnumerator<T> e = source.GetEnumerator();
        if (!e.MoveNext())
        {
            yield break;                         // 沒有元素就直接結束
        }
        T previous = e.Current;
        while (e.MoveNext())
        {
            yield return selector(previous, e.Current);
            previous = e.Current;
        }
    }
}
```

執行結果：

```
== 1. 執行時機 ==
Where + Select（一次處理一筆）：
  讀取 3
  得到 30
  讀取 1
  讀取 2
  得到 20
OrderBy（要先讀完才能排）：
  讀取 3
  讀取 1
  讀取 2
  得到 1
  得到 2
  得到 3
Take(1)（拿夠就停）：
  讀取 3
  得到 3
== 2. 多次列舉 ==
查詢寫好時，讀了 0 筆
2 筆共 200，來源讀了 6 筆
2 筆共 200，先 ToList() 只讀了 3 筆
== 3. IEnumerable 與 IQueryable ==
IQueryable 的 Where 記下條件：.Where(n => (n > 60))
換成 IEnumerable 之後還是查詢嗎？False
== 4. First 與 Single ==
First：95
Single 遇到兩筆：InvalidOperationException
SingleOrDefault 遇到兩筆：InvalidOperationException
First 找不到：InvalidOperationException
FirstOrDefault 找不到：0
FirstOrDefault 指定預設值：-1
== 5. GroupBy ==
  台北 小明：2 張訂單
  台中 小華：1 張訂單
  台北 阿傑：1 張訂單
CountBy：台北 3、台中 1
ToLookup 查台北 3 張，查高雄 0 張
== 6. Join ==
Join：小明/金卡、小華/銀卡、小華/生日券、小明/金卡
LeftJoin：小明/金卡、小華/銀卡、小華/生日券、小明/金卡、阿傑/無
== 7. SelectMany ==
Select 得到 4 個清單
SelectMany 得到 5 個品項
  小明的紅茶、小明的便當、小華的綠茶、小明的奶茶、阿傑的紅茶
== 8. 自己寫運算子 ==
相鄰的差：3、-1、5
也能接在其他運算子後面：5
參數檢查寫在 yield 方法裡：沒有例外
檢查和 yield 分開寫：ArgumentNullException
== 9. 少做白工 ==
Count(...) > 0：讀了 1,000 筆
Any(...)：讀了 11 筆
先 Select 再 Where：Slow 執行 1,000 次
先 Where 再 Select：Slow 執行 10 次
```

第 3 段用陣列加上 `AsQueryable()` 代替資料庫，只用來看條件有沒有被記下來；它的提供者最後還是在記憶體執行。

### C# 版本小知識

- **LINQ、擴充方法與查詢語法（C# 3.0）**：一起加入，見[第 21 章](../../03-whats-new/21-csharp-versions-1-to-6/README.zh-TW.md)。
- **迭代器 `yield return`（C# 2.0）**：比 LINQ 早一版。
- **元組（C# 7.0）**：適合當多欄位的分組鍵，見[第 22 章](../../03-whats-new/22-csharp-versions-7-to-10/README.zh-TW.md)。
- **擴充區塊（C# 14）**：範例的 `extension<T>(IEnumerable<T> source)`，把同一個接收者的擴充成員寫在一起，見[第 23 章](../../03-whats-new/23-csharp-versions-11-to-15/README.zh-TW.md)。以前的寫法是 `static IEnumerable<TResult> Pairwise<T, TResult>(this IEnumerable<T> source, ...)`，兩種都能用。

新的 LINQ 方法跟著 .NET 的版本，不是 C# 的版本：

| .NET 版本 | 新增的方法 |
| --- | --- |
| .NET 6 | `Chunk`（每幾個切一份）、`MinBy`、`MaxBy`、`DistinctBy`、`FirstOrDefault` 可以指定預設值 |
| .NET 9 | `CountBy`、`AggregateBy`、`Index`（同時拿到位置） |
| .NET 10 | `LeftJoin`、`RightJoin`、`Shuffle`、`Sequence` |
| .NET 11 | `FullJoin`；`Join` 系列可以不寫結果的 Lambda，直接得到元組 |

### 常見錯誤

- **把同一個查詢走訪好幾次**：每次都重新執行，先 `ToList()`。分析器規則 CA1851 可以找出這種寫法，但預設沒有開啟。
- **連續寫兩個 `OrderBy`**：後面的會重新排過，前一個不再是主要順序。第二個條件要用 `ThenBy`。
- **一邊走訪查詢、一邊改來源的 `List<T>`**：丟出 `InvalidOperationException`。先 `ToList()` 再改。
- **對空的序列用 `Max`、`Min`、`Average`**：`int` 這類不可為 null 的型別會丟出 `InvalidOperationException`（`Sum` 則是 0）。用 `DefaultIfEmpty` 補一個值，或先檢查。
- **忘了空序列的 `All` 是 `True`**：「全部及格」在沒有任何人時也成立，需要時另外檢查 `Any()`。
- **以為 `SingleOrDefault` 不會丟例外**：0 筆才給預設值，2 筆以上照樣丟出例外。
- **在 `Select` 裡做有副作用的事**（寫檔、改變數）：沒人走訪就不會執行，走訪兩次就做兩次。這種事用 `foreach`。

### 資料來源與延伸閱讀

- [Microsoft Learn：LINQ 查詢簡介（立即與延遲執行、每個運算子的分類表）](https://learn.microsoft.com/zh-tw/dotnet/csharp/linq/get-started/introduction-to-linq-queries)
- [Microsoft Learn：標準查詢運算子概觀](https://learn.microsoft.com/zh-tw/dotnet/csharp/linq/standard-query-operators/)
- [Microsoft Learn：Join 操作（含 `LeftJoin`）](https://learn.microsoft.com/zh-tw/dotnet/csharp/linq/standard-query-operators/join-operations)
- [Microsoft Learn：分組資料](https://learn.microsoft.com/zh-tw/dotnet/csharp/linq/standard-query-operators/grouping-data)
- [Microsoft Learn：投影作業（`Select` 與 `SelectMany`）](https://learn.microsoft.com/zh-tw/dotnet/csharp/linq/standard-query-operators/projection-operations)
- [Microsoft Learn：如何擴充 LINQ](https://learn.microsoft.com/zh-tw/dotnet/csharp/linq/how-to-extend-linq)
- [Microsoft Learn：yield 陳述式](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/statements/yield)
- [Microsoft Learn：Enumerable.Single 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.linq.enumerable.single)
- [Microsoft Learn：IQueryable&lt;T&gt; 介面](https://learn.microsoft.com/zh-tw/dotnet/api/system.linq.iqueryable-1)
- [Microsoft Learn：EF Core 的用戶端與伺服器評估](https://learn.microsoft.com/zh-tw/ef/core/querying/client-eval)
- [Microsoft Learn：CA1851 可能多次列舉 IEnumerable 集合](https://learn.microsoft.com/zh-tw/dotnet/fundamentals/code-analysis/quality-rules/ca1851)
- [Microsoft Learn：CA1827 可以使用 Any 時，請勿使用 Count/LongCount](https://learn.microsoft.com/zh-tw/dotnet/fundamentals/code-analysis/quality-rules/ca1827)

以上連結皆於 2026-12-31 實際開啟確認。EF Core 有沒有送出 `WHERE`，以及常見錯誤列出的例外與結果，在 repo 外的暫存專案用 .NET 11 與 EF Core 11.0.1（SQLite）實際執行過。各版 .NET 新增的方法，是比對官方參考套件並實際編譯確認的。這一章用讀取筆數和執行次數說明效能，沒有量測執行時間。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 04-linq/25-linq-in-depth
dotnet run
```

---

[← 上一章](../24-dictionary-and-linq/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../../05-asynchronous-programming/26-async-await/README.zh-TW.md)
