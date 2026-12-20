# 第 5 課：迴圈

**Lesson 5: Loops**

[繁體中文](#繁體中文) ｜ [English](#english)

## 繁體中文

迴圈讓電腦做它最擅長的事：不厭其煩地重複。

### 本課目標

- 用 `for` 處理「知道要跑幾次」的重複
- 用 `while` 處理「條件成立就繼續」的重複
- 用 `break` 離開迴圈、用 `continue` 跳過這一圈
- 寫出巢狀迴圈（迴圈裡面還有迴圈）

### 講解重點

**比喻：** `for` 像操場跑 10 圈，起跑前就知道要跑幾圈；`while` 像吃自助餐，「還餓就再拿一盤」，事先不知道幾盤。

`for (int i = 1; i <= 10; i++)` 拆成三段講：起點（`i` 從 1 開始）、繼續的條件（`i` 還沒超過 10）、每圈結束做什麼（`i` 加 1）。建議在白板上畫表格，一圈一圈寫下 `i` 和 `sum` 的值，學生會一下子看懂。

`sum += i` 是 `sum = sum + i` 的簡寫；`i++` 是 `i = i + 1` 的簡寫。

### 示範程式

```csharp
// for：知道要跑幾次
int sum = 0;
for (int i = 1; i <= 10; i++)
{
    sum += i;   // 等於 sum = sum + i
}
Console.WriteLine($"1 加到 10 = {sum}");

// while：不知道要跑幾次，條件成立就繼續
int money = 100;
int days = 0;
while (money > 0)
{
    money -= 30;
    days++;
}
Console.WriteLine($"100 元，每天花 30 元，撐了 {days} 天");

// break 與 continue
for (int i = 1; i <= 10; i++)
{
    if (i % 2 == 0) continue;  // 偶數跳過，直接進下一圈
    if (i > 7) break;          // 超過 7 就整個離開迴圈
    Console.Write($"{i} ");
}
Console.WriteLine();
```

輸出依序是「1 加到 10 = 55」、「撐了 4 天」和「1 3 5 7」。第二段可以問學生：為什麼是 4 天不是 3 天？（第 4 天只剩 10 元也照花，變成負數才停。）

### 常見錯誤與教學提醒

- **無窮迴圈**：`while` 裡忘了改變條件（例如忘了 `money -= 30`），程式會一直跑。教學生按 `Ctrl + C` 強制停止。
- **差一錯誤**：`i < 10` 和 `i <= 10` 差一圈，是老手也會犯的錯。每次寫完都問「最後一圈 `i` 是多少？」
- **在迴圈裡宣告累加變數**：`int sum = 0;` 放進迴圈，每圈都被歸零，結果永遠不對。
- 猜數字遊戲很適合讓學生互相玩，順便引出「二分搜尋」最多 7 次就能猜中的概念。

### 執行本課範例

本資料夾就是一個可執行的主控台專案，示範程式放在 [`Program.cs`](Program.cs)。

```
cd lessons/05-loops
dotnet run
```

## English

Loops let the computer do what it does best: repeat things without ever getting bored.

### Lesson goals

- Use `for` when you know how many times to repeat
- Use `while` to repeat "as long as a condition holds"
- Leave a loop with `break`, skip the current round with `continue`
- Write nested loops (a loop inside a loop)

### Key ideas

**Analogy:** `for` is running 10 laps of the track: you know the number of laps before you start. `while` is a buffet: "still hungry? take another plate"; you don't know in advance how many plates.

Explain `for (int i = 1; i <= 10; i++)` in three parts: the start (`i` begins at 1), the condition to keep going (`i` hasn't passed 10), and what to do at the end of each round (add 1 to `i`). Draw a table on the whiteboard and write down `i` and `sum` round by round; students get it right away.

`sum += i` is short for `sum = sum + i`; `i++` is short for `i = i + 1`.

### Demo code

```csharp
// for：知道要跑幾次
int sum = 0;
for (int i = 1; i <= 10; i++)
{
    sum += i;   // 等於 sum = sum + i
}
Console.WriteLine($"1 加到 10 = {sum}");

// while：不知道要跑幾次，條件成立就繼續
int money = 100;
int days = 0;
while (money > 0)
{
    money -= 30;
    days++;
}
Console.WriteLine($"100 元，每天花 30 元，撐了 {days} 天");

// break 與 continue
for (int i = 1; i <= 10; i++)
{
    if (i % 2 == 0) continue;  // 偶數跳過，直接進下一圈
    if (i > 7) break;          // 超過 7 就整個離開迴圈
    Console.Write($"{i} ");
}
Console.WriteLine();
```

The output is "1 加到 10 = 55" (1 to 10 adds up to 55), "撐了 4 天" (lasted 4 days) and "1 3 5 7". For the second part, ask: why 4 days and not 3? (On day 4 only 10 is left but it's spent anyway; the loop stops only once the money goes negative.)

### Common mistakes and teaching tips

- **Infinite loop**: forgetting to change the condition inside `while` (for example, leaving out `money -= 30`) makes the program run forever. Teach students to press `Ctrl + C` to stop it.
- **Off-by-one errors**: `i < 10` and `i <= 10` differ by one round; even experienced developers get this wrong. After every loop, ask "what is `i` in the last round?"
- **Declaring the running total inside the loop**: put `int sum = 0;` inside the loop and it resets every round, so the result is always wrong.
- A guess-the-number game is a fun thing for students to play with each other, and it leads into the idea that "binary search" always finds the number within 7 guesses.

### Run this lesson's sample

This folder is a runnable console project; the demo code is in [`Program.cs`](Program.cs).

```
cd lessons/05-loops
dotnet run
```

Comments, prompts and output in the sample code are in Traditional Chinese.

---

[← 第 4 課 / Lesson 4](../04-conditionals/README.md) ｜ [課程目錄 / Contents](../../README.md) ｜ [第 6 課 / Lesson 6 →](../06-methods/README.md)
