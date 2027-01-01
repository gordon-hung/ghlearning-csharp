# Chapter 9: Inheritance, Polymorphism and Interfaces

English ｜ [繁體中文](README.zh-TW.md)

Inheritance lets a class "reuse" another class, polymorphism lets the same instruction behave differently on different objects, and an interface only states "what you must be able to do".

### At a glance

- Inheritance with `: ParentClass`, and calling the parent constructor with `base(...)`
- Overriding a parent method with `virtual` and `override`
- Putting objects of different subclasses into one list and handling them with one loop (polymorphism)
- Defining and implementing an interface
- Abstract classes (`abstract`) and classes that can't be inherited further (`sealed`)
- Declared type vs actual type: check with `is` before using members only the subclass has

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

**Abstract classes, as an analogy:** `abstract class Vehicle` is like a form with only the outline filled in: you can't use it as is, and subclasses fill in the blanks. It is a class that can only be inherited, never created with `new`. It holds shared code (`Describe()`) and requires subclasses to implement certain members (`abstract int Wheels`). It sits between an ordinary class and an interface: it can contain code, or only requirements. `sealed` is the opposite: "this is the end of the line, no further inheritance".

**Declared type vs actual type:** in `Animal pet = new Dog("小黑");` the declared type (the compile-time type) is `Animal` and the actual object (the run-time type) is a `Dog`. Calls to `virtual` methods go by the actual type, so `pet.Speak()` barks; but the compiler only knows the declared type, so `pet.Fetch()` doesn't compile. To use members only `Dog` has, check first with `pet is Dog dog` (pattern matching is in [Chapter 4](../../01-get-started/04-conditionals/README.md) and [Chapter 12](../12-pattern-matching/README.md)).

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
```

Output: "小白：汪汪！", "咪咪：喵～", "阿黃：汪汪！", "Circle 面積：3.14", "Square 面積：4.00" (面積 = area), "小黑：汪汪！", "小黑 把球撿回來了" (小黑 fetched the ball), "Bike 有 2 個輪子" and "Car 有 4 個輪子" (has 2/4 wheels).

The payoff of polymorphism: if you later add a `Bird` class and put one in the list, the existing loop doesn't change at all.

### C# version notes

- **Inheritance, `virtual`/`override`, `abstract`, `sealed`, interfaces (C# 1.0)**: there from the start.
- **Default interface members (C# 8)**: an interface can include a default implementation of a method; implementing classes that don't write one get the default.
- **Records and `with` (C# 9)**: good for types that only hold data; `a with { Age = 21 }` copies an object and changes one value.
- **Union types and closed hierarchies (C# 15)**: declare "this value is always one of these few kinds" with `union`, or use `closed` so subclasses can only be defined in the same assembly. Once a `switch` lists every case it no longer needs `_`, and the compiler checks that nothing is missing. Both run in the C# 15 part of the [Chapter 23](../../03-whats-new/23-csharp-versions-11-to-15/README.md) example.

Records are in [Chapter 10](../10-records-and-structs/README.md); default interface members are in [Chapter 22](../../03-whats-new/22-csharp-versions-7-to-10/README.md); union types and closed hierarchies are in [Chapter 23](../../03-whats-new/23-csharp-versions-11-to-15/README.md).

### Common mistakes

- **Forgetting `virtual` or `override`**: leaving out `override` only gives a warning, but polymorphic calls then run the parent's version and print "發出聲音" (makes a sound); leaving out `virtual` fails to compile. Remember the two words as a pair.
- **Forgetting `: base(name)`**: when the parent only has a constructor with parameters, the subclass must pass the arguments up, or it won't compile.
- **Interface methods without `public`**: methods that implement an interface must be `public`.
- **Inheriting for the sake of it**: once you learn inheritance it's tempting to use it everywhere. A simple test: use inheritance only if "A is a kind of B" makes sense; otherwise use an interface or simply hold the object as a member.
- **A subclass that changes its base class's behavior**: "a square is a kind of rectangle" makes sense, but a square changes its height when you change its width, so using it in place of a rectangle gives the wrong area. Add a second test: "is everything that uses the base class still correct with the subclass?" See the Liskov substitution principle in [Chapter 14](../14-solid-principles/README.md); for interfaces so large that classes must implement methods they can't use, see interface segregation in the same chapter.
- **Creating an abstract class with `new`**: `new Vehicle()` doesn't compile (CS0144); create one of its subclasses instead.
- **Inheriting from a `sealed` class**: `class Tandem : Bike` doesn't compile (CS0509).
- **Calling a subclass-only method through a base-class variable**: `pet.Fetch()` doesn't compile (CS1061). Check with `is` first to get a variable of the subclass type.
- **Two interfaces with a method of the same name, and no idea how to implement each**: use explicit interface implementation. Advanced interface techniques (explicit implementation, default interface methods, static abstract members, covariance and contravariance) are in [Chapter 32](../../07-advanced-topics/32-interfaces-and-variance/README.md).
- **Note:** the `GetType().Name` used in `Vehicle.Describe()` is reflection: it finds the object's actual type at run time. Reflection and attributes are in [Chapter 30](../../07-advanced-topics/30-reflection-and-attributes/README.md).

### Sources and further reading

- [Microsoft Learn: Inheritance](https://learn.microsoft.com/dotnet/csharp/fundamentals/object-oriented/inheritance)
- [Microsoft Learn: Polymorphism](https://learn.microsoft.com/dotnet/csharp/fundamentals/object-oriented/polymorphism)
- [Microsoft Learn: Interfaces](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/interfaces)
- [Microsoft Learn: Abstract and sealed classes and class members](https://learn.microsoft.com/dotnet/csharp/programming-guide/classes-and-structs/abstract-and-sealed-classes-and-class-members)
- [Microsoft Learn: abstract keyword](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/abstract)
- [Microsoft Learn: sealed modifier](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/sealed)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 02-fundamentals/09-inheritance-and-interfaces
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../08-encapsulation/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../10-records-and-structs/README.md)
