Console.Write("請輸入分數：");
int score = int.Parse(Console.ReadLine() ?? "0");

if (score >= 90)
{
    Console.WriteLine("A，太棒了！");
}
else if (score >= 60)
{
    Console.WriteLine("及格");
}
else
{
    Console.WriteLine("不及格，再加油");
}

// 用 && （而且）、|| （或者）組合條件
int age = 20;
bool hasLicense = true;
if (age >= 18 && hasLicense)
{
    Console.WriteLine("可以開車");
}

// switch 運算式：很多選項時更清楚
string grade = score switch
{
    >= 90 => "A",
    >= 80 => "B",
    >= 70 => "C",
    >= 60 => "D",
    _ => "F"     // _ 代表「其他全部」
};
Console.WriteLine($"等第：{grade}");

// 模式比對：一次比對兩個值，_ 代表「這一個不管」
string driving = (age, hasLicense) switch
{
    (< 18, _) => "未滿 18 歲，還不能開車",
    (_, false) => "先去考駕照",
    _ => "可以上路"
};
Console.WriteLine(driving);

// 模式比對：依照型別和值分類，順便取出值
object?[] records = [score, "缺考", null];
foreach (object? record in records)
{
    string text = record switch
    {
        int points and >= 60 => $"{points} 分，及格",
        int points => $"{points} 分，不及格",
        string note => $"備註：{note}",
        null => "沒有資料",
        _ => "看不懂的資料"
    };
    Console.WriteLine(text);
}

string? nickname = null;
if (nickname is null)                  // 檢查 null 用 is null
{
    Console.WriteLine("還沒有暱稱");
}

// 列舉 enum：一組有名字的固定選項
Season season = Season.Summer;
string clothes = season switch
{
    Season.Spring or Season.Autumn => "薄外套",
    Season.Summer => "短袖",
    Season.Winter => "大衣",
    _ => "看天氣"                       // enum 也可能是沒有名字的數字，所以仍要有 _
};
Console.WriteLine($"{season}：穿{clothes}");

enum Season { Spring, Summer, Autumn, Winter }
