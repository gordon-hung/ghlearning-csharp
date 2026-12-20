# 第 2 章：變數與資料型別

[English](README.md) ｜ 繁體中文

變數是「貼了標籤的盒子」，型別決定盒子能裝什麼東西。

### 重點摘要

- 五種基本型別：`string`、`int`、`double`、`bool`、`char`
- 用字串插值 `$"...{變數}..."` 把變數印出來
- `var` 與 `const` 的用途

### 觀念講解

**比喻：** 搬家時每個紙箱貼上標籤（變數名稱），並規定只能放某類東西（型別）。標了「書」的箱子不能塞進一台冰箱；`int` 的變數也不能放進文字。

| 型別 | 裝什麼 | 例子 |
| --- | --- | --- |
| `string` | 文字 | `"小明"` |
| `int` | 整數 | `20` |
| `double` | 小數 | `172.5` |
| `bool` | 是或否 | `true` / `false` |
| `char` | 單一字元，用單引號 | `'O'` |

`=` 在程式裡不是「等於」，而是「把右邊的值放進左邊的盒子」。所以 `age = age + 1` 是合法的：先算右邊，再放回去。

### 範例程式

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

### 常見錯誤

- **忘了 `$`**：`"姓名：{name}"` 會原樣印出大括號。字串插值的 `$` 要放在引號前。
- **型別不合**：`int age = "20";` 會出錯。錯誤訊息會寫「無法將 string 轉換為 int」，讀錯誤訊息就能找到原因。
- **`char` 用了雙引號**：`'O'` 是字元，`"O"` 是字串，兩者不同。
- **變數名稱沒有意義**：用有意義的英文（`age` 而不是 `a`），第一個字小寫。這個習慣越早養成越好。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd chapters/02-variables-and-types
dotnet run
```

---

[← 上一章](../01-environment/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../03-input-output/README.zh-TW.md)
