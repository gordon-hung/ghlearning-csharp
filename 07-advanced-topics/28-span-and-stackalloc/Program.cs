using System.Buffers;

// 1. Span<T>：指向一段既有記憶體的「視窗」，切片不會複製資料
int[] scores = [90, 85, 70, 60, 95];
Span<int> middle = scores.AsSpan(1, 3);   // 從索引 1 開始的 3 個元素
middle[0] = 100;                          // 透過 Span 改的就是原本的陣列
Console.WriteLine($"Span 長度 {middle.Length}，陣列變成：{string.Join(", ", scores)}");

// 2. ReadOnlySpan<char>：切字串不產生新字串
string csv = "12,34,56,78";
Console.WriteLine($"用 Split 加總：{SumWithSplit(csv)}，用 Span 加總：{SumWithSpan(csv)}");
ReadOnlySpan<char> line = "2026-12-21 紅茶 35";
ReadOnlySpan<char> year = line[..4];      // 範圍運算子，得到的仍是 Span，不是新字串
Console.WriteLine($"年份：{int.Parse(year)}，最後一段：{line[(line.LastIndexOf(' ') + 1)..].ToString()}");

// 3. stackalloc：在堆疊上配置小塊暫存空間，離開方法就自動釋放，不經過 GC
Span<int> squares = stackalloc int[5];
for (int i = 0; i < squares.Length; i++)
{
    squares[i] = (i + 1) * (i + 1);
}
Console.WriteLine($"stackalloc 的平方數：{string.Join(", ", squares.ToArray())}");
Console.WriteLine($"{Repeat('*', 5)}；{Repeat('-', 500)}");

// 4. ref struct：只能活在堆疊上的型別，可以把 Span 當欄位
FieldReader reader = new FieldReader("小明,25,台北");
while (reader.TryReadNext(out ReadOnlySpan<char> field))
{
    Console.WriteLine($"  欄位：{field.ToString()}（長度 {field.Length}）");
}

// 5. ArrayPool<T>：大塊或大小不定的暫存陣列，用租的再歸還，減少配置
byte[] rented = ArrayPool<byte>.Shared.Rent(100);
try
{
    Console.WriteLine($"向 ArrayPool 要 100 個位元組，拿到的陣列長度至少 100 嗎？{rented.Length >= 100}");
}
finally
{
    ArrayPool<byte>.Shared.Return(rented);   // 一定要歸還，而且歸還後不能再用
}

static int SumWithSplit(string text)
{
    int total = 0;
    foreach (string part in text.Split(','))   // 每一段都是新的 string
    {
        total += int.Parse(part);
    }
    return total;
}

static int SumWithSpan(ReadOnlySpan<char> text)
{
    int total = 0;
    foreach (Range part in text.Split(','))    // 只回傳每一段的範圍，不產生字串
    {
        total += int.Parse(text[part]);
    }
    return total;
}

static string Repeat(char symbol, int count)
{
    // 小的用 stackalloc，太大就改用一般陣列，避免把堆疊用光
    const int MaxStackChars = 256;
    Span<char> buffer = count <= MaxStackChars ? stackalloc char[count] : new char[count];
    buffer.Fill(symbol);
    string where = count <= MaxStackChars ? "堆疊" : "堆積";
    return $"{count} 個 {symbol} 放在{where}，開頭是 {buffer[..Math.Min(count, 5)].ToString()}";
}

// ref struct：可以有 Span 欄位，但不能被裝箱、不能放進類別的欄位、不能跨 await
ref struct FieldReader
{
    private ReadOnlySpan<char> _remaining;
    private bool _done;

    public FieldReader(ReadOnlySpan<char> text)
    {
        _remaining = text;
        _done = false;
    }

    public bool TryReadNext(out ReadOnlySpan<char> field)
    {
        if (_done)
        {
            field = default;
            return false;
        }

        int comma = _remaining.IndexOf(',');
        if (comma < 0)
        {
            field = _remaining;
            _done = true;
        }
        else
        {
            field = _remaining[..comma];
            _remaining = _remaining[(comma + 1)..];
        }
        return true;
    }
}
