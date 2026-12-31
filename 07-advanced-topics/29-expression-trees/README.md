# Chapter 29: Expression trees

English ｜ [繁體中文](README.zh-TW.md)

Take the lambda `age => age >= 18`. Hand it to a `Func<int, bool>` and it compiles into code you can run directly. Hand it to an `Expression<Func<int, bool>>` and the compiler instead builds a tree that describes the code: where the parameter is, where the constant is, and what operation sits between them. A program can read that tree at run time, modify it, translate it into another language, or compile it into a delegate and run it. EF Core translating LINQ queries into SQL is built on expression trees.

Background: [Chapter 20 Dictionary and LINQ](../../04-linq/20-dictionary-and-linq/README.md), [Chapter 25 Delegates and events](../../06-csharp-concepts/25-delegates-and-events/README.md), [Chapter 4 Conditionals (pattern matching)](../../01-get-started/04-conditionals/README.md), [Chapter 26: Reflection and attributes](../26-reflection-and-attributes/README.md).

### At a glance

- An `Expression<Func<...>>` that receives a lambda holds data (a tree), not a method you can call directly
- The tree is made of nodes such as `ParameterExpression`, `ConstantExpression`, `BinaryExpression` and `MemberExpression`, and each node has a `NodeType`
- To run it, `Compile()` it into a delegate first; `Compile()` is expensive, so compile once and keep the delegate
- You can build a tree yourself with `Expression.Parameter`, `Expression.Multiply` and `Expression.Lambda`
- Walking the whole tree lets you translate it into another language; that's how LINQ providers such as EF Core turn queries into SQL
- LINQ methods on `IQueryable<T>` receive expression trees; LINQ methods on `IEnumerable<T>` receive delegates
- An expression tree can only hold a single expression: no statement bodies, no assignment, no `?.`

### Concepts

**Analogy:** a delegate is a dish that's already cooked; all you can do is eat it. An expression tree is the recipe: you can read it, change it (less salt), translate it for a cook who speaks another language, or follow it to make the dish (`Compile`).

#### One lambda, two results

Part 1 of the example declares two variables from the same lambda. `isAdultFunc(20)` runs directly; `isAdultExpr` can't be called, and printing it shows `age => (age >= 18)`, meaning it remembers the structure of the whole piece of code. Expression trees are immutable: "modifying" one actually builds a new tree.

#### The nodes of the tree

The body of `age >= 18` is a `BinaryExpression` whose `NodeType` is `GreaterThanOrEqual`; its left side is the `ParameterExpression` `age` and its right side is the `ConstantExpression` 18. Each kind of operation has its own node: member access is a `MemberExpression`, a method call is a `MethodCallExpression`, and `&&` is a `BinaryExpression` with `NodeType` `AndAlso`.

#### Running it: `Compile`

An expression tree has to be compiled into a delegate with `Compile()` before it can run. `Compile()` generates code at run time, which is expensive; the official documentation points out that you don't need to compile again every time you run it, so keep the compiled delegate and reuse it. How big the difference is appears in the measurements below.

#### Building a tree yourself

The `Expression` class has a family of factory methods: `Expression.Parameter` creates a parameter, `Expression.Constant` a constant, `Expression.Multiply` a multiplication, and `Expression.Lambda` wraps a body and its parameters into a lambda. Part 4 of the example builds `price => (price * 0.9)`; compiled, a 10% discount on 100 gives `90.0` (multiplying `decimal` values keeps the decimal places). This is how you build a query on the fly from conditions the user chose.

#### Translating: walking the whole tree

The `SqlTranslator` in part 5 recognizes each kind of node with a `switch` expression and property patterns ([Chapter 4](../../01-get-started/04-conditionals/README.md)) and walks the tree recursively, turning `p => p.Price > 100 && p.Category == "飲料"` into `(Price > 100 AND Category = '飲料')`. A real translator also has to handle method calls, captured local variables (which become parameters) and many more nodes; .NET provides the `ExpressionVisitor` class as a base for walking trees.

#### `IQueryable<T>` vs `IEnumerable<T>`

Calling `Where` on a `List<T>` uses the `IEnumerable<T>` version, which takes a `Func<T, bool>` delegate and runs item by item in memory. Calling `Where` on an `IQueryable<T>` takes an `Expression<Func<T, bool>>`, and the LINQ method just attaches the call to the tree: the `query.Expression` printed in part 6 records the whole `Where(...).OrderBy(...)` chain. Only when the query is actually walked does the query provider decide how to run it: the provider behind `AsQueryable()` compiles it and runs it in memory, while EF Core translates the tree into SQL and sends it to the database.

#### Results measured with BenchmarkDotNet

Measured on an Intel Core i7-12700, Windows 11, .NET 11.0.1; the full report is in the [benchmark project](../../benchmarks/29-expression-tree-benchmarks/README.md). Evaluating the same check, `age >= 18`, once, with an ordinary lambda's delegate as the baseline:

| Approach | Mean | Ratio | Allocated per call |
| --- | ---: | ---: | ---: |
| Delegate from an ordinary lambda | 1.13 ns | 1.00 | 0 |
| Delegate from `Compile()` once, cached | 1.92 ns | 1.70 | 0 |
| Cached interpreted delegate from `Compile(preferInterpretation: true)` | 42.36 ns | about 37 | 184 B |
| `Compile()` then call, every time | 19,328.77 ns | about 17,066 | 4,286 B |

What the table shows:

- A compiled, cached delegate is almost as fast as an ordinary lambda.
- Calling `Compile()` every time costs about 19 microseconds per call, more than ten thousand times slower than the call itself, and allocates over 4 KB.
- `Compile(preferInterpretation: true)` doesn't generate code; it interprets the tree instead. It's cheaper to create, but every call is dozens of times slower than the compiled version. Consider it only for trees you run once or twice.

### Example code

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

The output, in order:

- **Parts 1, 2 and 3**: the delegate returns `True`; the expression tree prints as `age => (age >= 18)`; the body is `GreaterThanOrEqual`, with `age` (Parameter) on the left and `18` (Constant) on the right; compiled, age 16 gives `False` and age 30 gives `True`.
- **Part 4**: the hand-built tree prints as `price => (price * 0.9)`, and 10% off 100 is `90.0`.
- **Part 5**: the translation is `WHERE (Price > 100 AND Category = '飲料')`.
- **Part 6**: the tree recorded by the query is ``System.Collections.Generic.List`1[Product].Where(p => (p.Price > 100)).OrderBy(p => p.Name)``, and the result is "咖啡豆、精品咖啡" (coffee beans, specialty coffee).

### Common mistakes

- **Calling `Compile()` every time you run it**: compiling is far slower than running; see the measurements above. Compile once and keep the delegate.
- **Writing a statement body in an expression tree**: `x => { return x; }` can't be converted to an expression tree (CS0834); only a single expression is allowed.
- **Using `?.` or assignment in an expression tree**: `s => s?.Length` doesn't compile (CS8072), and neither does `x => n = x` (CS0832).
- **Expecting an `IQueryable<T>` query to translate anything**: a query provider only understands the nodes it supports. Calling your own method inside an EF Core query may not translate to SQL and fails only at run time (see [Chapter 38](../38-ef-core/README.md) for an example).
- **Turning an `IQueryable<T>` into an `IEnumerable<T>` too early**: for example, `ToList()` followed by `Where` filters in memory, so the database has to send the whole table first. Just declaring the variable as `IEnumerable<T>` has the same effect; see [Chapter 21](../../04-linq/21-linq-in-depth/README.md).

### Sources and further reading

- [Microsoft Learn: Expression trees](https://learn.microsoft.com/dotnet/csharp/advanced-topics/expression-trees/) (the main source for this note)
- [Microsoft Learn: Expression tree data structures](https://learn.microsoft.com/dotnet/csharp/advanced-topics/expression-trees/expression-trees-explained)
- [Microsoft Learn: Building expression trees](https://learn.microsoft.com/dotnet/csharp/advanced-topics/expression-trees/expression-trees-building)
- [Microsoft Learn: Executing expression trees](https://learn.microsoft.com/dotnet/csharp/advanced-topics/expression-trees/expression-trees-execution) (no need to compile every time)
- [Microsoft Learn: Interpret expressions](https://learn.microsoft.com/dotnet/csharp/advanced-topics/expression-trees/expression-trees-interpreting)
- [Microsoft Learn: Translate expression trees](https://learn.microsoft.com/dotnet/csharp/advanced-topics/expression-trees/expression-trees-translating) (`ExpressionVisitor`)
- [Microsoft Learn: Expression class](https://learn.microsoft.com/dotnet/api/system.linq.expressions.expression)
- [Microsoft Learn: IQueryable interface](https://learn.microsoft.com/dotnet/api/system.linq.iqueryable)
- [Microsoft Learn: How queries work (EF Core)](https://learn.microsoft.com/ef/core/querying/how-query-works)

All links were opened and checked on 2026-12-21. Compile errors CS0834, CS8072 and CS0832 were confirmed by compiling a scratch project outside the repository. The performance figures in this note come from this repository's [BenchmarkDotNet reports](../../benchmarks/29-expression-tree-benchmarks/README.md), which record the machine they were measured on.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 07-advanced-topics/29-expression-trees
dotnet run
```

---

[← Previous](../28-interfaces-and-variance/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../30-garbage-collection/README.md)
