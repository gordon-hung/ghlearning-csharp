using System.Diagnostics;

// 一件一件做：每件都等它完成才做下一件
var sw = Stopwatch.StartNew();
await BoilWaterAsync();
await ToastBreadAsync();
Console.WriteLine($"依序做完，花了約 {sw.Elapsed.TotalSeconds:F0} 秒\n");

// 同時開始，再一起等：總時間只看最慢的那件
sw.Restart();
Task water = BoilWaterAsync();
Task bread = ToastBreadAsync();
await Task.WhenAll(water, bread);
Console.WriteLine($"同時進行，花了約 {sw.Elapsed.TotalSeconds:F0} 秒\n");

// 有回傳值的非同步方法：Task<T>
string weather = await GetWeatherAsync("台北");
Console.WriteLine(weather);

// WhenAny：同時問兩個氣象站，用先回答的那個
Task<string> stationA = AskStationAsync("A 站", 1500);
Task<string> stationB = AskStationAsync("B 站", 800);
Task<string> firstDone = await Task.WhenAny(stationA, stationB);
Console.WriteLine($"先回答的是 {await firstDone}");

// 取消：CancellationToken 讓呼叫的人可以喊停
using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
try
{
    await DownloadAsync(cts.Token);
}
catch (OperationCanceledException)
{
    Console.WriteLine("下載超過 1 秒，已取消");
}

// 例外：await 會把非同步方法裡的例外丟回來，照常用 try/catch 接
Task both = Task.WhenAll(FailAsync("A 站", 300), FailAsync("B 站", 100));
try
{
    await both;
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"await 只丟出其中一個：{ex.Message}");
    Console.WriteLine($"全部的例外共 {both.Exception!.InnerExceptions.Count} 個");
}

async Task BoilWaterAsync()
{
    Console.WriteLine("開始燒水...");
    await Task.Delay(3000);   // 模擬要等 3 秒，等的時候不佔住程式
    Console.WriteLine("水開了");
}

async Task ToastBreadAsync()
{
    Console.WriteLine("開始烤吐司...");
    await Task.Delay(2000);
    Console.WriteLine("吐司好了");
}

async Task<string> GetWeatherAsync(string city)
{
    await Task.Delay(1000);   // 模擬向網路要資料
    return $"{city}：晴，24 度";
}

async Task<string> AskStationAsync(string station, int milliseconds)
{
    await Task.Delay(milliseconds);
    return station;
}

async Task DownloadAsync(CancellationToken token)
{
    for (int i = 1; i <= 5; i++)
    {
        await Task.Delay(400, token);   // 收到取消時，Task.Delay 會丟出例外
        Console.WriteLine($"已下載 {i * 20}%");
    }
}

async Task FailAsync(string station, int milliseconds)
{
    await Task.Delay(milliseconds);
    throw new InvalidOperationException($"{station} 連不上");
}
