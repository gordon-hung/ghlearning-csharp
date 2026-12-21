# Chapter 21: Native interop (P/Invoke, LibraryImport and unsafe code)

English ｜ [繁體中文](README.zh-TW.md)

A .NET program isn't limited to libraries written in .NET. Operating-system APIs and libraries written in C or C++ are "native code", and C# can call them directly through P/Invoke (platform invoke); native code can also call back into C# methods. This note starts by calling `strlen` and `qsort` from the C standard library, then covers `LibraryImport`, marshalling, function pointers, `unsafe` code and pointers, and finally calls a few Windows APIs.

Background: [Chapter 16 Methods](../../06-csharp-concepts/16-methods/README.md), [Chapter 7 Classes and objects (structs and value types)](../../02-fundamentals/07-classes-and-objects/README.md), [Chapter 20: Garbage collection](../20-garbage-collection/README.md) (the GC moves objects, `SafeHandle` and `GC.KeepAlive`), [Chapter 22: Span<T>, ref struct and stackalloc](../22-span-and-stackalloc/README.md).

### At a glance

- P/Invoke lets C# declare an "external function" that is found in a native library and called at run time
- Since .NET 7 the recommended approach is `[LibraryImport]` on a `static partial` method, with a source generator producing the calling code at compile time; the older `[DllImport]` generates it at run time
- Marshalling converts between the .NET and native representations of data, for example from a C# UTF-16 string to a C UTF-8 string
- `unsafe` code can read and write memory directly through pointers, and the project must enable `AllowUnsafeBlocks`; `fixed` stops the GC from moving an object while you use it
- A function pointer `delegate* unmanaged` together with `[UnmanagedCallersOnly]` lets native code call back directly into a C# method
- When calling a Windows API that sets an error code, declare `SetLastError = true` and read the code with `Marshal.GetLastPInvokeError()`
- Native library names and available functions differ between operating systems; `NativeLibrary.SetDllImportResolver` lets you decide which file to load

### Concepts

**Analogy:** native interop is like phoning a foreign supplier through an interpreter. P/Invoke is dialing (finding their number and getting through), marshalling is the interpreting (turning your UTF-16 into the UTF-8 they understand), and `unsafe` code with pointers is walking a document straight to their desk without the interpreter: fastest, but if you get the address wrong, nobody stops you.

#### P/Invoke and LibraryImport

The example's `Crt` class declares two native functions:

- `[LibraryImport("crt", EntryPoint = "strlen", ...)]` on a `static partial` method tells the compiler "the body of this method lives in a native library, under the name `strlen`".
- `LibraryImport` works with the source generator added in .NET 7: the marshalling code is generated at compile time instead of at run time. The official docs require the project to enable `AllowUnsafeBlocks` (see [`21-native-interop.csproj`](21-native-interop.csproj)).
- The older `[DllImport]` style uses a `static extern` method, and its marshalling code (an IL stub) is generated at run time. The official docs explain that this code isn't available for ahead-of-time (AOT) compilation or IL trimming scenarios, and that its marshalling logic is hard to debug. New code should use `LibraryImport`.

The C standard library uses the Cdecl calling convention, so both methods also carry `[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]`.

#### Marshalling: how the data gets across

A C# `string` is UTF-16, while C's `strlen` takes a byte string terminated by `\0`. `StringMarshalling = StringMarshalling.Utf8` makes the generator convert the string to UTF-8 before passing it. That is why `"C# 互通"` in section 1 of the example has a `Length` of 5 in C# but `strlen` returns 9: the letters and the space take 1 byte each, and each of the two Chinese characters takes 3 bytes in UTF-8.

Structs are marshalled too. The example's `SystemTime` matches Windows' `SYSTEMTIME`, and `[StructLayout(LayoutKind.Sequential)]` declares that its fields are laid out in order. The order and size of the fields (8 `ushort`s) must match the native definition, or the values you read will be shifted.

#### unsafe code and pointers

Inside an `unsafe` block you can use pointers: `int* pointer = &value` takes the address of a variable, and `*pointer += 5` changes the value at that address directly. Section 3 of the example prints `15`. Pointers skip C#'s type and bounds checks, so a mistake can read or write memory you shouldn't touch. That is why you must write `unsafe` explicitly and the project must enable `AllowUnsafeBlocks`.

The GC can move managed objects at any time. Before handing an array to native code, "pin" it with `fixed (int* first = numbers)`: inside the `fixed` block the GC won't move the array, and the pointer is guaranteed to stay valid.

#### Function pointers and callbacks

C's `qsort` takes the address of a comparison function as a parameter. The C# 9 function pointer `delegate* unmanaged[Cdecl]<int*, int*, int>` describes "a native function with the Cdecl calling convention that takes two `int*` and returns `int`". `&Callbacks.CompareInts` takes the address of a C# method, and the method is marked `[UnmanagedCallersOnly]`, which means it can be called directly from native code. The official docs list the restrictions on such a method: it must be `static`, must not be called from managed code, must only have blittable arguments (types whose memory layout is the same in .NET and native code, such as `int` and pointers), and must not be generic. In section 2 of the example `qsort` sorts the array and calls back into this C# method for every comparison.

#### Error codes: SetLastError

Many Windows APIs return only a special value when they fail, and the actual reason has to be read separately with `GetLastError`. But the .NET runtime calls system APIs itself and may overwrite the error code before you read it. So declare `SetLastError = true`, which makes the runtime save the error code as soon as the call returns, and read it with `Marshal.GetLastPInvokeError()`. Section 4 of the example queries a file that doesn't exist: `GetFileAttributesW` returns `0xFFFFFFFF` with error code 2 (file not found), and `Win32Exception` turns the code into a text message.

#### Cross-platform: one name, different files

The C runtime library is `ucrtbase.dll` on Windows, `libSystem.dylib` on macOS and `libc.so.6` on Linux. The example writes the logical name `"crt"` in `LibraryImport`, then registers a resolver with `NativeLibrary.SetDllImportResolver` that swaps in the real file name for the current OS; for any other name it returns `IntPtr.Zero` and leaves it to the default loading rules. Windows APIs exist only on Windows, so the `Kernel32` class is marked `[SupportedOSPlatform("windows")]` and checked with `OperatingSystem.IsWindows()` before calling, which keeps the compiler's platform compatibility analysis from raising warning CA1416.

#### When to write P/Invoke yourself

The .NET class library already wraps most common system features, such as `Environment.ProcessId`, `DateTime.UtcNow` and `File.Exists`. Section 4 of the example compares the Windows API results with these .NET APIs, and they agree. Declare your own P/Invoke only when .NET doesn't provide what you need, or when you call your own or a vendor's native library.

### Example code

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

Running it on Windows 11 prints, in order:

- **Section 1**: `strlen = 9（UTF-8 位元組數），C# 的 Length = 5（UTF-16 字元數）`.
- **Section 2**: `qsort 排序後：3, 7, 19, 42, 88`.
- **Section 3**: `透過指標加 5 之後：15，int 佔 4 個位元組`.
- **Section 4**: the process IDs match (`True`); `GetFileAttributes 回傳 0xFFFFFFFF，錯誤碼 2：系統找不到指定的檔案。`; the year from `GetSystemTime` matches `DateTime.UtcNow` (`True`). The error message text comes from the operating system and depends on its display language.

This example was only run on Windows 11. The Linux and macOS library names (`libc.so.6`, `libSystem.dylib`) are taken from the examples in the official "Platform Invoke" docs and weren't tested; on those systems section 4 prints a message saying it was skipped.

### Common mistakes

- **Reading the error code without `SetLastError = true`**: you may get a value left by some other call in the runtime. Add `SetLastError = true` to the declaration and read `Marshal.GetLastPInvokeError()` right after the call.
- **Doing something else between the native call and reading the error code**: one more call to an API that sets the error code overwrites the original. Read it immediately.
- **Wrong string encoding**: C functions usually expect UTF-8 or ANSI, while Windows `W` APIs expect UTF-16. If a parameter is a `string` and you don't specify `StringMarshalling`, `LibraryImport` reports a compile error (SYSLIB1051) asking you to.
- **Struct field order or size that doesn't match the native definition**: declaring a `WORD` as `int`, for example, shifts every field after it, with no error message at all.
- **Passing the address of an array or string to native code without `fixed`**: once the GC moves the object, the address held by the native code is no longer valid.
- **Assuming a native function exists on every OS**: Windows APIs exist only on Windows, and C library file names differ between systems. Check with `OperatingSystem.IsWindows()` (calling a method marked `[SupportedOSPlatform("windows")]` without the check gives warning CA1416), or load per OS with `SetDllImportResolver`.
- **Writing P/Invoke when a .NET API would do**: you take on platform differences, marshalling mistakes and security risks. Check whether .NET already provides it.

### Sources and further reading

- [Microsoft Learn: Native interoperability](https://learn.microsoft.com/dotnet/standard/native-interop/) (the main source for this note)
- [Microsoft Learn: Platform Invoke (P/Invoke)](https://learn.microsoft.com/dotnet/standard/native-interop/pinvoke) (the Linux and macOS library names)
- [Microsoft Learn: P/Invoke source generation](https://learn.microsoft.com/dotnet/standard/native-interop/pinvoke-source-generation) (`LibraryImport`, the `AllowUnsafeBlocks` requirement, `DllImport` and AOT/trimming)
- [Microsoft Learn: Type marshalling](https://learn.microsoft.com/dotnet/standard/native-interop/type-marshalling)
- [Microsoft Learn: Native interoperability best practices](https://learn.microsoft.com/dotnet/standard/native-interop/best-practices) (`SetLastError` and `Marshal.GetLastPInvokeError`)
- [Microsoft Learn: Native library loading](https://learn.microsoft.com/dotnet/standard/native-interop/native-library-loading) (`NativeLibrary.SetDllImportResolver`)
- [Microsoft Learn: Marshal.GetLastPInvokeError method](https://learn.microsoft.com/dotnet/api/system.runtime.interopservices.marshal.getlastpinvokeerror)
- [Microsoft Learn: UnmanagedCallersOnlyAttribute class](https://learn.microsoft.com/dotnet/api/system.runtime.interopservices.unmanagedcallersonlyattribute) (its restrictions)
- [Microsoft Learn: CA1416 Validate platform compatibility](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1416)
- [Microsoft Learn: SYSLIB diagnostics for the LibraryImport generator](https://learn.microsoft.com/dotnet/fundamentals/syslib-diagnostics/syslib1050-1069) (SYSLIB1051)
- [Microsoft Learn: Unsafe code, pointer types and function pointers](https://learn.microsoft.com/dotnet/csharp/language-reference/unsafe-code) (`fixed`, function pointers)
- [Microsoft Learn: Language compiler options](https://learn.microsoft.com/dotnet/csharp/language-reference/compiler-options/language) (`AllowUnsafeBlocks`)
- [Microsoft Learn: Interoperability overview (C#)](https://learn.microsoft.com/dotnet/csharp/advanced-topics/interop/)

All links were opened and checked on 2026-12-21. Error SYSLIB1051 and warning CA1416 were confirmed by compiling a scratch project outside the repository. The example was only run on Windows 11; the Linux and macOS parts follow the official docs and weren't tested.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs). Unlike the other examples, its project file adds `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>`, because both `LibraryImport` and pointers need it.

```
cd 07-advanced-topics/21-native-interop
dotnet run
```

---

[← Previous](../20-garbage-collection/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../22-span-and-stackalloc/README.md)
