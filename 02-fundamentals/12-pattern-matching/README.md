# Chapter 12: Pattern matching in depth

English ｜ [繁體中文](README.zh-TW.md)

[Chapter 4](../../01-get-started/04-conditionals/README.md) used `switch` expressions and `is null`. This chapter combines all the patterns: branching on an object's shape and type and on a list's contents, and letting the compiler check that no case is missing.

Background: [Chapter 9 Inheritance, polymorphism and interfaces](../09-inheritance-and-interfaces/README.md), [Chapter 10 Records and structs](../10-records-and-structs/README.md) (positional patterns use deconstruction).

### At a glance

- A pattern describes what a value looks like; patterns nest, and can pull out the parts you need
- Matching goes from top to bottom and the first match wins, so write special cases first
- Patterns only compare with **constants**; to compare with another variable, use `when`
- The list pattern `[var first, .., var last]` matches the length and contents of a whole sequence
- The compiler warns when a `switch` expression misses a case; this is most useful with `closed` types, so don't hide it with `_`
- `not 1 or 2` means "(not 1) or 2"; write `not (1 or 2)`

### Concepts

**Analogy:** pattern matching is like a mail sorter glancing at envelopes: "Hualien or Taitung here, express stamps there, everything else here". The sorter looks at what the letter **looks like** rather than asking questions one at a time, starts from the first slot, and doesn't look further once one fits.

#### All the patterns

| Pattern | Written as | Matches when |
| --- | --- | --- |
| Constant | `42`, `null`, `"台北"` | equal to the constant |
| Type, declaration | `string`, `string s` | it's that type and not null; the second also gives it a name |
| Relational | `>= 1000`, `< 0` | the comparison is true |
| Logical | `and`, `or`, `not` | combines other patterns |
| Property | `{ Total: >= 1000 }`, `{ Buyer.IsVip: true }` | not null, and every property matches |
| Positional | `(0, _)` | every position matches after deconstruction |
| List | `[]`, `["add", var item]`, `[1, ..]` | the length and every element match |
| `var` | `var x` | **always**, including null; it only gives a name |
| Discard | `_` | always, without a name |

A property pattern simply doesn't match null, and doesn't throw. In section 1, `{ Buyer: { IsVip: true } }` is skipped for an order without a buyer, with no null check first.

#### `is`, `switch` statements and `switch` expressions

- One question: `if (x is ...)`
- A value for each case: a `switch` **expression**, which warns about missing cases
- Several things to do in each case: a `switch` **statement**, which **doesn't** warn about missing cases and just skips them

#### Tuple patterns: rules as a table

`(state, step) switch` looks at two values at once, and each line is one rule. It reads like the table in a specification and is easier to check than nested `if`s. Section 3 uses it for the state machine of a coin-operated gate.

Variables can't be used in patterns. `var (x, y) when x == y` takes out both values and compares them with `when`. The compiler always treats a line with `when` as one that might not match, so it doesn't count toward completeness.

#### List patterns

- `[]` is empty; `["add", var item]` is exactly two elements, the first being `"add"`.
- `..` stands for any number of remaining elements, and a list pattern can have at most one. `.. var items` takes them out; for an array or a `List<T>` that's a **new copy**, while a `Span<T>` doesn't copy.
- Arrays, `List<T>`, `string` and `Span<T>` all work. `IEnumerable<T>` doesn't, because its length isn't known and it can't be read by index (CS8985).

They suit data with a fixed shape, such as commands or a row of CSV.

#### Letting the compiler find missing cases

```csharp
closed record class Payment;
record class Cash(decimal Amount) : Payment;
record class Card(string LastFour) : Payment;
record class Transfer(string BankCode) : Payment;
```

`closed` means it can only be derived from in this assembly, so the compiler knows every possibility. Listing the three is complete. When you add a fourth payment method later, every place that misses it gets warning CS8509, which gives you the list of places to change.

**Don't add `_` just to silence the warning**: new cases would then quietly fall into `_` and nobody would tell you.

An `enum` is different: it can hold undefined numbers such as `(State)99`. After you list every name there's still warning CS8524, and meeting one at run time throws `SwitchExpressionException`. You can add `_ => throw new ArgumentOutOfRangeException(...)`, at the cost of no reminder when names are added; to keep the reminder, turn off only CS8524, as the example does.

#### Pattern matching or polymorphism?

| Situation | Use |
| --- | --- |
| you often add **types** and the operations are fixed | polymorphism: each new class implements them (see [Chapter 9](../09-inheritance-and-interfaces/README.md)) |
| the types are fixed and you often add **operations** | pattern matching: just add a method |
| you didn't write the types and can't add methods | pattern matching |

### Example code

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

Output:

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

What the output shows, section by section:

- **Section 1**: shipping is free from 1,000 or for a VIP, 150 to Hualien or Taitung and 80 otherwise; orders without a buyer cause no error.
- **Section 2**: each value takes the first line that fits, so -5 is "a negative integer" and the empty string has its own line.
- **Section 3**: the points are the origin, on an axis, on the diagonal, and other; the gate only changes state for a coin while idle or a push after paying.
- **Section 4**: commands are split by shape; "三" isn't a number, so that `add` falls through to "don't understand".
- **Section 5**: all three payment types are handled without `_`; an undefined enum value throws.
- **Section 6**: for 2, the version with parentheses is False and the one without is True; `var` matches null, the others don't; `is` recognizes NaN and `==` doesn't.

### C# version notes

- **Type, constant and `var` patterns, `when` (C# 7.0)**
- **`switch` expressions, property, positional and tuple patterns (C# 8)**
- **Relational and logical patterns (C# 9)**, **`{ Buyer.IsVip: true }` with a dot (C# 10)**
- **List patterns (C# 11)**
- **`closed` and `union` (C# 15)**: the compiler knows every possibility, so `_` isn't needed.

For an overview by version, see [Chapter 22](../../03-whats-new/22-csharp-versions-7-to-10/README.md) and [Chapter 23](../../03-whats-new/23-csharp-versions-11-to-15/README.md).

### Common mistakes

- **Writing the wider case first**: `> 8` after `> 5` can never match and doesn't compile (CS8510).
- **`is not 1 or 2`**: `not` binds first, so 2 matches too. The compiler gives warning CS9336; don't ignore it.
- **Using a variable as a pattern**: `x is limit` doesn't compile (CS9135); write `x == limit`.
- **Checking for a value with `is var x`**: it matches even null. To check for non-null and give a name, write `is { } x`.
- **Expecting `is null` to call a custom `==`**: it doesn't, which is exactly why it's recommended.
- **NaN in floating point**: `x == double.NaN` is always `False`; use `x is double.NaN` or `double.IsNaN(x)`.
- **Too many rules in one `switch`**: once it's longer than a screen, split it into methods with names.

### Sources and further reading

- [Microsoft Learn: Pattern matching overview](https://learn.microsoft.com/dotnet/csharp/fundamentals/patterns/pattern-matching)
- [Microsoft Learn: List patterns](https://learn.microsoft.com/dotnet/csharp/fundamentals/patterns/list-patterns)
- [Microsoft Learn: Patterns (language reference)](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/patterns) (the full rules for each pattern)
- [Microsoft Learn: switch expression](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/switch-expression)
- [Microsoft Learn: Build algorithms using pattern matching](https://learn.microsoft.com/dotnet/csharp/fundamentals/tutorials/build-algorithms-using-pattern-matching)

All links were opened and checked on 2027-01-01. The compile errors CS8510 and CS9135, the warnings CS8509, CS8524 and CS9336, and which types work with list patterns were confirmed by compiling scratch projects outside the repository. This chapter has no performance comparison, so it has no benchmark project.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 02-fundamentals/12-pattern-matching
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../11-nullable-reference-types/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../13-iterators-and-collections/README.md)
