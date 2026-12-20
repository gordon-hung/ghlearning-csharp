# Chapter 12: Exception Handling

English ｜ [繁體中文](README.zh-TW.md)

An exception is something unexpected that happens while the program runs. Learn to catch it and the program won't crash in front of the user.

### At a glance

- Catching exceptions with `try`, `catch` and `finally`
- Common exceptions: `FormatException` and `DivideByZeroException`
- Checking input ahead of time with `int.TryParse` to avoid exceptions
- Reporting errors from your own methods with `throw`

### Concepts

**Analogy:** a tightrope walker has a safety net underneath. `try` is walking the rope; `catch` is the net that catches you when you fall, so the whole show doesn't end. `finally` is the cleanup that always happens after the show, fall or no fall.

- The "type text and it crashes" from Chapter 3 is an uncaught `FormatException`. This chapter closes that loop.
- You can write several `catch` blocks and handle each kind of exception separately.
- **If you can check in advance, don't wait for it to fail**: `int.TryParse` returns `true` and puts the result in the `out` variable on success, or returns `false` on failure, without ever throwing. User input should almost always use it.
- `throw` goes the other direction: when your method finds that the data it was given is wrong, it throws an exception to notify the caller.

### Example code

```csharp
// 1. try / catch：把可能出錯的程式包起來
Console.Write("請輸入一個數字：");
try
{
    int n = int.Parse(Console.ReadLine() ?? "");
    Console.WriteLine($"100 除以 {n} = {100 / n}");
}
catch (FormatException)
{
    Console.WriteLine("輸入的不是數字");
}
catch (DivideByZeroException)
{
    Console.WriteLine("不能除以 0");
}
finally
{
    Console.WriteLine("（不論成功或失敗，finally 都會執行）");
}

// 2. 更好的做法：能事先檢查的，就別等它出錯
Console.Write("請再輸入一個數字：");
if (int.TryParse(Console.ReadLine(), out int value))
    Console.WriteLine($"你輸入了 {value}");
else
    Console.WriteLine("格式不對，但程式沒有當掉");

// 3. 自己丟出例外：告訴呼叫的人「你給的東西不對」
try
{
    SetAge(-5);
}
catch (ArgumentException ex)
{
    Console.WriteLine($"錯誤：{ex.Message}");
}

void SetAge(int age)
{
    if (age < 0)
        throw new ArgumentException("年齡不能是負數");
    Console.WriteLine($"年齡設定為 {age}");
}
```

When running it, try three values: `abc`, `0` and `4`, and watch where each of the three paths goes. These three inputs correspond exactly to three test cases: "bad format, divide by zero, normal".

### C# version notes

- **`try`/`catch`/`finally`, `throw` (C# 1.0)**: there from the start.
- **Exception filters with `when` (C# 6.0)**: catch only when a condition holds; otherwise the exception keeps going up:

  ```csharp
  catch (ArgumentException ex) when (ex.ParamName == "age")
  ```

- **`nameof` (C# 6.0)**: `nameof(age)` gives the string `"age"`, so renaming never leaves a stale name behind.
- **`await` inside `catch`/`finally` (C# 6.0)**.
- **Throw expressions (C# 7.0)**: `string name = input ?? throw new ArgumentNullException(nameof(input));` checks in a single line.
- **`using` declarations (C# 8)**: `using var writer = new StringWriter();` releases the resource automatically when it goes out of scope, which can often replace "cleaning up in `finally`".

Exception filters and `nameof` are in [Chapter 15](../15-csharp-versions-1-to-6/README.md); throw expressions and `using` declarations are in [Chapter 16](../16-csharp-versions-7-to-10/README.md).

### Common mistakes

- **Swallowing every error with an empty `catch`**: `catch { }` keeps the program from crashing, but it also hides the problem, which is then hard to find. At least print a message.
- **Wrapping too much in `try`**: wrap the whole program in one `try` and you can't tell which line failed. Wrap only the few lines that might fail.
- **Using exceptions for normal flow**: a user typo is an "expected situation"; check it with `TryParse`. Keep exceptions for real surprises.
- **Note:** Chapter 9 handled errors by "print a message, then return"; this chapter "throws an exception" instead. The difference: throwing lets the caller decide how to handle it, so the class itself doesn't have to print anything.

### Sources and further reading

- [Microsoft Learn: Exceptions and exception handling](https://learn.microsoft.com/dotnet/csharp/fundamentals/exceptions/)
- [Microsoft Learn: Exception-handling statements: throw and try, catch, finally](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/exception-handling-statements)
- [Microsoft Learn: Best practices for exceptions](https://learn.microsoft.com/dotnet/standard/exceptions/best-practices-for-exceptions)
- [Microsoft Learn: Int32.TryParse method](https://learn.microsoft.com/dotnet/api/system.int32.tryparse)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd chapters/12-exception-handling
dotnet run
```

This example waits for input in the terminal; type what the prompt asks for and press Enter.

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../11-dictionary-and-linq/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../13-async-await/README.md)
