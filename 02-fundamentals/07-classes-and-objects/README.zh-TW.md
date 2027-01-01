# 第 7 章：類別與物件

[English](README.md) ｜ 繁體中文

類別是設計圖，物件是照設計圖做出來的東西。這是物件導向（OOP）的第一步。

### 重點摘要

- 類別與物件的差別
- 有欄位和方法的類別
- 用 `new` 建立多個物件，並分別操作它們
- 值型別與參考型別：類別的變數指向同一個物件，結構的變數各自一份
- 類別、結構、record、列舉、介面各自適合的時機

### 觀念講解

**比喻：** 類別是「餅乾模具」，物件是用模具壓出來的「每一片餅乾」。同一個模具可以壓出很多片，每片可以撒不同的配料（不同的資料），但形狀和能做的事都一樣。

- **欄位**：物件身上的資料，例如狗的名字、年齡。
- **方法**：物件會做的事，例如叫、過生日。
- `new Dog()`：照設計圖做出一隻新的狗。
- `dog1.Name`：用「點」取用這個物件自己的資料。

關鍵觀念：`dog2.HaveBirthday()` 只會讓阿黃長一歲，小白不受影響。每個物件各自保存自己的資料。

**值型別與參考型別：** C# 的每一種型別不是值型別，就是參考型別，差別在「指派時發生什麼事」。

- **類別是參考型別**：變數裡放的是「物件在哪裡」。`Dog sameDog = dog1;` 並沒有做出新的狗，只是多一個名字指向同一隻狗，所以改了 `sameDog.Age`，`dog1.Age` 也跟著變。
- **結構 `struct` 是值型別**：變數裡放的就是資料本身。`Point copy = start;` 會複製一份，改 `copy.X` 不影響 `start`。`int`、`double`、`bool` 這些內建型別和列舉也都是值型別；`string`、陣列、`List<T>` 則是參考型別。

參考型別像共用的雲端文件：把連結分享出去，大家改的是同一份；值型別像影印本：每人一份，各改各的。

**該用哪一種型別：**

| 型別 | 適合 | 見 |
| --- | --- | --- |
| `class` 類別 | 有行為、狀態會改變的物件；大多數自訂型別都是類別 | 這一章、[第 8 章](../08-encapsulation/README.zh-TW.md)、[第 9 章](../09-inheritance-and-interfaces/README.zh-TW.md) |
| `struct` 結構 | 小而輕的值，例如座標點 | 這一章、[第 10 章](../10-records-and-structs/README.zh-TW.md) |
| `record` | 主要用來裝資料，用「值」比較是否相等 | [第 10 章](../10-records-and-structs/README.zh-TW.md) |
| `enum` 列舉 | 一組有名字的固定選項 | [第 4 章](../../01-get-started/04-conditionals/README.zh-TW.md) |
| `interface` 介面 | 不同型別共同遵守的規定 | [第 9 章](../09-inheritance-and-interfaces/README.zh-TW.md) |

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

輸出：「小白：汪汪！」「阿黃：汪汪！」「阿黃 現在 6 歲」，接著是「小白 現在 10 歲」（`sameDog` 和 `dog1` 是同一隻狗）和「start.X = 1，copy.X = 99」（兩個結構變數各自一份）。

### C# 版本小知識

- **類別、結構（C# 1.0）**：最早就有。結構 `struct` 適合「小而輕的值」，這一章的範例就有一個，更多例子見 [第 21 章](../../03-whats-new/21-csharp-versions-1-to-6/README.zh-TW.md)。
- **物件初始設定式（C# 3.0）**：建立物件時順便設定欄位或屬性，不用一行一行寫。
- **目標型別 `new`（C# 9）**：左邊已經寫了型別，右邊可以只寫 `new()`。

```csharp
Dog dog1 = new Dog { Name = "小白", Age = 3 };   // 物件初始設定式
Dog dog2 = new() { Name = "阿黃", Age = 5 };     // 目標型別 new
```

- **record（C# 9）**：只用來裝資料的類別，可以改用 record，一行就能宣告，還會自動用「值」比較兩個物件是否相等。見 [第 22 章](../../03-whats-new/22-csharp-versions-7-to-10/README.zh-TW.md)。

### 常見錯誤

- **類別寫在主程式上方**：同一個檔案裡，主程式的敘述必須在類別之前，否則會編譯錯誤。專案變大後，建議一個類別一個檔案（`Dog.cs`）。
- **忘了 `new`**：只寫 `Dog dog1;` 還沒有真的做出狗，使用前要 `new`。
- **忘了 `public`**：沒寫 `public` 時外面看不到欄位和方法。下一章會正式解釋。
- **補充：** 這裡刻意用公開欄位，先體會「誰都能改資料」的方便。下一章會看到它的危險：任何人都能把年齡改成 -5。
- **以為 `Dog b = a;` 會複製一隻狗**：類別是參考型別，兩個變數指向同一個物件。要兩隻狗就 `new` 兩次。
- **把大型或常常要改的資料做成 `struct`**：每次指派、傳進方法都會整份複製，改到的也只是複本。不確定時用 `class`。
- **一個類別什麼都做**：類別一開始很小，功能一路加上去，最後計算、輸出、存檔全擠在一起，改一處就怕壞另一處。怎麼判斷該拆、怎麼拆，見[第 14 章](../14-solid-principles/README.zh-TW.md)的單一職責原則。

### 資料來源與延伸閱讀

- [Microsoft Learn：C# 類別](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/types/classes)
- [Microsoft Learn：物件：建立型別的執行個體](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/object-oriented/objects)
- [Microsoft Learn：new 運算子](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/operators/new-operator)
- [Microsoft Learn：C# 型別系統（值型別與參考型別）](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/types/)
- [Microsoft Learn：C# 結構](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/types/structs)
- [Microsoft Learn：參考型別](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/keywords/reference-types)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 02-fundamentals/07-classes-and-objects
dotnet run
```

---

[← 上一章](../../01-get-started/06-arrays-and-lists/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../08-encapsulation/README.zh-TW.md)
