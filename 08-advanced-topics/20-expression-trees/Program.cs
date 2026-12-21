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
