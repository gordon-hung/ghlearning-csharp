# 第 36 章：Span<T>、ref struct 與 stackalloc

[English](README.md) ｜ 繁體中文

切字串、處理一段陣列時，最直覺的寫法常常會配置一堆新的字串和陣列，最後都要靠垃圾回收（GC）清掉。`Span<T>` 讓程式直接「看著」一段既有的記憶體工作，不用先複製；搭配 `stackalloc` 和 `ArrayPool<T>`，可以在需要暫存空間時少配置甚至不配置記憶體。這一章整理 Microsoft Learn〈效能工程〉裡的這幾項工具，並用 BenchmarkDotNet 量出差距。

前置知識：[第 6 章 陣列與 List](../../01-get-started/06-arrays-and-lists/README.zh-TW.md)、[第 7 章 類別與物件（值型別與參考型別）](../../02-fundamentals/07-classes-and-objects/README.zh-TW.md)、[第 22 章 C# 7–10](../../03-whats-new/22-csharp-versions-7-to-10/README.zh-TW.md)（C# 7.2 的 `ref struct`）、[第 34 章 記憶體回收](../34-garbage-collection/README.zh-TW.md)（受控堆積、LOH 與配置的成本）。

### 重點摘要

- `Span<T>` 是一段連續記憶體的「視窗」：可以指向陣列、`stackalloc` 的空間或原生記憶體，切片不複製資料
- `ReadOnlySpan<char>` 可以切字串而不產生新字串；`MemoryExtensions` 提供 `Split`、`IndexOf`、`Trim` 等 Span 版本
- `stackalloc` 在堆疊上配置暫存空間，方法結束就釋放，不經過 GC；只適合小塊，大小要設上限
- `ref struct` 只能活在堆疊上：不能裝箱、不能當類別的欄位、不能被 Lambda 捕捉、不能跨 `await`
- `ArrayPool<T>` 用租借取代配置：`Rent` 拿到的陣列可能比要求的大，用完一定要 `Return`
- 同步 API 用 `Span<T>`；要存起來或跨 `await` 時改用 `Memory<T>`
- 先量測再最佳化：這些寫法比較難讀，只用在量測證實是瓶頸的地方

### 觀念講解

**比喻：** 一般的 `Substring` 和 `Split` 像把書上的一段影印下來再讀，每影印一次就多一張紙要回收；`Span<T>` 像在書上放一個透明尺框住那一段，直接讀原書。`stackalloc` 像桌上的便條紙，用完隨手丟，不必送回收場；`ArrayPool<T>` 像圖書館借書，看完要還，而且借到的可能比你要的那本厚。

#### Span<T>：不複製的切片

範例第 1 段用 `scores.AsSpan(1, 3)` 取得陣列中間 3 個元素的 Span。Span 本身沒有資料，只記得「從哪裡開始、有多長」，所以透過 `middle[0] = 100` 改到的就是原本的陣列。`Span<T>` 可以指向受控陣列、`stackalloc` 配置的堆疊記憶體，或原生記憶體，用法都一樣。

#### ReadOnlySpan<char>：切字串不產生新字串

字串不能修改，所以切字串用的是 `ReadOnlySpan<char>`。範例第 2 段比較兩種加總逗號分隔數字的寫法：

- `string.Split(',')` 會配置一個陣列，裡面每一段都是新的 `string`。
- `ReadOnlySpan<char>` 的 `Split(',')` 只回傳每一段的 `Range`，再用 `text[part]` 取得那一段的 Span 交給 `int.Parse`，整個過程不產生字串。

範圍運算子也適用於 Span：`line[..4]` 得到的仍是 Span。要真的變成字串時才呼叫 `ToString()`。

#### stackalloc：堆疊上的暫存空間

`stackalloc int[5]` 在目前方法的堆疊上配置 5 個 `int`，指定給 `Span<int>` 後就能安全地使用，方法結束時自動釋放，GC 完全不用管。官方文件提醒：

- 堆疊空間有限，配置太多會丟出 `StackOverflowException`，而且這個例外無法攔截，程式會直接結束。
- 大小不固定時要設上限：小於上限用 `stackalloc`，超過就改用一般陣列。範例的 `Repeat` 用 `count <= MaxStackChars ? stackalloc char[count] : new char[count]` 做到這件事，5 個字元放堆疊、500 個字元放堆積。
- 不要在迴圈裡 `stackalloc`，在迴圈外配置一次、迴圈內重複使用。
- 新配置的記憶體內容是未定義的，使用前要自己填好值。

#### ref struct：只能活在堆疊上的型別

`Span<T>` 本身就是 `ref struct`。因為它可能指向堆疊上的記憶體，編譯器必須保證它不會活得比那塊記憶體久，所以 `ref struct` 有一連串限制：

- 不能放進類別或一般結構的欄位（CS8345），因為那些物件可能活在堆積上。
- 不能被 Lambda 或區域函式捕捉（CS8175）。
- 不能轉成 `object` 或其他參考型別（裝箱，CS0029）。
- 在 `async` 方法裡可以用，但不能跨過 `await`（CS4007）。
- 不能從方法回傳指向 `stackalloc` 空間的 Span（CS8352），因為方法結束時那塊空間就沒了。
- 不能當一般的泛型型別引數，例如 `List<Span<int>>`（CS9244）；標了 `allows ref struct` 的型別參數例外，見[第 31 章](../31-generics-in-depth/README.zh-TW.md)。

範例第 4 段自己寫了一個 `ref struct FieldReader`：因為它是 `ref struct`，才可以把 `ReadOnlySpan<char>` 存成欄位，一次讀出一個欄位、不產生任何字串。

#### ArrayPool<T>：借用陣列

需要的空間太大不適合 `stackalloc`，或者要存在欄位裡、要跨 `await`，又想避免每次配置新陣列，就向 `ArrayPool<T>.Shared` 租。要注意：

- `Rent(100)` 拿到的陣列「至少」100 個元素，可能更長，所以要自己記住實際要用的長度，通常寫成 `rented.AsSpan(0, size)`。
- 用 `try`／`finally` 確保一定 `Return`，而且只歸還一次。歸還後就不能再碰那個陣列，因為它可能已經借給別人；官方文件把重複歸還、歸還後繼續使用列為嚴重的安全性問題。
- `Return` 預設不清除內容（`clearArray` 預設是 `false`），所以租來的陣列可能還留著上一位使用者的資料。

#### Span<T> 與 Memory<T>

`Span<T>` 是 `ref struct`，所以不能存進類別的欄位，也不能跨 `await`。這時改用 `Memory<T>`：它是一般的結構，可以存起來，需要讀寫時再用 `.Span` 取得 Span（`MemoryPool<T>` 與歸還的責任見[第 37 章](../37-performance-and-memory/README.zh-TW.md)）。官方的使用準則第一條就是：同步 API 的參數用 `Span<T>`，不要用 `Memory<T>`。

#### 用 BenchmarkDotNet 量測的結果

量測環境：Intel Core i7-12700、Windows 11、.NET 11.0.1，完整報告見[量測專案](../../benchmarks/36-span-benchmarks/README.zh-TW.md)。

加總一行逗號分隔的 100 個數字：

| 做法 | 平均時間 | 倍數 | 每次配置 |
| --- | ---: | ---: | ---: |
| `string.Split` 再 `int.Parse` | 1,184.3 ns | 1.00 | 3,952 B |
| `ReadOnlySpan<char>.Split` 再 `int.Parse` | 762.5 ns | 0.65 | 0 |

需要一塊暫存緩衝區、填滿它再讀一個值，以 `new byte[]` 為基準：

| 做法 | 64 個位元組 | 倍數 | 1024 個位元組 | 倍數 | 每次配置 |
| --- | ---: | ---: | ---: | ---: | ---: |
| `new byte[size]` | 5.42 ns | 1.00 | 47.72 ns | 1.00 | 88 B／1,048 B |
| `stackalloc byte[size]` | 2.73 ns | 0.50 | 27.11 ns | 0.57 | 0 |
| `ArrayPool<byte>.Shared.Rent` | 10.62 ns | 1.96 | 20.27 ns | 0.43 | 0 |

從這兩張表可以看出：

- 用 Span 切字串，時間約少三分之一，而且完全不配置記憶體；省下的配置也代表 GC 要做的事變少。
- `stackalloc` 在兩種大小都比 `new` 快，而且不配置。
- `ArrayPool` 在 64 個位元組時反而比 `new` 慢將近一倍，因為租借和歸還本身有成本；到 1024 個位元組時就成了最快的做法。小塊暫存用 `stackalloc`，大塊或大小不定的才考慮 `ArrayPool`。
- 這些數字都是奈秒等級，只有在一秒執行很多次的程式碼裡才有意義。

### 範例程式

```csharp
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
```

執行後依序是：

- **第 1 段**：`Span 長度 3，陣列變成：90, 100, 70, 60, 95`，透過 Span 改到了原陣列。
- **第 2 段**：兩種加總都是 `180`；年份是 `2026`，最後一段是 `35`。
- **第 3 段**：平方數 `1, 4, 9, 16, 25`；5 個 `*` 放在堆疊、500 個 `-` 放在堆積。
- **第 4 段**：依序讀出「小明」「25」「台北」三個欄位，長度都是 2。
- **第 5 段**：向 `ArrayPool` 要 100 個位元組，拿到的長度至少 100：`True`。

### 常見錯誤

- **沒有上限地 `stackalloc`**：大小來自使用者輸入或檔案時，可能把堆疊用光，造成無法攔截的 `StackOverflowException`。一定要設上限，超過就改用陣列或 `ArrayPool`。
- **在迴圈裡 `stackalloc`**：每圈都在堆疊上多配置一塊，直到方法結束才釋放。移到迴圈外。
- **回傳指向 `stackalloc` 空間的 Span**：方法結束後那塊空間就無效了，編譯器會擋下（CS8352）。
- **想把 `Span<T>` 存進類別欄位或跨 `await` 使用**：編譯器會擋下（CS8345、CS4007）。改用 `Memory<T>` 或一般陣列。
- **以為 `ArrayPool.Rent(n)` 回傳的陣列長度剛好是 n**：可能更長；用 `rented.Length` 當資料長度會讀到多餘或殘留的資料。
- **`Return` 之後還繼續用租來的陣列**：那個陣列可能已經被別的程式碼租走，資料會互相覆蓋。
- **到處改寫成 Span 卻沒有量測**：程式變得難讀，卻不一定變快。先用 BenchmarkDotNet 或效能分析工具找到真正的瓶頸，步驟見[第 37 章](../37-performance-and-memory/README.zh-TW.md)。

### 資料來源與延伸閱讀

- [Microsoft Learn：減少記憶體配置（效能工程）](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/performance/)（這一章的主要來源）
- [Microsoft Learn：ref 結構類型](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/builtin-types/ref-struct)
- [Microsoft Learn：stackalloc 運算式](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/stackalloc)（堆疊有限、設定上限、內容未定義）
- [Microsoft Learn：記憶體與 Span 相關類型](https://learn.microsoft.com/zh-tw/dotnet/standard/memory-and-spans/)
- [Microsoft Learn：Memory<T> 與 Span<T> 使用方針](https://learn.microsoft.com/zh-tw/dotnet/standard/memory-and-spans/memory-t-usage-guidelines)
- [Microsoft Learn：減少記憶體配置的 ref 安全性實作](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/performance/ref-tutorial)
- [Microsoft Learn：Span<T> 結構](https://learn.microsoft.com/zh-tw/dotnet/api/system.span-1)
- [Microsoft Learn：MemoryExtensions 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.memoryextensions)
- [Microsoft Learn：ArrayPool<T> 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.buffers.arraypool-1)（`Rent` 回傳「至少」要求長度的陣列）
- [Microsoft Learn：ArrayPool<T>.Return 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.buffers.arraypool-1.return)（歸還後不能再使用、`clearArray`）
- [Microsoft Learn：StackOverflowException 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.stackoverflowexception)（無法用 `try`／`catch` 攔截）
- [Microsoft Learn：記憶體回收的基本概念](https://learn.microsoft.com/zh-tw/dotnet/standard/garbage-collection/fundamentals)

以上連結皆於 2026-12-21 實際開啟確認。編譯錯誤 CS8345、CS8175、CS0029、CS4007、CS8352、CS9244 在 repo 外的暫存專案實際編譯確認過。這一章的效能數據出自本 repo 的 [BenchmarkDotNet 報告](../../benchmarks/36-span-benchmarks/README.zh-TW.md)，量測環境記錄在報告開頭。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 07-advanced-topics/36-span-and-stackalloc
dotnet run
```

---

[← 上一章](../35-native-interop/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../37-performance-and-memory/README.zh-TW.md)
