# 第 9 章：繼承、多型與介面

[English](README.md) ｜ 繁體中文

繼承讓類別「沿用」另一個類別，多型讓同一句指令在不同物件上有不同反應，介面則只規定「一定要會做什麼」。

### 重點摘要

- 用 `: 父類別` 寫出繼承，並用 `base(...)` 呼叫父類別的建構函式
- 用 `virtual` 和 `override` 改寫父類別的方法
- 把不同子類別的物件放進同一個清單，用同一個迴圈操作（多型）
- 定義並實作介面
- 抽象類別 `abstract` 與不能再被繼承的 `sealed`
- 宣告的型別與實際的型別：先用 `is` 確認，再使用子類別才有的成員

### 觀念講解

**繼承的比喻：** 「動物」都有名字、都會發出聲音；「狗」是一種動物，不用重寫名字的部分，只要說明「狗的叫聲是汪汪」。父類別放共通的部分，子類別只寫不一樣的地方。

**多型的比喻：** 主持人對全場喊「自我介紹！」，每個人說的內容都不同。主持人不用知道每個人是誰，只要知道「他們都會自我介紹」。程式裡的 `a.Speak()` 就是這句口令。

**介面的比喻：** 介面像「駕照」。駕照只保證你會開車，不管你是工程師還是廚師。`IShape` 只保證「會算面積」，不管它是圓形還是正方形。介面名稱習慣用大寫 I 開頭。

|  | 繼承（class） | 介面（interface） |
| --- | --- | --- |
| 關係 | 「是一種」：狗是一種動物 | 「會做」：圓形會算面積 |
| 可以有程式碼 | 可以，子類別直接沿用 | 通常只有規定，由實作的類別寫 |
| 數量 | 只能有一個父類別 | 可以同時實作多個介面 |

範例程式裡的 `=> Side * Side` 是「只有一行時的簡寫」，等於 `{ return Side * Side; }`。

**抽象類別的比喻：** `abstract class Vehicle` 像一份只寫了大綱的表格，不能直接拿來用，要由子類別把空格填完。它是「只能被繼承、不能直接 `new`」的類別，適合放共通的程式碼（`Describe()`），同時規定子類別一定要實作某些成員（`abstract int Wheels`）。它介於一般類別和介面之間：可以有程式碼，也可以只有規定。`sealed` 則相反，表示「到此為止，不能再被繼承」。

**宣告的型別與實際的型別：** `Animal pet = new Dog("小黑");` 宣告的型別（編譯時期型別）是 `Animal`，實際的物件（執行時期型別）是 `Dog`。呼叫 `virtual` 方法時看的是實際的型別，所以 `pet.Speak()` 叫的是「汪汪」；但編譯器只認宣告的型別，所以 `pet.Fetch()` 會編譯失敗。要使用 `Dog` 才有的成員，先用 `pet is Dog dog` 確認（模式比對見 [第 4 章](../../01-get-started/04-conditionals/README.zh-TW.md)與[第 12 章](../12-pattern-matching/README.zh-TW.md)）。

### 範例程式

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

輸出：「小白：汪汪！」「咪咪：喵～」「阿黃：汪汪！」「Circle 面積：3.14」「Square 面積：4.00」「小黑：汪汪！」「小黑 把球撿回來了」「Bike 有 2 個輪子」「Car 有 4 個輪子」。

多型的好處：之後若新增一個 `Bird` 類別並放進清單，原本的迴圈一行都不用改。

### C# 版本小知識

- **繼承、`virtual`／`override`、`abstract`、`sealed`、介面（C# 1.0）**：最早就有。
- **預設介面成員（C# 8）**：介面裡可以直接寫方法的預設做法，實作的類別不寫就用預設。
- **record 與 `with`（C# 9）**：適合只裝資料的型別，`a with { Age = 21 }` 複製一份並改掉一個值。
- **聯集型別、封閉階層（C# 15）**：用 `union` 宣告「這個值只會是這幾種之一」，或用 `closed` 讓子類別只能在同一個組件裡定義。`switch` 列完所有情況後就不需要 `_`，編譯器會幫你檢查有沒有漏。兩者都可以在[第 23 章](../../03-whats-new/23-csharp-versions-11-to-15/README.zh-TW.md)範例的 C# 15 段落實際執行。

record 見[第 10 章](../10-records-and-structs/README.zh-TW.md)，預設介面成員見 [第 22 章](../../03-whats-new/22-csharp-versions-7-to-10/README.zh-TW.md)，聯集型別與封閉階層見 [第 23 章](../../03-whats-new/23-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **忘了 `virtual` 或 `override`**：少了 override 只會出警告，但多型時會呼叫到父類別的版本，印出「發出聲音」；少了 virtual 則直接編譯失敗。把兩個字當成一組記。
- **忘了 `: base(name)`**：父類別只有帶參數的建構函式時，子類別一定要把參數往上傳，否則編譯失敗。
- **介面方法沒寫 `public`**：實作介面的方法必須是 `public`。
- **為了繼承而繼承**：學會繼承後容易到處用。判斷句：「A 是一種 B」說得通才用繼承，否則用介面或直接把物件放進來。
- **子類別改變了父類別的行為**：「正方形是一種長方形」說得通，但正方形改寬也會改高，拿它代替長方形就算錯面積。判斷句要再加一句「任何用父類別的地方換成子類別，都還正確嗎？」，見[第 14 章](../14-solid-principles/README.zh-TW.md)的里氏替換原則；介面太大、逼類別實作用不到的方法，則見同一章的介面隔離原則。
- **`new` 一個抽象類別**：`new Vehicle()` 會編譯失敗（CS0144），要 `new` 它的子類別。
- **繼承 `sealed` 類別**：`class Tandem : Bike` 會編譯失敗（CS0509）。
- **用父類別型別的變數呼叫子類別才有的方法**：`pet.Fetch()` 會編譯失敗（CS1061）。先用 `is` 確認並取得子類別型別的變數。
- **兩個介面有同名的方法，不知道怎麼分別實作**：用明確介面實作。介面的進階寫法（明確實作、預設介面方法、靜態抽象成員、共變數與反變數）見[第 32 章](../../07-advanced-topics/32-interfaces-and-variance/README.zh-TW.md)。
- **補充：** `Vehicle.Describe()` 用的 `GetType().Name` 是反射：在執行時查出物件實際的型別。反射與屬性標記見[第 30 章](../../07-advanced-topics/30-reflection-and-attributes/README.zh-TW.md)。

### 資料來源與延伸閱讀

- [Microsoft Learn：繼承](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/object-oriented/inheritance)
- [Microsoft Learn：多型](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/object-oriented/polymorphism)
- [Microsoft Learn：介面](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/types/interfaces)
- [Microsoft Learn：抽象與密封類別及類別成員](https://learn.microsoft.com/zh-tw/dotnet/csharp/programming-guide/classes-and-structs/abstract-and-sealed-classes-and-class-members)
- [Microsoft Learn：abstract 關鍵字](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/keywords/abstract)
- [Microsoft Learn：sealed 修飾詞](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/keywords/sealed)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 02-fundamentals/09-inheritance-and-interfaces
dotnet run
```

---

[← 上一章](../08-encapsulation/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../10-records-and-structs/README.zh-TW.md)
