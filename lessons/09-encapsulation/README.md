# 第 9 課：封裝、屬性與建構函式

**Lesson 9: Encapsulation, Properties and Constructors**

[繁體中文](#繁體中文) ｜ [English](#english)

## 繁體中文

封裝是「把資料鎖起來，只開放安全的操作方式」，讓物件自己保護自己的資料不被亂改。

### 本課目標

- 說出 `public` 與 `private` 的差別
- 用屬性（`{ get; private set; }`）控制誰能讀、誰能改
- 寫建構函式，讓物件一建立就有必要的資料
- 在方法或屬性裡檢查不合理的值

### 講解重點

**比喻：** 銀行帳戶的餘額，你可以「看」，但不能自己打開金庫改數字，只能透過櫃台「存款」或「提款」，櫃台會檢查你的錢夠不夠。`private` 是金庫，`public` 方法是櫃台。

- **`private`**：只有類別自己能用。**`public`**：誰都能用。
- **屬性**：外表像欄位，但可以分開設定讀（`get`）和寫（`set`）的權限。`{ get; private set; }` 表示「誰都能看，只有我能改」。
- **建構函式**：名字和類別相同、沒有回傳型別，`new` 的時候會自動執行。用它確保「每個帳戶一開戶就有戶名」。
- 金額用 `decimal`，因為它算錢不會有小數誤差（`double` 算 0.1 + 0.2 會得到 0.30000000000000004）。

先用上一課的 `Dog` 示範問題：任何人都能寫 `dog1.Age = -5;`。再帶出本課的解法。

### 示範程式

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

輸出最後一行是「小明 的餘額：1200」。示範時把註解那行打開，讓學生看到編譯器擋下來的錯誤 CS0272（屬性的 set 存取子無法存取），體會「編譯器幫你守門」。

### 常見錯誤與教學提醒

- **建構函式寫了回傳型別**：`public void BankAccount(...)` 會變成普通方法，不是建構函式。建構函式沒有回傳型別。
- **參數和屬性同名搞混**：`Owner = owner;` 左邊大寫是屬性、右邊小寫是參數。大小寫一錯就變成自己指定給自己。
- **以為封裝是「藏起來不給看」**：重點是「只能用安全的方式改」，資料仍然可以讀。
- 這一課是 OOP 的轉捩點，建議多花時間。可以讓學生互相扮演「櫃台」和「客人」，客人想直接改餘額，櫃台負責拒絕。

### 執行本課範例

本資料夾就是一個可執行的主控台專案，示範程式放在 [`Program.cs`](Program.cs)。

```
cd lessons/09-encapsulation
dotnet run
```

## English

Encapsulation means "lock the data away and expose only safe ways to operate on it", so an object protects its own data from being changed carelessly.

### Lesson goals

- Explain the difference between `public` and `private`
- Use properties (`{ get; private set; }`) to control who can read and who can change
- Write a constructor so an object has the data it needs from the moment it is created
- Check for unreasonable values inside a method or property

### Key ideas

**Analogy:** you can "see" your bank account balance, but you can't open the vault and change the number yourself; you can only deposit or withdraw at the counter, and the counter checks whether you have enough money. `private` is the vault; `public` methods are the counter.

- **`private`**: only the class itself can use it. **`public`**: anyone can use it.
- **Properties**: look like fields, but reading (`get`) and writing (`set`) can have separate permissions. `{ get; private set; }` means "anyone can look, only I can change it".
- **Constructor**: has the same name as the class and no return type, and runs automatically on `new`. Use it to make sure "every account has an owner name from the moment it is opened".
- Use `decimal` for money, because it calculates without decimal rounding errors (with `double`, 0.1 + 0.2 gives 0.30000000000000004).

Start with last lesson's `Dog` to show the problem: anyone can write `dog1.Age = -5;`. Then bring in this lesson's solution.

### Demo code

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

The last line of output is "小明 的餘額：1200" (小明's balance: 1200). While demonstrating, uncomment the commented-out line so students see the compiler stop it with error CS0272 (the set accessor of the property is inaccessible), and feel "the compiler guards the door for you".

### Common mistakes and teaching tips

- **A constructor with a return type**: `public void BankAccount(...)` becomes an ordinary method, not a constructor. Constructors have no return type.
- **Confusing a parameter with a property of the same name**: in `Owner = owner;` the uppercase left side is the property and the lowercase right side is the parameter. Get the case wrong and you assign something to itself.
- **Thinking encapsulation means "hide it so nobody can see"**: the point is "it can only be changed in safe ways"; the data can still be read.
- This lesson is the turning point of OOP, so spend extra time on it. Let students role-play the "counter" and the "customer": the customer tries to change the balance directly, the counter refuses.

### Run this lesson's sample

This folder is a runnable console project; the demo code is in [`Program.cs`](Program.cs).

```
cd lessons/09-encapsulation
dotnet run
```

Comments, prompts and output in the sample code are in Traditional Chinese.

---

[← 第 8 課 / Lesson 8](../08-classes-and-objects/README.md) ｜ [課程目錄 / Contents](../../README.md) ｜ [第 10 課 / Lesson 10 →](../10-inheritance-and-interfaces/README.md)
