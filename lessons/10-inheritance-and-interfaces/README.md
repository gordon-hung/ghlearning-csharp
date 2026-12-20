# 第 10 課：繼承、多型與介面

**Lesson 10: Inheritance, Polymorphism and Interfaces**

[繁體中文](#繁體中文) ｜ [English](#english)

## 繁體中文

繼承讓類別「沿用」另一個類別，多型讓同一句指令在不同物件上有不同反應，介面則只規定「一定要會做什麼」。

### 本課目標

- 用 `: 父類別` 寫出繼承，並用 `base(...)` 呼叫父類別的建構函式
- 用 `virtual` 和 `override` 改寫父類別的方法
- 把不同子類別的物件放進同一個清單，用同一個迴圈操作（多型）
- 定義並實作介面

### 講解重點

**繼承的比喻：** 「動物」都有名字、都會發出聲音；「狗」是一種動物，不用重寫名字的部分，只要說明「狗的叫聲是汪汪」。父類別放共通的部分，子類別只寫不一樣的地方。

**多型的比喻：** 老師對全班喊「自我介紹！」，每個學生說的內容都不同。老師不用知道每個人是誰，只要知道「他們都會自我介紹」。程式裡的 `a.Speak()` 就是這句口令。

**介面的比喻：** 介面像「駕照」。駕照只保證你會開車，不管你是學生還是廚師。`IShape` 只保證「會算面積」，不管它是圓形還是正方形。介面名稱習慣用大寫 I 開頭。

|  | 繼承（class） | 介面（interface） |
| --- | --- | --- |
| 關係 | 「是一種」：狗是一種動物 | 「會做」：圓形會算面積 |
| 可以有程式碼 | 可以，子類別直接沿用 | 通常只有規定，由實作的類別寫 |
| 數量 | 只能有一個父類別 | 可以同時實作多個介面 |

示範程式裡的 `=> Side * Side` 是「只有一行時的簡寫」，等於 `{ return Side * Side; }`。

### 示範程式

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

輸出：「小白：汪汪！」「咪咪：喵～」「阿黃：汪汪！」「Circle 面積：3.14」「Square 面積：4.00」。

### 常見錯誤與教學提醒

- **忘了 `virtual` 或 `override`**：少了 override 只會出警告，但多型時會呼叫到父類別的版本，印出「發出聲音」；少了 virtual 則直接編譯失敗。讓學生把兩個字當成一組記。
- **忘了 `: base(name)`**：父類別只有帶參數的建構函式時，子類別一定要把參數往上傳，否則編譯失敗。
- **介面方法沒寫 `public`**：實作介面的方法必須是 `public`。
- **為了繼承而繼承**：新手學會繼承後容易到處用。給一個判斷句：「A 是一種 B」說得通才用繼承，否則用介面或直接把物件放進來。
- 這一課觀念密度最高。如果時間不夠，介面可以延到下一課開頭，先把繼承和多型講透。

### 執行本課範例

本資料夾就是一個可執行的主控台專案，示範程式放在 [`Program.cs`](Program.cs)。

```
cd lessons/10-inheritance-and-interfaces
dotnet run
```

## English

Inheritance lets a class "reuse" another class, polymorphism lets the same instruction behave differently on different objects, and an interface only states "what you must be able to do".

### Lesson goals

- Write inheritance with `: ParentClass` and call the parent constructor with `base(...)`
- Override a parent method with `virtual` and `override`
- Put objects of different subclasses into one list and handle them with one loop (polymorphism)
- Define and implement an interface

### Key ideas

**Inheritance analogy:** every "animal" has a name and makes a sound; a "dog" is a kind of animal, so it doesn't rewrite the name part, it only says "a dog's sound is woof". The parent class holds what is shared; subclasses only write what's different.

**Polymorphism analogy:** the teacher tells the whole class "introduce yourselves!" and every student says something different. The teacher doesn't need to know who each one is, only that "they can all introduce themselves". In the code, `a.Speak()` is that instruction.

**Interface analogy:** an interface is like a driver's license. The license only guarantees you can drive, whether you're a student or a chef. `IShape` only guarantees "can calculate an area", whether it's a circle or a square. Interface names conventionally start with a capital I.

|  | Inheritance (class) | Interface |
| --- | --- | --- |
| Relationship | "is a": a dog is an animal | "can do": a circle can calculate its area |
| Can contain code | yes, subclasses reuse it directly | usually only the rules; the implementing class writes the code |
| How many | only one parent class | can implement several interfaces at once |

The `=> Side * Side` in the demo is the "single-line shorthand", the same as `{ return Side * Side; }`.

### Demo code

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

### Common mistakes and teaching tips

- **Forgetting `virtual` or `override`**: leaving out `override` only gives a warning, but polymorphic calls then run the parent's version and print "發出聲音" (makes a sound); leaving out `virtual` fails to compile. Have students remember the two words as a pair.
- **Forgetting `: base(name)`**: when the parent only has a constructor with parameters, the subclass must pass the arguments up, or it won't compile.
- **Interface methods without `public`**: methods that implement an interface must be `public`.
- **Inheriting for the sake of it**: once beginners learn inheritance they tend to use it everywhere. Give them a test: use inheritance only if "A is a kind of B" makes sense; otherwise use an interface or simply hold the object as a member.
- This lesson is the densest in concepts. If time runs short, push interfaces to the start of the next lesson and get inheritance and polymorphism solid first.

### Run this lesson's sample

This folder is a runnable console project; the demo code is in [`Program.cs`](Program.cs).

```
cd lessons/10-inheritance-and-interfaces
dotnet run
```

Comments, prompts and output in the sample code are in Traditional Chinese.

---

[← 第 9 課 / Lesson 9](../09-encapsulation/README.md) ｜ [課程目錄 / Contents](../../README.md) ｜ [第 11 課 / Lesson 11 →](../11-dictionary-and-linq/README.md)
