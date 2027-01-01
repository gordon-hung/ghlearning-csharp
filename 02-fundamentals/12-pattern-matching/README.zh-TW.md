# 第 12 章：模式比對深入

[English](README.md) ｜ 繁體中文

[第 4 章](../../01-get-started/04-conditionals/README.zh-TW.md)用過 `switch` 運算式和 `is null`。這一章把所有模式組合起來：依物件的形狀、型別和清單的內容分流，並讓編譯器檢查有沒有漏掉情況。

前置知識：[第 9 章 繼承、多型與介面](../09-inheritance-and-interfaces/README.zh-TW.md)、[第 10 章 record 與 struct](../10-records-and-structs/README.zh-TW.md)（位置模式用到解構）。

### 重點摘要

- 模式描述「值長什麼樣子」，可以一層一層組合，還能順便取出需要的部分
- 由上往下比對，第一個符合的就是結果，所以特殊的情況寫在前面
- 模式只能和**常數**比較；要和另一個變數比，用 `when`
- 清單模式 `[var first, .., var last]` 比對整串的長度與內容
- `switch` 運算式漏掉情況時，編譯器會警告；搭配 `closed` 型別最有用，不要用 `_` 蓋掉
- `not 1 or 2` 的意思是「(不是 1) 或 2」，要寫成 `not (1 or 2)`

### 觀念講解

**比喻：** 模式比對像郵局的分信員。看一眼信封：「寄到花蓮或台東的放這格、貼限時郵票的放那格、其他的放這裡」。他看的是信的**樣子**，不是一步一步問問題；而且從第一格開始比，符合就放進去，不會再看後面的格子。

#### 所有的模式

| 模式 | 寫法 | 符合的條件 |
| --- | --- | --- |
| 常數 | `42`、`null`、`"台北"` | 等於這個常數 |
| 型別、宣告 | `string`、`string s` | 是這個型別而且不是 null；後者順便取出來 |
| 關聯 | `>= 1000`、`< 0` | 大小關係成立 |
| 邏輯 | `and`、`or`、`not` | 組合其他模式 |
| 屬性 | `{ Total: >= 1000 }`、`{ Buyer.IsVip: true }` | 不是 null，而且每個屬性都符合 |
| 位置 | `(0, _)` | 解構之後，每個位置都符合 |
| 清單 | `[]`、`["add", var item]`、`[1, ..]` | 長度與每個元素都符合 |
| `var` | `var x` | **一定**符合，包括 null，只是取個名字 |
| 捨棄 | `_` | 一定符合，不取名字 |

屬性模式遇到 null 就是不符合，不會丟例外。範例第 1 段沒有買家的訂單，`{ Buyer: { IsVip: true } }` 直接跳過，不用先檢查 null。

#### `is`、`switch` 陳述式、`switch` 運算式

- 只問一個問題：`if (x is ...)`
- 每種情況算出一個值：`switch` **運算式**，漏掉情況會警告
- 每種情況要做好幾件事：`switch` **陳述式**，漏掉情況**不會**警告，就直接跳過

#### 元組模式：把規則寫成表格

`(state, step) switch` 同時看兩個值，每一行就是一條規則，讀起來和規格書上的表格一樣，比巢狀的 `if` 容易檢查。範例第 3 段用它寫了投幣式閘門的狀態機。

模式裡不能寫變數。`var (x, y) when x == y` 先取出兩個值，再用 `when` 比較。有 `when` 的那一行，編譯器一律當成「可能不符合」，不會算進完整性檢查。

#### 清單模式

- `[]` 是空的；`["add", var item]` 是剛好兩個元素，第一個是 `"add"`。
- `..` 代表其餘任意個，一個清單模式裡最多只能有一個。`.. var items` 把其餘的部分取出來；對陣列和 `List<T>` 來說是**新的一份複本**，`Span<T>` 則不用複製。
- 陣列、`List<T>`、`string`、`Span<T>` 都可以用。`IEnumerable<T>` 不行，因為不知道長度，也不能用索引讀取（CS8985）。

它很適合解析指令、CSV 的一列這類「形狀固定」的資料。

#### 讓編譯器檢查有沒有漏

```csharp
closed record class Payment;
record class Cash(decimal Amount) : Payment;
record class Card(string LastFour) : Payment;
record class Transfer(string BankCode) : Payment;
```

`closed` 表示只能在這個組件裡衍生，所以編譯器知道所有的可能。`switch` 列出三種就完整了；之後新增第四種付款方式，所有漏掉的地方都會出現警告 CS8509，等於自動列出要修改的清單。

**不要為了消除警告而加 `_`**：加了之後，新增的情況會默默走進 `_`，再也沒有人提醒。

`enum` 不一樣：它可以裝沒有定義的數字，例如 `(State)99`。列出所有名稱之後還會有警告 CS8524，執行時遇到就丟 `SwitchExpressionException`。加上 `_ => throw new ArgumentOutOfRangeException(...)`，代價是以後新增名稱時不會提醒；想保留提醒，就像範例一樣只關掉 CS8524。

#### 模式比對還是多型

| 情況 | 用 |
| --- | --- |
| 常常新增**型別**，操作固定 | 多型：新的類別自己實作（見[第 9 章](../09-inheritance-and-interfaces/README.zh-TW.md)） |
| 型別固定，常常新增**操作** | 模式比對：新增一個方法就好 |
| 型別不是你寫的，不能加方法 | 模式比對 |

### 範例程式

```csharp
using System.Runtime.CompilerServices;

// ===== 1. 把各種模式組合起來 =====
Console.WriteLine("== 1. 組合模式：運費 ==");
Order[] orders =
[
    new("台北", 1500, new Member("小明", IsVip: false)),
    new("台北", 300, new Member("小華", IsVip: true)),
    new("花蓮", 300, null),
    new("台北", 300, null),
];
foreach (Order order in orders)
{
    Console.WriteLine($"{order.City} {order.Total} 元：運費 {ShippingFee(order)}");
}

static int ShippingFee(Order order) => order switch
{
    { Total: >= 1000 } => 0,                                // 屬性模式 + 關聯模式
    { Buyer: { IsVip: true } } => 0,                        // 巢狀；也可以寫成 { Buyer.IsVip: true }
    { City: "花蓮" or "台東" } => 150,                      // 常數模式 + 邏輯模式
    _ => 80,
};

// ===== 2. 型別模式：不同型別，不同處理 =====
Console.WriteLine("\n== 2. 型別模式 ==");
object?[] values = [42, -5, "你好", "", new List<int> { 1, 2 }, 3.5, null];
foreach (object? value in values)
{
    Console.WriteLine(Describe(value));
}

static string Describe(object? value) => value switch
{
    int and < 0 => "負整數",                                // 型別 + 條件，不需要變數
    int n => $"整數 {n}",                                   // 宣告模式：順便取出來
    string { Length: 0 } => "空字串",
    string s => $"字串「{s}」",
    IEnumerable<int> numbers => $"一串整數，總和 {numbers.Sum()}",
    null => "null",
    _ => $"其他：{value.GetType().Name}",
};

// ===== 3. 位置模式與元組：同時看好幾個值 =====
Console.WriteLine("\n== 3. 位置模式與元組 ==");
Console.WriteLine($"{Where(new Point(0, 0))}、{Where(new Point(0, 5))}、{Where(new Point(3, 3))}、{Where(new Point(2, -1))}");

static string Where(Point point) => point switch
{
    (0, 0) => "原點",                                       // record 自動有 Deconstruct，所以可以用位置比對
    (0, _) or (_, 0) => "在軸上",
    var (x, y) when x == y => "在對角線上",                  // 模式只能和常數比；兩個變數互比要用 when
    _ => "其他",
};

State state = State.Idle;
foreach (Input step in new[] { Input.Coin, Input.Coin, Input.Push, Input.Push })
{
    State next = (state, step) switch                       // 狀態機：一行就是一條規則
    {
        (State.Idle, Input.Coin) => State.Paid,
        (State.Paid, Input.Push) => State.Idle,
        (var current, _) => current,                        // 其他組合：維持原狀
    };
    Console.WriteLine($"{state} + {step} → {next}");
    state = next;
}

// ===== 4. 清單模式：比對整串的形狀 =====
Console.WriteLine("\n== 4. 清單模式：解析指令 ==");
foreach (string line in new[] { "add 紅茶 3", "add 紅茶", "remove 紅茶 綠茶", "add 紅茶 三", "" })
{
    Console.WriteLine($"「{line}」→ {Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries))}");
}

static string Parse(string[] parts) => parts switch
{
    [] => "沒有輸入",
    ["add", var item] => $"加 1 個{item}",
    ["add", var item, var text] when int.TryParse(text, out int count) => $"加 {count} 個{item}",
    ["remove", .. var items] => $"移除 {items.Length} 種",   // .. 是其餘的部分，可以取出來
    [var command, ..] => $"看不懂 {command}",
};

Console.WriteLine($"頭尾相同：{IsSameEnds([1, 2, 1])}、{IsSameEnds([1, 2])}");
static bool IsSameEnds(int[] numbers) => numbers is [var first, .., var last] && first == last;

// ===== 5. 完整性：漏掉的情況，編譯器會提醒 =====
Console.WriteLine("\n== 5. 完整性檢查 ==");
Payment[] payments = [new Cash(100), new Card("1234"), new Transfer("822")];
foreach (Payment payment in payments)
{
    Console.WriteLine(Pay(payment));
}

// Payment 是 closed，編譯器知道只有三種；少寫一種會得到警告 CS8509，所以不要用 _ 蓋過去
static string Pay(Payment payment) => payment switch
{
    Cash { Amount: var amount } => $"現金 {amount} 元",
    Card { LastFour: var digits } => $"信用卡末四碼 {digits}",
    Transfer(var bank) => $"從 {bank} 銀行轉帳",
};

try
{
    Console.WriteLine(NameOf((State)99));
}
catch (SwitchExpressionException ex)
{
    Console.WriteLine($"enum 收到沒有定義的值：{ex.GetType().Name}");
}

#pragma warning disable CS8524                                // 沒有處理「未定義的 enum 值」，這裡故意示範會怎樣
static string NameOf(State state) => state switch
{
    State.Idle => "等待投幣",
    State.Paid => "已付款",
};
#pragma warning restore CS8524

// ===== 6. 三個容易寫錯的地方 =====
Console.WriteLine("\n== 6. 容易寫錯的地方 ==");
int number = 2;
Console.WriteLine($"2 不是 1 也不是 2？not (1 or 2)：{number is not (1 or 2)}");
#pragma warning disable CS9336                                // 編譯器會提醒 or 後面是多餘的，這裡故意示範
Console.WriteLine($"漏了括號，not 1 or 2：{number is not 1 or 2}");
#pragma warning restore CS9336
string? text = null;
Console.WriteLine($"null is var x：{text is var x}，null is {{ }}：{text is { }}，null is string：{text is string}");
double result = Math.Sqrt(-1);                                // 負數開根號得到 NaN
Console.WriteLine($"NaN 用 is 比：{result is double.NaN}，用 == 比：{result == double.NaN}");

// ---- 型別 ----
record Member(string Name, bool IsVip);
record Order(string City, decimal Total, Member? Buyer);
record Point(int X, int Y);

enum State { Idle, Paid }
enum Input { Coin, Push }

closed record class Payment;                                  // C# 15：只能在這個組件裡衍生
record class Cash(decimal Amount) : Payment;
record class Card(string LastFour) : Payment;
record class Transfer(string BankCode) : Payment;
```

執行結果：

```
== 1. 組合模式：運費 ==
台北 1500 元：運費 0
台北 300 元：運費 0
花蓮 300 元：運費 150
台北 300 元：運費 80

== 2. 型別模式 ==
整數 42
負整數
字串「你好」
空字串
一串整數，總和 3
其他：Double
null

== 3. 位置模式與元組 ==
原點、在軸上、在對角線上、其他
Idle + Coin → Paid
Paid + Coin → Paid
Paid + Push → Idle
Idle + Push → Idle

== 4. 清單模式：解析指令 ==
「add 紅茶 3」→ 加 3 個紅茶
「add 紅茶」→ 加 1 個紅茶
「remove 紅茶 綠茶」→ 移除 2 種
「add 紅茶 三」→ 看不懂 add
「」→ 沒有輸入
頭尾相同：True、False

== 5. 完整性檢查 ==
現金 100 元
信用卡末四碼 1234
從 822 銀行轉帳
enum 收到沒有定義的值：SwitchExpressionException

== 6. 容易寫錯的地方 ==
2 不是 1 也不是 2？not (1 or 2)：False
漏了括號，not 1 or 2：True
null is var x：True，null is { }：False，null is string：False
NaN 用 is 比：True，用 == 比：False
```

### C# 版本小知識

- **型別、常數、`var` 模式與 `when`（C# 7.0）**
- **`switch` 運算式、屬性、位置、元組模式（C# 8）**
- **關聯、邏輯模式（C# 9）**、**`{ Buyer.IsVip: true }` 直接往下寫（C# 10）**
- **清單模式（C# 11）**
- **`closed` 與 `union`（C# 15）**：編譯器知道所有的可能，不需要 `_`。

版本介紹見[第 22 章](../../03-whats-new/22-csharp-versions-7-to-10/README.zh-TW.md)與[第 23 章](../../03-whats-new/23-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **把範圍大的寫在前面**：`> 5` 之後的 `> 8` 永遠比不到，編譯失敗（CS8510）。
- **`is not 1 or 2`**：`not` 先結合，2 也會符合。編譯器會提出警告 CS9336，不要忽略。
- **拿變數當模式**：`x is limit` 編譯失敗（CS9135），寫 `x == limit`。
- **用 `is var x` 檢查有沒有值**：它連 null 都符合。要檢查不是 null 並取名，寫 `is { } x`。
- **用 `is` 判斷自訂了 `==` 的型別是不是 null，以為會呼叫 `==`**：`is null` 不會，這正是建議用它的原因。
- **浮點數的 NaN**：`x == double.NaN` 永遠是 `False`，`x is double.NaN` 或 `double.IsNaN(x)` 才對。
- **一個 `switch` 塞進太多規則**：超過一個畫面就拆成幾個有名字的方法。

### 資料來源與延伸閱讀

- [Microsoft Learn：模式比對概觀](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/patterns/pattern-matching)
- [Microsoft Learn：清單模式](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/patterns/list-patterns)
- [Microsoft Learn：模式（語言參考）](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/patterns)（每種模式的完整規則）
- [Microsoft Learn：switch 運算式](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/switch-expression)
- [Microsoft Learn：使用模式比對建立演算法](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/tutorials/build-algorithms-using-pattern-matching)

以上連結皆於 2027-01-01 實際開啟確認。編譯錯誤 CS8510、CS9135 與警告 CS8509、CS8524、CS9336，以及哪些型別可以用清單模式，都在 repo 外的暫存專案實際編譯確認過。這一章沒有效能比較，所以沒有量測專案。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 02-fundamentals/12-pattern-matching
dotnet run
```

---

[← 上一章](../11-nullable-reference-types/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../13-iterators-and-collections/README.zh-TW.md)
