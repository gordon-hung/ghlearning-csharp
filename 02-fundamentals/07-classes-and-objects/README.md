# Chapter 7: Classes and Objects

English ｜ [繁體中文](README.zh-TW.md)

A class is a blueprint; an object is a thing built from that blueprint. This is the first step into object-oriented programming (OOP).

### At a glance

- The difference between a class and an object
- A class with fields and methods
- Creating several objects with `new` and working with each one separately
- Value types and reference types: class variables point to the same object, struct variables each hold their own copy
- When to use a class, a struct, a record, an enum or an interface

### Concepts

**Analogy:** a class is a "cookie cutter" and each object is "a cookie" pressed out with it. One cutter makes many cookies, and each can have different toppings (different data), but the shape and what they can do are the same.

- **Fields**: data on the object, such as a dog's name and age.
- **Methods**: things the object can do, such as bark or have a birthday.
- `new Dog()`: build a new dog from the blueprint.
- `dog1.Name`: use the "dot" to reach this object's own data.

Key idea: `dog2.HaveBirthday()` only makes 阿黃 one year older; 小白 is unaffected. Each object keeps its own data.

**Value types and reference types:** every C# type is either a value type or a reference type, and the difference is what happens on assignment.

- **Classes are reference types**: the variable holds "where the object is". `Dog sameDog = dog1;` doesn't make a new dog; it just gives the same dog a second name, so changing `sameDog.Age` changes `dog1.Age` too.
- **A `struct` is a value type**: the variable holds the data itself. `Point copy = start;` makes a copy, so changing `copy.X` doesn't affect `start`. Built-in types such as `int`, `double` and `bool`, and enums, are value types too; `string`, arrays and `List<T>` are reference types.

A reference type is like a shared online document: share the link and everyone edits the same one. A value type is like a photocopy: everyone gets their own and edits it separately.

**Which kind of type to use:**

| Type | Good for | See |
| --- | --- | --- |
| `class` | objects with behavior and changing state; most custom types are classes | this chapter, [Chapter 8](../08-encapsulation/README.md), [Chapter 9](../09-inheritance-and-interfaces/README.md) |
| `struct` | small, lightweight values such as a coordinate point | this chapter, [Chapter 10](../10-records-and-structs/README.md) |
| `record` | mainly holding data, compared by value | [Chapter 10](../10-records-and-structs/README.md) |
| `enum` | a fixed set of named options | [Chapter 4](../../01-get-started/04-conditionals/README.md) |
| `interface` | a contract that different types follow | [Chapter 9](../09-inheritance-and-interfaces/README.md) |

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
```

Output: "小白：汪汪！", "阿黃：汪汪！" (Woof!) and "阿黃 現在 6 歲" (阿黃 is now 6), followed by "小白 現在 10 歲" (`sameDog` and `dog1` are the same dog) and "start.X = 1，copy.X = 99" (each struct variable has its own copy).

### C# version notes

- **Classes and structs (C# 1.0)**: there from the start. A `struct` suits "small, lightweight values"; this chapter's example has one, and there are more in [Chapter 21](../../03-whats-new/21-csharp-versions-1-to-6/README.md).
- **Object initializers (C# 3.0)**: set fields or properties while creating the object, instead of one line each.
- **Target-typed `new` (C# 9)**: when the left side already names the type, the right side can be just `new()`.

```csharp
Dog dog1 = new Dog { Name = "小白", Age = 3 };   // object initializer
Dog dog2 = new() { Name = "阿黃", Age = 5 };     // target-typed new
```

- **Records (C# 9)**: a class that only holds data can be a record instead: one line to declare, and two objects are compared by "value". See [Chapter 22](../../03-whats-new/22-csharp-versions-7-to-10/README.md).

### Common mistakes

- **Class written above the main program**: in the same file, the main program's statements must come before the classes, otherwise it won't compile. As projects grow, put one class per file (`Dog.cs`).
- **Forgetting `new`**: writing only `Dog dog1;` doesn't actually build a dog yet; you need `new` before using it.
- **Forgetting `public`**: without `public`, fields and methods can't be seen from outside. The next chapter explains why.
- **Note:** public fields are used here on purpose, to show how convenient it is that "anyone can change the data". The next chapter shows the danger: anyone can set the age to -5.
- **Expecting `Dog b = a;` to copy the dog**: classes are reference types, so both variables point to the same object. For two dogs, use `new` twice.
- **Making large or frequently changed data a `struct`**: every assignment and every call that passes it copies the whole thing, and changes only affect the copy. When in doubt, use a `class`.
- **One class that does everything**: a class starts small, features pile up, and eventually calculation, output and saving are all crammed together, so every change risks breaking something else. For when and how to split it, see the single responsibility principle in [Chapter 14](../14-solid-principles/README.md).

### Sources and further reading

- [Microsoft Learn: C# classes](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/classes)
- [Microsoft Learn: Objects: create instances of types](https://learn.microsoft.com/dotnet/csharp/fundamentals/object-oriented/objects)
- [Microsoft Learn: The new operator](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/new-operator)
- [Microsoft Learn: The C# type system (value types and reference types)](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/)
- [Microsoft Learn: C# structs](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/structs)
- [Microsoft Learn: Reference types](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/reference-types)

All links were opened and checked on 2026-12-20.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs).

```
cd 02-fundamentals/07-classes-and-objects
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../../01-get-started/06-arrays-and-lists/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../08-encapsulation/README.md)
