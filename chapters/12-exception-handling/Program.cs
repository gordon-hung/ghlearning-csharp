// 1. try / catch：把可能出錯的程式包起來
Console.Write("請輸入一個數字：");
try
{
    int n = int.Parse(Console.ReadLine() ?? "");
    Console.WriteLine($"100 除以 {n} = {100 / n}");
}
catch (FormatException)
{
    Console.WriteLine("輸入的不是數字");
}
catch (DivideByZeroException)
{
    Console.WriteLine("不能除以 0");
}
finally
{
    Console.WriteLine("（不論成功或失敗，finally 都會執行）");
}

// 2. 更好的做法：能事先檢查的，就別等它出錯
Console.Write("請再輸入一個數字：");
if (int.TryParse(Console.ReadLine(), out int value))
    Console.WriteLine($"你輸入了 {value}");
else
    Console.WriteLine("格式不對，但程式沒有當掉");

// 3. 自己丟出例外：告訴呼叫的人「你給的東西不對」
try
{
    SetAge(-5);
}
catch (ArgumentException ex)
{
    Console.WriteLine($"錯誤：{ex.Message}");
}

// 4. 自訂例外與重新丟出：內建的例外不夠貼切時，自己定義一種
Wallet wallet = new Wallet(100);
try
{
    Pay(wallet, 300);
}
catch (InsufficientBalanceException ex)
{
    Console.WriteLine($"付款失敗：{ex.Message}，還差 {ex.Shortage} 元");
}

// 5. using：離開範圍時一定會呼叫 Dispose，就算中途出錯也一樣
try
{
    using MeetingRoom room = new MeetingRoom("A 會議室");
    throw new InvalidOperationException("投影機壞了");
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"會議中斷：{ex.Message}");
}

void SetAge(int age)
{
    if (age < 0)
        throw new ArgumentException("年齡不能是負數");
    Console.WriteLine($"年齡設定為 {age}");
}

void Pay(Wallet w, int amount)
{
    try
    {
        w.Withdraw(amount);
    }
    catch (InsufficientBalanceException)
    {
        Console.WriteLine("（Pay 記下這次失敗，再把同一個例外往外丟）");
        throw;   // 不要寫 throw ex;，會弄丟原本出錯的位置
    }
}

class Wallet
{
    public int Balance { get; private set; }

    public Wallet(int balance)
    {
        Balance = balance;
    }

    public void Withdraw(int amount)
    {
        if (amount > Balance)
            throw new InsufficientBalanceException(amount - Balance);
        Balance -= amount;
    }
}

// 自訂例外：繼承 Exception，名稱以 Exception 結尾
class InsufficientBalanceException : Exception
{
    public int Shortage { get; }

    public InsufficientBalanceException(int shortage)
        : base("餘額不足")
    {
        Shortage = shortage;
    }
}

// 實作 IDisposable 的類別，可以放進 using
class MeetingRoom : IDisposable
{
    private readonly string _name;

    public MeetingRoom(string name)
    {
        _name = name;
        Console.WriteLine($"借用 {_name}");
    }

    public void Dispose()
    {
        Console.WriteLine($"歸還 {_name}");
    }
}
