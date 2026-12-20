Console.Write("請輸入你的名字：");
string name = Console.ReadLine() ?? "";

Console.Write("請輸入你的年齡：");
int age = int.Parse(Console.ReadLine() ?? "0");

Console.WriteLine($"{name}，十年後你 {age + 10} 歲。");

// 整數除法的陷阱
Console.WriteLine(7 / 2);     // 3
Console.WriteLine(7 / 2.0);   // 3.5
Console.WriteLine(7 % 2);     // 1（餘數）

// 型別轉換：不會遺失資料的自動轉，可能遺失資料的要明確轉型
int apples = 7;
double average = apples;               // 隱含轉換：int 放進 double 不會遺失資料
int rounded = (int)3.99;               // 明確轉型：小數部分直接捨去，不是四捨五入
Console.WriteLine($"{average} {rounded}");   // 7 3

// 字串常用功能
string s = "Hello C#";
Console.WriteLine(s.Length);            // 8
Console.WriteLine(s.ToUpper());         // HELLO C#
Console.WriteLine(s.Contains("C#"));    // True
Console.WriteLine(s.Replace("Hello", "Hi")); // Hi C#
