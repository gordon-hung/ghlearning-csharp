# Chapter 34: Garbage collection: the managed heap, generations, LOH/POH, and the dispose pattern

English ｜ [繁體中文](README.zh-TW.md)

After writing `new` in C#, you never write "free this memory," because the .NET garbage collector (GC) automatically finds objects that are no longer used and reclaims their memory. This chapter explains how the GC allocates and reclaims memory, what generations and the large object heap are, how workstation and server GC differ, how to release native resources the GC can't manage with the dispose pattern and `SafeHandle`, and finally how to observe the GC. Garbage collection isn't part of the C# documentation's table of contents; it lives in the [Garbage collection](https://learn.microsoft.com/dotnet/standard/garbage-collection/) section of the .NET fundamentals documentation.

Background: [Chapter 7 Classes and objects](../../02-fundamentals/07-classes-and-objects/README.md) (value types and reference types), [Chapter 20 Exception handling](../../02-fundamentals/20-exception-handling/README.md) (`using` and `IDisposable`).

### At a glance

- **The managed heap**: objects of reference types are allocated on the managed heap; allocating just moves a pointer forward, almost as fast as allocating on the stack. The GC starts from the roots (static fields, local variables, GC handles, and so on); any object it can't reach is garbage, and after a collection the live objects are compacted together
- **Generations**: new objects start in generation 0, move to generation 1 after surviving one collection, and to generation 2 after surviving another. Most objects die in generation 0, so the GC usually collects only generation 0, which is cheap and fast
- **LOH and POH**: objects of 85,000 bytes or more go on the large object heap (LOH), which is collected only together with generation 2 and normally isn't compacted; `GC.AllocateArray(..., pinned: true)` allocates on the pinned object heap (POH), whose objects are never moved
- **Kinds of GC**: workstation GC is the default for ordinary apps; server GC has one heap per logical CPU and collects with several threads at once, giving high throughput at a high resource cost; background GC (on by default) lets the program keep running during generation 2 collections
- **Native resources**: the GC only manages managed memory; native resources such as file handles must be released with `Dispose`. Wrap them in a `SafeHandle` rather than writing your own finalizer, and use `using` to make sure `Dispose` is always called
- **Tools to use sparingly**: you almost never need to call `GC.Collect`; `GC.KeepAlive` keeps an object alive at least until a given line; a weak reference lets you "use the object if it's still there, rebuild it if it was collected"
- **Observation**: in code, use `GC.CollectionCount`, `GC.GetGCMemoryInfo`, and `GC.GetTotalAllocatedBytes`; from outside, use `dotnet-counters`

### Concepts

**Analogy:** the managed heap is like a long table in a cafeteria. New guests (new objects) always sit down at the end of the table, so seating them is fast. A cleaner (the GC) comes by every now and then, sees which seats nobody is using anymore (no variable refers to them), clears them, and asks the guests still eating to move up so the empty seats end up at the far end. Guests who just sat down usually finish quickly and leave, so the cleaner most often checks only the new section by the door (generation 0); guests who stay a long time move to the inner section (generation 2) and are rarely disturbed. Guests with big luggage (large objects) sit in a separate area (the LOH), because moving them is too much work, so they are never asked to move. As for umbrellas the guests borrowed (native resources), the cleaner doesn't return them; the guests have to return them themselves (`Dispose`).

#### The managed heap and allocation

When a process starts, the runtime reserves a contiguous region of address space called the managed heap. Every object of a reference type is allocated there: the heap keeps a pointer to where the next object goes, and allocating a new object just adds to that pointer, which the official docs describe as almost as fast as allocating from the stack.

Section 1 of the example measures allocations with `GC.GetAllocatedBytesForCurrentThread()` (x64):

| Code | Allocated | Why |
| --- | --- | --- |
| `new PointClass(1, 2)` (a class with two `int`s) | 24 bytes | 16 bytes of object header and type information, plus 8 bytes for the two `int`s |
| `new PointStruct(1, 2)` (a struct with two `int`s) | 0 bytes | the struct's value lives directly in the variable; this local variable needs no heap |
| `new int[10]` | 64 bytes | array header and length, plus 40 bytes of elements |

A struct isn't "always on the stack": it lives wherever its variable lives, so as a field of a class or an array element it is on the heap too, and converting it to `object` (boxing) allocates. [Chapter 36](../36-span-and-stackalloc/README.md)'s `stackalloc` and `Span<T>` use exactly this to avoid heap allocations.

**When collections happen and how the GC decides what is alive:** a collection happens when generation 0 allocations pass a threshold (which is tuned dynamically as the program runs), when the system is low on memory, or when `GC.Collect` is called. The GC starts from the application's roots, which include static fields, local variables on thread stacks, CPU registers, GC handles, and the finalization queue, and finds every object reachable from them; anything unreachable is garbage. A collection has three phases: marking live objects, updating references to objects that will move, and compacting (moving live objects together and gathering the free space at the end). Before a collection starts, every managed thread except the one that triggered it is suspended.

#### Generations 0, 1, and 2

The GC is built on an observation: new objects usually stop being used quickly, while old objects usually live a long time. So the managed heap is split into three generations that are handled separately:

- **Generation 0**: every newly allocated small object starts here. It is collected most often, and most objects are reclaimed in this generation.
- **Generation 1**: objects that survived one generation 0 collection; a buffer between short-lived and long-lived objects.
- **Generation 2**: objects that survived a generation 1 collection, such as caches or static data used for the whole life of the program. Objects that survive a generation 2 collection stay in generation 2.

Collecting a generation also collects every younger generation, so a generation 2 collection is also called a full GC; that is why the `GC.Collect()` in section 6 of the example raises all three counts by 1. Section 2 uses `GC.GetGeneration` to follow one object: it starts in generation 0, is in generation 1 after `GC.Collect(0)`, in generation 2 after `GC.Collect(1)`, and stays in generation 2 however many times you collect after that (`GC.MaxGeneration` is 2).

#### The large object heap (LOH) and the pinned object heap (POH)

Objects of 85,000 bytes or more (usually arrays) go on the large object heap (LOH). The LOH is sometimes called "generation 3," but logically it is collected together with generation 2, so `GC.GetGeneration` returns 2. Section 3 of the example shows `new byte[84_000]` in generation 0 and `new byte[85_000]` in generation 2.

The LOH differs from the ordinary small object heap in a few ways:

- **No compaction**: moving large objects is too expensive, so the GC just turns dead objects on the LOH into a free list that can be reused (a sweep). If needed, set `GCSettings.LargeObjectHeapCompactionMode` to compact the LOH during the next full blocking collection.
- **Expensive allocation**: .NET guarantees that the memory for every new object is cleared, so the cost of allocating a large object is dominated by clearing memory.
- **Triggers generation 2 collections**: when LOH allocations pass their threshold, the collection triggered is a generation 2 collection. Repeatedly allocating and discarding short-lived large arrays makes the program do frequent full collections. The official recommendation is to pool large objects and reuse them, for example with `ArrayPool<T>` (compared in the benchmarks below).

.NET 5 added the pinned object heap (POH). Arrays allocated with `GC.AllocateArray<T>(length, pinned: true)` go on the POH and are never moved by the GC, which suits buffers whose address you hand to native code for a long time, without pinning them each time with `fixed` as in [Chapter 35](../35-native-interop/README.md). In the example, the array on the POH also reports generation 2. `GC.GetGCMemoryInfo().GenerationInfo` lists five areas in order, Gen0, Gen1, Gen2, LOH, and POH, and the example prints each area's size after the collection.

#### Workstation GC and server GC

| | Workstation GC | Server GC |
| --- | --- | --- |
| Default | the default for standalone apps (console, desktop) | has to be configured; for hosted apps (for example, those hosted by ASP.NET), the host decides |
| Where collection runs | on the user thread that triggered it, at normal priority | on one dedicated thread per logical CPU (highest priority on Windows) |
| Heaps | one | one per logical CPU, collected at the same time |
| Character | small resource use, designed for client apps | faster than workstation GC for the same heap size, high throughput, but resource-intensive |

A machine with only one logical CPU always uses workstation GC. Several processes using server GC on the same machine compete for the CPU; for hundreds of instances, the official docs suggest workstation GC with background GC turned off. Starting with .NET 9, server GC enables DATAS (Dynamic adaptation to application sizes) by default, which adjusts the heap size to the amount of long-lived data the app has.

**Background GC**: generation 2 collections take longer, so background GC runs them on a dedicated background thread while the program keeps running, and can still squeeze in generation 0 and 1 collections when needed (those are called foreground collections, and they suspend all managed threads). Background GC applies only to generation 2, is on by default, and works with both workstation and server GC; it replaced the "concurrent GC" of early .NET Framework.

**How to configure it**: add `<ServerGarbageCollection>true</ServerGarbageCollection>` to the `.csproj` to switch to server GC, and `<ConcurrentGarbageCollection>false</ConcurrentGarbageCollection>` to turn off background GC; you can also use `System.GC.Server` and `System.GC.Concurrent` in `runtimeconfig.json`, or the environment variables `DOTNET_gcServer` and `DOTNET_gcConcurrent`. Section 4 of the example prints the current settings: by default `IsServerGC = False` and `LatencyMode = Interactive` (background GC on); running with `DOTNET_gcServer=1` gives `IsServerGC = True`, and with `DOTNET_gcConcurrent=0` `LatencyMode` becomes `Batch` (background GC off).

#### Finalizers and the dispose pattern

The GC only manages managed memory. For native resources such as file handles, window handles, network connections, or memory allocated with `Marshal.AllocHGlobal`, the GC knows when the object wrapping the resource dies, but not how to release the resource itself. There are two ways to release a native resource:

- **`Dispose` (deterministic release)**: the user calls it when done, and the resource is returned immediately. With a `using` statement or `using` declaration, it is always called when the scope ends, even if an exception is thrown along the way (see [Chapter 20](../../02-fundamentals/20-exception-handling/README.md)).
- **A finalizer (the fallback)**: declared in C# as `~ClassName()`. If the user forgets `Dispose`, the GC notices the object is dead and hands it to the finalizer thread to run its finalizer. When it runs is undefined, and so is the order; and according to the official docs, an object with a finalizer needs at least two garbage collections before its memory is reclaimed: the first collection finds it dead and queues its finalizer, and only a later collection actually reclaims it. Starting with .NET 5, finalizers that haven't run yet are not run when the app terminates either.

Section 5 of the example shows this in practice:

- Object A, never disposed, is released by its finalizer after one collection. At that point the short weak reference is already dead (`False`), but the long weak reference that tracks resurrection can still reach it (`True`), because its memory hasn't been reclaimed yet; only after one more collection does the long weak reference die too. That is "at least two collections."
- Object B, wrapped in `using`, is released by `Dispose` when the scope ends. `Dispose` calls `GC.SuppressFinalize(this)`, so later collections don't run its finalizer again, and the output shows "B released by Dispose" only once.

**The standard dispose pattern**:

- `Dispose()` calls `Dispose(true)` and then `GC.SuppressFinalize(this)`.
- A class that isn't `sealed` provides `protected virtual void Dispose(bool disposing)`: `disposing` is `true` when the user called it, so it may release other managed objects; `false` means the finalizer called it, so it may release only native resources, because other managed objects may already have been finalized.
- `Dispose` must be safe to call more than once; calls after the first do nothing.

**Prefer `SafeHandle`**: the official recommendation is to wrap a native resource in a class derived from `SafeHandle` instead of writing a finalizer yourself. `SafeHandle` has its own finalizer and guarantees that `ReleaseHandle` is called only once; a class that owns one just needs to be `sealed`, implement `IDisposable`, and forward `Dispose` to it, with no finalizer at all. .NET ships `SafeFileHandle`, `SafeWaitHandle`, `SafeRegistryHandle`, and others. The example's `NativeMemoryHandle` derives from `SafeHandleZeroOrMinusOneIsInvalid` and wraps memory from `Marshal.AllocHGlobal`: disposing it twice runs `ReleaseHandle` only once, and the one that was never disposed is released by `SafeHandle`'s finalizer after a collection. P/Invoke in [Chapter 35](../35-native-interop/README.md) also recommends passing handles as `SafeHandle`.

#### GC.Collect, GC.KeepAlive, and weak references

- **`GC.Collect`**: forces a collection. The official docs say that in almost all cases you don't need to call it, because the GC picks the best time itself, and inducing collections too often hurts performance. The rare exception is a point where the program has just released a lot of memory (for example, after closing a very large dialog). `GC.Collect(generation, GCCollectionMode.Optimized)` lets the GC decide whether a collection is worth it. This chapter's example calls `GC.Collect` only to demonstrate behavior.
- **`GC.KeepAlive(obj)`**: keeps an object alive at least until the line that calls `KeepAlive`. In JIT-optimized code, an object can be collected after its local variable's last use, even if the method hasn't returned yet. If you hand only a native handle from inside an object to native code and never touch the object again, the object can be finalized while the native code is still using the handle, which releases the handle under it. In section 6 of the example, two methods take `Handle` and then force a collection: in the Release configuration (`dotnet run -c Release`), the object in the method without `KeepAlive` has already been finalized (`True`), while the one with `KeepAlive` hasn't (`False`). The Debug configuration (the default `dotnet run`) doesn't do this optimization, so locals live until the method ends and both print `False`. When you pass a `SafeHandle` to P/Invoke, platform invoke keeps it alive for the duration of the call, so you don't need `KeepAlive` yourself (see the official `SafeHandle` docs).
- **Weak references (`WeakReference<T>`)**: an ordinary reference is a strong reference, and as long as it points to an object, that object won't be collected. A weak reference lets the GC collect the object, but until it does you can get a strong reference back with `TryGetTarget` and keep using it. It suits objects that use a lot of memory but can be rebuilt if collected, such as a large cache. In the example, with a strong reference still around, `TryGetTarget` is `True` after a collection; with only the weak reference left, it is `False`. The official guidance is to avoid weak references to small objects (the weak reference itself is about as big) and not to use them in place of a real caching policy.

#### Observing the GC

In code:

| API | What it returns |
| --- | --- |
| `GC.CollectionCount(generation)` | how many times that generation has been collected since the process started (collecting a higher generation counts for the lower ones too) |
| `GC.GetAllocatedBytesForCurrentThread()`, `GC.GetTotalAllocatedBytes()` | bytes allocated so far by the current thread, or by the whole process |
| `GC.GetGCMemoryInfo()` | information about the latest collection: its number (`Index`), the generation collected, whether it compacted, whether it was a background collection, the heap size, the pause time percentage, and the size of each area |
| `GC.GetTotalPauseDuration()` | the total time the GC has paused the program since it started |
| `GCSettings.IsServerGC`, `GCSettings.LatencyMode` | the kind of GC and the latency mode in use |

Section 7 of the example allocates a million `byte[100]` arrays (about 127 MB); during that time there are about 9 generation 0 collections and no generation 1 or 2 collections, because each array is useless as soon as it is allocated and all of them die in generation 0.

From outside the program, use `dotnet-counters` to watch a running process live (install it with `dotnet tool install --global dotnet-counters`):

```
dotnet-counters monitor --name 34-garbage-collection --counters System.Runtime[dotnet.gc.collections,dotnet.gc.heap.total_allocated,dotnet.gc.last_collection.heap.size]
```

`dotnet.gc.collections` lists collection counts for `gen0`/`gen1`/`gen2`, and `dotnet.gc.last_collection.heap.size` lists the size of `gen0`, `gen1`, `gen2`, `loh`, and `poh`. These `System.Runtime` metrics are available starting with .NET 9; for apps on .NET 8 or earlier, the tool falls back to the older EventCounters (such as `gen-0-gc-count`). `dotnet-counters` is meant for long-running programs such as web services; this chapter's example finishes in under a second, so it wasn't actually observed with the tool. For real output, and for finding what keeps memory alive with `dotnet-gcdump` and `dotnet-dump`, see [Chapter 49](../49-observability/README.md); [Chapter 37](../37-performance-and-memory/README.md) goes all the way from the symptom to the method to change.

#### Results measured with BenchmarkDotNet

The numbers in the [benchmark reports](../../benchmarks/34-gc-benchmarks/README.md) come from an i7-12700 on .NET 11.0.1 and will differ on other machines; compare the ratios rather than the absolute times. The `Gen0`/`Gen1`/`Gen2` columns are the number of collections of that generation per 1,000 calls.

Creating 1,000 objects with two `int`s per call:

| Approach | Mean | Ratio | Allocated | Collections per 1,000 calls |
| --- | ---: | ---: | ---: | --- |
| Struct | 0.38 μs | 0.11 | 0 B | none |
| Class (baseline) | 3.46 μs | 1.00 | 24,000 B | Gen0 1.83 |
| Class with an (empty) finalizer | 90.49 μs | 26.17 | 24,000 B | Gen0 1.83, Gen1 1.71 |

Getting one array per call:

| Approach | Mean | Ratio | Allocated | Collections per 1,000 calls |
| --- | ---: | ---: | ---: | --- |
| `new byte[80_000]` (small object heap, baseline) | 2,481 ns | 1.00 | 80,024 B | Gen0 6.10, Gen1 1.52 |
| `new byte[90_000]` (LOH) | 5,500 ns | 2.24 | 90,042 B | Gen0, Gen1, Gen2 28.56 each |
| Renting 90,000 bytes from `ArrayPool<byte>.Shared` and returning them | 7.1 ns | 0.003 | 0 B | none |

Eight threads each creating 100,000 small objects (18.31 MB allocated per call):

| GC | Mean | Ratio | Collections per 1,000 calls |
| --- | ---: | ---: | --- |
| Workstation GC (baseline) | 1.02 ms | 1.00 | Gen0 1,471.68, Gen1 41.99 |
| Server GC | 1.22 ms | 1.19 | Gen0 406.25 |

How to read them:

- The class and the struct hold the same data, but each class instance needs a 24-byte heap allocation, takes about 9 times as long as the struct, and causes generation 0 collections.
- Adding a finalizer that does nothing keeps the allocation the same but makes it 26 times slower: every object is registered in the finalization queue, and when it dies it first has to wait for its finalizer to run, so it survives the collection and is promoted to generation 1 (the `Gen1` column). That is why you shouldn't write empty finalizers.
- Only 10 KB apart, the 90,000-byte array lands on the LOH, takes 2.2 times as long as the 80,000-byte array, and triggers a generation 2 collection roughly every 35 allocations; the 80,000-byte array causes only a few generation 0 and 1 collections. Reusing one buffer with `ArrayPool<T>` allocates nothing at all.
- Server GC has one heap per CPU and collects far less often (406 versus 1,472), yet in this short benchmark with a tiny heap each call is slightly slower. Server GC pays off for long-running, high-throughput services with large heaps; decide whether to switch by measuring your own workload, not from this number alone.

### Example code

```csharp
using System.Runtime;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

// 1. 受控堆積與配置：參考型別配置在受控堆積上，結構放在變數所在的位置
Console.WriteLine("== 1. 受控堆積與配置 ==");
long before = GC.GetAllocatedBytesForCurrentThread();
Holder.Keep = new PointClass(1, 2);
long classBytes = GC.GetAllocatedBytesForCurrentThread() - before;

before = GC.GetAllocatedBytesForCurrentThread();
PointStruct point = new PointStruct(1, 2);
long structBytes = GC.GetAllocatedBytesForCurrentThread() - before;

before = GC.GetAllocatedBytesForCurrentThread();
Holder.Keep = new int[10];
long arrayBytes = GC.GetAllocatedBytesForCurrentThread() - before;

Console.WriteLine($"new PointClass(1, 2)：配置 {classBytes} bytes");
Console.WriteLine($"new PointStruct(1, 2)：配置 {structBytes} bytes（X = {point.X}）");
Console.WriteLine($"new int[10]：配置 {arrayBytes} bytes");

// 2. 世代：新物件在第 0 代，撐過一次回收就升一代，最多到第 2 代
Console.WriteLine("== 2. 世代 ==");
object survivor = new object();
Console.WriteLine($"GC.MaxGeneration = {GC.MaxGeneration}");
Console.WriteLine($"剛建立：第 {GC.GetGeneration(survivor)} 代");
GC.Collect(0);
Console.WriteLine($"撐過第 0 代回收：第 {GC.GetGeneration(survivor)} 代");
GC.Collect(1);
Console.WriteLine($"再撐過第 1 代回收：第 {GC.GetGeneration(survivor)} 代");
GC.Collect();
Console.WriteLine($"完整回收之後：還是第 {GC.GetGeneration(survivor)} 代");

// 3. 大型物件堆積（LOH）與釘選物件堆積（POH）
Console.WriteLine("== 3. LOH 與 POH ==");
byte[] small = new byte[84_000];
byte[] large = new byte[85_000];
byte[] pinned = GC.AllocateArray<byte>(1_000, pinned: true);
Console.WriteLine($"new byte[84_000]：第 {GC.GetGeneration(small)} 代（小型物件堆積）");
Console.WriteLine($"new byte[85_000]：第 {GC.GetGeneration(large)} 代（LOH，跟著第 2 代一起回收）");
Console.WriteLine($"GC.AllocateArray(pinned: true)：第 {GC.GetGeneration(pinned)} 代（POH）");
GC.Collect();
GCMemoryInfo heapInfo = GC.GetGCMemoryInfo();
string[] heapNames = ["Gen0", "Gen1", "Gen2", "LOH", "POH"];
for (int i = 0; i < heapInfo.GenerationInfo.Length; i++)
{
    Console.WriteLine($"  {heapNames[i],-4} 回收後大小：{heapInfo.GenerationInfo[i].SizeAfterBytes:N0} bytes");
}
GC.KeepAlive(small);
GC.KeepAlive(large);
GC.KeepAlive(pinned);

// 4. GC 的種類：工作站或伺服器、是否使用背景 GC
Console.WriteLine("== 4. 工作站與伺服器 GC、背景 GC ==");
Console.WriteLine($"GCSettings.IsServerGC = {GCSettings.IsServerGC}");
Console.WriteLine($"GCSettings.LatencyMode = {GCSettings.LatencyMode}（Interactive 表示啟用背景 GC，Batch 表示關閉）");

// 5. finalizer 與 Dispose 模式
Console.WriteLine("== 5. finalizer、Dispose 與 SafeHandle ==");
Log.Lines.Clear();
(WeakReference shortRef, WeakReference longRef) = CreateForgottenResource();
GC.Collect();
GC.WaitForPendingFinalizers();
Console.WriteLine($"忘了 Dispose，回收一次之後：{string.Join("、", Log.Lines)}");
Console.WriteLine($"  短弱參考還活著嗎？{shortRef.IsAlive}；長弱參考（追蹤復活）還活著嗎？{longRef.IsAlive}");
GC.Collect();
Console.WriteLine($"  再回收一次之後，長弱參考還活著嗎？{longRef.IsAlive}");

Log.Lines.Clear();
using (FinalizableResource resource = new FinalizableResource("B"))
{
    Log.Lines.Add("使用 B");
}
GC.Collect();
GC.WaitForPendingFinalizers();
Console.WriteLine($"用 using 包起來：{string.Join("、", Log.Lines)}");

Log.Lines.Clear();
NativeBuffer buffer = new NativeBuffer(64);
buffer.Dispose();
buffer.Dispose();
Console.WriteLine($"SafeHandle 包裝的原生記憶體，Dispose 兩次：{string.Join("、", Log.Lines)}，IsClosed = {buffer.IsClosed}");

Log.Lines.Clear();
CreateForgottenBuffer();
GC.Collect();
GC.WaitForPendingFinalizers();
Console.WriteLine($"SafeHandle 忘了 Dispose，回收之後：{string.Join("、", Log.Lines)}");

// 6. GC.Collect、GC.KeepAlive 與弱參考
Console.WriteLine("== 6. GC.Collect、KeepAlive 與弱參考 ==");
int gen0 = GC.CollectionCount(0), gen1 = GC.CollectionCount(1), gen2 = GC.CollectionCount(2);
GC.Collect();
Console.WriteLine($"GC.Collect() 一次：Gen0 +{GC.CollectionCount(0) - gen0}，Gen1 +{GC.CollectionCount(1) - gen1}，Gen2 +{GC.CollectionCount(2) - gen2}");

byte[] strong = new byte[1_000];
WeakReference<byte[]> withStrong = new WeakReference<byte[]>(strong);
WeakReference<byte[]> weakOnly = CreateWeakOnly();
GC.Collect();
Console.WriteLine($"還有強參考時，回收之後弱參考取得到嗎？{withStrong.TryGetTarget(out _)}");
Console.WriteLine($"只剩弱參考時，回收之後弱參考取得到嗎？{weakOnly.TryGetTarget(out _)}");
GC.KeepAlive(strong);

Console.WriteLine($"方法還沒結束，物件就被 finalize 了嗎？沒有 KeepAlive：{FinalizedWithoutKeepAlive()}，有 KeepAlive：{FinalizedWithKeepAlive()}");

// 7. 觀察 GC：計數、配置量、暫停時間與最近一次回收的資訊
Console.WriteLine("== 7. 觀察 GC ==");
gen0 = GC.CollectionCount(0);
gen1 = GC.CollectionCount(1);
gen2 = GC.CollectionCount(2);
long allocatedBefore = GC.GetTotalAllocatedBytes();
for (int i = 0; i < 1_000_000; i++)
{
    Holder.Keep = new byte[100];
}
Console.WriteLine($"配置 100 萬個 byte[100]：約 {(GC.GetTotalAllocatedBytes() - allocatedBefore) / 1_000_000} MB");
Console.WriteLine($"期間的回收次數：Gen0 +{GC.CollectionCount(0) - gen0}，Gen1 +{GC.CollectionCount(1) - gen1}，Gen2 +{GC.CollectionCount(2) - gen2}");
GCMemoryInfo last = GC.GetGCMemoryInfo();
Console.WriteLine($"最近一次回收：第 {last.Index} 次，第 {last.Generation} 代，壓縮 = {last.Compacted}，背景 = {last.Concurrent}");
Console.WriteLine($"受控堆積大小 {last.HeapSizeBytes / 1024:N0} KB，暫停時間佔 {last.PauseTimePercentage:0.##}%");
Console.WriteLine($"程式啟動以來 GC 暫停的總時間：{GC.GetTotalPauseDuration().TotalMilliseconds:0.##} ms");

// 建立一個沒有 Dispose 的物件，回傳指向它的短弱參考與長弱參考
[MethodImpl(MethodImplOptions.NoInlining)]
static (WeakReference, WeakReference) CreateForgottenResource()
{
    FinalizableResource resource = new FinalizableResource("A");
    return (new WeakReference(resource), new WeakReference(resource, trackResurrection: true));
}

[MethodImpl(MethodImplOptions.NoInlining)]
static void CreateForgottenBuffer()
{
    _ = new NativeBuffer(32);
}

// 建立物件後只留下弱參考，沒有任何變數指向它
[MethodImpl(MethodImplOptions.NoInlining)]
static WeakReference<byte[]> CreateWeakOnly() => new WeakReference<byte[]>(new byte[1_000]);

// 取出原生資源的 handle 之後就不再碰物件本身；最佳化過的程式碼裡，GC 可能在方法結束前就認定物件沒用了
[MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.AggressiveOptimization)]
static bool FinalizedWithoutKeepAlive()
{
    StrongBox<bool> finalized = new StrongBox<bool>();
    FinalizableResource resource = new FinalizableResource("C") { OnFinalized = () => finalized.Value = true };
    IntPtr handle = resource.Handle;
    GC.Collect();
    GC.WaitForPendingFinalizers();
    return finalized.Value && handle != IntPtr.Zero;   // 這時還在使用 handle，假裝原生程式碼還在用它
}

[MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.AggressiveOptimization)]
static bool FinalizedWithKeepAlive()
{
    StrongBox<bool> finalized = new StrongBox<bool>();
    FinalizableResource resource = new FinalizableResource("D") { OnFinalized = () => finalized.Value = true };
    IntPtr handle = resource.Handle;
    GC.Collect();
    GC.WaitForPendingFinalizers();
    bool result = finalized.Value && handle != IntPtr.Zero;
    GC.KeepAlive(resource);   // 讓 resource 至少活到這一行
    return result;
}

static class Holder
{
    public static object? Keep;
}

static class Log
{
    public static readonly List<string> Lines = [];
}

class PointClass(int x, int y)
{
    public int X = x;
    public int Y = y;
}

struct PointStruct(int x, int y)
{
    public int X = x;
    public int Y = y;
}

// 示範用：直接持有原生資源、自己寫 finalizer 的類別（實務上優先改用 SafeHandle）
// 為了讓輸出看得到 finalizer 有沒有執行，才在 finalizer 裡寫 Log、呼叫委派；實務上 finalizer 只該釋放原生資源
class FinalizableResource : IDisposable
{
    private readonly string _name;
    private bool _disposed;

    public FinalizableResource(string name)
    {
        _name = name;
        Handle = new IntPtr(42);
    }

    public IntPtr Handle { get; }

    public Action? OnFinalized { get; set; }

    ~FinalizableResource()
    {
        Dispose(disposing: false);
        OnFinalized?.Invoke();
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;
        if (OnFinalized is null)
        {
            Log.Lines.Add(disposing ? $"{_name} 由 Dispose 釋放" : $"{_name} 由 finalizer 釋放");
        }
    }
}

// 用 SafeHandle 包裝 Marshal.AllocHGlobal 配置的原生記憶體
sealed class NativeMemoryHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    public NativeMemoryHandle(int size) : base(ownsHandle: true)
    {
        SetHandle(Marshal.AllocHGlobal(size));
    }

    protected override bool ReleaseHandle()
    {
        Marshal.FreeHGlobal(handle);
        Log.Lines.Add("ReleaseHandle 釋放原生記憶體");
        return true;
    }
}

// 擁有 SafeHandle 的類別：sealed、不需要自己寫 finalizer，Dispose 只要轉交給 SafeHandle
sealed class NativeBuffer : IDisposable
{
    private readonly NativeMemoryHandle _handle;

    public NativeBuffer(int size)
    {
        _handle = new NativeMemoryHandle(size);
    }

    public bool IsClosed => _handle.IsClosed;

    public void Dispose() => _handle.Dispose();
}
```

The output, section by section (the sizes, counts, and times in sections 3 and 7 vary between runs and machines):

- **Section 1**: the class allocates 24 bytes, the struct 0 bytes, and `int[10]` 64 bytes.
- **Section 2**: `GC.MaxGeneration = 2`; the object is in generation 0, then 1, then 2, and stays in generation 2 after a full collection.
- **Section 3**: `byte[84_000]` is in generation 0, `byte[85_000]` and the array on the POH are in generation 2, followed by the sizes of Gen0, Gen1, Gen2, LOH, and POH after a collection; the roughly 85 KB on the LOH is that `byte[85_000]`.
- **Section 4**: `IsServerGC = False`, `LatencyMode = Interactive`.
- **Section 5**: "A released by its finalizer", the short weak reference is `False` and the long one `True`, and after another collection the long one is `False`; "using B, B released by Dispose"; the `SafeHandle` prints "ReleaseHandle freed native memory" only once in both cases, with `IsClosed = True`.
- **Section 6**: `GC.Collect()` raises Gen0, Gen1, and Gen2 by 1 each; the weak reference is `True` with a strong reference and `False` without; the `KeepAlive` line prints `False`, `False` in Debug and `True`, `False` in Release.
- **Section 7**: about 127 MB allocated; the collection counts, the latest collection's details, and the pause times differ on every run.

(The example's output text is in Traditional Chinese; the quotes above are translations.)

### Common mistakes

- **Forgetting `Dispose` and expecting the GC to handle it**: the GC never calls `Dispose`; it only runs the finalizer much later (or never). Always put objects that implement `IDisposable`, such as files, connections, and `ThreadLocal<T>` (see [Chapter 41](../41-lazy-and-thread-local/README.md)), in `using`. `HttpClient` is the exception: don't create and dispose one per request; see [Chapter 47](../47-ihttpclientfactory/README.md).
- **Writing your own finalizer around a native resource**: it's easy to get wrong, and the object has to survive an extra collection. Use `SafeHandle` instead. A class that holds only managed resources needs no finalizer at all.
- **Writing an empty finalizer**: every object with a finalizer is registered in the finalization queue, so an empty finalizer just slows down allocation and collection for nothing (see the benchmarks below).
- **Touching other managed objects in a finalizer**: they may already have been finalized. A finalizer (`Dispose(false)`) should release only native resources.
- **Calling `GC.Collect()` all over the program**: it defeats the GC's self-tuning and promotes short-lived objects to older generations early. To find out how much memory is in use, use `GC.GetGCMemoryInfo` or `dotnet-counters`, not forced collections.
- **Repeatedly allocating and discarding large arrays**: every array of 85,000 bytes or more lands on the LOH and triggers generation 2 collections. Reuse buffers, or use `ArrayPool<T>` (see [Chapter 36](../36-span-and-stackalloc/README.md)).
- **Assuming an object lives until the method returns**: in the Release configuration, an object can be collected right after its last use. When you hand out only a native handle, use `SafeHandle` or `GC.KeepAlive`.
- **"Memory leaks" from static collections or events you never unsubscribe from**: the GC only reclaims unreachable objects; an object referenced by a static field, a cache, or an event subscription is always reachable and so is never collected. For how to unsubscribe from events, see [Chapter 29](../../06-csharp-concepts/29-delegates-and-events/README.md).

### Sources and further reading

- [Microsoft Learn: Garbage collection](https://learn.microsoft.com/dotnet/standard/garbage-collection/)
- [Microsoft Learn: Fundamentals of garbage collection](https://learn.microsoft.com/dotnet/standard/garbage-collection/fundamentals) (the managed heap, roots, generations, the phases of a collection; the main source for this chapter)
- [Microsoft Learn: The large object heap on Windows systems](https://learn.microsoft.com/dotnet/standard/garbage-collection/large-object-heap) (the 85,000-byte threshold, no compaction, performance implications)
- [Microsoft Learn: Workstation and server garbage collection](https://learn.microsoft.com/dotnet/standard/garbage-collection/workstation-server-gc)
- [Microsoft Learn: Background garbage collection](https://learn.microsoft.com/dotnet/standard/garbage-collection/background-gc)
- [Microsoft Learn: Runtime configuration options for garbage collection](https://learn.microsoft.com/dotnet/core/runtime-config/garbage-collector) (`System.GC.Server`, `System.GC.Concurrent`, the matching MSBuild properties and environment variables, DATAS)
- [Microsoft Learn: GCLatencyMode enum](https://learn.microsoft.com/dotnet/api/system.runtime.gclatencymode)
- [Microsoft Learn: Implement a Dispose method](https://learn.microsoft.com/dotnet/standard/garbage-collection/implementing-dispose) (the dispose pattern, `SafeHandle`)
- [Microsoft Learn: SafeHandle class](https://learn.microsoft.com/dotnet/api/system.runtime.interopservices.safehandle) (keeping handles from being reclaimed early during platform invoke)
- [Microsoft Learn: Object.Finalize method](https://learn.microsoft.com/dotnet/api/system.object.finalize) (the finalization queue, at least two collections, the `SafeHandle` alternative)
- [Microsoft Learn: Finalizers (C# Programming Guide)](https://learn.microsoft.com/dotnet/csharp/programming-guide/classes-and-structs/finalizers) (don't write empty finalizers; .NET 5 and later don't run finalizers at termination)
- [Microsoft Learn: Induced collections](https://learn.microsoft.com/dotnet/standard/garbage-collection/induced) (`GC.Collect` and `GCCollectionMode`)
- [Microsoft Learn: GC.KeepAlive method](https://learn.microsoft.com/dotnet/api/system.gc.keepalive)
- [Microsoft Learn: Weak references](https://learn.microsoft.com/dotnet/standard/garbage-collection/weak-references)
- [Microsoft Learn: GC.AllocateArray method](https://learn.microsoft.com/dotnet/api/system.gc.allocatearray)
- [Microsoft Learn: .NET runtime metrics](https://learn.microsoft.com/dotnet/core/diagnostics/built-in-metrics-runtime) (`dotnet.gc.collections` and the size of each area, including the POH)
- [Microsoft Learn: Investigate performance counters (dotnet-counters)](https://learn.microsoft.com/dotnet/core/diagnostics/dotnet-counters)

All links were opened and checked on 2026-12-21. The allocation sizes, generations, finalizer and weak reference behavior in the example, and the effect of `DOTNET_gcServer` and `DOTNET_gcConcurrent`, come from actually running it on .NET 11.0.1 (Windows x64); the Debug/Release difference in the `GC.KeepAlive` line was checked by running both configurations. The performance numbers in this chapter come from this repo's [BenchmarkDotNet reports](../../benchmarks/34-gc-benchmarks/README.md); the measurement environment is recorded at the top of each report.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 07-advanced-topics/34-garbage-collection
dotnet run
```

To see the effect of `GC.KeepAlive` in optimized code, use the Release configuration: `dotnet run -c Release`. To switch to server GC or turn off background GC, run `DOTNET_gcServer=1 dotnet run` or `DOTNET_gcConcurrent=0 dotnet run` in Git Bash (in PowerShell, first run `$env:DOTNET_gcServer = "1"`).

---

[← Previous](../33-expression-trees/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../35-native-interop/README.md)
