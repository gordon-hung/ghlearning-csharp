# 第 9 章：封裝、屬性與建構函式

[English](README.md) ｜ 繁體中文

封裝是「把資料鎖起來，只開放安全的操作方式」，讓物件自己保護自己的資料不被亂改。

### 重點摘要

- `public` 與 `private` 的差別
- 用屬性（`{ get; private set; }`）控制誰能讀、誰能改
- 建構函式讓物件一建立就有必要的資料
- 在方法或屬性裡檢查不合理的值

### 觀念講解

**比喻：** 銀行帳戶的餘額，你可以「看」，但不能自己打開金庫改數字，只能透過櫃台「存款」或「提款」，櫃台會檢查你的錢夠不夠。`private` 是金庫，`public` 方法是櫃台。

- **`private`**：只有類別自己能用。**`public`**：誰都能用。
- **屬性**：外表像欄位，但可以分開設定讀（`get`）和寫（`set`）的權限。`{ get; private set; }` 表示「誰都能看，只有我能改」。
- **建構函式**：名字和類別相同、沒有回傳型別，`new` 的時候會自動執行。用它確保「每個帳戶一開戶就有戶名」。
- 金額用 `decimal`，因為它算錢不會有小數誤差（`double` 算 0.1 + 0.2 會得到 0.30000000000000004）。

先回想上一章的 `Dog`：任何人都能寫 `dog1.Age = -5;`。封裝就是解決這個問題的方法。

### 範例程式

```csharp
BankAccount account = new BankAccount("小明", 1000);
account.Deposit(500);
account.Withdraw(2000);   // 餘額不足，會被擋下
account.Withdraw(300);
Console.WriteLine($"{account.Owner} 的餘額：{account.Balance}");
// account.Balance = 999999;  // 這行打開會編譯錯誤：外面不能直接改餘額

class BankAccount
{
    // 屬性：外面可以讀，只有類別自己能改
    public string Owner { get; }
    public decimal Balance { get; private set; }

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
        Console.WriteLine($"提領 {amount}，餘額 {Balance}");
    }
}
```

輸出最後一行是「小明 的餘額：1200」。把註解那行打開，會看到編譯器擋下來的錯誤 CS0272（屬性的 set 存取子無法存取），這就是「編譯器幫你守門」。

### 常見錯誤

- **建構函式寫了回傳型別**：`public void BankAccount(...)` 會變成普通方法，不是建構函式。建構函式沒有回傳型別。
- **參數和屬性同名搞混**：`Owner = owner;` 左邊大寫是屬性、右邊小寫是參數。大小寫一錯就變成自己指定給自己。
- **以為封裝是「藏起來不給看」**：重點是「只能用安全的方式改」，資料仍然可以讀。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd chapters/09-encapsulation
dotnet run
```

---

[← 上一章](../08-classes-and-objects/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../10-inheritance-and-interfaces/README.zh-TW.md)
