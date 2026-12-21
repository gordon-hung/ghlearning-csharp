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
