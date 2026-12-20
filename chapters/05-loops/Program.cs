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
