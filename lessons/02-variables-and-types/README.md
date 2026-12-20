# 第 2 課：變數與資料型別

**Lesson 2: Variables and Data Types**

[繁體中文](#繁體中文) ｜ [English](#english)

## 繁體中文

變數是「貼了標籤的盒子」，型別決定盒子能裝什麼東西。

### 本課目標

- 宣告並使用 `string`、`int`、`double`、`bool`、`char` 五種基本型別
- 用字串插值 `$"...{變數}..."` 把變數印出來
- 分辨 `var` 與 `const` 的用途

### 講解重點

**比喻：** 搬家時每個紙箱貼上標籤（變數名稱），並規定只能放某類東西（型別）。標了「書」的箱子不能塞進一台冰箱；`int` 的變數也不能放進文字。

| 型別 | 裝什麼 | 例子 |
| --- | --- | --- |
| `string` | 文字 | `"小明"` |
| `int` | 整數 | `20` |
| `double` | 小數 | `172.5` |
| `bool` | 是或否 | `true` / `false` |
| `char` | 單一字元，用單引號 | `'O'` |

`=` 在程式裡不是「等於」，而是「把右邊的值放進左邊的盒子」。所以 `age = age + 1` 是合法的：先算右邊，再放回去。

### 示範程式

```csharp
string name = "小明";     // 文字
int age = 20;             // 整數
double height = 172.5;    // 小數
bool isStudent = true;    // 是或否
char bloodType = 'O';     // 單一字元

Console.WriteLine($"姓名：{name}");
Console.WriteLine($"年齡：{age}");
Console.WriteLine($"身高：{height} 公分");
Console.WriteLine($"是學生嗎？{isStudent}");
Console.WriteLine($"血型：{bloodType}");

age = age + 1;            // 變數可以改值
Console.WriteLine($"過完生日，{name} {age} 歲了");

var city = "台北";        // var：讓編譯器自己判斷型別
const double Pi = 3.14159; // const：常數，之後不能改
Console.WriteLine($"{city}，圓周率約 {Pi}");
```

執行後最後兩行會是「過完生日，小明 21 歲了」和「台北，圓周率約 3.14159」。

### 常見錯誤與教學提醒

- **忘了 `$`**：`"姓名：{name}"` 會原樣印出大括號。字串插值的 `$` 要放在引號前。
- **型別不合**：`int age = "20";` 會出錯。帶學生念錯誤訊息裡的「無法將 string 轉換為 int」。
- **`char` 用了雙引號**：`'O'` 是字元，`"O"` 是字串，兩者不同。
- 變數命名用有意義的英文（`age` 而不是 `a`），第一個字小寫。這個習慣越早養成越好。

### 執行本課範例

本資料夾就是一個可執行的主控台專案，示範程式放在 [`Program.cs`](Program.cs)。

```
cd lessons/02-variables-and-types
dotnet run
```

## English

A variable is a "labeled box", and its type decides what the box may hold.

### Lesson goals

- Declare and use five basic types: `string`, `int`, `double`, `bool` and `char`
- Print variables with string interpolation `$"...{variable}..."`
- Tell what `var` and `const` are for

### Key ideas

**Analogy:** when you move house, every box gets a label (the variable name) and a rule about what kind of things go inside (the type). A box labeled "books" can't take a fridge; an `int` variable can't take text.

| Type | Holds | Example |
| --- | --- | --- |
| `string` | text | `"小明"` |
| `int` | whole numbers | `20` |
| `double` | decimals | `172.5` |
| `bool` | yes or no | `true` / `false` |
| `char` | a single character, in single quotes | `'O'` |

In a program `=` does not mean "equals"; it means "put the value on the right into the box on the left". That is why `age = age + 1` is valid: work out the right side first, then put it back.

### Demo code

```csharp
string name = "小明";     // 文字
int age = 20;             // 整數
double height = 172.5;    // 小數
bool isStudent = true;    // 是或否
char bloodType = 'O';     // 單一字元

Console.WriteLine($"姓名：{name}");
Console.WriteLine($"年齡：{age}");
Console.WriteLine($"身高：{height} 公分");
Console.WriteLine($"是學生嗎？{isStudent}");
Console.WriteLine($"血型：{bloodType}");

age = age + 1;            // 變數可以改值
Console.WriteLine($"過完生日，{name} {age} 歲了");

var city = "台北";        // var：讓編譯器自己判斷型別
const double Pi = 3.14159; // const：常數，之後不能改
Console.WriteLine($"{city}，圓周率約 {Pi}");
```

The last two lines of output are "過完生日，小明 21 歲了" (after the birthday, 小明 is 21) and "台北，圓周率約 3.14159" (Taipei, pi is about 3.14159).

### Common mistakes and teaching tips

- **Forgetting `$`**: `"姓名：{name}"` prints the braces as-is. The `$` for interpolation goes in front of the quotes.
- **Type mismatch**: `int age = "20";` fails. Read the error message together: "cannot convert string to int".
- **Double quotes for a `char`**: `'O'` is a character, `"O"` is a string; they are different.
- Name variables with meaningful English words (`age`, not `a`), starting with a lowercase letter. The earlier this habit forms, the better.

### Run this lesson's sample

This folder is a runnable console project; the demo code is in [`Program.cs`](Program.cs).

```
cd lessons/02-variables-and-types
dotnet run
```

Comments, prompts and output in the sample code are in Traditional Chinese.

---

[← 第 1 課 / Lesson 1](../01-environment/README.md) ｜ [課程目錄 / Contents](../../README.md) ｜ [第 3 課 / Lesson 3 →](../03-input-output/README.md)
