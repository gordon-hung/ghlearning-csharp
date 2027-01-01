using System.Collections;
using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Collections.ObjectModel;

// ===== 1. foreach 背後：一直問「還有下一個嗎」 =====
Console.WriteLine("== 1. foreach 拆開來看 ==");
List<string> drinks = ["紅茶", "綠茶"];
using (IEnumerator<string> e = ((IEnumerable<string>)drinks).GetEnumerator())
{
    while (e.MoveNext())                    // 往下一個走，沒有了就回傳 false
    {
        Console.WriteLine(e.Current);       // 目前的這一個
    }
}

// ===== 2. yield return：執行到一半會暫停 =====
Console.WriteLine("\n== 2. 誰先誰後 ==");
IEnumerable<int> numbers = CountTo(3);      // 這一行什麼都不會印：方法還沒開始執行
Console.WriteLine("已經呼叫 CountTo");
foreach (int n in numbers)
{
    Console.WriteLine($"  收到 {n}");
    if (n == 2)
    {
        break;                              // 提早離開：3 不會被算出來，但 finally 會執行
    }
}

static IEnumerable<int> CountTo(int max)
{
    Console.WriteLine("  開始");
    try
    {
        for (int i = 1; i <= max; i++)
        {
            Console.WriteLine($"  算出 {i}");
            yield return i;                 // 交出一個值，暫停在這裡
        }
    }
    finally
    {
        Console.WriteLine("  收尾");         // 走完或提早離開都會執行，適合關檔案
    }
}

// ===== 3. 每次走訪都重新執行一遍 =====
Console.WriteLine("\n== 3. 走訪兩次，就做兩次 ==");
int reads = 0;
IEnumerable<string> lines = ReadLines();
Console.WriteLine($"數量 {lines.Count()}，第一筆 {lines.First()}，讀了 {reads} 次");
reads = 0;
List<string> saved = ReadLines().ToList();  // 先存起來
Console.WriteLine($"數量 {saved.Count}，第一筆 {saved[0]}，讀了 {reads} 次");

IEnumerable<string> ReadLines()
{
    reads++;                                // 假裝每次都要重新開檔案
    yield return "第一行";
    yield return "第二行";
}

// ===== 4. 沒有盡頭的序列、走訪樹狀資料 =====
Console.WriteLine("\n== 4. 迭代器適合做的事 ==");
Console.WriteLine($"費氏數列前 10 個：{string.Join(" ", Fibonacci().Take(10))}");
Folder root = new("文件", [new("照片", [new("2026", [])]), new("報表", [])]);
foreach ((string name, int depth) in Walk(root))
{
    Console.WriteLine($"{new string(' ', depth * 2)}{name}");
}

static IEnumerable<long> Fibonacci()
{
    (long a, long b) = (0, 1);
    while (true)                            // 不會卡住：沒有人要下一個，就不會往下跑
    {
        yield return a;
        (a, b) = (b, a + b);
    }
}

static IEnumerable<(string Name, int Depth)> Walk(Folder folder, int depth = 0)
{
    yield return (folder.Name, depth);
    foreach (Folder child in folder.Children)
    {
        foreach ((string Name, int Depth) item in Walk(child, depth + 1))
        {
            yield return item;
        }
    }
}

// ===== 5. 讓自己的型別可以用 foreach =====
Console.WriteLine("\n== 5. 自己的集合 ==");
Playlist playlist = new();
playlist.Add("晴天");
playlist.Add("稻香");
Console.WriteLine(string.Join("、", playlist));          // 實作 IEnumerable<T>，就能用 foreach、LINQ 和 string.Join

// ===== 6. 走訪時不能改 =====
Console.WriteLine("\n== 6. 走訪時修改 ==");
List<int> scores = [50, 80, 40, 90];
try
{
    foreach (int score in scores)
    {
        if (score < 60)
        {
            scores.Remove(score);
        }
    }
}
catch (InvalidOperationException)
{
    Console.WriteLine("foreach 裡移除：InvalidOperationException");
}

scores = [50, 80, 40, 90];
scores.RemoveAll(score => score < 60);
Console.WriteLine($"RemoveAll：{string.Join("、", scores)}");

// ===== 7. 依用途選集合 =====
Console.WriteLine("\n== 7. 各有專長的集合 ==");
HashSet<string> seen = [with(StringComparer.OrdinalIgnoreCase), "Tea", "TEA", "Coffee"];   // C# 15：with 傳入比較子
Console.WriteLine($"HashSet 不重複：{seen.Count} 個；再加 tea：{seen.Add("tea")}");
HashSet<int> mine = [1, 2, 3], yours = [2, 3, 4];
Console.WriteLine($"交集 {string.Join(" ", mine.Intersect(yours))}，差集 {string.Join(" ", mine.Except(yours))}");

Queue<string> queue = new(["先來", "後到"]);
Stack<string> stack = new(["先放", "後放"]);
Console.WriteLine($"Queue 先拿到：{queue.Dequeue()}；Stack 先拿到：{stack.Pop()}");

PriorityQueue<string, int> emergency = new();
emergency.Enqueue("感冒", 3);
emergency.Enqueue("骨折", 1);                            // 數字小的先出來
Console.WriteLine($"PriorityQueue 先拿到：{emergency.Dequeue()}");

// ===== 8. 唯讀、不可變、凍結 =====
Console.WriteLine("\n== 8. 唯讀、不可變、凍結 ==");
List<string> source = ["紅茶"];
ReadOnlyCollection<string> view = source.AsReadOnly();   // 唯讀的「窗戶」：看得到，不能從這裡改
ImmutableList<string> immutable = [.. source];           // 不可變：自己的一份
FrozenSet<string> frozen = source.ToFrozenSet();         // 凍結：自己的一份，為查詢最佳化
source.Add("綠茶");
Console.WriteLine($"原本的清單加一個之後：唯讀 {view.Count}、不可變 {immutable.Count}、凍結 {frozen.Count}");

ImmutableList<string> added = immutable.Add("烏龍");      // 回傳新的一份，原本的不變
Console.WriteLine($"不可變的 Add：原本 {immutable.Count} 個，新的 {added.Count} 個");

IReadOnlyList<string> exposed = source;                  // 只是換個型別看，轉回去還是改得到
((List<string>)exposed).Clear();
Console.WriteLine($"IReadOnlyList 轉回 List 清空：剩 {source.Count} 個");

ImmutableArray<int> uninitialized = default;             // struct：default 不是空的，是還沒初始化
Console.WriteLine($"ImmutableArray 的 default：IsDefault = {uninitialized.IsDefault}");

// ---- 型別 ----
record Folder(string Name, List<Folder> Children);

class Playlist : IEnumerable<string>
{
    private readonly List<string> _songs = [];

    public void Add(string song) => _songs.Add(song);

    public IEnumerator<string> GetEnumerator()
    {
        foreach (string song in _songs)
        {
            yield return song;              // 編譯器幫你做出 IEnumerator<string>
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();   // 舊介面也要有，直接轉給上面那個
}
