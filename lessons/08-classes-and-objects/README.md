# 第 8 課：類別與物件

**Lesson 8: Classes and Objects**

[繁體中文](#繁體中文) ｜ [English](#english)

## 繁體中文

類別是設計圖，物件是照設計圖做出來的東西。這是物件導向（OOP）的第一步。

### 本課目標

- 說出類別與物件的差別
- 寫一個有欄位和方法的類別
- 用 `new` 建立多個物件，並分別操作它們

### 講解重點

**比喻：** 類別是「餅乾模具」，物件是用模具壓出來的「每一片餅乾」。同一個模具可以壓出很多片，每片可以撒不同的配料（不同的資料），但形狀和能做的事都一樣。

- **欄位**：物件身上的資料，例如狗的名字、年齡。
- **方法**：物件會做的事，例如叫、過生日。
- `new Dog()`：照設計圖做出一隻新的狗。
- `dog1.Name`：用「點」取用這個物件自己的資料。

關鍵觀念：`dog2.HaveBirthday()` 只會讓阿黃長一歲，小白不受影響。每個物件各自保存自己的資料。

### 示範程式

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

輸出：「小白：汪汪！」「阿黃：汪汪！」「阿黃 現在 6 歲」。

### 常見錯誤與教學提醒

- **類別寫在主程式上方**：同一個檔案裡，主程式的敘述必須在類別之前，否則會編譯錯誤。專案變大後，建議一個類別一個檔案（`Dog.cs`）。
- **忘了 `new`**：只寫 `Dog dog1;` 還沒有真的做出狗，使用前要 `new`。
- **忘了 `public`**：沒寫 `public` 時外面看不到欄位和方法。下一課會正式解釋，這堂先請學生照抄。
- 這堂刻意用公開欄位，讓學生先體會「誰都能改資料」的方便。下一課再示範它的危險：任何人都能把年齡改成 -5。

### 執行本課範例

本資料夾就是一個可執行的主控台專案，示範程式放在 [`Program.cs`](Program.cs)。

```
cd lessons/08-classes-and-objects
dotnet run
```

## English

A class is a blueprint; an object is a thing built from that blueprint. This is the first step into object-oriented programming (OOP).

### Lesson goals

- Explain the difference between a class and an object
- Write a class with fields and methods
- Create several objects with `new` and work with each one separately

### Key ideas

**Analogy:** a class is a "cookie cutter" and each object is "a cookie" pressed out with it. One cutter makes many cookies, and each can have different toppings (different data), but the shape and what they can do are the same.

- **Fields**: data on the object, such as a dog's name and age.
- **Methods**: things the object can do, such as bark or have a birthday.
- `new Dog()`: build a new dog from the blueprint.
- `dog1.Name`: use the "dot" to reach this object's own data.

Key idea: `dog2.HaveBirthday()` only makes 阿黃 one year older; 小白 is unaffected. Each object keeps its own data.

### Demo code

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

### Common mistakes and teaching tips

- **Class written above the main program**: in the same file, the main program's statements must come before the classes, otherwise it won't compile. As projects grow, put one class per file (`Dog.cs`).
- **Forgetting `new`**: writing only `Dog dog1;` doesn't actually build a dog yet; you need `new` before using it.
- **Forgetting `public`**: without `public`, fields and methods can't be seen from outside. The next lesson explains why; for now, have students copy it as written.
- This lesson deliberately uses public fields so students first feel how convenient it is that "anyone can change the data". The next lesson shows the danger: anyone can set the age to -5.

### Run this lesson's sample

This folder is a runnable console project; the demo code is in [`Program.cs`](Program.cs).

```
cd lessons/08-classes-and-objects
dotnet run
```

Comments, prompts and output in the sample code are in Traditional Chinese.

---

[← 第 7 課 / Lesson 7](../07-arrays-and-lists/README.md) ｜ [課程目錄 / Contents](../../README.md) ｜ [第 9 課 / Lesson 9 →](../09-encapsulation/README.md)
