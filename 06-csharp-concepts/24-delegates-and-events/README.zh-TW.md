# 第 24 章：委派與事件

[English](README.md) ｜ 繁體中文

委派讓你把方法當成資料，存進變數或交給別的方法；事件建立在委派之上，讓一個物件通知其他物件「某件事發生了」。

### 重點摘要

- 委派（delegate）是一種型別，規定方法要收什麼參數、回傳什麼；多半直接用現成的 `Func<...>`（有回傳值）和 `Action<...>`（沒有回傳值）
- Lambda 是臨時寫一個方法的簡短寫法，可以直接放進委派
- 閉包：Lambda 捕捉的是**變數本身**，不是當時的值；`for` 迴圈的 `i` 要先複製，`foreach` 的變數不用
- 多播委派：一個委派可以依序呼叫好幾個方法；只拿得到最後一個的回傳值，中間有一個丟出例外，後面就不執行
- 事件（event）：外面只能用 `+=` 訂閱、`-=` 取消，只有宣告它的類別能觸發；慣例用 `EventHandler<T>`
- 發布者活得比訂閱者久時，要取消訂閱，否則訂閱者會一直留在記憶體

### 觀念講解

**比喻：** 委派像寫著做法的紙條，交給誰，誰就能照著做。事件像飲料店的叫號：你登記「好了叫我」（訂閱），店家做好時通知所有登記的人（觸發），店家不必認識你；離開時要取消登記，不然店裡的名單會一直留著你。

#### 委派：把方法當成資料

`delegate decimal PriceRule(decimal price);` 宣告一種委派型別：收一個 `decimal`、回傳一個 `decimal` 的方法都放得進去。`PriceRule rule = MemberPrice;` 沒有寫括號，所以存進去的是方法本身；之後寫 `rule(100)` 才真的呼叫。

自己宣告委派型別的機會不多，.NET 已經準備好通用的：

| 型別 | 意思 | 例子 |
| --- | --- | --- |
| `Func<T, TResult>` | 收 `T`、回傳 `TResult`（最後一個型別一定是回傳值） | `Func<decimal, decimal>` |
| `Func<TResult>` | 不收參數、有回傳值 | `Func<int>` |
| `Action<T>`、`Action` | 做完就好，沒有回傳值 | `Action<string>` |
| `Predicate<T>` | 收 `T`、回傳 `bool` | `List<T>.Find` 的參數 |

委派看的是型別，不只看長相：`PriceRule` 和 `Func<decimal, decimal>` 的參數與回傳型別相同，仍然不能互相指派（CS0029）。

最常見的用途是「流程固定，其中一步由呼叫的人決定」。範例的 `Apply` 負責逐一處理每個價格，怎麼算由傳進來的方法決定。[第 20 章](../../04-linq/20-dictionary-and-linq/README.zh-TW.md)的 `Where`、`Select` 就是這樣做的。

#### 閉包：捕捉的是變數，不是值

Lambda 可以使用外面的變數，這叫**捕捉**（capture），Lambda 和它捕捉的變數合起來叫**閉包**（closure）。有兩個後果：

- **看到的是呼叫當下的值**。範例先建立 `price * discount` 的 Lambda，再把 `discount` 從 0.9 改成 0.5，呼叫時算出來的是 50。
- **變數會活得更久**。`CreateCounter` 的 `count` 是區域變數，但方法結束後還在，因為回傳的 Lambda 還要用它，所以能接著數 1、2、3。

最有名的陷阱是 `for` 迴圈：整個迴圈只有一個 `i`，三個 Lambda 共用它，等到呼叫時 `i` 已經是 3，結果是 3、3、3。在迴圈裡宣告 `int copy = i;`，每一圈都是新的變數，結果就是 0、1、2。`foreach` 的變數每一圈本來就是新的，不用複製。這在延後執行的程式特別容易遇到，例如在迴圈裡用 `Task.Run(() => ...)` 啟動工作。

#### 多播委派：一次呼叫好幾個

`+=` 把方法加進委派，呼叫時依加入的順序一個一個執行；`-=` 移除。要記得兩件事：

- **回傳值只剩最後一個**。範例的 `combined(100)` 得到 80，前面算出的 90 被丟掉。全部都要的話，用 `GetInvocationList()` 拿出來逐一呼叫。`Func<Task>` 也一樣：`await` 只等到最後一個方法的工作。
- **例外會中斷後面的方法**。範例的第二個方法丟出例外，第三個就沒有執行，例外則傳回給呼叫的人。

#### 事件：有保護的委派

如果把委派直接做成公開欄位，外面的程式可以用 `=` 蓋掉別人的訂閱，也可以自己假裝觸發。加上 `event` 之後，類別外面只能寫 `+=` 和 `-=`，其他寫法都是編譯錯誤 CS0070。

.NET 的事件有固定的寫法：

- 委派型別用 `EventHandler<T>`，也就是收兩個參數（`object? sender` 是誰發出的，`e` 是附帶的資料）、沒有回傳值。不帶資料時用 `EventHandler`，觸發時傳 `EventArgs.Empty`。
- 資料類別的名稱以 `EventArgs` 結尾，屬性做成唯讀，因為所有訂閱者拿到的是同一個物件。傳統上會繼承 `EventArgs`，現在的 `EventHandler<T>` 已經不要求。
- 觸發的程式放在 `protected virtual void OnXxx(...)` 裡，讓衍生類別可以改寫。
- 用 `DrinkReady?.Invoke(this, e)` 觸發。沒有人訂閱時事件是 `null`，直接呼叫會丟出 `NullReferenceException`。

**怎麼選：** 需要對方提供一個做法才能完成工作（排序要怎麼比、折扣要怎麼算），用委派參數；只是通知「發生了」，有沒有人聽都照常運作，用事件。[第 13 章](../../02-fundamentals/13-ddd-domain-model/README.zh-TW.md)的「領域事件」名字很像，但那是存在清單裡的一般物件，不是 C# 的 `event`。

#### 取消訂閱與記憶體洩漏

`-=` 要交回**同一個**方法。兩個長得一樣的 Lambda 是兩個不同的方法，範例用另一個 Lambda 取消，訂閱數還是 1，而且不會有任何錯誤訊息。之後需要取消的話，就用有名字的方法，或先把 Lambda 存進變數。

訂閱時，發布者手上的委派會指著訂閱者。只要發布者還在，記憶體回收（GC）就不會回收訂閱者，就算程式其他地方已經不用它。範例第 7 段用弱參考確認：忘記取消的顧客回收之後還在（`True`），有取消的已經被回收（`False`）。如果發布者活得和程式一樣久（例如 `static` 事件或單例服務），訂閱者又一直新增，記憶體就會一路增加。常見做法是讓訂閱者實作 `IDisposable`，在 `Dispose` 裡 `-=`（見[第 16 章](../../02-fundamentals/16-exception-handling/README.zh-TW.md)）。反過來，發布者和訂閱者一起消失時，不取消也沒關係。GC 怎麼判斷物件還要不要，見[第 28 章](../../07-advanced-topics/28-garbage-collection/README.zh-TW.md)。

### 範例程式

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

執行結果：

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

第 2 段的 45.0 和第 1 段的 80 小數位數不同，是因為 `decimal` 會保留算式的小數位數：乘以 `0.9m` 有一位，減 20 沒有。第 7 段呼叫 `GC.Collect()` 只是為了示範，一般程式不需要自己呼叫。

### C# 版本小知識

- **委派與事件（C# 1.0）**：從第一版就有。
- **匿名方法（C# 2.0）**：`delegate (int x) { return x * 2; }`，Lambda 的前身，現在幾乎都改寫成 Lambda。
- **Lambda（C# 3.0）**：`x => x * 2`，隨 LINQ 一起加入。
- **`foreach` 的變數每一圈都是新的（C# 5.0）**：之前的版本和 `for` 一樣共用一個變數，所以舊文章會說 `foreach` 也要先複製。
- **`?.Invoke`（C# 6.0）**：以前要先把事件存進區域變數，檢查不是 `null` 再呼叫。
- **`static` Lambda 與捨棄參數（C# 9）**：加上 `static` 就不能捕捉外面的變數（CS8820），可以避免不小心捕捉；用不到的參數寫成 `_`。
- **Lambda 的自然型別（C# 10）**：可以用 `var` 接，由編譯器推斷委派型別。
- **Lambda 參數預設值（C# 12）**：見[第 23 章](../23-methods/README.zh-TW.md)。

  ```csharp
  Func<int, int> square = static x => x * x;       // C# 9：static Lambda 不能捕捉外面的變數
  Func<int, int, int> first = (x, _) => x;         // C# 9：用 _ 丟掉用不到的參數
  var twice = (int x) => x * 2;                    // C# 10：編譯器推斷成 Func<int, int>
  ```

- **null 條件式指派（C# 14）**：訂閱也能寫成 `shop?.DrinkReady += handler;`，`shop` 是 `null` 就略過。同一版也讓事件可以宣告成 `partial`。

各版本的說明見[第 17 章](../../03-whats-new/17-csharp-versions-1-to-6/README.zh-TW.md)、[第 18 章](../../03-whats-new/18-csharp-versions-7-to-10/README.zh-TW.md)、[第 19 章](../../03-whats-new/19-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **存方法時多寫了括號**：`rule = MemberPrice(100)` 是先呼叫再存結果，型別對不上就會編譯錯誤；要存方法本身就不寫括號。
- **在 `for` 迴圈裡直接捕捉 `i`**：全部的 Lambda 會看到迴圈結束後的值，先複製到迴圈內的變數。
- **用 Lambda 訂閱，又想用同樣的 Lambda 取消**：取消不到，也沒有錯誤訊息。
- **同一個方法訂閱兩次**：每次觸發會執行兩次，`-=` 一次只移除一個。常見原因是把 `+=` 寫在會重複執行的地方，例如每次開啟畫面時。
- **一個訂閱者丟出例外，其他人就收不到**：訂閱者應該自己處理例外。發布者不能信任訂閱者時，可以逐一呼叫並分別接住：

  ```csharp
  foreach (EventHandler<DrinkReadyEventArgs> one in DrinkReady?.GetInvocationList() ?? [])
  {
      try { one(this, e); }
      catch (Exception ex) { Console.WriteLine($"有一個訂閱者失敗：{ex.Message}"); }
  }
  ```

- **在 `async` 事件處理常式裡讓例外跑出去**：事件沒有回傳值，所以只能寫成 `async void`，發布者接不到它的例外，程式可能因此直接結束。整段用 `try`／`catch` 包起來，原因見[第 21 章](../../05-asynchronous-programming/21-async-await/README.zh-TW.md)：

  ```csharp
  shop.DrinkReady += async (sender, e) =>
  {
      try
      {
          await SendMessageAsync(e.Name);
      }
      catch (Exception ex)
      {
          Console.WriteLine($"通知失敗：{ex.Message}");   // 例外留在這裡處理，不要讓它跑出去
      }
  };
  ```

### 資料來源與延伸閱讀

- [Microsoft Learn：Lambda 運算式、委派與事件](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/types/delegates-lambdas)
- [Microsoft Learn：委派和事件的簡介](https://learn.microsoft.com/zh-tw/dotnet/csharp/delegates-overview)
- [Microsoft Learn：委派的常見模式](https://learn.microsoft.com/zh-tw/dotnet/csharp/delegates-patterns)
- [Microsoft Learn：如何合併委派（多播委派）](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/delegates/how-to-combine-delegates-multicast-delegates)
- [Microsoft Learn：Lambda 運算式（捕捉外部變數、自然型別）](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/lambda-expressions)
- [Microsoft Learn：標準的 .NET 事件模式](https://learn.microsoft.com/zh-tw/dotnet/csharp/event-pattern)
- [Microsoft Learn：更新的 .NET Core 事件模式（`async` 訂閱者）](https://learn.microsoft.com/zh-tw/dotnet/csharp/modern-events)
- [Microsoft Learn：委派與事件怎麼選](https://learn.microsoft.com/zh-tw/dotnet/csharp/distinguish-delegates-events)
- [Microsoft Learn：如何訂閱及取消訂閱事件](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/events/how-to-subscribe-to-and-unsubscribe-from-events)
- [Microsoft Learn：C# 語言規格的陳述式（`foreach` 變數怎麼被捕捉）](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/language-specification/statements)
- [Eric Lippert：Closing over the loop variable considered harmful](https://ericlippert.com/2009/11/12/closing-over-the-loop-variable-considered-harmful-part-one/)（英文；作者當時在 C# 編譯器團隊，文章開頭註明 C# 5 改了 `foreach`）

以上連結皆於 2026-12-31 實際開啟確認。執行結果、編譯錯誤代碼，以及「同一個方法訂閱兩次」「`await` 只等最後一個」是在 .NET 11 實際執行確認的；第 7 段的回收結果在 Debug 與 Release 都一樣。C# 5.0 之前的 `foreach` 行為依上面的文章，沒有用舊編譯器實測。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 06-csharp-concepts/24-delegates-and-events
dotnet run
```

---

[← 上一章](../23-methods/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../../07-advanced-topics/25-reflection-and-attributes/README.zh-TW.md)
