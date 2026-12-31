# 第 23 章：方法

[English](README.md) ｜ 繁體中文

方法是把一段程式包起來、取個名字，之後只要喊名字就能重複使用。

### 重點摘要

- 定義並呼叫自己寫的方法
- 有回傳值（`int`、`double`、`bool`…）和沒有回傳值（`void`）的方法
- 參數與參數預設值

### 觀念講解

**比喻：** 方法像飲料店的「點餐代號」。你說「一杯 3 號，半糖」（呼叫方法並給參數），店員照固定步驟做好，再把飲料交給你（回傳值）。你不用每次都重講一遍做法。

- 方法名稱後的括號放**參數**，是方法做事需要的材料。
- 開頭的型別是**回傳型別**，`void` 代表「做完就好，不交回東西」。
- `return` 會把結果交回去，並立刻結束這個方法。

為什麼要拆方法：程式變長後，好名字的方法讓主程式讀起來像文章，例如 `if (IsEven(n))` 比 `if (n % 2 == 0)` 更好懂。

### 範例程式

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

### C# 版本小知識

- **參數預設值與具名引數（C# 4.0）**：範例程式的 `discount = 0.9` 就是選擇性參數。具名引數可以寫出參數名稱，順序也能換，正好避開「參數順序搞錯」的問題：

  ```csharp
  Console.WriteLine($"具名引數：{GetDiscountPrice(discount: 0.8, original: 1000)}");
  ```

- **運算式主體 `=>`（C# 6.0 起）**：只有一行的方法可以寫成 `int Square(int x) => x * x;`。
- **區域函式（C# 7.0）**：寫在主程式下方的方法，正式名稱就是區域函式，C# 7 才加入。
- **元組回傳多個值（C# 7.0）**：`(int Min, int Max) MinMax(int[] values)` 一次交回兩個值。
- **Lambda 參數預設值（C# 12）**：`var greet = (string who = "朋友") => $"嗨，{who}";`。

範例見 [第 17 章](../../03-whats-new/17-csharp-versions-1-to-6/README.zh-TW.md)、[第 18 章](../../03-whats-new/18-csharp-versions-7-to-10/README.zh-TW.md)、[第 19 章](../../03-whats-new/19-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **有回傳型別卻沒 `return`**：編譯器會說「並非所有程式碼路徑都會傳回值」。檢查 `if` 的每條路是否都有 `return`。
- **把 `Console.WriteLine` 當回傳**：方法裡印出結果，不等於把結果交回去。「印出 8」和「回傳 8」不同，後者才能拿去繼續計算。
- **參數順序搞錯**：`GetDiscountPrice(0.8, 1000)` 會把 0.8 當成原價、1000 當成折扣。乘法剛好算出一樣的 800，看起來沒錯反而更危險。參數要照定義的順序給。
- **補充：** 這裡用的是寫在主程式下方的方法（正式名稱叫「區域函式」）。從第 7 章開始，方法會改放進類別裡，那時會看到 `public`、`static` 等字。

### 資料來源與延伸閱讀

- [Microsoft Learn：方法](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/classes-and-structs/methods)
- [Microsoft Learn：方法參數與修飾詞](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/keywords/method-parameters)
- [Microsoft Learn：具名引數與選擇性引數](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/classes-and-structs/named-and-optional-arguments)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 06-csharp-concepts/23-methods
dotnet run
```

---

[← 上一章](../../05-asynchronous-programming/22-advanced-async/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../../07-advanced-topics/24-reflection-and-attributes/README.zh-TW.md)
