# 第 5 章：迴圈

[English](README.md) ｜ 繁體中文

迴圈讓電腦做它最擅長的事：不厭其煩地重複。

### 重點摘要

- `for` 處理「知道要跑幾次」的重複
- `while` 處理「條件成立就繼續」的重複
- `break` 離開迴圈、`continue` 跳過這一圈
- 巢狀迴圈（迴圈裡面還有迴圈）

### 觀念講解

**比喻：** `for` 像操場跑 10 圈，起跑前就知道要跑幾圈；`while` 像吃自助餐，「還餓就再拿一盤」，事先不知道幾盤。

`for (int i = 1; i <= 10; i++)` 拆成三段看：起點（`i` 從 1 開始）、繼續的條件（`i` 還沒超過 10）、每圈結束做什麼（`i` 加 1）。在紙上畫表格，一圈一圈寫下 `i` 和 `sum` 的值，很快就能看懂。

`sum += i` 是 `sum = sum + i` 的簡寫；`i++` 是 `i = i + 1` 的簡寫。

### 範例程式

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

輸出依序是「1 加到 10 = 55」、「撐了 4 天」和「1 3 5 7」。為什麼是 4 天不是 3 天？因為第 4 天只剩 10 元也照花，變成負數才停。

### 常見錯誤

- **無窮迴圈**：`while` 裡忘了改變條件（例如忘了 `money -= 30`），程式會一直跑。按 `Ctrl + C` 可以強制停止。
- **差一錯誤**：`i < 10` 和 `i <= 10` 差一圈，是老手也會犯的錯。每次寫完都問自己「最後一圈 `i` 是多少？」
- **在迴圈裡宣告累加變數**：`int sum = 0;` 放進迴圈，每圈都被歸零，結果永遠不對。
- **延伸觀念：** 猜 1 到 100 的數字時，每次都猜剩下範圍的中間值（二分搜尋），最多 7 次就能猜中。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd chapters/05-loops
dotnet run
```

---

[← 上一章](../04-conditionals/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../06-methods/README.zh-TW.md)
