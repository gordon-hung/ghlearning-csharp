# Chapter 20: Exception Handling

English ｜ [繁體中文](README.zh-TW.md)

An exception is something unexpected that happens while the program runs. Learn to catch it and the program won't crash in front of the user.

### At a glance

- Catching exceptions with `try`, `catch` and `finally`
- Common exceptions: `FormatException` and `DivideByZeroException`
- Checking input ahead of time with `int.TryParse` to avoid exceptions
- Reporting errors from your own methods with `throw`
- Custom exception classes, and `throw;` to pass the same exception on unchanged
- `using` and `IDisposable`: resources are always released when the scope ends
- Common exceptions the runtime throws by itself

### Concepts

**Analogy:** a tightrope walker has a safety net underneath. `try` is walking the rope; `catch` is the net that catches you when you fall, so the whole show doesn't end. `finally` is the cleanup that always happens after the show, fall or no fall.

- The "type text and it crashes" from Chapter 3 is an uncaught `FormatException`. This chapter closes that loop.
- You can write several `catch` blocks and handle each kind of exception separately.
- **If you can check in advance, don't wait for it to fail**: `int.TryParse` returns `true` and puts the result in the `out` variable on success, or returns `false` on failure, without ever throwing. User input should almost always use it.
- `throw` goes the other direction: when your method finds that the data it was given is wrong, it throws an exception to notify the caller.

**Custom exceptions:** when no built-in exception (`ArgumentException`, `InvalidOperationException` and so on) fits, derive your own from `Exception`. End its name with `Exception`, and it can carry extra data, such as `Shortage` (how much money is missing) in the example. Look for a suitable built-in one first, and only define your own when there isn't one. The official guidance is to give a custom exception the three common constructors (no parameters, a message, a message plus an inner exception); the example writes only one to stay short.

**Rethrowing with `throw;`:** sometimes a `catch` only wants to log something and doesn't intend to handle the error, so it writes `throw;` to pass the same exception further out. An exception carries a stack trace (`StackTrace`) recording which line threw it and which methods it passed through; `throw;` keeps that record.

**`using` and `IDisposable`:** resources such as files and network connections must be given back when you're done. A class implements the `IDisposable` interface and gives the resource back in its `Dispose` method; `using` guarantees `Dispose` is called when the scope ends, even if an exception is thrown partway through, which is like having the `try`/`finally` written for you. Analogy: when you borrow a meeting room, you return the key on the way out however the meeting went.

**Exceptions the runtime throws by itself:** some exceptions don't come from a `throw` you wrote; the .NET runtime throws them when a basic operation fails:

| Exception | When |
| --- | --- |
| `DivideByZeroException` | an integer divided by 0 (this chapter's example) |
| `IndexOutOfRangeException` | an array index below 0 or past the end ([Chapter 6](../../01-get-started/06-arrays-and-lists/README.md)) |
| `NullReferenceException` | using a member of `null`, such as `name.Length` when `name` is `null`; [Chapter 11](../11-nullable-reference-types/README.md) shows how to prevent it |
| `InvalidCastException` | a cast fails at run time |
| `OverflowException` | a calculation overflows inside `checked` |
| `StackOverflowException` | a method keeps calling itself until the call stack runs out; it can't be caught with `catch`, and the program ends |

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

// 4. 自訂例外與重新丟出：內建的例外不夠貼切時，自己定義一種
Wallet wallet = new Wallet(100);
try
{
    Pay(wallet, 300);
}
catch (InsufficientBalanceException ex)
{
    Console.WriteLine($"付款失敗：{ex.Message}，還差 {ex.Shortage} 元");
}

// 5. using：離開範圍時一定會呼叫 Dispose，就算中途出錯也一樣
try
{
    using MeetingRoom room = new MeetingRoom("A 會議室");
    throw new InvalidOperationException("投影機壞了");
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"會議中斷：{ex.Message}");
}

void SetAge(int age)
{
    if (age < 0)
        throw new ArgumentException("年齡不能是負數");
    Console.WriteLine($"年齡設定為 {age}");
}

void Pay(Wallet w, int amount)
{
    try
    {
        w.Withdraw(amount);
    }
    catch (InsufficientBalanceException)
    {
        Console.WriteLine("（Pay 記下這次失敗，再把同一個例外往外丟）");
        throw;   // 不要寫 throw ex;，會弄丟原本出錯的位置
    }
}

class Wallet
{
    public int Balance { get; private set; }

    public Wallet(int balance)
    {
        Balance = balance;
    }

    public void Withdraw(int amount)
    {
        if (amount > Balance)
            throw new InsufficientBalanceException(amount - Balance);
        Balance -= amount;
    }
}

// 自訂例外：繼承 Exception，名稱以 Exception 結尾
class InsufficientBalanceException : Exception
{
    public int Shortage { get; }

    public InsufficientBalanceException(int shortage)
        : base("餘額不足")
    {
        Shortage = shortage;
    }
}

// 實作 IDisposable 的類別，可以放進 using
class MeetingRoom : IDisposable
{
    private readonly string _name;

    public MeetingRoom(string name)
    {
        _name = name;
        Console.WriteLine($"借用 {_name}");
    }

    public void Dispose()
    {
        Console.WriteLine($"歸還 {_name}");
    }
}
```

When running it, try three values: `abc`, `0` and `4`, and watch where each of the three paths goes. These three inputs correspond exactly to three test cases: "bad format, divide by zero, normal".

The last two parts need no input and always print "（Pay 記下這次失敗，再把同一個例外往外丟）" (Pay logs the failure and rethrows the same exception) and "付款失敗：餘額不足，還差 200 元" (payment failed: insufficient balance, 200 short), then "借用 A 會議室" (borrow meeting room A), "歸還 A 會議室" (return meeting room A) and "會議中斷：投影機壞了" (meeting interrupted: the projector broke). "Return" appears before "interrupted", which shows `Dispose` ran before the `catch` was entered.

### C# version notes

- **`try`/`catch`/`finally`, `throw`, the `using` statement (C# 1.0)**: there from the start.
- **Exception filters with `when` (C# 6.0)**: catch only when a condition holds; otherwise the exception keeps going up:

  ```csharp
  catch (ArgumentException ex) when (ex.ParamName == "age")
  ```

- **`nameof` (C# 6.0)**: `nameof(age)` gives the string `"age"`, so renaming never leaves a stale name behind.
- **`await` inside `catch`/`finally` (C# 6.0)**.
- **Throw expressions (C# 7.0)**: `string name = input ?? throw new ArgumentNullException(nameof(input));` checks in a single line.
- **`using` declarations (C# 8)**: `using var writer = new StringWriter();` releases the resource automatically when it goes out of scope, which can often replace "cleaning up in `finally`". The `using MeetingRoom room = ...` in part 5 of the example is a `using` declaration.

Exception filters and `nameof` are in [Chapter 21](../../03-whats-new/21-csharp-versions-1-to-6/README.md); throw expressions and `using` declarations are in [Chapter 22](../../03-whats-new/22-csharp-versions-7-to-10/README.md).

### Common mistakes

- **Swallowing every error with an empty `catch`**: `catch { }` keeps the program from crashing, but it also hides the problem, which is then hard to find. At least print a message.
- **Wrapping too much in `try`**: wrap the whole program in one `try` and you can't tell which line failed. Wrap only the few lines that might fail.
- **Using exceptions for normal flow**: a user typo is an "expected situation"; check it with `TryParse`. Keep exceptions for real surprises.
- **Note:** Chapter 8 handled errors by "print a message, then return"; this chapter "throws an exception" instead. The difference: throwing lets the caller decide how to handle it, so the class itself doesn't have to print anything.
- **Rethrowing with `throw ex;`**: the stack trace restarts at that line and the original location of the error is lost; the compiler warns CA2200. Use `throw;` instead.
- **Always throwing `Exception`**: `throw new Exception("...")` leaves the caller unable to tell what kind of error happened. Pick the most fitting built-in exception, or define your own.
- **Not releasing resources**: if an object that implements `IDisposable` (such as a `StreamWriter` for writing files) isn't put in a `using`, data may not reach the file yet and the file may stay locked. The garbage collector won't call `Dispose` for you; see [Chapter 34](../../07-advanced-topics/34-garbage-collection/README.md) for how the GC works, the dispose pattern, and `SafeHandle`.

### Sources and further reading

- [Microsoft Learn: Exceptions and exception handling](https://learn.microsoft.com/dotnet/csharp/fundamentals/exceptions/)
- [Microsoft Learn: Exception-handling statements: throw and try, catch, finally](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/exception-handling-statements)
- [Microsoft Learn: Best practices for exceptions](https://learn.microsoft.com/dotnet/standard/exceptions/best-practices-for-exceptions)
- [Microsoft Learn: Int32.TryParse method](https://learn.microsoft.com/dotnet/api/system.int32.tryparse)
- [Microsoft Learn: Create and throw exceptions](https://learn.microsoft.com/dotnet/csharp/fundamentals/exceptions/creating-and-throwing-exceptions)
- [Microsoft Learn: Compiler-generated exceptions](https://learn.microsoft.com/dotnet/csharp/fundamentals/exceptions/compiler-generated-exceptions)
- [Microsoft Learn: How to create user-defined exceptions](https://learn.microsoft.com/dotnet/standard/exceptions/how-to-create-user-defined-exceptions)
- [Microsoft Learn: using statement](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/using)
- [Microsoft Learn: Using objects that implement IDisposable](https://learn.microsoft.com/dotnet/standard/garbage-collection/using-objects)
- [Microsoft Learn: CA2200: Rethrow to preserve stack details](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca2200)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 02-fundamentals/20-exception-handling
dotnet run
```

This example waits for input in the terminal; type what the prompt asks for and press Enter.

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../19-architecture-comparison/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../../03-whats-new/21-csharp-versions-1-to-6/README.md)
