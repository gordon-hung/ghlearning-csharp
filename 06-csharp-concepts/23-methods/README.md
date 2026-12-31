# Chapter 23: Methods

English ｜ [繁體中文](README.zh-TW.md)

A method wraps a piece of code and gives it a name, so you can reuse it just by calling that name.

### At a glance

- Defining and calling your own methods
- Methods that return a value (`int`, `double`, `bool`, …) and those that don't (`void`)
- Parameters and default parameter values

### Concepts

**Analogy:** a method is like a drink shop's "order number". You say "one number 3, half sugar" (call the method and pass arguments); the staff follow fixed steps and hand you the drink (the return value). You don't have to explain the recipe every time.

- The parentheses after the method name hold the **parameters**: the ingredients the method needs.
- The type at the front is the **return type**; `void` means "just do the job, hand nothing back".
- `return` hands the result back and ends the method immediately.

Why split code into methods: as programs grow, well-named methods make the main program read like prose; `if (IsEven(n))` is clearer than `if (n % 2 == 0)`.

### Example code

```csharp
// 主程式：呼叫下面定義好的方法
SayHello("小明");
SayHello("小華");

int total = Add(3, 5);
Console.WriteLine($"3 + 5 = {total}");

double price = GetDiscountPrice(1000);       // 沒給折扣，用預設 0.9
double vipPrice = GetDiscountPrice(1000, 0.8);
Console.WriteLine($"一般價 {price}，VIP 價 {vipPrice}");

// ---- 方法定義區 ----

// void：只做事，不回傳結果
void SayHello(string name)
{
    Console.WriteLine($"你好，{name}！");
}

// int：做完事要交回一個整數
int Add(int a, int b)
{
    return a + b;
}

// 參數可以有預設值
double GetDiscountPrice(double original, double discount = 0.9)
{
    return original * discount;
}
```

The last line of output is "一般價 900，VIP 價 800" (regular price 900, VIP price 800).

### C# version notes

- **Default parameter values and named arguments (C# 4.0)**: the `discount = 0.9` in the example code is an optional parameter. Named arguments let you write the parameter names and even change the order, which avoids the "arguments in the wrong order" mistake:

  ```csharp
  Console.WriteLine($"具名引數：{GetDiscountPrice(discount: 0.8, original: 1000)}");
  ```

- **Expression bodies `=>` (C# 6.0 onward)**: a one-line method can be written as `int Square(int x) => x * x;`.
- **Local functions (C# 7.0)**: the methods written below the main program are local functions, added in C# 7.
- **Returning several values with tuples (C# 7.0)**: `(int Min, int Max) MinMax(int[] values)` hands back two values at once.
- **Default values for lambda parameters (C# 12)**: `var greet = (string who = "朋友") => $"嗨，{who}";`.

Examples are in [Chapter 17](../../03-whats-new/17-csharp-versions-1-to-6/README.md), [Chapter 18](../../03-whats-new/18-csharp-versions-7-to-10/README.md) and [Chapter 19](../../03-whats-new/19-csharp-versions-11-to-15/README.md).

### Common mistakes

- **A return type but no `return`**: the compiler says "not all code paths return a value". Check that every branch of the `if` has a `return`.
- **Treating `Console.WriteLine` as returning**: printing a result inside a method is not the same as handing it back. "Print 8" and "return 8" differ: only the second can be used in further calculations.
- **Arguments in the wrong order**: `GetDiscountPrice(0.8, 1000)` treats 0.8 as the price and 1000 as the discount. Multiplication happens to give the same 800, which looks right and is therefore even more dangerous. Pass arguments in the order they are defined.
- **Note:** these methods are written below the main program (their official name is "local functions"). From Chapter 7 on, methods move into classes, and words like `public` and `static` appear.

### Sources and further reading

- [Microsoft Learn: Methods](https://learn.microsoft.com/dotnet/csharp/programming-guide/classes-and-structs/methods)
- [Microsoft Learn: Method parameters and modifiers](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/method-parameters)
- [Microsoft Learn: Named and optional arguments](https://learn.microsoft.com/dotnet/csharp/programming-guide/classes-and-structs/named-and-optional-arguments)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 06-csharp-concepts/23-methods
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../../05-asynchronous-programming/22-advanced-async/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../../07-advanced-topics/24-reflection-and-attributes/README.md)
