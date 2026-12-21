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
