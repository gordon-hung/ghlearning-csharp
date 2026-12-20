# 第 6 課：方法

**Lesson 6: Methods**

[繁體中文](#繁體中文) ｜ [English](#english)

## 繁體中文

方法是把一段程式包起來、取個名字，之後只要喊名字就能重複使用。

### 本課目標

- 定義並呼叫自己寫的方法
- 分辨有回傳值（`int`、`double`、`bool`…）和沒有回傳值（`void`）的方法
- 使用參數與參數預設值

### 講解重點

**比喻：** 方法像飲料店的「點餐代號」。你說「一杯 3 號，半糖」（呼叫方法並給參數），店員照固定步驟做好，再把飲料交給你（回傳值）。你不用每次都重講一遍做法。

- 方法名稱後的括號放**參數**，是方法做事需要的材料。
- 開頭的型別是**回傳型別**，`void` 代表「做完就好，不交回東西」。
- `return` 會把結果交回去，並立刻結束這個方法。

為什麼要拆方法：程式變長後，好名字的方法讓主程式讀起來像文章，例如 `if (IsEven(n))` 比 `if (n % 2 == 0)` 更好懂。

### 示範程式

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

輸出最後一行是「一般價 900，VIP 價 800」。

### 常見錯誤與教學提醒

- **有回傳型別卻沒 `return`**：編譯器會說「並非所有程式碼路徑都會傳回值」。帶學生檢查 `if` 的每條路是否都有 `return`。
- **把 `Console.WriteLine` 當回傳**：方法裡印出結果，不等於把結果交回去。讓學生比較「印出 8」和「回傳 8」的差別，後者才能拿去繼續計算。
- **參數順序搞錯**：`GetDiscountPrice(0.8, 1000)` 會把 0.8 當成原價、1000 當成折扣。乘法剛好算出一樣的 800，看起來沒錯反而更危險。提醒學生參數要照定義的順序給，這也是很好的討論題。
- 這裡用的是寫在主程式下方的方法（正式名稱叫「區域函式」）。第 8 課開始，方法會改放進類別裡，那時會看到 `public`、`static` 等字，先跟學生預告。

### 執行本課範例

本資料夾就是一個可執行的主控台專案，示範程式放在 [`Program.cs`](Program.cs)。

```
cd lessons/06-methods
dotnet run
```

## English

A method wraps a piece of code and gives it a name, so you can reuse it just by calling that name.

### Lesson goals

- Define and call your own methods
- Tell methods that return a value (`int`, `double`, `bool`, …) from those that don't (`void`)
- Use parameters and default parameter values

### Key ideas

**Analogy:** a method is like a drink shop's "order number". You say "one number 3, half sugar" (call the method and pass arguments); the staff follow fixed steps and hand you the drink (the return value). You don't have to explain the recipe every time.

- The parentheses after the method name hold the **parameters**: the ingredients the method needs.
- The type at the front is the **return type**; `void` means "just do the job, hand nothing back".
- `return` hands the result back and ends the method immediately.

Why split code into methods: as programs grow, well-named methods make the main program read like prose; `if (IsEven(n))` is clearer than `if (n % 2 == 0)`.

### Demo code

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

### Common mistakes and teaching tips

- **A return type but no `return`**: the compiler says "not all code paths return a value". Have students check that every branch of the `if` has a `return`.
- **Treating `Console.WriteLine` as returning**: printing a result inside a method is not the same as handing it back. Compare "print 8" with "return 8": only the second can be used in further calculations.
- **Arguments in the wrong order**: `GetDiscountPrice(0.8, 1000)` treats 0.8 as the price and 1000 as the discount. Multiplication happens to give the same 800, which looks right and is therefore even more dangerous. Remind students to pass arguments in the order they are defined; it also makes a good discussion question.
- These methods are written below the main program (their official name is "local functions"). From Lesson 8 on, methods move into classes and words like `public` and `static` appear; give students a heads-up.

### Run this lesson's sample

This folder is a runnable console project; the demo code is in [`Program.cs`](Program.cs).

```
cd lessons/06-methods
dotnet run
```

Comments, prompts and output in the sample code are in Traditional Chinese.

---

[← 第 5 課 / Lesson 5](../05-loops/README.md) ｜ [課程目錄 / Contents](../../README.md) ｜ [第 7 課 / Lesson 7 →](../07-arrays-and-lists/README.md)
