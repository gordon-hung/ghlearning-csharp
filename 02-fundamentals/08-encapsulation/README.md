# Chapter 8: Encapsulation, Properties and Constructors

English ｜ [繁體中文](README.zh-TW.md)

Encapsulation means "lock the data away and expose only safe ways to operate on it", so an object protects its own data from being changed carelessly.

### At a glance

- The difference between `public` and `private`
- Properties (`{ get; private set; }`) that control who can read and who can change
- Constructors that give an object the data it needs from the moment it is created
- Checking for unreasonable values inside a method or property
- Naming conventions: which names use PascalCase, which use camelCase, and why private fields start with `_`

### Concepts

**Analogy:** you can "see" your bank account balance, but you can't open the vault and change the number yourself; you can only deposit or withdraw at the counter, and the counter checks whether you have enough money. `private` is the vault; `public` methods are the counter.

- **`private`**: only the class itself can use it. **`public`**: anyone can use it.
- **Properties**: look like fields, but reading (`get`) and writing (`set`) can have separate permissions. `{ get; private set; }` means "anyone can look, only I can change it".
- **Constructor**: has the same name as the class and no return type, and runs automatically on `new`. Use it to make sure "every account has an owner name from the moment it is opened".
- Use `decimal` for money, because it calculates without decimal rounding errors (with `double`, 0.1 + 0.2 gives 0.30000000000000004).

Recall the `Dog` from the previous chapter: anyone could write `dog1.Age = -5;`. Encapsulation is how you fix that.

**Naming conventions:** the C# community follows a shared set of capitalization habits, so a name tells you what it is:

| What | Convention | Example |
| --- | --- | --- |
| Classes, structs, enums, methods, properties | PascalCase: every word capitalized | `BankAccount`, `Deposit`, `Balance` |
| Interfaces | `I` followed by PascalCase | `IShape` ([Chapter 9](../09-inheritance-and-interfaces/README.md)) |
| Parameters, local variables | camelCase: first word lowercase | `owner`, `initialBalance` |
| `private` fields | `_` followed by camelCase | `_transactionCount` |
| Constants | PascalCase | `Pi` ([Chapter 2](../../01-get-started/02-variables-and-types/README.md)) |
| Asynchronous methods | end with `Async` | `BoilWaterAsync` ([Chapter 21](../../05-asynchronous-programming/21-async-await/README.md)) |

These are conventions, and the compiler doesn't check them; the rules for names themselves (such as not starting with a digit) are in Chapter 2. In the example, `_transactionCount` is a private field that the outside reads through the read-only property `TransactionCount`; it only goes up when a deposit or withdrawal succeeds.

### Example code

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

The last two lines of output are "小明 的餘額：1200" (小明's balance: 1200) and "成功的交易：2 筆" (successful transactions: 2; the blocked withdrawal doesn't count). Uncomment the commented-out line and the compiler stops it with error CS0272 (the set accessor of the property is inaccessible): "the compiler guards the door for you".

### C# version notes

Properties and constructors are among the parts of the language that changed the most:

| Syntax | Added in |
| --- | --- |
| Properties (with your own field and `get`/`set`) | C# 1.0 |
| Different access for `get` and `set`, e.g. `private set` | C# 2.0 |
| Auto-implemented properties `{ get; set; }` | C# 3.0 |
| Read-only auto-properties `{ get; }`, property initializers `= "（未命名）"` | C# 6.0 |
| `init`: settable only during creation | C# 9 |
| `required`: must be given a value during creation | C# 11 |
| Primary constructors `class BankAccount(string owner, decimal initialBalance)` | C# 12 |
| The `field` keyword | C# 14 |

**The `field` keyword (C# 14)**: validating a property value used to require declaring your own private field (such as `_score`). Now `field` stands for the backing field the compiler generates, so you write one field less:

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

**Primary constructors (C# 12)**: put the constructor parameters right after the class name:

```csharp
class BankAccount(string owner, decimal initialBalance)
{
    public string Owner { get; } = owner;
    public decimal Balance { get; private set; } = initialBalance;

    public void Deposit(decimal amount) => Balance += amount;
}
```

`init` is in [Chapter 18](../../03-whats-new/18-csharp-versions-7-to-10/README.md); `required`, primary constructors and `field` are in [Chapter 19](../../03-whats-new/19-csharp-versions-11-to-15/README.md).

### Common mistakes

- **A constructor with a return type**: `public void BankAccount(...)` becomes an ordinary method, not a constructor. Constructors have no return type.
- **Confusing a parameter with a property of the same name**: in `Owner = owner;` the uppercase left side is the property and the lowercase right side is the parameter. Get the case wrong and you assign something to itself.
- **Thinking encapsulation means "hide it so nobody can see"**: the point is "it can only be changed in safe ways"; the data can still be read.
- **Creating the services a class needs with `new` inside it**: encapsulation is about a class's own data, not about other classes' implementations. When a class needs a service such as sending email or saving files, take an interface through the constructor instead, so it can be swapped and tested; see dependency inversion and dependency injection in [Chapter 10](../10-solid-principles/README.md).
- **Encapsulating the properties but leaving the rules outside**: after switching properties to `private set`, if rules such as "can this order be placed" or "the maximum quantity" still live in some other service, the object can still end up in an invalid state. Move the rules into the object's methods too; see the DDD domain model in [Chapter 13](../13-ddd-domain-model/README.md).
- **Thinking naming conventions are compiler rules**: a class named `bankAccount` still compiles, but readers will take it for a variable. Follow the conventions and anyone can tell at a glance whether a name is a type, a property or a local variable.

### Sources and further reading

- [Microsoft Learn: Classes, structs and records (object-oriented programming and encapsulation)](https://learn.microsoft.com/dotnet/csharp/fundamentals/object-oriented/)
- [Microsoft Learn: Access modifiers](https://learn.microsoft.com/dotnet/csharp/programming-guide/classes-and-structs/access-modifiers)
- [Microsoft Learn: Properties](https://learn.microsoft.com/dotnet/csharp/programming-guide/classes-and-structs/properties)
- [Microsoft Learn: Constructors](https://learn.microsoft.com/dotnet/csharp/programming-guide/classes-and-structs/constructors)
- [Microsoft Learn: Identifier names: rules and conventions](https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/identifier-names)
- [Microsoft Learn: Naming guidelines](https://learn.microsoft.com/dotnet/standard/design-guidelines/naming-guidelines)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 02-fundamentals/08-encapsulation
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../07-classes-and-objects/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../09-inheritance-and-interfaces/README.md)
