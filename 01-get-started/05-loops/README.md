# Chapter 5: Loops

English ｜ [繁體中文](README.zh-TW.md)

Loops let the computer do what it does best: repeat things without ever getting bored.

### At a glance

- `for` when you know how many times to repeat
- `while` to repeat "as long as a condition holds"
- `break` to leave a loop, `continue` to skip the current round
- Nested loops (a loop inside a loop)
- Iterators with `yield return`: write your own sequence that hands out one value at a time

### Concepts

**Analogy:** `for` is running 10 laps of the track: you know the number of laps before you start. `while` is a buffet: "still hungry? take another plate"; you don't know in advance how many plates.

Read `for (int i = 1; i <= 10; i++)` in three parts: the start (`i` begins at 1), the condition to keep going (`i` hasn't passed 10), and what to do at the end of each round (add 1 to `i`). Drawing a table on paper and writing down `i` and `sum` round by round makes it click quickly.

`sum += i` is short for `sum = sum + i`; `i++` is short for `i = i + 1`.

**Iterators:** sometimes you want to make your own series of values for `foreach` to take one by one (`foreach` is covered in detail in [Chapter 6](../06-arrays-and-lists/README.md); for now, it "takes the values out of a sequence one at a time"). Declare the return type as `IEnumerable<int>` and hand out values with `yield return`; a method like this is called an iterator.

An iterator doesn't compute the whole series up front: when `foreach` asks for the next value, the method runs on to the next `yield return`, hands the value over, and pauses there. Analogy: a ticket machine that prints one ticket each time someone presses the button, instead of printing a whole stack in advance. That's why "（算出 3）" (computed 3) and "拿到 3" (got 3) alternate in the example. To end the sequence early, write `yield break`. [Chapter 13](../../02-fundamentals/13-iterators-and-collections/README.md) explains how iterators work, and [Chapter 25](../../04-linq/25-linq-in-depth/README.md) uses iterators to write LINQ operators.

### Example code

```csharp
// for：知道要跑幾次
int sum = 0;
for (int i = 1; i <= 10; i++)
{
    sum += i;   // 等於 sum = sum + i
}
Console.WriteLine($"1 加到 10 = {sum}");

// while：不知道要跑幾次，條件成立就繼續
int money = 100;
int days = 0;
while (money > 0)
{
    money -= 30;
    days++;
}
Console.WriteLine($"100 元，每天花 30 元，撐了 {days} 天");

// break 與 continue
for (int i = 1; i <= 10; i++)
{
    if (i % 2 == 0) continue;  // 偶數跳過，直接進下一圈
    if (i > 7) break;          // 超過 7 就整個離開迴圈
    Console.Write($"{i} ");
}
Console.WriteLine();

// 迭代器：yield return 一次交出一個值，foreach 要下一個時才繼續算
foreach (int n in Countdown(3))
{
    Console.WriteLine($"拿到 {n}");
}

IEnumerable<int> Countdown(int from)
{
    for (int i = from; i >= 1; i--)
    {
        Console.WriteLine($"（算出 {i}）");
        yield return i;   // 交出一個值後暫停在這裡，下次從這裡繼續
    }
}
```

The output is "1 加到 10 = 55" (1 to 10 adds up to 55), "撐了 4 天" (lasted 4 days) and "1 3 5 7", followed by the iterator part: "（算出 3）", "拿到 3", "（算出 2）", "拿到 2", "（算出 1）", "拿到 1". Why 4 days and not 3? On day 4 only 10 is left but it's spent anyway; the loop stops only once the money goes negative.

### C# version notes

- **`for`, `while`, `foreach` (C# 1.0)**: there from the start.
- **Iterators with `yield return` (C# 2.0)**: write your own sequence that `foreach` can walk through, one value at a time; the last part of the example is one. For more examples, see [Chapter 21](../../03-whats-new/21-csharp-versions-1-to-6/README.md).
- **`await foreach` (C# 8)**: walk through an asynchronous stream where each value takes a moment to arrive. See [Chapter 22](../../03-whats-new/22-csharp-versions-7-to-10/README.md).
- **Labeled `break`/`continue` (C# 15)**: inside nested loops, `break` only leaves the innermost loop. From C# 15 on you can name an outer loop and jump straight out of it:

  ```csharp
  outer: for (int i = 1; i <= 9; i++)
  {
      for (int j = 1; j <= 9; j++)
      {
          if (i * j > 20)
          {
              Console.WriteLine($"第一個大於 20 的乘積：{i} x {j} = {i * j}");
              break outer;
          }
      }
  }
  ```

  This needs C# 15 (the .NET 11 SDK), which the example projects in these notes use. The same code runs in the C# 15 part of the [Chapter 23](../../03-whats-new/23-csharp-versions-11-to-15/README.md) example.

### Common mistakes

- **Infinite loop**: forgetting to change the condition inside `while` (for example, leaving out `money -= 30`) makes the program run forever. Press `Ctrl + C` to stop it.
- **Off-by-one errors**: `i < 10` and `i <= 10` differ by one round; even experienced developers get this wrong. After every loop, ask yourself "what is `i` in the last round?"
- **Declaring the running total inside the loop**: put `int sum = 0;` inside the loop and it resets every round, so the result is always wrong.
- **Related idea:** when guessing a number from 1 to 100, always guessing the middle of the remaining range (binary search) finds it within 7 guesses.
- **Calling an iterator without walking through it**: `Countdown(3);` on its own prints nothing, because an iterator only starts running when someone asks it for a value.

### Sources and further reading

- [Microsoft Learn: Iteration statements: for, foreach, do and while](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/iteration-statements)
- [Microsoft Learn: Jump statements: break, continue, return and goto](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/jump-statements)
- [Microsoft Learn: Iterators](https://learn.microsoft.com/dotnet/csharp/fundamentals/building-software/iterators)
- [Microsoft Learn: yield statement](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/yield)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 01-get-started/05-loops
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../04-conditionals/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../06-arrays-and-lists/README.md)
