string name = "小明";     // 文字
int age = 20;             // 整數
double height = 172.5;    // 小數
bool isStudent = true;    // 是或否
char bloodType = 'O';     // 單一字元

Console.WriteLine($"姓名：{name}");
Console.WriteLine($"年齡：{age}");
Console.WriteLine($"身高：{height} 公分");
Console.WriteLine($"是學生嗎？{isStudent}");
Console.WriteLine($"血型：{bloodType}");

age = age + 1;            // 變數可以改值
Console.WriteLine($"過完生日，{name} {age} 歲了");

var city = "台北";        // var：讓編譯器自己判斷型別
const double Pi = 3.14159; // const：常數，之後不能改
Console.WriteLine($"{city}，圓周率約 {Pi}");
