# 第 2 章：變數與資料型別

[English](README.md) ｜ 繁體中文

變數是「貼了標籤的盒子」，型別決定盒子能裝什麼東西。

### 重點摘要

- 五種基本型別：`string`、`int`、`double`、`bool`、`char`
- 用字串插值 `$"...{變數}..."` 把變數印出來
- `var` 與 `const` 的用途
- 取名字的規則（編譯器會檢查）與慣例（大家習慣的寫法）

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

**取名字的規則與慣例：** 變數、方法、類別的名字叫識別碼。

- **規則**（不遵守就編譯失敗）：開頭要是字母或底線 `_`，不能用數字開頭；也不能直接用 `class`、`int` 這類關鍵字。真的要用關鍵字當名字，前面加 `@`，例如 `@event`。
- **慣例**（編譯器不管，但大家都這樣寫）：區域變數用 camelCase，第一個字小寫、之後每個單字的字首大寫，例如 `bloodType`、`isStudent`；常數用 PascalCase，例如 `Pi`。類別、方法、屬性等其他名字的慣例見 [第 8 章](../../02-fundamentals/08-encapsulation/README.zh-TW.md)。
- **`var` 的慣例**：右邊一看就知道型別時才用 `var`，例如 `var city = "台北";`；看不出來時就寫出型別。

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

### C# 版本小知識

| 寫法 | 加入版本 | 說明 |
| --- | --- | --- |
| `var` | C# 3.0 | 讓編譯器從右邊推斷型別 |
| 字串插值 `$"...{變數}..."` | C# 6.0 | 以前要寫 `string.Format("姓名：{0}", name)` |
| 數字分隔符號 `1_000_000`、二進位 `0b1010` | C# 7.0 | 長數字比較好讀 |
| 常數插值字串 `const string Title = $"{App} v1";` | C# 10 | 內容都是常數時，`const` 也能用插值 |
| 原始字串常值 `"""..."""` | C# 11 | 多行文字、含雙引號的文字不用跳脫 |

字串插值出現以前的寫法，對照看看：

```csharp
Console.WriteLine(string.Format("姓名：{0}，年齡：{1}", name, age));   // C# 6 以前
Console.WriteLine($"姓名：{name}，年齡：{age}");                        // C# 6 起
```

數字常值見 [第 13 章](../../03-whats-new/13-csharp-versions-7-to-10/README.zh-TW.md)，原始字串常值見 [第 14 章](../../03-whats-new/14-csharp-versions-11-to-15/README.zh-TW.md)。

### 常見錯誤

- **忘了 `$`**：`"姓名：{name}"` 會原樣印出大括號。字串插值的 `$` 要放在引號前。
- **型別不合**：`int age = "20";` 會出錯。錯誤訊息會寫「無法將 string 轉換為 int」，讀錯誤訊息就能找到原因。
- **`char` 用了雙引號**：`'O'` 是字元，`"O"` 是字串，兩者不同。
- **變數名稱沒有意義**：用有意義的英文（`age` 而不是 `a`），第一個字小寫。這個習慣越早養成越好。
- **名字用數字開頭或撞到關鍵字**：`int 2nd = 1;`、`int class = 1;` 都會編譯失敗（CS1001：必須是識別項）。

### 資料來源與延伸閱讀

- [Microsoft Learn：C# 型別系統](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/types/)
- [Microsoft Learn：內建型別](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/builtin-types/built-in-types)
- [Microsoft Learn：宣告陳述式（區域變數、常數與 var）](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/statements/declarations)
- [Microsoft Learn：const 關鍵字](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/keywords/const)
- [Microsoft Learn：$ 字串插值](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/tokens/interpolated)
- [Microsoft Learn：識別碼名稱：規則和慣例](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/coding-style/identifier-names)
- [Microsoft Learn：.NET 程式碼撰寫慣例](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/coding-style/coding-conventions)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 01-get-started/02-variables-and-types
dotnet run
```

---

[← 上一章](../01-environment/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../03-input-output/README.zh-TW.md)
