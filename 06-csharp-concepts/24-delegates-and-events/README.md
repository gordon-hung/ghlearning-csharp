# Chapter 24: Delegates and events

English ｜ [繁體中文](README.zh-TW.md)

A delegate lets you treat a method as data: store it in a variable or hand it to another method. Events build on delegates so that one object can tell others "something happened".

### At a glance

- A delegate is a type that says which parameters a method takes and what it returns; most of the time you use the ready-made `Func<...>` (returns a value) and `Action<...>` (returns nothing)
- A lambda is a short way to write a method on the spot, and it can go straight into a delegate
- Closures: a lambda captures the **variable itself**, not its value at that moment; copy the `i` of a `for` loop first, but not the variable of a `foreach`
- Multicast delegates: one delegate can call several methods in order; you only get the last return value, and if one throws, the rest don't run
- Events: outside code can only subscribe with `+=` and unsubscribe with `-=`, and only the declaring class can raise them; the convention is `EventHandler<T>`
- When the publisher outlives the subscriber, unsubscribe, or the subscriber stays in memory

### Concepts

**Analogy:** a delegate is like a note with instructions on it: whoever you give it to can carry them out. An event is like a drink shop calling out orders: you register "call me when it's ready" (subscribe), and the shop notifies everyone on the list when it's done (raises the event) without knowing who you are. Take your name off when you leave, or the shop keeps you on the list.

#### Delegates: methods as data

`delegate decimal PriceRule(decimal price);` declares a delegate type: any method that takes a `decimal` and returns a `decimal` fits. `PriceRule rule = MemberPrice;` has no parentheses, so it stores the method itself; the method only runs when you write `rule(100)`.

You rarely need to declare your own delegate type, because .NET provides general-purpose ones:

| Type | Meaning | Example |
| --- | --- | --- |
| `Func<T, TResult>` | takes a `T`, returns a `TResult` (the last type is always the return value) | `Func<decimal, decimal>` |
| `Func<TResult>` | takes nothing, returns a value | `Func<int>` |
| `Action<T>`, `Action` | does something and returns nothing | `Action<string>` |
| `Predicate<T>` | takes a `T`, returns `bool` | the parameter of `List<T>.Find` |

Delegates are matched by type, not just by shape: `PriceRule` and `Func<decimal, decimal>` have the same parameter and return types, but you still can't assign one to the other (CS0029).

The most common use is "the process is fixed, but the caller decides one step". `Apply` in the example goes through the prices, and the method you pass in decides the calculation. `Where` and `Select` in [Chapter 20](../../04-linq/20-dictionary-and-linq/README.md) work the same way.

#### Closures: the variable is captured, not the value

A lambda can use variables from outside it. That's called **capturing**, and a lambda together with its captured variables is a **closure**. This has two consequences:

- **It sees the value at the time of the call.** The example creates the lambda `price * discount`, then changes `discount` from 0.9 to 0.5; the call gives 50.
- **The variable lives longer.** `count` in `CreateCounter` is a local variable, but it survives after the method returns because the returned lambda still needs it, so it keeps counting 1, 2, 3.

The best-known trap is the `for` loop: there is a single `i` for the whole loop, all three lambdas share it, and by the time they're called `i` is 3, so you get 3, 3, 3. Declaring `int copy = i;` inside the loop gives each iteration a new variable, and the result is 0, 1, 2. A `foreach` variable is already new on every iteration, so it needs no copy. You're most likely to meet this in code that runs later, such as starting work with `Task.Run(() => ...)` inside a loop.

#### Multicast delegates: calling several at once

`+=` adds a method to a delegate, and a call runs them one by one in the order they were added; `-=` removes one. Keep two things in mind:

- **Only the last return value is left.** `combined(100)` in the example gives 80, and the 90 computed first is thrown away. To get all of them, take the methods out with `GetInvocationList()` and call them one by one. The same goes for `Func<Task>`: `await` only waits for the last method's task.
- **An exception stops the methods after it.** The second method in the example throws, so the third never runs, and the exception goes back to the caller.

#### Events: delegates with protection

If you expose a delegate as a public field, outside code can wipe out other subscriptions with `=` or pretend to raise it. With `event`, code outside the class can only write `+=` and `-=`; anything else is compile error CS0070.

.NET events follow a standard pattern:

- Use `EventHandler<T>` as the delegate type. It takes two parameters (`object? sender` is who raised it, `e` is the data that comes with it) and returns nothing. For an event without data, use `EventHandler` and pass `EventArgs.Empty` when raising it.
- Name the data class with the suffix `EventArgs` and make its properties read-only, because every subscriber receives the same object. Traditionally it derives from `EventArgs`; `EventHandler<T>` no longer requires that.
- Put the code that raises the event in `protected virtual void OnXxx(...)` so derived classes can override it.
- Raise it with `DrinkReady?.Invoke(this, e)`. With no subscribers the event is `null`, and calling it directly throws a `NullReferenceException`.

**Which to choose:** if the work can't be done without something the caller supplies (how to compare when sorting, how to work out a discount), take a delegate parameter. If you're only announcing that something happened and everything works whether or not anyone listens, use an event. The "domain events" in [Chapter 13](../../02-fundamentals/13-ddd-domain-model/README.md) have a similar name, but they are ordinary objects kept in a list, not the C# `event`.

#### Unsubscribing and memory leaks

`-=` needs the **same** method back. Two lambdas that look the same are two different methods: the example tries to unsubscribe with another lambda, and the subscriber count is still 1, without any error message. If you'll need to unsubscribe later, use a named method or store the lambda in a variable first.

When you subscribe, the delegate held by the publisher points to the subscriber. As long as the publisher is alive, the garbage collector (GC) won't reclaim the subscriber, even if nothing else in the program uses it. Section 7 of the example checks this with weak references: the customer who forgot to unsubscribe is still there after a collection (`True`), and the one who did unsubscribe is gone (`False`). If the publisher lives as long as the program (a `static` event or a singleton service, for example) and new subscribers keep arriving, memory keeps growing. The usual answer is for the subscriber to implement `IDisposable` and do the `-=` in `Dispose` (see [Chapter 16](../../02-fundamentals/16-exception-handling/README.md)). If the publisher and subscriber disappear together, you don't need to unsubscribe. [Chapter 28](../../07-advanced-topics/28-garbage-collection/README.md) explains how the GC decides whether an object is still needed.

### Example code

```csharp
using System.Runtime.CompilerServices;

// ===== 1. 委派：把方法存進變數，之後再呼叫 =====
Console.WriteLine("== 1. 委派 ==");
PriceRule rule = MemberPrice;                    // 沒有括號：存的是方法本身，不是呼叫的結果
Console.WriteLine($"會員價：{rule(100)}");
rule = HappyHourPrice;                           // 換一個參數與回傳型別相同的方法
Console.WriteLine($"優惠時段：{rule(100)}");

// ===== 2. Func、Action 與 Lambda：不必自己宣告委派型別 =====
Console.WriteLine("== 2. Func、Action 與 Lambda ==");
Func<decimal, decimal> staffPrice = price => price * 0.5m;   // 最後一個型別是回傳值
Action<string> print = text => Console.WriteLine($"  {text}");   // Action 沒有回傳值
decimal[] prices = [50, 65, 80];
print($"會員價：{string.Join("、", Apply(prices, MemberPrice))}");
print($"員工價：{string.Join("、", Apply(prices, staffPrice))}");
print($"加 5 元：{string.Join("、", Apply(prices, price => price + 5))}");

// ===== 3. 閉包：Lambda 捕捉的是變數，不是當時的值 =====
Console.WriteLine("== 3. 閉包 ==");
decimal discount = 0.9m;
Func<decimal, decimal> discounted = price => price * discount;
discount = 0.5m;                                 // 建立 Lambda 之後才改
Console.WriteLine($"100 元打折後：{discounted(100)}");   // 用的是呼叫當下的 0.5

Func<int> nextNumber = CreateCounter();
Console.WriteLine($"取號：{nextNumber()}、{nextNumber()}、{nextNumber()}");

List<Func<int>> shared = [];
for (int i = 0; i < 3; i++)
{
    shared.Add(() => i);                         // 三個 Lambda 共用同一個 i
}
Console.WriteLine($"for 直接捕捉 i：{string.Join("、", shared.Select(f => f()))}");

List<Func<int>> copied = [];
for (int i = 0; i < 3; i++)
{
    int copy = i;                                // 每一圈都是新的變數
    copied.Add(() => copy);
}
Console.WriteLine($"for 先複製再捕捉：{string.Join("、", copied.Select(f => f()))}");

List<Func<int>> each = [];
foreach (int n in new[] { 0, 1, 2 })
{
    each.Add(() => n);                           // foreach 的變數每一圈都是新的
}
Console.WriteLine($"foreach 直接捕捉：{string.Join("、", each.Select(f => f()))}");

// ===== 4. 多播委派：一個變數裡放好幾個方法 =====
Console.WriteLine("== 4. 多播委派 ==");
Action<string> notify = name => Console.WriteLine($"  螢幕：{name} 好了");
notify += name => Console.WriteLine($"  廣播：{name} 好了");
notify("紅茶");

PriceRule combined = MemberPrice;
combined += HappyHourPrice;
Console.WriteLine($"有回傳值時只拿到最後一個：{combined(100)}");
foreach (PriceRule one in combined.GetInvocationList().Cast<PriceRule>())
{
    Console.WriteLine($"  逐一呼叫：{one(100)}");
}

Action steps = () => Console.WriteLine("  第一個：完成");
steps += () => throw new InvalidOperationException("第二個壞了");
steps += () => Console.WriteLine("  第三個：完成");
try
{
    steps();
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"  例外：{ex.Message}（第三個沒有執行）");
}

// ===== 5. 事件：只讓外面訂閱與取消，不讓外面觸發 =====
Console.WriteLine("== 5. 事件 ==");
var shop = new DrinkShop();
shop.Finish(1, "紅茶");                          // 還沒有人訂閱，什麼事都不會發生
shop.DrinkReady += ShowOnScreen;
shop.DrinkReady += (sender, e) => Console.WriteLine($"  廣播：{e.Number} 號請取餐");
shop.Finish(2, "綠茶");
// shop.DrinkReady(shop, new DrinkReadyEventArgs(3, "奶茶"));   // 編譯錯誤 CS0070：外面不能觸發
// shop.DrinkReady = null;                                      // 編譯錯誤 CS0070：外面不能清空

// ===== 6. 取消訂閱：要交回同一個方法 =====
Console.WriteLine("== 6. 取消訂閱 ==");
var kiosk = new DrinkShop();
kiosk.DrinkReady += (sender, e) => Console.WriteLine($"  Lambda 收到 {e.Name}");
kiosk.DrinkReady -= (sender, e) => Console.WriteLine($"  Lambda 收到 {e.Name}");   // 長得一樣，但不是同一個
Console.WriteLine($"用另一個 Lambda 取消後，訂閱數：{kiosk.SubscriberCount}");

EventHandler<DrinkReadyEventArgs> handler = (sender, e) => Console.WriteLine($"  handler 收到 {e.Name}");
kiosk.DrinkReady += handler;
Console.WriteLine($"加入 handler 後，訂閱數：{kiosk.SubscriberCount}");
kiosk.DrinkReady -= handler;                     // 存成變數，就能交回同一個
Console.WriteLine($"用 handler 取消後，訂閱數：{kiosk.SubscriberCount}");

// ===== 7. 忘記取消訂閱：發布者會讓訂閱者一直留在記憶體 =====
Console.WriteLine("== 7. 忘記取消訂閱 ==");
var longLived = new DrinkShop();
WeakReference forgotten = VisitWithoutLeaving(longLived);
WeakReference polite = VisitAndLeave(longLived);
GC.Collect();
GC.WaitForPendingFinalizers();
GC.Collect();
Console.WriteLine($"沒有取消訂閱的顧客還在記憶體：{forgotten.IsAlive}");
Console.WriteLine($"有取消訂閱的顧客還在記憶體：{polite.IsAlive}");
Console.WriteLine($"店裡還記著的訂閱數：{longLived.SubscriberCount}");

// ---- 方法定義區 ----

decimal MemberPrice(decimal price) => price * 0.9m;

decimal HappyHourPrice(decimal price) => price - 20;

// 做法由呼叫的人決定：rule 是參數，但它是一個方法
IEnumerable<decimal> Apply(IEnumerable<decimal> source, Func<decimal, decimal> rule)
{
    foreach (decimal price in source)
    {
        yield return rule(price);
    }
}

// count 是區域變數，但被 Lambda 捕捉，方法結束後還活著
Func<int> CreateCounter()
{
    int count = 0;
    return () => ++count;
}

void ShowOnScreen(object? sender, DrinkReadyEventArgs e) =>
    Console.WriteLine($"  螢幕：{e.Number} 號 {e.Name}");

// 用獨立的方法建立顧客，方法結束後這裡就沒有變數指著他（NoInlining 避免被併進主程式）
[MethodImpl(MethodImplOptions.NoInlining)]
static WeakReference VisitWithoutLeaving(DrinkShop shop)
{
    var customer = new Customer("小明");
    shop.DrinkReady += customer.OnDrinkReady;
    return new WeakReference(customer);          // 弱參考：看得到物件還在不在，但不會留住它
}

[MethodImpl(MethodImplOptions.NoInlining)]
static WeakReference VisitAndLeave(DrinkShop shop)
{
    var customer = new Customer("小華");
    shop.DrinkReady += customer.OnDrinkReady;
    shop.DrinkReady -= customer.OnDrinkReady;    // 同一個物件的同一個方法，可以取消
    return new WeakReference(customer);
}

// ---- 型別定義區 ----

// 委派型別：規定方法要收什麼、回傳什麼
delegate decimal PriceRule(decimal price);

// 事件要附帶的資料
class DrinkReadyEventArgs(int number, string name) : EventArgs
{
    public int Number { get; } = number;
    public string Name { get; } = name;
}

// 發布者：不知道有誰訂閱，只負責說「飲料好了」
class DrinkShop
{
    public event EventHandler<DrinkReadyEventArgs>? DrinkReady;

    public int SubscriberCount => DrinkReady?.GetInvocationList().Length ?? 0;

    public void Finish(int number, string name) =>
        OnDrinkReady(new DrinkReadyEventArgs(number, name));

    // ?. ：沒有人訂閱時 DrinkReady 是 null，就不呼叫
    protected virtual void OnDrinkReady(DrinkReadyEventArgs e) => DrinkReady?.Invoke(this, e);
}

// 訂閱者
class Customer(string name)
{
    public void OnDrinkReady(object? sender, DrinkReadyEventArgs e) =>
        Console.WriteLine($"  {name} 聽到 {e.Number} 號");
}
```

Output:

```
== 1. 委派 ==
會員價：90.0
優惠時段：80
== 2. Func、Action 與 Lambda ==
  會員價：45.0、58.5、72.0
  員工價：25.0、32.5、40.0
  加 5 元：55、70、85
== 3. 閉包 ==
100 元打折後：50.0
取號：1、2、3
for 直接捕捉 i：3、3、3
for 先複製再捕捉：0、1、2
foreach 直接捕捉：0、1、2
== 4. 多播委派 ==
  螢幕：紅茶 好了
  廣播：紅茶 好了
有回傳值時只拿到最後一個：80
  逐一呼叫：90.0
  逐一呼叫：80
  第一個：完成
  例外：第二個壞了（第三個沒有執行）
== 5. 事件 ==
  螢幕：2 號 綠茶
  廣播：2 號請取餐
== 6. 取消訂閱 ==
用另一個 Lambda 取消後，訂閱數：1
加入 handler 後，訂閱數：2
用 handler 取消後，訂閱數：1
== 7. 忘記取消訂閱 ==
沒有取消訂閱的顧客還在記憶體：True
有取消訂閱的顧客還在記憶體：False
店裡還記著的訂閱數：1
```

What the output shows, section by section:

- **Section 1**: the member price of 100 is 90.0; the same variable then holds the happy-hour rule and gives 80.
- **Section 2**: the prices 50, 65 and 80 with the member rule, the staff rule (half price), and a lambda that adds 5.
- **Section 3**: 100 after the discount is 50.0, because the lambda sees the changed value; the counter gives 1, 2, 3; capturing `i` in a `for` loop gives 3, 3, 3, copying it first gives 0, 1, 2, and `foreach` gives 0, 1, 2.
- **Section 4**: the screen and the loudspeaker both announce the black tea; the combined price rule returns only the last result (80), while calling each one gives 90.0 and 80; the first step completes, the second throws, and the third never runs.
- **Section 5**: order 1 has no subscribers, so nothing is printed; order 2 (green tea) reaches both subscribers.
- **Section 6**: the subscriber count is 1 after trying to unsubscribe with another lambda, 2 after adding `handler`, and 1 after removing it.
- **Section 7**: the customer who didn't unsubscribe is still in memory (`True`), the one who did isn't (`False`), and the shop still holds 1 subscription.

The number of decimal places differs (90.0 and 80) because `decimal` keeps the scale of the calculation: multiplying by `0.9m` leaves one place, subtracting 20 leaves none. Section 7 calls `GC.Collect()` only for the demonstration; ordinary programs don't need to.

### C# version notes

- **Delegates and events (C# 1.0)**: there from the first version.
- **Anonymous methods (C# 2.0)**: `delegate (int x) { return x * 2; }`, the forerunner of lambdas; nearly always written as a lambda today.
- **Lambdas (C# 3.0)**: `x => x * 2`, added together with LINQ.
- **A new `foreach` variable on every iteration (C# 5.0)**: earlier versions shared one variable, just like `for`, which is why older articles tell you to copy it in a `foreach` too.
- **`?.Invoke` (C# 6.0)**: before this, you had to store the event in a local variable, check that it wasn't `null`, and then call it.
- **`static` lambdas and discard parameters (C# 9)**: a `static` lambda can't capture outside variables (CS8820), which prevents accidental captures; write `_` for parameters you don't use.
- **Natural types for lambdas (C# 10)**: you can assign a lambda to `var` and the compiler works out the delegate type.
- **Default lambda parameters (C# 12)**: see [Chapter 23](../23-methods/README.md).

  ```csharp
  Func<int, int> square = static x => x * x;       // C# 9: a static lambda can't capture outside variables
  Func<int, int, int> first = (x, _) => x;         // C# 9: discard a parameter you don't use with _
  var twice = (int x) => x * 2;                    // C# 10: the compiler infers Func<int, int>
  ```

- **Null-conditional assignment (C# 14)**: you can also subscribe with `shop?.DrinkReady += handler;`, which does nothing when `shop` is `null`. The same version lets you declare events as `partial`.

For each version, see [Chapter 17](../../03-whats-new/17-csharp-versions-1-to-6/README.md), [Chapter 18](../../03-whats-new/18-csharp-versions-7-to-10/README.md) and [Chapter 19](../../03-whats-new/19-csharp-versions-11-to-15/README.md).

### Common mistakes

- **Adding parentheses when storing a method**: `rule = MemberPrice(100)` calls the method and stores the result, which fails to compile when the types don't match; leave the parentheses out to store the method itself.
- **Capturing `i` directly in a `for` loop**: every lambda sees the value after the loop has ended; copy it to a variable inside the loop first.
- **Subscribing with a lambda and unsubscribing with an identical one**: it removes nothing and gives no error.
- **Subscribing the same method twice**: it runs twice each time the event is raised, and one `-=` removes only one. The usual cause is a `+=` in code that runs repeatedly, such as every time a screen opens.
- **One subscriber throws and the others hear nothing**: subscribers should handle their own exceptions. If the publisher can't trust them, it can call them one by one and catch each failure:

  ```csharp
  foreach (EventHandler<DrinkReadyEventArgs> one in DrinkReady?.GetInvocationList() ?? [])
  {
      try { one(this, e); }
      catch (Exception ex) { Console.WriteLine($"A subscriber failed: {ex.Message}"); }
  }
  ```

- **Letting an exception escape from an `async` event handler**: events return nothing, so the handler has to be `async void`; the publisher can't catch its exceptions, and the program may end because of one. Wrap the whole body in `try`/`catch`; [Chapter 21](../../05-asynchronous-programming/21-async-await/README.md) explains why:

  ```csharp
  shop.DrinkReady += async (sender, e) =>
  {
      try
      {
          await SendMessageAsync(e.Name);
      }
      catch (Exception ex)
      {
          Console.WriteLine($"Notification failed: {ex.Message}");   // handle it here; don't let it escape
      }
  };
  ```

### Sources and further reading

- [Microsoft Learn: Lambda expressions, delegates, and events](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/delegates-lambdas)
- [Microsoft Learn: Introduction to delegates and events](https://learn.microsoft.com/dotnet/csharp/delegates-overview)
- [Microsoft Learn: Common patterns for delegates](https://learn.microsoft.com/dotnet/csharp/delegates-patterns)
- [Microsoft Learn: How to combine delegates (multicast delegates)](https://learn.microsoft.com/dotnet/csharp/programming-guide/delegates/how-to-combine-delegates-multicast-delegates)
- [Microsoft Learn: Lambda expressions (capturing outer variables, natural types)](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/lambda-expressions)
- [Microsoft Learn: Standard .NET event patterns](https://learn.microsoft.com/dotnet/csharp/event-pattern)
- [Microsoft Learn: The updated .NET Core event pattern (`async` subscribers)](https://learn.microsoft.com/dotnet/csharp/modern-events)
- [Microsoft Learn: Delegates vs. events](https://learn.microsoft.com/dotnet/csharp/distinguish-delegates-events)
- [Microsoft Learn: How to subscribe to and unsubscribe from events](https://learn.microsoft.com/dotnet/csharp/programming-guide/events/how-to-subscribe-to-and-unsubscribe-from-events)
- [Microsoft Learn: Statements in the C# language specification (how a `foreach` variable is captured)](https://learn.microsoft.com/dotnet/csharp/language-reference/language-specification/statements)
- [Eric Lippert: Closing over the loop variable considered harmful](https://ericlippert.com/2009/11/12/closing-over-the-loop-variable-considered-harmful-part-one/) (the author was on the C# compiler team at the time; a note at the top says that C# 5 changed `foreach`)

All links were opened and checked on 2026-12-31. The output, the compiler error codes, "subscribing the same method twice" and "`await` only waits for the last one" were confirmed by running them on .NET 11; the collection results in section 7 are the same in Debug and Release. The `foreach` behavior before C# 5.0 comes from the article above and wasn't tested with an old compiler.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 06-csharp-concepts/24-delegates-and-events
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../23-methods/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../../07-advanced-topics/25-reflection-and-attributes/README.md)
