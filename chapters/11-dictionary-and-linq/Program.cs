// Dictionary：用「鍵」查「值」，像電話簿
Dictionary<string, int> stock = new()
{
    ["蘋果"] = 10,
    ["香蕉"] = 5
};
stock["芒果"] = 8;        // 新增
stock["蘋果"] -= 3;       // 修改

if (stock.TryGetValue("香蕉", out int bananas))
{
    Console.WriteLine($"香蕉還有 {bananas} 根");
}
Console.WriteLine($"有賣西瓜嗎？{stock.ContainsKey("西瓜")}");

foreach (var item in stock)
{
    Console.WriteLine($"{item.Key}：{item.Value}");
}

// LINQ：用一句話對集合做篩選、排序、統計
List<int> scores = [85, 42, 92, 58, 77, 100];
var passed = scores.Where(s => s >= 60).OrderByDescending(s => s);
Console.WriteLine($"及格的分數（高到低）：{string.Join(", ", passed)}");
Console.WriteLine($"平均：{scores.Average():F1}");
Console.WriteLine($"最高：{scores.Max()}，不及格人數：{scores.Count(s => s < 60)}");
var curved = scores.Select(s => Math.Min(s + 10, 100));
Console.WriteLine($"每人加 10 分（上限 100）：{string.Join(", ", curved)}");

// 延遲執行：查詢只是先寫好的「做法」，真正走訪時才去算
List<int> numbers = [1, 2, 3];
var bigOnes = numbers.Where(n => n > 1);              // 這時還沒有篩選
numbers.Add(4);                                       // 查詢寫好之後才加進去
Console.WriteLine($"大於 1：{string.Join(", ", bigOnes)}");    // 2, 3, 4：後加的 4 也在
var snapshot = numbers.Where(n => n > 1).ToList();   // ToList() 立刻算好，存成一份 List
numbers.Add(5);
Console.WriteLine($"快照：{string.Join(", ", snapshot)}");     // 2, 3, 4：之後加的 5 不在

// GroupBy：依某個值分組
List<Sale> sales =
[
    new Sale("小明", "飲料", 50),
    new Sale("小華", "便當", 120),
    new Sale("小明", "便當", 100),
    new Sale("小美", "飲料", 45),
    new Sale("阿傑", "飲料", 30),
];
foreach (var category in sales.GroupBy(s => s.Category))
{
    Console.WriteLine($"{category.Key}：{category.Count()} 筆，共 {category.Sum(s => s.Amount)} 元");
}

// Join：用相同的鍵把兩個集合配對起來（這裡用查詢語法，比較好讀）
List<Member> members =
[
    new Member("小明", "台北"),
    new Member("小華", "台中"),
    new Member("小美", "高雄"),
];
var withCity = from sale in sales
               join member in members on sale.Customer equals member.Name
               select $"{member.City} 的 {sale.Customer} 買了{sale.Category}";
foreach (string line in withCity)
{
    Console.WriteLine(line);
}

record Sale(string Customer, string Category, int Amount);
record Member(string Name, string City);
