// 多型：同一個清單裝不同動物，呼叫同一個方法，各自有不同反應
List<Animal> animals = [new Dog("小白"), new Cat("咪咪"), new Dog("阿黃")];
foreach (Animal a in animals)
{
    a.Speak();
}

// 介面：只規定「一定要會做什麼」
List<IShape> shapes = [new Circle(1), new Square(2)];
foreach (IShape s in shapes)
{
    Console.WriteLine($"{s.GetType().Name} 面積：{s.GetArea():F2}");
}

// 宣告的型別是 Animal，實際裝的是 Dog
Animal pet = new Dog("小黑");
pet.Speak();                           // 執行時是 Dog，所以叫「汪汪」
if (pet is Dog dog)                    // 要用 Dog 才有的方法，先用 is 確認
{
    dog.Fetch();
}

// 抽象類別：只能被繼承，不能直接 new
List<Vehicle> vehicles = [new Bike(), new Car()];
foreach (Vehicle v in vehicles)
{
    Console.WriteLine(v.Describe());
}

// ---- 繼承 ----
class Animal
{
    public string Name { get; }

    public Animal(string name)
    {
        Name = name;
    }

    public virtual void Speak()        // virtual：子類別可以改寫
    {
        Console.WriteLine($"{Name} 發出聲音");
    }
}

class Dog : Animal                     // Dog 繼承 Animal
{
    public Dog(string name) : base(name) { }

    public override void Speak()       // override：改寫父類別的做法
    {
        Console.WriteLine($"{Name}：汪汪！");
    }

    public void Fetch()                // 只有 Dog 才有的方法
    {
        Console.WriteLine($"{Name} 把球撿回來了");
    }
}

class Cat : Animal
{
    public Cat(string name) : base(name) { }

    public override void Speak()
    {
        Console.WriteLine($"{Name}：喵～");
    }
}

// ---- 介面 ----
interface IShape
{
    double GetArea();
}

class Circle : IShape
{
    public double Radius { get; }
    public Circle(double radius) { Radius = radius; }
    public double GetArea() => Math.PI * Radius * Radius;
}

class Square : IShape
{
    public double Side { get; }
    public Square(double side) { Side = side; }
    public double GetArea() => Side * Side;
}

// ---- 抽象類別與 sealed ----
abstract class Vehicle
{
    public abstract int Wheels { get; }          // abstract：子類別一定要實作

    public string Describe() => $"{GetType().Name} 有 {Wheels} 個輪子";
}

sealed class Bike : Vehicle                      // sealed：不能再被繼承
{
    public override int Wheels => 2;
}

sealed class Car : Vehicle
{
    public override int Wheels => 4;
}
