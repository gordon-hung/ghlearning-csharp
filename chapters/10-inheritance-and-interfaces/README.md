# Chapter 10: Inheritance, Polymorphism and Interfaces

English ｜ [繁體中文](README.zh-TW.md)

Inheritance lets a class "reuse" another class, polymorphism lets the same instruction behave differently on different objects, and an interface only states "what you must be able to do".

### At a glance

- Inheritance with `: ParentClass`, and calling the parent constructor with `base(...)`
- Overriding a parent method with `virtual` and `override`
- Putting objects of different subclasses into one list and handling them with one loop (polymorphism)
- Defining and implementing an interface

### Concepts

**Inheritance analogy:** every "animal" has a name and makes a sound; a "dog" is a kind of animal, so it doesn't rewrite the name part, it only says "a dog's sound is woof". The parent class holds what is shared; subclasses only write what's different.

**Polymorphism analogy:** a host tells everyone in the room "introduce yourselves!" and each person says something different. The host doesn't need to know who each one is, only that "they can all introduce themselves". In the code, `a.Speak()` is that instruction.

**Interface analogy:** an interface is like a driver's license. The license only guarantees you can drive, whether you're an engineer or a chef. `IShape` only guarantees "can calculate an area", whether it's a circle or a square. Interface names conventionally start with a capital I.

|  | Inheritance (class) | Interface |
| --- | --- | --- |
| Relationship | "is a": a dog is an animal | "can do": a circle can calculate its area |
| Can contain code | yes, subclasses reuse it directly | usually only the rules; the implementing class writes the code |
| How many | only one parent class | can implement several interfaces at once |

The `=> Side * Side` in the example is the "single-line shorthand", the same as `{ return Side * Side; }`.

### Example code

```csharp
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
```

Output: "小白：汪汪！", "咪咪：喵～", "阿黃：汪汪！", "Circle 面積：3.14" and "Square 面積：4.00" (面積 = area).

The payoff of polymorphism: if you later add a `Bird` class and put one in the list, the existing loop doesn't change at all.

### C# version notes

- **Inheritance, `virtual`/`override`, interfaces (C# 1.0)**: there from the start.
- **Default interface members (C# 8)**: an interface can include a default implementation of a method; implementing classes that don't write one get the default.
- **Records and `with` (C# 9)**: good for types that only hold data; `a with { Age = 21 }` copies an object and changes one value.
- **Union types and closed hierarchies (C# 15)**: declare "this value is always one of these few kinds" with `union`, or use `closed` so subclasses can only be defined in the same assembly. Once a `switch` lists every case it no longer needs `_`, and the compiler checks that nothing is missing. Both run in the C# 15 part of the [Chapter 17](../17-csharp-versions-11-to-15/README.md) example.

Default interface members and records are in [Chapter 16](../16-csharp-versions-7-to-10/README.md); union types and closed hierarchies are in [Chapter 17](../17-csharp-versions-11-to-15/README.md).

### Common mistakes

- **Forgetting `virtual` or `override`**: leaving out `override` only gives a warning, but polymorphic calls then run the parent's version and print "發出聲音" (makes a sound); leaving out `virtual` fails to compile. Remember the two words as a pair.
- **Forgetting `: base(name)`**: when the parent only has a constructor with parameters, the subclass must pass the arguments up, or it won't compile.
- **Interface methods without `public`**: methods that implement an interface must be `public`.
- **Inheriting for the sake of it**: once you learn inheritance it's tempting to use it everywhere. A simple test: use inheritance only if "A is a kind of B" makes sense; otherwise use an interface or simply hold the object as a member.

### Sources and further reading

- [Microsoft Learn: Inheritance](https://learn.microsoft.com/dotnet/csharp/fundamentals/object-oriented/inheritance)
- [Microsoft Learn: Polymorphism](https://learn.microsoft.com/dotnet/csharp/fundamentals/object-oriented/polymorphism)
- [Microsoft Learn: Interfaces](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/interfaces)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd chapters/10-inheritance-and-interfaces
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../09-encapsulation/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../11-dictionary-and-linq/README.md)
