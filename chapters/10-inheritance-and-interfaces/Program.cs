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
