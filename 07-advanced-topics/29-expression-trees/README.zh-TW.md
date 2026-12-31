# 第 29 章：表達式樹（expression tree）

[English](README.md) ｜ 繁體中文

同一個 Lambda `age => age >= 18`，交給 `Func<int, bool>` 會編譯成可以直接執行的程式碼；交給 `Expression<Func<int, bool>>`，編譯器則會產生一棵描述這段程式碼的「樹」：哪裡是參數、哪裡是常數、中間是什麼運算。程式可以在執行時讀這棵樹、修改它、把它翻譯成別種語言，或編譯成委派來執行。EF Core 把 LINQ 查詢翻譯成 SQL，靠的就是表達式樹。表達式樹在 [第 17 章](../../03-whats-new/17-csharp-versions-1-to-6/README.zh-TW.md) 的 C# 3.0 段落也譯作「運算式樹」。

前置知識：[第 20 章 Dictionary 與 LINQ](../../04-linq/20-dictionary-and-linq/README.zh-TW.md)、[第 25 章 委派與事件](../../06-csharp-concepts/25-delegates-and-events/README.zh-TW.md)、[第 4 章 條件判斷（模式比對）](../../01-get-started/04-conditionals/README.zh-TW.md)、[第 26 章：反射與屬性標記](../26-reflection-and-attributes/README.zh-TW.md)。

### 重點摘要

- `Expression<Func<...>>` 接住 Lambda，得到的是資料（一棵樹），不是可以直接呼叫的方法
- 樹由節點組成：`ParameterExpression`、`ConstantExpression`、`BinaryExpression`、`MemberExpression`……每個節點有 `NodeType`
- 要執行先 `Compile()` 成委派；`Compile()` 很花時間，編譯一次就把委派存起來
- 可以用 `Expression.Parameter`、`Expression.Multiply`、`Expression.Lambda` 自己組一棵樹
- 走訪整棵樹就能翻譯成別的語言，這就是 LINQ 提供者（例如 EF Core）把查詢變成 SQL 的原理
- `IQueryable<T>` 的 LINQ 方法收到的是表達式樹，`IEnumerable<T>` 的 LINQ 方法收到的是委派
- 表達式樹只能放單一運算式：不能有陳述式本體、不能指派、不能用 `?.`

### 觀念講解

**比喻：** 委派像一道已經煮好的菜，只能吃；表達式樹像這道菜的食譜，可以讀、可以改（少放鹽），也可以翻譯成另一種語言給別的廚師，或者照著做出一道菜（`Compile`）。

#### 同一個 Lambda，兩種結果

範例第 1 段用同一段 Lambda 宣告兩個變數。`isAdultFunc(20)` 直接執行；`isAdultExpr` 不能直接呼叫，印出來是 `age => (age >= 18)`，代表它記得整段程式碼的結構。表達式樹是不可變的：要「修改」其實是建立一棵新的樹。

#### 樹的節點

`age >= 18` 的本體是一個 `BinaryExpression`（二元運算），`NodeType` 是 `GreaterThanOrEqual`，左邊是 `ParameterExpression` 的 `age`，右邊是 `ConstantExpression` 的 18。每種運算都有對應的節點：成員存取是 `MemberExpression`、方法呼叫是 `MethodCallExpression`、`&&` 是 `NodeType` 為 `AndAlso` 的 `BinaryExpression`。

#### 執行：`Compile`

表達式樹要先 `Compile()` 成委派才能執行。`Compile()` 會在執行時產生程式碼，是很花時間的動作；官方文件提醒不需要每次執行都重新編譯，把編譯出來的委派留著重複用。差距有多大，見下方的量測結果。

#### 自己組一棵樹

`Expression` 類別有一系列工廠方法：`Expression.Parameter` 建立參數、`Expression.Constant` 建立常數、`Expression.Multiply` 建立乘法、`Expression.Lambda` 把本體和參數包成 Lambda。範例第 4 段組出 `price => (price * 0.9)`，編譯後 100 元打九折得到 `90.0`（`decimal` 相乘會保留小數位數）。需要依使用者的條件動態組查詢時，就是這樣組樹。

#### 翻譯：走訪整棵樹

範例第 5 段的 `SqlTranslator` 用 `switch` 運算式和屬性模式（[第 4 章](../../01-get-started/04-conditionals/README.zh-TW.md)）認出每種節點，遞迴走過整棵樹，把 `p => p.Price > 100 && p.Category == "飲料"` 翻成 `(Price > 100 AND Category = '飲料')`。真正的翻譯器還要處理方法呼叫、捕捉的區域變數（會變成參數）等更多節點；.NET 提供 `ExpressionVisitor` 類別當成走訪樹的基礎。

#### `IQueryable<T>` 與 `IEnumerable<T>`

對 `List<T>` 呼叫 `Where`，用的是 `IEnumerable<T>` 的版本，參數是 `Func<T, bool>` 委派，在記憶體裡一筆一筆執行。對 `IQueryable<T>` 呼叫 `Where`，參數是 `Expression<Func<T, bool>>`，LINQ 方法只是把呼叫接到樹上：範例第 6 段印出的 `query.Expression` 記錄了整串 `Where(...).OrderBy(...)`。等真正走訪時，查詢提供者才決定怎麼執行：`AsQueryable()` 的提供者會編譯後在記憶體執行，EF Core 則把樹翻譯成 SQL 送到資料庫。

#### 用 BenchmarkDotNet 量測的結果

量測環境：Intel Core i7-12700、Windows 11、.NET 11.0.1，完整報告見[量測專案](../../benchmarks/29-expression-tree-benchmarks/README.zh-TW.md)。執行同一個判斷 `age >= 18` 一次，以一般 Lambda 的委派為基準：

| 做法 | 平均時間 | 倍數 | 每次配置 |
| --- | ---: | ---: | ---: |
| 一般 Lambda 的委派 | 1.13 ns | 1.00 | 0 |
| `Compile()` 一次、存起來的委派 | 1.92 ns | 1.70 | 0 |
| `Compile(preferInterpretation: true)` 存起來的解譯模式委派 | 42.36 ns | 約 37 | 184 B |
| 每次都 `Compile()` 再呼叫 | 19,328.77 ns | 約 17,066 | 4,286 B |

從這張表可以看出：

- 編譯好、存起來的委派，和一般 Lambda 幾乎一樣快。
- 每次都重新 `Compile()`，一次要約 19 微秒，比執行本身慢一萬多倍，還配置 4 KB 以上的記憶體。
- `Compile(preferInterpretation: true)` 不產生程式碼，改用解譯的方式執行：建立時比較省事，但每次執行都比編譯版慢幾十倍。只執行一兩次的樹才考慮用它。

### 範例程式

```csharp
using System.Linq.Expressions;

// 1. 同一個 Lambda：給 Func 就是可執行的程式碼，給 Expression<Func> 就是描述程式碼的資料
Func<int, bool> isAdultFunc = age => age >= 18;
Expression<Func<int, bool>> isAdultExpr = age => age >= 18;
Console.WriteLine($"委派：{isAdultFunc(20)}");
Console.WriteLine($"表達式樹：{isAdultExpr}");

// 2. 拆開來看樹上的節點
var body = (BinaryExpression)isAdultExpr.Body;
Console.WriteLine($"本體：{body.NodeType}，左邊：{body.Left}（{body.Left.NodeType}），右邊：{body.Right}（{body.Right.NodeType}）");

// 3. 要執行，先 Compile 成委派
Func<int, bool> compiled = isAdultExpr.Compile();
Console.WriteLine($"編譯後呼叫：16 歲 {compiled(16)}，30 歲 {compiled(30)}");

// 4. 自己組一棵樹：price => price * 0.9
ParameterExpression price = Expression.Parameter(typeof(decimal), "price");
BinaryExpression discounted = Expression.Multiply(price, Expression.Constant(0.9m));
Expression<Func<decimal, decimal>> discount = Expression.Lambda<Func<decimal, decimal>>(discounted, price);
Console.WriteLine($"自己組的樹：{discount}，100 元打九折是 {discount.Compile()(100m)}");

// 5. 翻譯：走訪整棵樹，轉成另一種語言（這裡是簡化的 SQL WHERE 子句）
Expression<Func<Product, bool>> filter = p => p.Price > 100 && p.Category == "飲料";
Console.WriteLine($"翻譯成 SQL：WHERE {SqlTranslator.Translate(filter.Body)}");

// 6. IQueryable：LINQ 方法收到的是表達式樹，查詢本身記錄著整棵樹
List<Product> products =
[
    new Product("紅茶", "飲料", 35),
    new Product("咖啡豆", "食品", 450),
    new Product("精品咖啡", "飲料", 180),
];
IQueryable<Product> query = products.AsQueryable().Where(p => p.Price > 100).OrderBy(p => p.Name);
Console.WriteLine($"查詢記錄的樹：{query.Expression}");
Console.WriteLine($"結果：{string.Join("、", query.Select(p => p.Name))}");

record Product(string Name, string Category, decimal Price);

// 把表達式樹翻成 SQL 的極簡版：只認得比較、AND／OR、屬性和常數
static class SqlTranslator
{
    public static string Translate(Expression node) => node switch
    {
        BinaryExpression { NodeType: ExpressionType.AndAlso } b => $"({Translate(b.Left)} AND {Translate(b.Right)})",
        BinaryExpression { NodeType: ExpressionType.OrElse } b => $"({Translate(b.Left)} OR {Translate(b.Right)})",
        BinaryExpression b => $"{Translate(b.Left)} {ToSqlOperator(b.NodeType)} {Translate(b.Right)}",
        MemberExpression member => member.Member.Name,
        ConstantExpression { Value: string text } => $"'{text}'",
        ConstantExpression constant => $"{constant.Value}",
        _ => throw new NotSupportedException($"不支援的節點：{node.NodeType}")
    };

    private static string ToSqlOperator(ExpressionType type) => type switch
    {
        ExpressionType.Equal => "=",
        ExpressionType.NotEqual => "<>",
        ExpressionType.GreaterThan => ">",
        ExpressionType.GreaterThanOrEqual => ">=",
        ExpressionType.LessThan => "<",
        ExpressionType.LessThanOrEqual => "<=",
        _ => throw new NotSupportedException($"不支援的運算子：{type}")
    };
}
```

執行後依序是：

- **第 1、2、3 段**：委派回傳 `True`；表達式樹印成 `age => (age >= 18)`；本體是 `GreaterThanOrEqual`，左邊 `age`（Parameter），右邊 `18`（Constant）；編譯後 16 歲 `False`、30 歲 `True`。
- **第 4 段**：自己組的樹印成 `price => (price * 0.9)`，100 元打九折是 `90.0`。
- **第 5 段**：翻譯成 `WHERE (Price > 100 AND Category = '飲料')`。
- **第 6 段**：查詢記錄的樹是 ``System.Collections.Generic.List`1[Product].Where(p => (p.Price > 100)).OrderBy(p => p.Name)``，結果是「咖啡豆、精品咖啡」。

### 常見錯誤

- **每次執行都呼叫 `Compile()`**：編譯比執行本身慢非常多，見上面的量測結果。編譯一次，把委派存起來。
- **在表達式樹裡寫陳述式本體**：`x => { return x; }` 不能轉成表達式樹（CS0834），只能寫單一運算式。
- **在表達式樹裡用 `?.` 或指派**：`s => s?.Length` 會編譯失敗（CS8072），`x => n = x` 也會（CS0832）。
- **以為 `IQueryable<T>` 的查詢什麼都能翻譯**：查詢提供者只認得它支援的節點。在 EF Core 的查詢裡呼叫自己寫的方法，可能無法翻譯成 SQL，執行時才丟出例外（實際的例子見[第 41 章](../41-ef-core/README.zh-TW.md)）。
- **把 `IQueryable<T>` 太早轉成 `IEnumerable<T>`**：例如先 `ToList()` 再 `Where`，篩選就會在記憶體裡做，資料庫得先把整張表送過來。連變數宣告成 `IEnumerable<T>` 都會這樣，見[第 21 章](../../04-linq/21-linq-in-depth/README.zh-TW.md)。

### 資料來源與延伸閱讀

- [Microsoft Learn：表達式樹](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/expression-trees/)（這一章的主要來源）
- [Microsoft Learn：表達式樹資料結構](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/expression-trees/expression-trees-explained)
- [Microsoft Learn：建置表達式樹](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/expression-trees/expression-trees-building)
- [Microsoft Learn：執行表達式樹](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/expression-trees/expression-trees-execution)（不需要每次重新編譯）
- [Microsoft Learn：解譯表達式](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/expression-trees/expression-trees-interpreting)
- [Microsoft Learn：翻譯表達式樹](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/expression-trees/expression-trees-translating)（`ExpressionVisitor`）
- [Microsoft Learn：Expression 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.linq.expressions.expression)
- [Microsoft Learn：IQueryable 介面](https://learn.microsoft.com/zh-tw/dotnet/api/system.linq.iqueryable)
- [Microsoft Learn：EF Core 查詢運作原理](https://learn.microsoft.com/zh-tw/ef/core/querying/how-query-works)

以上連結皆於 2026-12-21 實際開啟確認。編譯錯誤 CS0834、CS8072、CS0832 在 repo 外的暫存專案實際編譯確認過。這一章的效能數據出自本 repo 的 [BenchmarkDotNet 報告](../../benchmarks/29-expression-tree-benchmarks/README.zh-TW.md)，量測環境記錄在報告開頭。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 07-advanced-topics/29-expression-trees
dotnet run
```

---

[← 上一章](../28-interfaces-and-variance/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../30-garbage-collection/README.zh-TW.md)
