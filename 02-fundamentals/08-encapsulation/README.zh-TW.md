# 第 8 章：封裝、屬性與建構函式

[English](README.md) ｜ 繁體中文

封裝是「把資料鎖起來，只開放安全的操作方式」，讓物件自己保護自己的資料不被亂改。

### 重點摘要

- `public` 與 `private` 的差別
- 用屬性（`{ get; private set; }`）控制誰能讀、誰能改
- 建構函式讓物件一建立就有必要的資料
- 在方法或屬性裡檢查不合理的值
- 命名慣例：哪些名字用 PascalCase、哪些用 camelCase、私有欄位為什麼以 `_` 開頭

### 觀念講解

**比喻：** 銀行帳戶的餘額，你可以「看」，但不能自己打開金庫改數字，只能透過櫃台「存款」或「提款」，櫃台會檢查你的錢夠不夠。`private` 是金庫，`public` 方法是櫃台。

- **`private`**：只有類別自己能用。**`public`**：誰都能用。
- **屬性**：外表像欄位，但可以分開設定讀（`get`）和寫（`set`）的權限。`{ get; private set; }` 表示「誰都能看，只有我能改」。
- **建構函式**：名字和類別相同、沒有回傳型別，`new` 的時候會自動執行。用它確保「每個帳戶一開戶就有戶名」。
- 金額用 `decimal`，因為它算錢不會有小數誤差（`double` 算 0.1 + 0.2 會得到 0.30000000000000004）。

先回想上一章的 `Dog`：任何人都能寫 `dog1.Age = -5;`。封裝就是解決這個問題的方法。

**命名慣例：** C# 社群有一套大家都遵守的大小寫習慣，看名字就知道它是什麼：

| 對象 | 慣例 | 例子 |
| --- | --- | --- |
| 類別、結構、列舉、方法、屬性 | PascalCase：每個單字字首大寫 | `BankAccount`、`Deposit`、`Balance` |
| 介面 | `I` 開頭再接 PascalCase | `IShape`（[第 9 章](../09-inheritance-and-interfaces/README.zh-TW.md)） |
| 參數、區域變數 | camelCase：第一個字小寫 | `owner`、`initialBalance` |
| `private` 欄位 | `_` 開頭再接 camelCase | `_transactionCount` |
| 常數 | PascalCase | `Pi`（[第 2 章](../../01-get-started/02-variables-and-types/README.zh-TW.md)） |
| 非同步方法 | 結尾加 `Async` | `BoilWaterAsync`（[第 21 章](../../05-asynchronous-programming/21-async-await/README.zh-TW.md)） |

這些是慣例，編譯器不會檢查；名字本身的規則（例如不能用數字開頭）見第 2 章。範例裡的 `_transactionCount` 是私有欄位，外面透過唯讀屬性 `TransactionCount` 讀取，只有存款、提款成功時才會加一。

### 範例程式

```csharp
BankAccount account = new BankAccount("小明", 1000);
account.Deposit(500);
account.Withdraw(2000);   // 餘額不足，會被擋下
account.Withdraw(300);
Console.WriteLine($"{account.Owner} 的餘額：{account.Balance}");
Console.WriteLine($"成功的交易：{account.TransactionCount} 筆");
// account.Balance = 999999;  // 這行打開會編譯錯誤：外面不能直接改餘額

class BankAccount
{
    // 屬性：外面可以讀，只有類別自己能改
    public string Owner { get; }
    public decimal Balance { get; private set; }

    // 私有欄位：只給類別自己用，命名慣例是 _ 開頭的 camelCase
    private int _transactionCount;

    public int TransactionCount => _transactionCount;

    // 建構函式：new 的時候就把必要資料準備好
    public BankAccount(string owner, decimal initialBalance)
    {
        Owner = owner;
        Balance = initialBalance;
    }

    public void Deposit(decimal amount)
    {
        if (amount <= 0)
        {
            Console.WriteLine("存款金額要大於 0");
            return;
        }
        Balance += amount;
        _transactionCount++;
        Console.WriteLine($"存入 {amount}，餘額 {Balance}");
    }

    public void Withdraw(decimal amount)
    {
        if (amount > Balance)
        {
            Console.WriteLine($"餘額不足，無法提領 {amount}");
            return;
        }
        Balance -= amount;
        _transactionCount++;
        Console.WriteLine($"提領 {amount}，餘額 {Balance}");
    }
}
```

輸出最後兩行是「小明 的餘額：1200」和「成功的交易：2 筆」（被擋下的那次提領不算）。把註解那行打開，會看到編譯器擋下來的錯誤 CS0272（屬性的 set 存取子無法存取），這就是「編譯器幫你守門」。

### C# 版本小知識

屬性和建構函式的寫法，是這門語言變化最多的地方之一：

| 寫法 | 加入版本 |
| --- | --- |
| 屬性（自己寫欄位和 `get`／`set`） | C# 1.0 |
| `get` 和 `set` 用不同存取權限，例如 `private set` | C# 2.0 |
| 自動實作屬性 `{ get; set; }` | C# 3.0 |
| 唯讀自動屬性 `{ get; }`、屬性初始設定式 `= "（未命名）"` | C# 6.0 |
| `init`：只能在建立時設定 | C# 9 |
| `required`：建立時一定要給值 | C# 11 |
| 主要建構函式 `class BankAccount(string owner, decimal initialBalance)` | C# 12 |
| `field` 關鍵字 | C# 14 |

**`field` 關鍵字（C# 14）**：以前要驗證屬性的值，得自己宣告一個私有欄位（例如 `_score`）。現在可以用 `field` 代表編譯器產生的後援欄位，少寫一個欄位：

```csharp
public int Score
{
    get;
    set
    {
        if (value is < 0 or > 100)
        {
            Console.WriteLine($"分數 {value} 不合理，請輸入 0 到 100");
            return;
        }
        field = value;
    }
}
```

**主要建構函式（C# 12）**：把建構函式的參數直接寫在類別名稱後面：

```csharp
class BankAccount(string owner, decimal initialBalance)
{
    public string Owner { get; } = owner;
    public decimal Balance { get; private set; } = initialBalance;

    public void Deposit(decimal amount) => Balance += amount;
}
```

`init` 見 [第 18 章](../../03-whats-new/18-csharp-versions-7-to-10/README.zh-TW.md)，`required`、主要建構函式、`field` 見 [第 19 章](../../03-whats-new/19-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **建構函式寫了回傳型別**：`public void BankAccount(...)` 會變成普通方法，不是建構函式。建構函式沒有回傳型別。
- **參數和屬性同名搞混**：`Owner = owner;` 左邊大寫是屬性、右邊小寫是參數。大小寫一錯就變成自己指定給自己。
- **以為封裝是「藏起來不給看」**：重點是「只能用安全的方式改」，資料仍然可以讀。
- **在類別裡自己 `new` 需要的服務**：封裝的是自己的資料，不是別人的實作。類別需要寄信、存檔之類的服務時，改成從建構函式傳入介面，之後才換得掉、測得了，見[第 10 章](../10-solid-principles/README.zh-TW.md)的依賴反轉與依賴注入。
- **封裝只做到屬性，規則還是寫在外面**：屬性改成 `private set` 後，如果「能不能下單」「數量上限」這些規則仍然寫在別的服務裡，物件還是可能被弄成不合法的狀態。把規則也搬進物件的方法裡，見[第 13 章](../13-ddd-domain-model/README.zh-TW.md)的 DDD 領域模型。
- **以為命名慣例是編譯器的規定**：類別寫成 `bankAccount` 也能編譯，但讀的人會以為它是變數。照著慣例寫，別人一眼就分得出名字是型別、屬性還是區域變數。

### 資料來源與延伸閱讀

- [Microsoft Learn：類別、結構與記錄（物件導向與封裝）](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/object-oriented/)
- [Microsoft Learn：存取修飾詞](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/classes-and-structs/access-modifiers)
- [Microsoft Learn：屬性](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/classes-and-structs/properties)
- [Microsoft Learn：建構函式](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/classes-and-structs/constructors)
- [Microsoft Learn：識別碼名稱：規則和慣例](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/coding-style/identifier-names)
- [Microsoft Learn：命名指導方針](https://learn.microsoft.com/zh-tw/dotnet/standard/design-guidelines/naming-guidelines)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 02-fundamentals/08-encapsulation
dotnet run
```

---

[← 上一章](../07-classes-and-objects/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../09-inheritance-and-interfaces/README.zh-TW.md)
