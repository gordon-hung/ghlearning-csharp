# 第 5 章：迴圈

[English](README.md) ｜ 繁體中文

迴圈讓電腦做它最擅長的事：不厭其煩地重複。

### 重點摘要

- `for` 處理「知道要跑幾次」的重複
- `while` 處理「條件成立就繼續」的重複
- `break` 離開迴圈、`continue` 跳過這一圈
- 巢狀迴圈（迴圈裡面還有迴圈）
- 迭代器 `yield return`：自己寫一個一次交出一個值的序列

### 觀念講解

**比喻：** `for` 像操場跑 10 圈，起跑前就知道要跑幾圈；`while` 像吃自助餐，「還餓就再拿一盤」，事先不知道幾盤。

`for (int i = 1; i <= 10; i++)` 拆成三段看：起點（`i` 從 1 開始）、繼續的條件（`i` 還沒超過 10）、每圈結束做什麼（`i` 加 1）。在紙上畫表格，一圈一圈寫下 `i` 和 `sum` 的值，很快就能看懂。

`sum += i` 是 `sum = sum + i` 的簡寫；`i++` 是 `i = i + 1` 的簡寫。

**迭代器：** 有時候想自己做一串值給 `foreach` 一個一個拿（`foreach` 會在 [第 6 章](../06-arrays-and-lists/README.zh-TW.md) 詳細介紹，這裡先知道它是「把序列裡的值一個一個拿出來」）。回傳型別寫 `IEnumerable<int>`，在方法裡用 `yield return` 交出值，這種方法就叫迭代器。

迭代器不會一次把整串算好：`foreach` 要下一個值時，方法才往下跑到下一個 `yield return`，交出值後就暫停在那裡。比喻：發號碼牌的機器，有人按一下才吐出一張，不會先把一整疊印好。範例裡「（算出 3）」「拿到 3」交錯出現，就是這個原因。想提早結束序列，可以寫 `yield break`。迭代器怎麼運作見[第 13 章](../../02-fundamentals/13-iterators-and-collections/README.zh-TW.md)，用它自己寫 LINQ 運算子見[第 25 章](../../04-linq/25-linq-in-depth/README.zh-TW.md)。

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

// 迭代器：yield return 一次交出一個值，foreach 要下一個時才繼續算
foreach (int n in Countdown(3))
{
    Console.WriteLine($"拿到 {n}");
}

IEnumerable<int> Countdown(int from)
{
    for (int i = from; i >= 1; i--)
    {
        Console.WriteLine($"（算出 {i}）");
        yield return i;   // 交出一個值後暫停在這裡，下次從這裡繼續
    }
}
```

輸出依序是「1 加到 10 = 55」、「撐了 4 天」和「1 3 5 7」，最後是迭代器那段：「（算出 3）」「拿到 3」「（算出 2）」「拿到 2」「（算出 1）」「拿到 1」。為什麼是 4 天不是 3 天？因為第 4 天只剩 10 元也照花，變成負數才停。

### C# 版本小知識

- **`for`、`while`、`foreach`（C# 1.0）**：最早就有。
- **迭代器 `yield return`（C# 2.0）**：自己寫一個能被 `foreach` 走訪的序列，一次給一個值，範例最後一段就是。更多例子見 [第 21 章](../../03-whats-new/21-csharp-versions-1-to-6/README.zh-TW.md)。
- **`await foreach`（C# 8）**：走訪「每個值都要等一下才拿得到」的非同步串流。見 [第 22 章](../../03-whats-new/22-csharp-versions-7-to-10/README.zh-TW.md)。
- **標籤 `break`／`continue`（C# 15）**：巢狀迴圈裡，`break` 只會離開最內層。C# 15 起可以替外層迴圈取名字，直接跳出外層：

  ```csharp
  outer: for (int i = 1; i <= 9; i++)
  {
      for (int j = 1; j <= 9; j++)
      {
          if (i * j > 20)
          {
              Console.WriteLine($"第一個大於 20 的乘積：{i} x {j} = {i * j}");
              break outer;
          }
      }
  }
  ```

  這段需要 C# 15（.NET 11 SDK），這份筆記的範例專案就是用它。同樣的程式碼在[第 23 章](../../03-whats-new/23-csharp-versions-11-to-15/README.zh-TW.md)範例的 C# 15 段落可以實際執行。

### 常見錯誤

- **無窮迴圈**：`while` 裡忘了改變條件（例如忘了 `money -= 30`），程式會一直跑。按 `Ctrl + C` 可以強制停止。
- **差一錯誤**：`i < 10` 和 `i <= 10` 差一圈，是老手也會犯的錯。每次寫完都問自己「最後一圈 `i` 是多少？」
- **在迴圈裡宣告累加變數**：`int sum = 0;` 放進迴圈，每圈都被歸零，結果永遠不對。
- **延伸觀念：** 猜 1 到 100 的數字時，每次都猜剩下範圍的中間值（二分搜尋），最多 7 次就能猜中。
- **呼叫迭代器卻沒有走訪**：單獨寫 `Countdown(3);` 什麼都不會印，因為迭代器要等有人來拿值才會開始跑。

### 資料來源與延伸閱讀

- [Microsoft Learn：反覆項目陳述式：for、foreach、do 與 while](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/statements/iteration-statements)
- [Microsoft Learn：跳躍陳述式：break、continue、return 與 goto](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/statements/jump-statements)
- [Microsoft Learn：迭代器](https://learn.microsoft.com/zh-tw/dotnet/csharp/fundamentals/building-software/iterators)
- [Microsoft Learn：yield 陳述式](https://learn.microsoft.com/zh-tw/dotnet/csharp/language-reference/statements/yield)

以上連結皆於 2026-12-20 實際開啟確認。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。

```
cd 01-get-started/05-loops
dotnet run
```

---

[← 上一章](../04-conditionals/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../06-arrays-and-lists/README.zh-TW.md)
