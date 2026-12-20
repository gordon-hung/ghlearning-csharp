# 第 8 章：類別與物件

[English](README.md) ｜ 繁體中文

類別是設計圖，物件是照設計圖做出來的東西。這是物件導向（OOP）的第一步。

### 重點摘要

- 類別與物件的差別
- 有欄位和方法的類別
- 用 `new` 建立多個物件，並分別操作它們

### 觀念講解

**比喻：** 類別是「餅乾模具」，物件是用模具壓出來的「每一片餅乾」。同一個模具可以壓出很多片，每片可以撒不同的配料（不同的資料），但形狀和能做的事都一樣。

- **欄位**：物件身上的資料，例如狗的名字、年齡。
- **方法**：物件會做的事，例如叫、過生日。
- `new Dog()`：照設計圖做出一隻新的狗。
- `dog1.Name`：用「點」取用這個物件自己的資料。

關鍵觀念：`dog2.HaveBirthday()` 只會讓阿黃長一歲，小白不受影響。每個物件各自保存自己的資料。

### 範例程式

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

### 常見錯誤

- **類別寫在主程式上方**：同一個檔案裡，主程式的敘述必須在類別之前，否則會編譯錯誤。專案變大後，建議一個類別一個檔案（`Dog.cs`）。
- **忘了 `new`**：只寫 `Dog dog1;` 還沒有真的做出狗，使用前要 `new`。
- **忘了 `public`**：沒寫 `public` 時外面看不到欄位和方法。下一章會正式解釋。
- **補充：** 這裡刻意用公開欄位，先體會「誰都能改資料」的方便。下一章會看到它的危險：任何人都能把年齡改成 -5。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd chapters/08-classes-and-objects
dotnet run
```

---

[← 上一章](../07-arrays-and-lists/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../09-encapsulation/README.zh-TW.md)
