# Chapter 8: Classes and Objects

English ｜ [繁體中文](README.zh-TW.md)

A class is a blueprint; an object is a thing built from that blueprint. This is the first step into object-oriented programming (OOP).

### At a glance

- The difference between a class and an object
- A class with fields and methods
- Creating several objects with `new` and working with each one separately

### Concepts

**Analogy:** a class is a "cookie cutter" and each object is "a cookie" pressed out with it. One cutter makes many cookies, and each can have different toppings (different data), but the shape and what they can do are the same.

- **Fields**: data on the object, such as a dog's name and age.
- **Methods**: things the object can do, such as bark or have a birthday.
- `new Dog()`: build a new dog from the blueprint.
- `dog1.Name`: use the "dot" to reach this object's own data.

Key idea: `dog2.HaveBirthday()` only makes 阿黃 one year older; 小白 is unaffected. Each object keeps its own data.

### Example code

```csharp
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
```

Output: "小白：汪汪！", "阿黃：汪汪！" (Woof!) and "阿黃 現在 6 歲" (阿黃 is now 6).

### C# version notes

- **Classes and structs (C# 1.0)**: there from the start. A `struct` suits "small, lightweight values"; see the example in [Chapter 15](../15-csharp-versions-1-to-6/README.md).
- **Object initializers (C# 3.0)**: set fields or properties while creating the object, instead of one line each.
- **Target-typed `new` (C# 9)**: when the left side already names the type, the right side can be just `new()`.

```csharp
Dog dog1 = new Dog { Name = "小白", Age = 3 };   // object initializer
Dog dog2 = new() { Name = "阿黃", Age = 5 };     // target-typed new
```

- **Records (C# 9)**: a class that only holds data can be a record instead: one line to declare, and two objects are compared by "value". See [Chapter 16](../16-csharp-versions-7-to-10/README.md).

### Common mistakes

- **Class written above the main program**: in the same file, the main program's statements must come before the classes, otherwise it won't compile. As projects grow, put one class per file (`Dog.cs`).
- **Forgetting `new`**: writing only `Dog dog1;` doesn't actually build a dog yet; you need `new` before using it.
- **Forgetting `public`**: without `public`, fields and methods can't be seen from outside. The next chapter explains why.
- **Note:** public fields are used here on purpose, to show how convenient it is that "anyone can change the data". The next chapter shows the danger: anyone can set the age to -5.

### Sources and further reading

- [Microsoft Learn: C# classes](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/classes)
- [Microsoft Learn: Objects: create instances of types](https://learn.microsoft.com/dotnet/csharp/fundamentals/object-oriented/objects)
- [Microsoft Learn: The new operator](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/new-operator)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd chapters/08-classes-and-objects
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../07-arrays-and-lists/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../09-encapsulation/README.md)
