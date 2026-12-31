using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

// ---- 1. 取消：分清楚是逾時，還是使用者喊停 ----
Console.WriteLine("== 1. 取消與逾時 ==");
Console.WriteLine(await QueryWithTimeoutAsync(50, TimeSpan.FromSeconds(5), CancellationToken.None));

try
{
    await QueryWithTimeoutAsync(5000, TimeSpan.FromMilliseconds(100), CancellationToken.None);
}
catch (TimeoutException ex)
{
    Console.WriteLine($"逾時：{ex.Message}");
}

using (CancellationTokenSource user = new CancellationTokenSource())
{
    Task<string> query = QueryWithTimeoutAsync(5000, TimeSpan.FromSeconds(5), user.Token);
    user.Cancel();                                      // 使用者按下「取消」
    try
    {
        await query;
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine($"使用者取消，Task 的狀態是 {query.Status}");
    }
}

Task<string> legacy = OldApiAsync();                    // 不支援 CancellationToken 的舊 API
try
{
    await legacy.WaitAsync(TimeSpan.FromMilliseconds(100));
}
catch (TimeoutException)
{
    Console.WriteLine($"WaitAsync 不等了，但工作停了嗎？{legacy.IsCompleted}");
}
Console.WriteLine($"後來它還是做完了：{await legacy}");

// ---- 2. WhenAll：一個失敗，其他的結果還在 ----
Console.WriteLine("== 2. Task.WhenAll 的例外 ==");
Task<int>[] stock = [GetStockAsync("紅茶", 150), GetStockAsync("缺貨茶", 50), GetStockAsync("綠茶", 100)];
await ((Task)Task.WhenAll(stock)).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing); // 等全部結束，先不丟例外
foreach (Task<int> task in stock)
{
    Console.WriteLine(task.IsCompletedSuccessfully ? $"成功：{task.Result} 杯" : $"失敗：{task.Exception!.InnerException!.Message}");
}

// WhenEach：誰先完成就先處理誰
await foreach (Task<string> done in Task.WhenEach(DelayAsync("慢", 300), DelayAsync("快", 50), DelayAsync("中", 150)))
{
    Console.Write($"{await done} ");
}
Console.WriteLine();

// ---- 3. 限制同時進行的數量 ----
Console.WriteLine("== 3. 限制同時數量 ==");
Lock gate = new Lock();
int running = 0;
int peak = 0;
await Parallel.ForEachAsync(Enumerable.Range(1, 12), new ParallelOptions { MaxDegreeOfParallelism = 3 }, async (id, token) =>
{
    lock (gate)
    {
        running++;
        peak = Math.Max(peak, running);
    }
    await Task.Delay(50, token);
    lock (gate)
    {
        running--;
    }
});
Console.WriteLine($"12 件工作都做完了，同時進行沒有超過 3 件？{peak <= 3}");

// ---- 4. ValueTask：結果常常已經在手上 ----
Console.WriteLine("== 4. ValueTask ==");
PriceCache cache = new PriceCache();
ValueTask<decimal> first = cache.GetAsync("紅茶");
Console.WriteLine($"第一次：馬上有結果嗎？{first.IsCompleted}，價格 {await first}");
ValueTask<decimal> second = cache.GetAsync("紅茶");
Console.WriteLine($"第二次：馬上有結果嗎？{second.IsCompleted}，價格 {await second}，資料庫共查了 {cache.DatabaseQueries} 次");

// ---- 5. IAsyncEnumerable：一頁一頁拿 ----
Console.WriteLine("== 5. 非同步串流 ==");
await foreach (int orderId in ReadOrdersAsync())
{
    Console.WriteLine($"  處理訂單 {orderId}");
    if (orderId == 3)
    {
        break;                                          // 提早離開，後面的頁不會再查
    }
}

using (CancellationTokenSource stop = new CancellationTokenSource())
{
    try
    {
        await foreach (int orderId in ReadOrdersAsync().WithCancellation(stop.Token))
        {
            Console.WriteLine($"  處理訂單 {orderId}，然後喊停");
            stop.Cancel();
        }
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("  串流已取消");
    }
}

// ---- 6. 死結：在只有一條執行緒的環境裡同步等待 ----
Console.WriteLine("== 6. 同步等待造成的死結 ==");
Console.WriteLine($"主控台程式有 SynchronizationContext 嗎？{SynchronizationContext.Current is not null}");
using (SingleThreadContext ui = new SingleThreadContext())  // 模擬 WinForms／WPF 的 UI 執行緒
{
    bool blocked = await ui.RunAsync(() => Task.FromResult(LoadAsync().Wait(500)));
    Console.WriteLine($"UI 執行緒用 Wait() 等：500 毫秒內完成？{blocked}");

    bool configured = await ui.RunAsync(() => Task.FromResult(LoadWithoutContextAsync().Wait(5000)));
    Console.WriteLine($"方法裡用了 ConfigureAwait(false)：完成？{configured}");

    bool awaited = await ui.RunAsync(async () =>
    {
        int before = Environment.CurrentManagedThreadId;
        await LoadAsync();
        return before == Environment.CurrentManagedThreadId;
    });
    Console.WriteLine($"改用 await：完成，而且回到同一條 UI 執行緒？{awaited}");
}

// ==== 1. 取消 ====
static async Task<string> QueryWithTimeoutAsync(int workMilliseconds, TimeSpan timeout, CancellationToken userToken)
{
    using CancellationTokenSource timeoutSource = new CancellationTokenSource(timeout);
    using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(userToken, timeoutSource.Token);
    try
    {
        await Task.Delay(workMilliseconds, linked.Token); // 任何一邊取消，這裡都會停
        return "查詢完成";
    }
    catch (OperationCanceledException) when (timeoutSource.IsCancellationRequested && !userToken.IsCancellationRequested)
    {
        throw new TimeoutException($"超過 {timeout.TotalMilliseconds} 毫秒");
    }
}

static async Task<string> OldApiAsync()
{
    await Task.Delay(300);
    return "舊 API 的結果";
}

// ==== 2. WhenAll 與 WhenEach ====
static async Task<int> GetStockAsync(string name, int milliseconds)
{
    await Task.Delay(milliseconds);
    return name == "缺貨茶" ? throw new InvalidOperationException($"查不到{name}") : milliseconds;
}

static async Task<string> DelayAsync(string name, int milliseconds)
{
    await Task.Delay(milliseconds);
    return name;
}

// ==== 5. 非同步串流 ====
static async IAsyncEnumerable<int> ReadOrdersAsync([EnumeratorCancellation] CancellationToken token = default)
{
    try
    {
        for (int page = 1; page <= 3; page++)
        {
            Console.WriteLine($"  查詢第 {page} 頁");
            await Task.Delay(50, token);
            yield return page * 2 - 1;                  // 每頁兩筆
            yield return page * 2;
        }
    }
    finally
    {
        Console.WriteLine("  關閉連線");                // 提早離開或取消也會執行
    }
}

// ==== 6. 死結 ====
static async Task<string> LoadAsync()
{
    await Task.Delay(50);                               // 之後要回到原本的執行緒才能繼續
    return "資料";
}

static async Task<string> LoadWithoutContextAsync()
{
    await Task.Delay(50).ConfigureAwait(false);         // 之後在哪條執行緒繼續都可以
    return "資料";
}

// ==== 4. ValueTask ====
class PriceCache
{
    private readonly Dictionary<string, decimal> _prices = [];

    public int DatabaseQueries { get; private set; }

    public ValueTask<decimal> GetAsync(string name) =>
        _prices.TryGetValue(name, out decimal price)
            ? ValueTask.FromResult(price)               // 已經有答案，不用建立 Task
            : new ValueTask<decimal>(QueryDatabaseAsync(name));

    private async Task<decimal> QueryDatabaseAsync(string name)
    {
        DatabaseQueries++;
        await Task.Delay(50);
        return _prices[name] = 35m;
    }
}

// ==== 只有一條執行緒的環境，像 UI 程式：所有工作排隊，由同一條執行緒依序執行 ====
class SingleThreadContext : SynchronizationContext, IDisposable
{
    private readonly BlockingCollection<Action> _queue = [];

    public SingleThreadContext()
    {
        Thread thread = new Thread(() =>
        {
            SetSynchronizationContext(this);
            foreach (Action action in _queue.GetConsumingEnumerable())
            {
                action();
            }
        });
        thread.IsBackground = true;
        thread.Start();
    }

    public override void Post(SendOrPostCallback callback, object? state) => _queue.Add(() => callback(state));

    public Task<T> RunAsync<T>(Func<Task<T>> work)
    {
        TaskCompletionSource<T> result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        _queue.Add(async () =>
        {
            try
            {
                result.SetResult(await work());
            }
            catch (Exception ex)
            {
                result.SetException(ex);
            }
        });
        return result.Task;
    }

    public void Dispose() => _queue.CompleteAdding();
}
