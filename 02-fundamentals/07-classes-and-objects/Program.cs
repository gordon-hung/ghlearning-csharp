// 用 Dog 這張設計圖做出兩隻狗
Dog dog1 = new Dog();
dog1.Name = "小白";
dog1.Age = 3;

Dog dog2 = new Dog();
dog2.Name = "阿黃";
dog2.Age = 5;

dog1.Bark();
dog2.Bark();
dog2.HaveBirthday();
Console.WriteLine($"{dog2.Name} 現在 {dog2.Age} 歲");

// 類別是參考型別：兩個變數指向同一隻狗
Dog sameDog = dog1;
sameDog.Age = 10;
Console.WriteLine($"{dog1.Name} 現在 {dog1.Age} 歲");    // 10：改到的是同一個物件

// 結構是值型別：指派時複製一份
Point start = new Point { X = 1, Y = 2 };
Point copy = start;
copy.X = 99;
Console.WriteLine($"start.X = {start.X}，copy.X = {copy.X}");   // 1 和 99：各自一份

// 類別（設計圖）要寫在主程式下方，或放在獨立的 Dog.cs 檔案
class Dog
{
    public string Name = "";   // 欄位：這隻狗的資料
    public int Age;

    public void Bark()         // 方法：這隻狗會做的事
    {
        Console.WriteLine($"{Name}：汪汪！");
    }

    public void HaveBirthday()
    {
        Age++;
    }
}

struct Point                   // 結構：小而輕的值
{
    public int X;
    public int Y;
}
