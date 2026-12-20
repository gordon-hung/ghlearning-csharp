# Chapter 9: Encapsulation, Properties and Constructors

English ｜ [繁體中文](README.zh-TW.md)

Encapsulation means "lock the data away and expose only safe ways to operate on it", so an object protects its own data from being changed carelessly.

### At a glance

- The difference between `public` and `private`
- Properties (`{ get; private set; }`) that control who can read and who can change
- Constructors that give an object the data it needs from the moment it is created
- Checking for unreasonable values inside a method or property

### Concepts

**Analogy:** you can "see" your bank account balance, but you can't open the vault and change the number yourself; you can only deposit or withdraw at the counter, and the counter checks whether you have enough money. `private` is the vault; `public` methods are the counter.

- **`private`**: only the class itself can use it. **`public`**: anyone can use it.
- **Properties**: look like fields, but reading (`get`) and writing (`set`) can have separate permissions. `{ get; private set; }` means "anyone can look, only I can change it".
- **Constructor**: has the same name as the class and no return type, and runs automatically on `new`. Use it to make sure "every account has an owner name from the moment it is opened".
- Use `decimal` for money, because it calculates without decimal rounding errors (with `double`, 0.1 + 0.2 gives 0.30000000000000004).

Recall the `Dog` from the previous chapter: anyone could write `dog1.Age = -5;`. Encapsulation is how you fix that.

### Example code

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

The last line of output is "小明 的餘額：1200" (小明's balance: 1200). Uncomment the commented-out line and the compiler stops it with error CS0272 (the set accessor of the property is inaccessible): "the compiler guards the door for you".

### Common mistakes

- **A constructor with a return type**: `public void BankAccount(...)` becomes an ordinary method, not a constructor. Constructors have no return type.
- **Confusing a parameter with a property of the same name**: in `Owner = owner;` the uppercase left side is the property and the lowercase right side is the parameter. Get the case wrong and you assign something to itself.
- **Thinking encapsulation means "hide it so nobody can see"**: the point is "it can only be changed in safe ways"; the data can still be read.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd chapters/09-encapsulation
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../08-classes-and-objects/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../10-inheritance-and-interfaces/README.md)
