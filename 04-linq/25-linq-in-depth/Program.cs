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
