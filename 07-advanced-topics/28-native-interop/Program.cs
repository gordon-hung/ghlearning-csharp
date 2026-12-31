using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

// 「crt」不是真的檔名，由這個解析器依 OS 換成實際的 C 執行階段程式庫
NativeLibrary.SetDllImportResolver(Assembly.GetExecutingAssembly(), ResolveCrt);

// 1. 呼叫 C 的 strlen：C# 字串轉成 UTF-8 傳過去
string text = "C# 互通";
Console.WriteLine($"strlen = {Crt.StrLen(text)}（UTF-8 位元組數），C# 的 Length = {text.Length}（UTF-16 字元數）");

// 2. 傳陣列給 C 的 qsort，再讓它回頭呼叫 C# 寫的比較函式（函式指標）
int[] numbers = [42, 7, 19, 3, 88];
unsafe
{
    fixed (int* first = numbers)   // 釘住陣列，排序期間 GC 不能搬動它
    {
        Crt.QSort(first, (nuint)numbers.Length, sizeof(int), &Callbacks.CompareInts);
    }
}
Console.WriteLine($"qsort 排序後：{string.Join(", ", numbers)}");

// 3. 指標：unsafe 區塊裡可以直接讀寫記憶體位址
unsafe
{
    int value = 10;
    int* pointer = &value;
    *pointer += 5;
    Console.WriteLine($"透過指標加 5 之後：{value}，int 佔 {sizeof(int)} 個位元組");
}

// 4. Windows API：錯誤碼與結構
if (OperatingSystem.IsWindows())
{
    Console.WriteLine($"GetCurrentProcessId 和 Environment.ProcessId 相同嗎？{Kernel32.GetCurrentProcessId() == Environment.ProcessId}");

    uint attributes = Kernel32.GetFileAttributes("不存在的檔案.txt");
    int error = Marshal.GetLastPInvokeError();   // SetLastError = true 才讀得到
    Console.WriteLine($"GetFileAttributes 回傳 0x{attributes:X}，錯誤碼 {error}：{new Win32Exception(error).Message}");

    Kernel32.GetSystemTime(out SystemTime now);
    Console.WriteLine($"GetSystemTime 的年份和 DateTime.UtcNow 相同嗎？{now.Year == DateTime.UtcNow.Year}");
}
else
{
    Console.WriteLine("第 4 段呼叫的是 Windows API，這個 OS 略過");
}

static IntPtr ResolveCrt(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
{
    if (libraryName != Crt.LibraryName)
        return IntPtr.Zero;   // 其他程式庫交給預設的載入規則

    string actualName = OperatingSystem.IsWindows() ? "ucrtbase.dll"
        : OperatingSystem.IsMacOS() ? "libSystem.dylib"
        : "libc.so.6";
    return NativeLibrary.Load(actualName, assembly, searchPath);
}

// LibraryImport：編譯時由原始碼產生器產生呼叫原生函式的程式碼
static unsafe partial class Crt
{
    public const string LibraryName = "crt";

    [LibraryImport(LibraryName, EntryPoint = "strlen", StringMarshalling = StringMarshalling.Utf8)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial nuint StrLen(string text);

    [LibraryImport(LibraryName, EntryPoint = "qsort")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    public static partial void QSort(void* items, nuint count, nuint size, delegate* unmanaged[Cdecl]<int*, int*, int> compare);
}

static unsafe class Callbacks
{
    // 讓原生程式碼可以直接呼叫的 C# 方法
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    public static int CompareInts(int* left, int* right) => (*left).CompareTo(*right);
}

[SupportedOSPlatform("windows")]
static partial class Kernel32
{
    [LibraryImport("kernel32.dll")]
    public static partial uint GetCurrentProcessId();

    [LibraryImport("kernel32.dll", EntryPoint = "GetFileAttributesW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    public static partial uint GetFileAttributes(string fileName);

    [LibraryImport("kernel32.dll")]
    public static partial void GetSystemTime(out SystemTime time);
}

// 對應 Windows 的 SYSTEMTIME 結構：欄位順序與大小都要和原生的定義一致
[StructLayout(LayoutKind.Sequential)]
struct SystemTime
{
    public ushort Year;
    public ushort Month;
    public ushort DayOfWeek;
    public ushort Day;
    public ushort Hour;
    public ushort Minute;
    public ushort Second;
    public ushort Milliseconds;
}
