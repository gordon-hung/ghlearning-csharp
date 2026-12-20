Console.Write("請輸入你的名字：");
string name = Console.ReadLine() ?? "";

Console.Write("請輸入你的年齡：");
int age = int.Parse(Console.ReadLine() ?? "0");

Console.WriteLine($"{name}，十年後你 {age + 10} 歲。");

// 整數除法的陷阱
Console.WriteLine(7 / 2);     // 3
Console.WriteLine(7 / 2.0);   // 3.5
Console.WriteLine(7 % 2);     // 1（餘數）

// 字串常用功能
string s = "Hello C#";
Console.WriteLine(s.Length);            // 8
Console.WriteLine(s.ToUpper());         // HELLO C#
Console.WriteLine(s.Contains("C#"));    // True
Console.WriteLine(s.Replace("Hello", "Hi")); // Hi C#
