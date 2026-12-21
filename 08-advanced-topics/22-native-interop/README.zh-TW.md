# 第 22 章：原生互通性（P/Invoke、LibraryImport 與 unsafe 程式碼）

[English](README.md) ｜ 繁體中文

.NET 程式不是只能呼叫 .NET 寫的程式庫。Windows、Linux 這些系統本身的 API、C 或 C++ 寫的程式庫都是「原生程式碼」，C# 可以透過 P/Invoke（平台叫用）直接呼叫它們，也可以讓原生程式碼回頭呼叫 C# 的方法。這一章從呼叫 C 標準函式庫的 `strlen`、`qsort` 開始，介紹 `LibraryImport`、封送處理（marshalling）、函式指標、`unsafe` 程式碼與指標，最後呼叫幾個 Windows API。

前置知識：[第 17 章 方法](../../07-csharp-concepts/17-methods/README.zh-TW.md)、[第 7 章 類別與物件（結構與值型別）](../../02-fundamentals/07-classes-and-objects/README.zh-TW.md)、[第 21 章：記憶體回收](../21-garbage-collection/README.zh-TW.md)（GC 會搬動物件、`SafeHandle` 與 `GC.KeepAlive`）、[第 23 章：Span<T>、ref struct 與 stackalloc](../23-span-and-stackalloc/README.zh-TW.md)。

### 重點摘要

- P/Invoke 讓 C# 宣告一個「外部函式」，執行時從原生程式庫找到它並呼叫
- .NET 7 起建議用 `[LibraryImport]` 加 `static partial` 方法，由原始碼產生器在編譯時產生呼叫程式碼；舊的 `[DllImport]` 在執行時才產生
- 封送處理負責在 .NET 和原生的資料表示方式之間轉換，例如 C# 的 UTF-16 字串轉成 C 的 UTF-8 字串
- `unsafe` 程式碼可以用指標直接讀寫記憶體，專案要開啟 `AllowUnsafeBlocks`；`fixed` 讓 GC 在使用期間不搬動物件
- 函式指標 `delegate* unmanaged` 加上 `[UnmanagedCallersOnly]`，讓原生程式碼直接回呼 C# 方法
- 呼叫會設定錯誤碼的 Windows API，要宣告 `SetLastError = true`，再用 `Marshal.GetLastPInvokeError()` 讀取
- 原生程式庫的名稱和可用的函式因 OS 而異，可以用 `NativeLibrary.SetDllImportResolver` 自己決定要載入哪個檔案

### 觀念講解

**比喻：** 原生互通像請口譯員和外國廠商通電話。P/Invoke 是撥號（找到對方的號碼並接通），封送處理是口譯（把中文的 UTF-16 翻成對方聽得懂的 UTF-8），`unsafe` 和指標則是直接把文件遞到對方桌上，不經過口譯：最快，但寫錯地址沒有人會幫你擋。

#### P/Invoke 與 LibraryImport

範例的 `Crt` 類別宣告了兩個原生函式：

- `[LibraryImport("crt", EntryPoint = "strlen", ...)]` 標在 `static partial` 方法上，告訴編譯器「這個方法的本體在原生程式庫裡，名字叫 `strlen`」。
- `LibraryImport` 搭配 .NET 7 加入的原始碼產生器：編譯時就產生封送處理的程式碼，不必在執行時產生。官方文件要求專案開啟 `AllowUnsafeBlocks`（見 [`22-native-interop.csproj`](22-native-interop.csproj)）。
- 舊的 `[DllImport]` 寫法用 `static extern` 方法，封送處理的程式碼（IL stub）在執行時才產生。官方文件說明這種程式碼無法用在預先編譯（AOT）和 IL 修剪（trimming）的情境，封送邏輯也不容易除錯。新程式碼建議用 `LibraryImport`。

C 標準函式庫的呼叫慣例是 Cdecl，所以兩個方法都加上 `[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]`。

#### 封送處理：資料怎麼過去

C# 的 `string` 是 UTF-16，C 的 `strlen` 收的是以 `\0` 結尾的位元組字串。`StringMarshalling = StringMarshalling.Utf8` 讓產生器先把字串轉成 UTF-8 再傳過去。所以範例第 1 段的 `"C# 互通"` 在 C# 裡 `Length` 是 5，傳給 `strlen` 卻得到 9：英文和空白各佔 1 個位元組，兩個中文字在 UTF-8 裡各佔 3 個位元組。

結構也要封送：範例的 `SystemTime` 對應 Windows 的 `SYSTEMTIME`，用 `[StructLayout(LayoutKind.Sequential)]` 宣告欄位依序排列，欄位的順序和大小（8 個 `ushort`）都要和原生的定義一致，否則讀出來的值會錯位。

#### unsafe 程式碼與指標

`unsafe` 區塊裡可以用指標：`int* pointer = &value` 取得變數的位址，`*pointer += 5` 直接改那個位址上的值。範例第 3 段印出 `15`。指標跳過了 C# 的型別與邊界檢查，寫錯就可能讀寫到不該碰的記憶體，所以要明確寫 `unsafe`，專案也要開啟 `AllowUnsafeBlocks`。

GC 可能在任何時候搬動受控物件。把陣列交給原生程式碼之前，要用 `fixed (int* first = numbers)` 把它「釘住」：在 `fixed` 區塊裡，GC 不會搬動這個陣列，指標保證有效。

#### 函式指標與回呼

C 的 `qsort` 要一個比較函式的位址當參數。C# 9 的函式指標 `delegate* unmanaged[Cdecl]<int*, int*, int>` 描述「一個 Cdecl 呼叫慣例、收兩個 `int*`、回傳 `int` 的原生函式」。`&Callbacks.CompareInts` 取得 C# 方法的位址，方法本身標上 `[UnmanagedCallersOnly]`，代表它可以直接被原生程式碼呼叫。官方文件列出這種方法的限制：必須是 `static`、不能從受控程式碼呼叫、參數只能是 blittable 型別（在 .NET 和原生的記憶體表示方式相同，例如 `int` 和指標），也不能是泛型。範例第 2 段由 `qsort` 排序陣列，每次比較都回頭呼叫這個 C# 方法。

#### 錯誤碼：SetLastError

很多 Windows API 失敗時只回傳一個特殊值，真正的原因要另外用 `GetLastError` 讀。但 .NET 執行階段自己也會呼叫系統 API，可能在你讀之前覆蓋掉錯誤碼。所以要在宣告時寫 `SetLastError = true`，讓執行階段在呼叫結束時立刻把錯誤碼存起來，再用 `Marshal.GetLastPInvokeError()` 讀取。範例第 4 段查詢一個不存在的檔案，`GetFileAttributesW` 回傳 `0xFFFFFFFF`，錯誤碼是 2（找不到檔案），`Win32Exception` 會把錯誤碼轉成文字說明。

#### 跨平台：同一個名字，不同的檔案

C 執行階段程式庫在 Windows 是 `ucrtbase.dll`、在 macOS 是 `libSystem.dylib`、在 Linux 是 `libc.so.6`。範例在 `LibraryImport` 裡寫一個邏輯名稱 `"crt"`，再用 `NativeLibrary.SetDllImportResolver` 註冊解析器，依 OS 換成實際的檔名；其他名稱回傳 `IntPtr.Zero`，交給預設的載入規則。Windows API 只存在 Windows 上，所以 `Kernel32` 類別標上 `[SupportedOSPlatform("windows")]`，呼叫前用 `OperatingSystem.IsWindows()` 檢查，編譯器的平台相容性分析才不會發出 CA1416 警告。

#### 什麼時候需要自己寫 P/Invoke

.NET 的類別庫已經包好大部分常用的系統功能，例如 `Environment.ProcessId`、`DateTime.UtcNow`、`File.Exists`。範例第 4 段把 Windows API 的結果和這些 .NET API 對照，兩邊一致。只有在 .NET 沒有提供、或要呼叫自己或廠商的原生程式庫時，才需要自己宣告 P/Invoke。

### 範例程式

```csharp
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
```

在 Windows 11 上執行後依序是：

- **第 1 段**：`strlen = 9（UTF-8 位元組數），C# 的 Length = 5（UTF-16 字元數）`。
- **第 2 段**：`qsort 排序後：3, 7, 19, 42, 88`。
- **第 3 段**：`透過指標加 5 之後：15，int 佔 4 個位元組`。
- **第 4 段**：行程 ID 相同（`True`）；`GetFileAttributes 回傳 0xFFFFFFFF，錯誤碼 2：系統找不到指定的檔案。`；`GetSystemTime` 的年份和 `DateTime.UtcNow` 相同（`True`）。錯誤碼的文字說明來自 OS，會隨系統語言不同。

這個範例只在 Windows 11 上實際執行過。Linux 與 macOS 的程式庫名稱（`libc.so.6`、`libSystem.dylib`）取自官方〈平台叫用〉文件的範例，沒有實際測試；在這兩個系統上第 4 段會印出略過的訊息。

### 常見錯誤

- **忘了 `SetLastError = true` 就讀錯誤碼**：讀到的可能是執行階段其他呼叫留下的值。宣告時加上 `SetLastError = true`，呼叫後立刻用 `Marshal.GetLastPInvokeError()` 讀。
- **呼叫原生函式之後、讀錯誤碼之前又做了其他事**：中間只要再呼叫一次會設定錯誤碼的 API，原本的錯誤碼就被覆蓋了。呼叫完立刻讀。
- **字串編碼搞錯**：C 函式通常要 UTF-8 或 ANSI，Windows 的 `W` 版 API 要 UTF-16。參數有 `string` 卻沒有指定 `StringMarshalling`，`LibraryImport` 會在編譯時報錯（SYSLIB1051）要求你指定。
- **結構欄位順序或大小和原生定義不一致**：例如把 `WORD` 宣告成 `int`，後面的欄位全部錯位，而且不會有任何錯誤訊息。
- **把陣列或字串的位址交給原生程式碼卻沒有 `fixed`**：GC 搬動物件後，原生程式碼手上的位址就失效了。要長時間交給原生程式碼的緩衝區，可以用 `GC.AllocateArray(..., pinned: true)` 配置在不會被搬動的 POH（見[第 21 章](../21-garbage-collection/README.zh-TW.md)）。
- **以為原生函式在每個 OS 都有**：Windows API 只在 Windows 上存在，C 程式庫的檔名也因系統而異。用 `OperatingSystem.IsWindows()` 檢查（沒檢查就呼叫標了 `[SupportedOSPlatform("windows")]` 的方法，會得到 CA1416 警告），或用 `SetDllImportResolver` 依系統載入。
- **能用 .NET API 卻自己寫 P/Invoke**：多了平台差異、封送錯誤和安全性的風險。先找找 .NET 有沒有提供。

### 資料來源與延伸閱讀

- [Microsoft Learn：原生互通性](https://learn.microsoft.com/zh-tw/dotnet/standard/native-interop/)（這一章的主要來源）
- [Microsoft Learn：平台叫用（P/Invoke）](https://learn.microsoft.com/zh-tw/dotnet/standard/native-interop/pinvoke)（Linux 與 macOS 的程式庫名稱）
- [Microsoft Learn：P/Invoke 原始碼產生](https://learn.microsoft.com/zh-tw/dotnet/standard/native-interop/pinvoke-source-generation)（`LibraryImport`、需要 `AllowUnsafeBlocks`、`DllImport` 不適用 AOT 與修剪）
- [Microsoft Learn：型別封送處理](https://learn.microsoft.com/zh-tw/dotnet/standard/native-interop/type-marshalling)
- [Microsoft Learn：原生互通性最佳做法](https://learn.microsoft.com/zh-tw/dotnet/standard/native-interop/best-practices)（`SetLastError` 與 `Marshal.GetLastPInvokeError`）
- [Microsoft Learn：原生程式庫載入](https://learn.microsoft.com/zh-tw/dotnet/standard/native-interop/native-library-loading)（`NativeLibrary.SetDllImportResolver`）
- [Microsoft Learn：Marshal.GetLastPInvokeError 方法](https://learn.microsoft.com/zh-tw/dotnet/api/system.runtime.interopservices.marshal.getlastpinvokeerror)
- [Microsoft Learn：UnmanagedCallersOnlyAttribute 類別](https://learn.microsoft.com/zh-tw/dotnet/api/system.runtime.interopservices.unmanagedcallersonlyattribute)（使用限制）
- [Microsoft Learn：CA1416 驗證平台相容性](https://learn.microsoft.com/zh-tw/dotnet/fundamentals/code-analysis/quality-rules/ca1416)
- [Microsoft Learn：LibraryImport 產生器的 SYSLIB 診斷](https://learn.microsoft.com/zh-tw/dotnet/fundamentals/syslib-diagnostics/syslib1050-1069)（SYSLIB1051）
- [Microsoft Learn：不安全的程式碼、指標類型和函式指標](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/unsafe-code)（`fixed`、函式指標）
- [Microsoft Learn：語言編譯器選項](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/compiler-options/language)（`AllowUnsafeBlocks`）
- [Microsoft Learn：互通性概觀（C#）](https://learn.microsoft.com/zh-tw/dotnet/csharp/advanced-topics/interop/)

以上連結皆於 2026-12-21 實際開啟確認。SYSLIB1051 錯誤與 CA1416 警告在 repo 外的暫存專案實際編譯確認過。範例只在 Windows 11 上實際執行過，Linux 與 macOS 的部分依官方文件撰寫、沒有實際測試。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。和其他範例不同，專案檔多了 `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>`，因為 `LibraryImport` 和指標都需要它。

```
cd 08-advanced-topics/22-native-interop
dotnet run
```

---

[← 上一章](../21-garbage-collection/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../23-span-and-stackalloc/README.zh-TW.md)
