# Chapter 36: Span<T>, ref struct and stackalloc

English ｜ [繁體中文](README.zh-TW.md)

When you cut up a string or work on part of an array, the most obvious code often allocates a pile of new strings and arrays that the garbage collector (GC) then has to clean up. `Span<T>` lets a program work directly on a piece of existing memory, without copying it first. Together with `stackalloc` and `ArrayPool<T>`, it lets you allocate less memory, or none at all, when you need temporary space. This note covers these tools from the Microsoft Learn "Performance engineering" section and measures the difference with BenchmarkDotNet.

Background: [Chapter 6 Arrays and lists](../../01-get-started/06-arrays-and-lists/README.md), [Chapter 7 Classes and objects (value and reference types)](../../02-fundamentals/07-classes-and-objects/README.md), [Chapter 22 C# 7–10](../../03-whats-new/22-csharp-versions-7-to-10/README.md) (`ref struct` in C# 7.2), [Chapter 34 Garbage collection](../34-garbage-collection/README.md) (the managed heap, the LOH, and the cost of allocation).

### At a glance

- `Span<T>` is a "window" onto contiguous memory: it can point to an array, `stackalloc` space or native memory, and slicing it copies nothing
- `ReadOnlySpan<char>` slices strings without creating new strings; `MemoryExtensions` provides Span versions of `Split`, `IndexOf`, `Trim` and more
- `stackalloc` allocates temporary space on the stack, released when the method ends and never touched by the GC; use it only for small buffers, with a size limit
- A `ref struct` can only live on the stack: it can't be boxed, can't be a field of a class, can't be captured by a lambda and can't cross an `await`
- `ArrayPool<T>` replaces allocating with renting: the array from `Rent` may be larger than requested, and you must always `Return` it
- Use `Span<T>` for synchronous APIs; switch to `Memory<T>` when the data must be stored or cross an `await`
- Measure before optimizing: this style is harder to read, so use it only where measurements show a bottleneck

### Concepts

**Analogy:** an ordinary `Substring` or `Split` is like photocopying a passage from a book before reading it, and every copy is another sheet of paper to recycle. `Span<T>` is like laying a transparent ruler over that passage and reading the book itself. `stackalloc` is a sticky note on your desk that you toss when you're done, with no trip to the recycling center. `ArrayPool<T>` is a library loan: you have to give the book back, and the copy you get may be thicker than the one you asked for.

#### Span<T>: slicing without copying

Section 1 of the example uses `scores.AsSpan(1, 3)` to get a Span over the middle 3 elements of an array. The Span holds no data of its own; it only remembers where it starts and how long it is, so `middle[0] = 100` changes the original array. A `Span<T>` can point to a managed array, stack memory from `stackalloc`, or native memory, and it's used the same way in every case.

#### ReadOnlySpan<char>: slicing strings without new strings

Strings can't be modified, so slicing a string gives a `ReadOnlySpan<char>`. Section 2 of the example compares two ways to add up comma-separated numbers:

- `string.Split(',')` allocates an array, and every piece in it is a new `string`.
- `ReadOnlySpan<char>`'s `Split(',')` only returns a `Range` for each piece. `text[part]` then gives a Span over that piece for `int.Parse`, and the whole process creates no strings.

The range operator works on Spans too: `line[..4]` is still a Span. Call `ToString()` only when you really need a string.

#### stackalloc: temporary space on the stack

`stackalloc int[5]` allocates 5 `int`s on the current method's stack. Assigned to a `Span<int>`, it can be used safely and is released automatically when the method ends, with no GC involved at all. The official docs warn:

- Stack space is limited. Allocating too much throws a `StackOverflowException`, which can't be caught, so the process ends.
- When the size isn't fixed, set a limit: use `stackalloc` below it and an ordinary array above it. The example's `Repeat` does this with `count <= MaxStackChars ? stackalloc char[count] : new char[count]`, so 5 characters go on the stack and 500 go on the heap.
- Don't `stackalloc` inside a loop. Allocate once outside the loop and reuse the buffer inside it.
- The content of newly allocated memory is undefined, so fill in the values yourself before using it.

#### ref struct: types that live only on the stack

`Span<T>` is itself a `ref struct`. Because it may point to stack memory, the compiler has to guarantee that it never outlives that memory, so a `ref struct` comes with a set of restrictions:

- It can't be a field of a class or an ordinary struct (CS8345), because those objects may live on the heap.
- It can't be captured by a lambda or local function (CS8175).
- It can't be converted to `object` or another reference type, which would box it (CS0029).
- It can be used in an `async` method, but not across an `await` (CS4007).
- A method can't return a Span over its own `stackalloc` space (CS8352), because that space is gone when the method ends.
- It can't be an ordinary generic type argument, as in `List<Span<int>>` (CS9244); a type parameter marked `allows ref struct` is the exception, see [Chapter 31](../31-generics-in-depth/README.md).

Section 4 of the example defines its own `ref struct FieldReader`. Only because it is a `ref struct` can it store a `ReadOnlySpan<char>` as a field and read one field at a time without creating any strings.

#### ArrayPool<T>: borrowing arrays

When the space you need is too large for `stackalloc`, or it has to be stored in a field or cross an `await`, and you still want to avoid allocating a new array every time, rent one from `ArrayPool<T>.Shared`. Keep in mind:

- `Rent(100)` returns an array of "at least" 100 elements, possibly longer, so keep track of the length you actually use, usually as `rented.AsSpan(0, size)`.
- Use `try`/`finally` to make sure you always `Return` it, exactly once. After returning it, don't touch the array again, because it may already be lent to someone else; the official docs call returning twice or using the array after returning it a high-severity security issue.
- `Return` doesn't clear the contents by default (`clearArray` defaults to `false`), so a rented array may still hold the previous user's data.

#### Span<T> vs Memory<T>

`Span<T>` is a `ref struct`, so it can't be stored in a class field or cross an `await`. Use `Memory<T>` for those cases: it's an ordinary struct that can be stored, and you get a Span from `.Span` when you need to read or write (for `MemoryPool<T>` and who must return the memory, see [Chapter 37](../37-performance-and-memory/README.md)). Rule #1 of the official usage guidelines is: for a synchronous API, use `Span<T>` instead of `Memory<T>` as the parameter.

#### Results measured with BenchmarkDotNet

Measured on an Intel Core i7-12700, Windows 11, .NET 11.0.1; see the [benchmark project](../../benchmarks/36-span-benchmarks/README.md) for the full reports.

Adding up a line of 100 comma-separated numbers:

| Approach | Mean | Ratio | Allocated per call |
| --- | ---: | ---: | ---: |
| `string.Split`, then `int.Parse` | 1,184.3 ns | 1.00 | 3,952 B |
| `ReadOnlySpan<char>.Split`, then `int.Parse` | 762.5 ns | 0.65 | 0 |

Getting a temporary buffer, filling it and reading one value, with `new byte[]` as the baseline:

| Approach | 64 bytes | Ratio | 1024 bytes | Ratio | Allocated per call |
| --- | ---: | ---: | ---: | ---: | ---: |
| `new byte[size]` | 5.42 ns | 1.00 | 47.72 ns | 1.00 | 88 B / 1,048 B |
| `stackalloc byte[size]` | 2.73 ns | 0.50 | 27.11 ns | 0.57 | 0 |
| `ArrayPool<byte>.Shared.Rent` | 10.62 ns | 1.96 | 20.27 ns | 0.43 | 0 |

What the tables show:

- Slicing the string with Span takes about a third less time and allocates nothing; fewer allocations also mean less work for the GC.
- `stackalloc` beats `new` at both sizes and allocates nothing.
- At 64 bytes `ArrayPool` is almost twice as slow as `new`, because renting and returning have a cost of their own; at 1024 bytes it is the fastest option. Use `stackalloc` for small temporary buffers, and consider `ArrayPool` for large or variable-size ones.
- These are nanosecond-level numbers; they matter only in code that runs many times per second.

### Example code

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

The output, in order:

- **Section 1**: `Span 長度 3，陣列變成：90, 100, 70, 60, 95`; the Span changed the original array.
- **Section 2**: both sums are `180`; the year is `2026` and the last piece is `35`.
- **Section 3**: the squares `1, 4, 9, 16, 25`; 5 `*` characters are on the stack and 500 `-` characters are on the heap.
- **Section 4**: the three fields "小明", "25" and "台北", each of length 2.
- **Section 5**: asking `ArrayPool` for 100 bytes returns an array of at least 100: `True`.

### Common mistakes

- **`stackalloc` with no limit**: when the size comes from user input or a file, it can exhaust the stack and cause a `StackOverflowException` that can't be caught. Always set a limit, and use an array or `ArrayPool` above it.
- **`stackalloc` inside a loop**: each iteration allocates another block on the stack, and none of them is released until the method ends. Move it outside the loop.
- **Returning a Span over `stackalloc` space**: that space is invalid once the method ends, and the compiler rejects it (CS8352).
- **Storing a `Span<T>` in a class field or using it across `await`**: the compiler rejects both (CS8345, CS4007). Use `Memory<T>` or an ordinary array instead.
- **Assuming `ArrayPool.Rent(n)` returns exactly n elements**: it may be longer; using `rented.Length` as the data length reads extra or leftover data.
- **Using a rented array after `Return`**: another piece of code may have rented it already, and the two will overwrite each other's data.
- **Rewriting everything with Span without measuring**: the code gets harder to read and isn't necessarily faster. Find the real bottleneck first with BenchmarkDotNet or a profiler; [Chapter 37](../37-performance-and-memory/README.md) shows the steps.

### Sources and further reading

- [Microsoft Learn: Reduce memory allocations (performance engineering)](https://learn.microsoft.com/dotnet/csharp/advanced-topics/performance/) (the main source for this note)
- [Microsoft Learn: ref structure types](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/ref-struct)
- [Microsoft Learn: stackalloc expression](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/stackalloc) (limited stack, setting a limit, undefined content)
- [Microsoft Learn: Memory- and span-related types](https://learn.microsoft.com/dotnet/standard/memory-and-spans/)
- [Microsoft Learn: Memory<T> and Span<T> usage guidelines](https://learn.microsoft.com/dotnet/standard/memory-and-spans/memory-t-usage-guidelines)
- [Microsoft Learn: Reduce memory allocations using ref safety](https://learn.microsoft.com/dotnet/csharp/advanced-topics/performance/ref-tutorial)
- [Microsoft Learn: Span<T> struct](https://learn.microsoft.com/dotnet/api/system.span-1)
- [Microsoft Learn: MemoryExtensions class](https://learn.microsoft.com/dotnet/api/system.memoryextensions)
- [Microsoft Learn: ArrayPool<T> class](https://learn.microsoft.com/dotnet/api/system.buffers.arraypool-1) (`Rent` returns an array of "at least" the requested length)
- [Microsoft Learn: ArrayPool<T>.Return method](https://learn.microsoft.com/dotnet/api/system.buffers.arraypool-1.return) (no use after returning, `clearArray`)
- [Microsoft Learn: StackOverflowException class](https://learn.microsoft.com/dotnet/api/system.stackoverflowexception) (can't be caught with `try`/`catch`)
- [Microsoft Learn: Fundamentals of garbage collection](https://learn.microsoft.com/dotnet/standard/garbage-collection/fundamentals)

All links were opened and checked on 2026-12-21. Compile errors CS8345, CS8175, CS0029, CS4007, CS8352 and CS9244 were confirmed by compiling a scratch project outside the repository. The performance figures in this note come from this repository's [BenchmarkDotNet reports](../../benchmarks/36-span-benchmarks/README.md), which record the machine they were measured on.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 07-advanced-topics/36-span-and-stackalloc
dotnet run
```

---

[← Previous](../35-native-interop/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../37-performance-and-memory/README.md)
