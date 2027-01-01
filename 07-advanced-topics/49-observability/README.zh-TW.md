# 第 49 章：可觀測性與診斷（OpenTelemetry、dotnet-counters、dotnet-trace）

[English](README.md) ｜ 繁體中文

程式在自己的電腦上出問題，可以設中斷點慢慢看；上線之後不行，只能靠程式平常留下的資料判斷發生了什麼事。這一章先用 .NET 內建的 API 記錄追蹤與指標，交給 OpenTelemetry 收集，並和日誌對起來；再用 `dotnet-counters`、`dotnet-trace`、`dotnet-dump` 等工具，從外面檢查一個正在執行的程式。

前置知識：[第 43 章 Generic Host](../43-generic-host/README.zh-TW.md)（依賴注入與結構化日誌）、[第 34 章 記憶體回收](../34-garbage-collection/README.zh-TW.md)、[第 47 章 `IHttpClientFactory`](../47-ihttpclientfactory/README.zh-TW.md)。

### 重點摘要

- 三種訊號：**日誌**說明發生了什麼事，**指標**說明整體狀況如何，**追蹤**說明一個請求的時間花在哪裡
- 程式裡只用 .NET 內建的 `ILogger`、`Meter`、`ActivitySource`；OpenTelemetry 負責收集與送出，換後端不用改商業邏輯
- `Activity` 就是 OpenTelemetry 說的 span；沒有人收集時 `StartActivity` 回傳 `null`，所以一律寫 `activity?.`
- 跨行程靠 `traceparent` 標頭接續同一個 trace：`HttpClient` 會自動帶，自己寫的佇列訊息要自己放
- 指標的標籤只放種類有限的值；訂單編號、使用者編號放在 span 或日誌
- 診斷工具不用改程式：先用 `dotnet-counters` 看症狀，再依症狀選 `dotnet-trace`（慢、CPU 高）、`dotnet-gcdump`／`dotnet-dump`（記憶體）、`dotnet-stack`（卡住）

### 觀念講解

**比喻：** 把系統想成一家醫院。指標是牆上的儀表板：現在候診幾人、平均等多久，一眼看出今天是否不正常。追蹤是一位病人的就診紀錄：掛號、抽血、看診、領藥各花了多久，卡在哪一站。日誌是每一站寫下的備註。三者都寫著同一個病歷號碼（TraceId），才能從「今天等很久」一路查到「這位病人在抽血站等了一小時，因為機器故障」。診斷工具則像 X 光和抽血檢查：平常不做，懷疑有問題時才對特定的病人做。

#### 三種訊號

| | 回答的問題 | .NET 的 API | 資料量 |
| --- | --- | --- | --- |
| 日誌（log） | 發生了什麼事？ | `ILogger<T>` | 每件事一筆 |
| 指標（metric） | 整體狀況如何？多少、多快？ | `Meter` | 固定：先彙總再送出，和請求數無關 |
| 追蹤（trace） | 這一個請求的時間花在哪？ | `ActivitySource`／`Activity` | 每個請求數筆到數十筆，常搭配取樣 |

常見的順序是：指標觸發警示 → 找一個有問題的 trace → 看那個 trace 的日誌。

#### .NET 與 OpenTelemetry 的分工

[OpenTelemetry](https://opentelemetry.io/docs/languages/dotnet/)（常簡稱 OTel）是業界共用的標準，規定遙測資料長什麼樣子、怎麼傳送。其他語言要另外引用 OpenTelemetry 的 API，.NET 則直接用平台內建的型別：

```
你的程式（ILogger、Meter、ActivitySource）→ OpenTelemetry SDK（收集、取樣、彙總）→ 匯出器 → 後端
```

好處是函式庫作者不需要參考 OpenTelemetry。`HttpClient`、執行階段本身也都用這些 API 產生資料，只要登記名稱就收得到。名稱對照：

| OpenTelemetry | .NET |
| --- | --- |
| Tracer | `ActivitySource` |
| Span | `Activity` |
| Attribute | Tag（標籤） |

範例的匯出器 `ActionExporter` 只把資料交給一個委派，目的是讓輸出容易讀。實際使用時換成 OTLP 匯出器（套件 `OpenTelemetry.Exporter.OpenTelemetryProtocol`），Grafana、Jaeger、Azure Monitor 等後端多半能直接或透過 Collector 接收：

```csharp
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("shop"))
    .WithTracing(tracing => tracing
        .AddSource("Shop.Orders", "System.Net.Http")
        .SetSampler(new ParentBasedSampler(new TraceIdRatioBasedSampler(0.1))))
    .WithMetrics(metrics => metrics
        .AddMeter("Shop.Orders", "System.Net.Http", "System.Runtime"))
    .WithLogging()
    .UseOtlpExporter();
```

目的地用環境變數 `OTEL_EXPORTER_OTLP_ENDPOINT` 設定。開發時想看圖形畫面，可以用 Aspire Dashboard，它能單獨以容器執行。

#### 追蹤：`ActivitySource` 與 `Activity`

一個 **trace** 是一個請求的完整過程，由許多 **span** 組成；每個 span 有開始與結束時間、自己的 SpanId、父 span 的 SpanId，同一個 trace 的 span 共用 TraceId。

- `ActivitySource` 建立一次，存在 `static` 欄位，名稱要獨一無二（例如公司名加元件名）。
- `using Activity? activity = Source.StartActivity("...")`：離開範圍時自動結束。目前的 span 存在 `Activity.Current`，會跟著 `await` 走，所以裡面再開的 span 自動成為子 span，不必一路傳參數。
- **沒有人收集時 `StartActivity` 回傳 `null`**，省下建立物件的成本。後面都要寫成 `activity?.SetTag(...)`。
- 失敗時用 `SetStatus(ActivityStatusCode.Error, ...)` 標記，再用 `AddException` 附上例外。只丟出例外不會自動變成錯誤：範例裡 `check stock` 丟了例外，但沒有設定狀態，所以它的 span 看起來和成功一樣。

#### 和日誌對起來

日誌在某個 span 進行中寫下時，OpenTelemetry 會自動記下當時的 TraceId 與 SpanId，不用改任何 `ILogger` 呼叫。範例第 4 段的 `T1 S1` 和第 2 段的 `place order` 是同一組識別碼。日誌的寫法（訊息範本、等級）見[第 43 章](../43-generic-host/README.zh-TW.md)。

#### 跨行程：`traceparent`

呼叫別的服務時，要把目前的識別碼一起帶過去，對方才能接續同一個 trace。W3C 規定的格式是一個叫 `traceparent` 的標頭：

```
00-<32 個十六進位字的 TraceId>-<16 個十六進位字的 SpanId>-<旗標>
```

旗標的最低位元表示這個 trace 有被取樣，下一個位元表示 TraceId 是隨機產生的，所以範例印出 `03`。

- **HTTP**：`HttpClient` 會自動帶上，ASP.NET Core 也會自動讀取。記得把 `System.Net.Http` 加進 `AddSource`：.NET 9 起它已經填好方法、網址、狀態碼等標籤，不一定需要另外安裝 `OpenTelemetry.Instrumentation.Http`。沒有加的話標頭照樣會送出，但裡面的 SpanId 指向一個沒有被匯出的 span，後端會看到「找不到父 span」。
- **訊息佇列**：不少用戶端套件會自己處理；沒有的話就像範例，用 `DistributedContextPropagator` 寫進訊息標頭，另一端用 `ActivityContext.TryParse` 還原。

#### 指標：`Meter`

| 種類 | 用途 | 範例 |
| --- | --- | --- |
| `Counter` | 只增加的累計 | 訂單數、錯誤數 |
| `Histogram` | 數值的分布 | 回應時間、每張訂單的數量 |
| `UpDownCounter`／`ObservableUpDownCounter` | 會增會減，可以加總 | 佇列長度、使用中的連線數 |
| `Gauge`／`ObservableGauge` | 目前的值，加總沒有意義 | 溫度、CPU 使用率 |

名稱以 `Observable` 開頭的，在收集時才呼叫你給的委派，所以委派要很快。時間類的量測用 `Histogram`，不要只記平均：平均 100 ms 可能是大家都 100 ms，也可能是少數人等了 10 秒。有依賴注入時用 `IMeterFactory` 建立 `Meter`，主機會自動登記它。

**標籤的種類要有限（基數）。** 每一種標籤組合都是一條獨立的時間序列，要占記憶體，後端也常依此計費。`result` 只有幾種值，沒問題；`order.id` 每張訂單都不同，就會無限增加。OpenTelemetry .NET 預設每個指標最多 2,000 種組合。實測用 5,000 個不同的編號當標籤，匯出時只剩 2,001 筆，超出的 3,000 次全部併進標籤為 `otel.metric.overflow=true` 的那一筆，總和仍然正確，但已經分不出是誰。

#### 取樣：不必每個 trace 都留

流量大時保留所有 trace 太貴。`TraceIdRatioBasedSampler(0.1)` 依 TraceId 決定保留約 10%；外面包一層 `ParentBasedSampler`，已經有父 span 時就跟著父 span 的決定，一個 trace 要嘛完整、要嘛都沒有。實測 10,000 個 trace 留下 986 個，每一個都是完整的。

這種一開始就決定的做法叫 head sampling，代價是出錯的 trace 也可能被丟掉。想保留所有錯誤的 trace，要在 OpenTelemetry Collector 做 tail sampling（等整個 trace 結束再決定）。指標不受取樣影響，所以總數與錯誤率要看指標，不要用 trace 的數量推算。

#### 診斷工具：從外面檢查執行中的程式

這些工具透過 .NET 執行階段內建的診斷通道連進行程，程式不需要修改，也不用重新啟動。安裝方式都是 `dotnet tool install --global <名稱>`。

| 症狀 | 先用 | 再用 |
| --- | --- | --- |
| 不知道哪裡不對 | `dotnet-counters`：即時看 CPU、GC、執行緒集區與自訂指標 | 依下面各列 |
| 慢、CPU 高 | `dotnet-counters` 確認 | `dotnet-trace`：找出時間花在哪個方法 |
| 記憶體一直增加 | `dotnet-counters` 看 GC 後的堆積大小 | `dotnet-gcdump`（檔案小）或 `dotnet-dump`（最完整） |
| 卡住不動 | `dotnet-stack`：印出每個執行緒停在哪裡 | `dotnet-dump`：查鎖被誰拿著 |
| 當掉 | 設定環境變數讓執行階段自動留下傾印 | `dotnet-dump analyze` |

範例加上 `load` 參數會持續吃 CPU、記憶體只增不減，可以拿來試。在第一個終端機執行：

```
dotnet run -c Release -- load 60
```

在第二個終端機依序試：

```
dotnet-counters monitor --name 49-observability --counters Shop.Orders,System.Runtime
dotnet-stack report --name 49-observability
dotnet-trace collect --name 49-observability --duration 00:00:00:05 -o app.nettrace
dotnet-trace report app.nettrace topN -n 5
dotnet-gcdump collect --name 49-observability -o app.gcdump
dotnet-gcdump report app.gcdump
dotnet-dump collect --name 49-observability --type Heap -o app.dmp
dotnet-dump analyze app.dmp
```

**`dotnet-counters`** 不需要 OpenTelemetry 也讀得到自訂的 `Meter`。以下是某一秒的部分數值（改用 `collect --format csv` 存檔取得）。CPU 時間每秒增加約 0.73 秒，表示大約用掉 0.73 個核心：

```
shop.orders ({order} / 1 sec)[result=ok]                 16
dotnet.process.cpu.time (s / 1 sec)[cpu.mode=user]       0.734375
dotnet.gc.heap.total_allocated (By / 1 sec)              209632
```

**`dotnet-trace`** 的報告：

```
Top 5 Functions (Exclusive)                                                  Inclusive           Exclusive
1. WaitHandle.WaitForMultipleObjectsIgnoringSyncContext(int*,int32,bool,i    33.33%              33.33%
2. RuntimeType.GetCorElementType()                                           33.33%              33.33%
3. 49-observability!LoadDemo.BurnCpu()                                       30.08%              30.08%
4. Thread.Sleep(int32)                                                       3.24%               3.24%
5. Stopwatch.get_Elapsed()                                                   0.01%               0.01%
```

預設的取樣看的是**經過的時間**，不是 CPU 時間，等待中的執行緒也算在內。當時有 3 個執行緒，各占 33.33%；主執行緒的 33.33% 裡有 30.08% 在 `BurnCpu`，它就是元凶。讀報告時先找自己程式的方法，不要被排在最前面的等待嚇到。`.nettrace` 檔也可以用 Visual Studio 或 PerfView 開啟；`--format Speedscope` 會產生可以在 [speedscope](https://www.speedscope.app/) 看火焰圖的檔案。

**`dotnet-dump`** 進入 `analyze` 後，先用 `dumpheap -stat` 看哪種型別占最多，再用 `dumpheap -type System.Byte[] -min 10000` 找出大陣列的位址，最後用 `gcroot <位址>` 查是誰留住它。這次的結果是 238 個 `byte[]`，共約 2.4 MB，留住它們的是一個 `List<byte[]>`（以下省略位址）：

```
-> System.Object[]
-> System.Collections.Generic.List<System.Byte[]>
-> System.Byte[][]
-> System.Byte[]
```

用 `dotnet-trace` 找出誰在配置記憶體、比較兩份 `dotnet-gcdump` 找出什麼一直增加，見[第 37 章](../37-performance-and-memory/README.zh-TW.md)。

正式環境使用時要注意：`dotnet-dump` 會讓程式暫停，檔案也可能很大；`dotnet-gcdump` 會觸發一次第 2 代回收；傾印裡有記憶體的全部內容，包括密碼與個人資料，要當成機密檔案保管。

### 範例程式

範例分成六段，不連任何外部服務。TraceId 與 SpanId 每次執行都不同，所以印出時換成 `T1`、`S1` 這種代號。專案多參考兩個 NuGet 套件：`Microsoft.Extensions.Hosting` 與 `OpenTelemetry.Extensions.Hosting`。

```csharp
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

// 加上 load 參數時持續製造負載，讓 dotnet-counters、dotnet-trace 等工具有東西可看
if (args is ["load", .. var rest])
{
    LoadDemo.Run(TimeSpan.FromSeconds(rest is [var text] ? int.Parse(text) : 60));
    return;
}

// ===== 1. 沒有人收集時，StartActivity 回傳 null =====
Console.WriteLine("== 1. 沒有人收集 ==");
using (Activity? nobody = OrderService.Source.StartActivity("place order"))
{
    Console.WriteLine($"StartActivity 回傳 null：{nobody is null}");
}

// ===== 設定 OpenTelemetry：三種訊號各接一個匯出器 =====
var ids = new ShortIds();
var spans = new List<string>();
var logs = new List<string>();
var metrics = new List<string>();

HostApplicationBuilder builder = Host.CreateApplicationBuilder();
builder.Logging.ClearProviders();
builder.Logging.AddFilter("Microsoft", LogLevel.Warning);
builder.Services.AddSingleton<OrderMetrics>();
builder.Services.AddSingleton<OrderService>();
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("shop"))
    .WithTracing(tracing => tracing
        .AddSource(OrderService.SourceName)
        .AddProcessor(new SimpleActivityExportProcessor(
            new ActionExporter<Activity>(activity => spans.Add(Describe.Span(activity, ids))))))
    .WithMetrics(meter => meter
        .AddMeter(OrderMetrics.MeterName)
        .AddReader(new BaseExportingMetricReader(
            new ActionExporter<Metric>(metric => metrics.AddRange(Describe.Points(metric))))))
    .WithLogging(logging => logging
        .AddProcessor(new SimpleLogRecordExportProcessor(
            new ActionExporter<LogRecord>(record => logs.Add(Describe.Log(record, ids))))),
        options => options.IncludeFormattedMessage = true);

using IHost host = builder.Build();
await host.StartAsync(); // 收集從這裡開始
var service = host.Services.GetRequiredService<OrderService>();

// ===== 2. 追蹤：一張訂單是一個 trace，每個步驟是一個 span =====
Console.WriteLine();
Console.WriteLine("== 2. 追蹤（子 span 先結束，所以先匯出）==");
service.Place("A001", quantity: 2);
Flush(spans);

// ===== 3. 失敗的訂單：狀態與例外記在 span 上 =====
Console.WriteLine();
Console.WriteLine("== 3. 失敗的訂單 ==");
service.Place("A002", quantity: 50);
Flush(spans);

// ===== 4. 日誌自動帶著 TraceId，可以和 span 對起來 =====
Console.WriteLine();
Console.WriteLine("== 4. 同一段時間的日誌 ==");
Flush(logs);

// ===== 5. 跨行程：把 traceparent 放進訊息，另一端接續同一個 trace =====
Console.WriteLine();
Console.WriteLine("== 5. 處理佇列裡的訊息 ==");
Dictionary<string, string> message = service.Outbox.Peek();
string[] parts = message["traceparent"].Split('-');
Console.WriteLine($"traceparent 有 {parts.Length} 段：版本 {parts[0]}、TraceId {ids.Trace(parts[1])}、SpanId {ids.Span(parts[2])}、旗標 {parts[3]}");
service.Ship(service.Outbox.Dequeue());
Flush(spans);

// ===== 6. 指標：很多次量測，匯出時只剩彙總後的數字 =====
Console.WriteLine();
Console.WriteLine("== 6. 指標 ==");
service.Place("A003", quantity: 8);
service.Place("A004", quantity: 3);
host.Services.GetRequiredService<MeterProvider>().ForceFlush();
Flush(metrics);

await host.StopAsync();

static void Flush(List<string> lines)
{
    lines.ForEach(Console.WriteLine);
    lines.Clear();
}

// 商業邏輯只用 .NET 內建的 API，不需要認識 OpenTelemetry
class OrderService(OrderMetrics metrics, ILogger<OrderService> logger)
{
    public const string SourceName = "Shop.Orders";
    public static readonly ActivitySource Source = new(SourceName, "1.0.0");

    // 代替真正的訊息佇列：每則訊息是一組標頭
    public Queue<Dictionary<string, string>> Outbox { get; } = new();

    public void Place(string orderId, int quantity)
    {
        using Activity? activity = Source.StartActivity("place order");
        activity?.SetTag("order.id", orderId);
        activity?.SetTag("order.quantity", quantity);
        try
        {
            CheckStock(quantity);
            Enqueue(orderId);
            logger.LogInformation("訂單 {OrderId} 成立，數量 {Quantity}", orderId, quantity);
            metrics.Placed(quantity, "ok");
        }
        catch (InvalidOperationException ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            activity?.AddException(ex);
            logger.LogError(ex, "訂單 {OrderId} 失敗", orderId);
            metrics.Placed(quantity, "out_of_stock");
        }
        metrics.QueueLength = Outbox.Count;
    }

    private static void CheckStock(int quantity)
    {
        using Activity? activity = Source.StartActivity("check stock");
        if (quantity > 10)
        {
            throw new InvalidOperationException("庫存不足");
        }
    }

    private void Enqueue(string orderId)
    {
        using Activity? activity = Source.StartActivity("send shipment", ActivityKind.Producer);
        var headers = new Dictionary<string, string> { ["order.id"] = orderId };
        // 把目前 span 的識別碼寫進標頭（W3C 格式的 traceparent）
        DistributedContextPropagator.Current.Inject(activity, headers,
            static (carrier, name, value) => ((Dictionary<string, string>)carrier!)[name] = value);
        Outbox.Enqueue(headers);
    }

    public void Ship(Dictionary<string, string> headers)
    {
        // 從標頭還原對方的 span，當作自己的父 span
        ActivityContext.TryParse(headers.GetValueOrDefault("traceparent"), null, isRemote: true, out ActivityContext parent);
        using Activity? activity = Source.StartActivity("process shipment", ActivityKind.Consumer, parent);
        activity?.SetTag("order.id", headers["order.id"]);
        metrics.QueueLength = Outbox.Count;
    }
}

class OrderMetrics
{
    public const string MeterName = "Shop.Orders";
    private readonly Counter<long> _orders;
    private readonly Histogram<int> _quantity;

    public int QueueLength { get; set; }

    public OrderMetrics(IMeterFactory factory)
    {
        Meter meter = factory.Create(MeterName);
        _orders = meter.CreateCounter<long>("shop.orders", "{order}", "處理過的訂單數");
        _quantity = meter.CreateHistogram("shop.order.quantity", "{item}", "每張訂單的數量",
            advice: new InstrumentAdvice<int> { HistogramBucketBoundaries = [1, 5, 10] });
        // 匯出時才呼叫委派讀取目前的值
        meter.CreateObservableUpDownCounter("shop.queue.length", () => QueueLength, "{message}", "等待出貨的訊息數");
    }

    public void Placed(int quantity, string result)
    {
        _orders.Add(1, new KeyValuePair<string, object?>("result", result));
        _quantity.Record(quantity);
    }
}

// 匯出器：OpenTelemetry 把資料交給它，要送去哪裡由它決定；這裡只交給一個委派
class ActionExporter<T>(Action<T> action) : BaseExporter<T> where T : class
{
    public override ExportResult Export(in Batch<T> batch)
    {
        foreach (T item in batch)
        {
            action(item);
        }
        return ExportResult.Success;
    }
}

static class Describe
{
    public static string Span(Activity activity, ShortIds ids)
    {
        string parent = activity.ParentSpanId == default ? "無" : ids.Span(activity.ParentSpanId.ToHexString());
        string text = $"[{ids.Trace(activity.TraceId.ToHexString())}] {ids.Span(activity.SpanId.ToHexString())}（父 {parent}）{activity.DisplayName}";
        if (activity.Kind != ActivityKind.Internal)
        {
            text += $" {activity.Kind}";
        }
        foreach ((string key, object? value) in activity.TagObjects)
        {
            text += $" {key}={value}";
        }
        if (activity.Status == ActivityStatusCode.Error)
        {
            text += $" 狀態=Error（{activity.StatusDescription}）事件={string.Join(",", activity.Events.Select(e => e.Name))}";
        }
        return text;
    }

    public static string Log(LogRecord record, ShortIds ids) =>
        $"[{ids.Trace(record.TraceId.ToHexString())}] {ids.Span(record.SpanId.ToHexString())} {record.LogLevel}：{record.FormattedMessage}";

    // 一種標籤組合就是一筆 MetricPoint（一條時間序列）
    public static List<string> Points(Metric metric)
    {
        var lines = new List<string>();
        foreach (ref readonly MetricPoint point in metric.GetMetricPoints())
        {
            string text = metric.Name;
            foreach ((string key, object? value) in point.Tags)
            {
                text += $" {key}={value}";
            }
            text += metric.MetricType == MetricType.Histogram
                ? $"：次數 {point.GetHistogramCount()}，總和 {point.GetHistogramSum()}，分布 {Buckets(point)}"
                : $"：{point.GetSumLong()}";
            lines.Add(text);
        }
        return lines;
    }

    private static string Buckets(in MetricPoint point)
    {
        var parts = new List<string>();
        foreach (HistogramBucket bucket in point.GetHistogramBuckets())
        {
            parts.Add($"<={bucket.ExplicitBound}:{bucket.BucketCount}");
        }
        return string.Join(" ", parts);
    }
}

// TraceId 與 SpanId 每次執行都不同，換成 T1、S1 這樣的代號方便閱讀
class ShortIds
{
    private readonly Dictionary<string, string> _traces = [];
    private readonly Dictionary<string, string> _spans = [];

    public string Trace(string id) => Get(_traces, id, "T");
    public string Span(string id) => Get(_spans, id, "S");

    private static string Get(Dictionary<string, string> map, string id, string prefix)
    {
        if (!map.TryGetValue(id, out string? name))
        {
            map[id] = name = $"{prefix}{map.Count + 1}";
        }
        return name;
    }
}

// 給診斷工具觀察的負載：吃 CPU、記憶體只增不減，並持續記錄指標
static class LoadDemo
{
    private static readonly List<byte[]> Leaked = [];

    public static void Run(TimeSpan duration)
    {
        using ServiceProvider services = new ServiceCollection().AddMetrics().AddSingleton<OrderMetrics>().BuildServiceProvider();
        var metrics = services.GetRequiredService<OrderMetrics>();
        Console.WriteLine($"PID {Environment.ProcessId}，執行 {duration.TotalSeconds} 秒");
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed < duration)
        {
            BurnCpu();
            Leaked.Add(new byte[10_000]);
            metrics.Placed(quantity: 3, "ok");
            Thread.Sleep(5);
        }
        Console.WriteLine($"結束，留住了 {Leaked.Count} 個陣列");
    }

    private static void BurnCpu()
    {
        long sum = 0;
        for (int i = 0; i < 200_000_000; i++)
        {
            sum += i % 7;
        }
        GC.KeepAlive(sum);
    }
}
```

執行結果：

```
== 1. 沒有人收集 ==
StartActivity 回傳 null：True

== 2. 追蹤（子 span 先結束，所以先匯出）==
[T1] S2（父 S1）check stock
[T1] S3（父 S1）send shipment Producer
[T1] S1（父 無）place order order.id=A001 order.quantity=2

== 3. 失敗的訂單 ==
[T2] S5（父 S4）check stock
[T2] S4（父 無）place order order.id=A002 order.quantity=50 狀態=Error（庫存不足）事件=exception

== 4. 同一段時間的日誌 ==
[T1] S1 Information：訂單 A001 成立，數量 2
[T2] S4 Error：訂單 A002 失敗

== 5. 處理佇列裡的訊息 ==
traceparent 有 4 段：版本 00、TraceId T1、SpanId S3、旗標 03
[T1] S6（父 S3）process shipment Consumer order.id=A001

== 6. 指標 ==
shop.orders result=ok：3
shop.orders result=out_of_stock：1
shop.order.quantity：次數 4，總和 63，分布 <=1:0 <=5:2 <=10:1 <=∞:1
shop.queue.length：2
```

第 2 段的 `check stock` 比 `place order` 先印出，因為 span 結束時才匯出，子 span 一定先結束。第 5 段的 `process shipment` 和第 2 段同樣是 `T1`，父 span 是送出訊息的 `S3`，兩端就這樣接起來了。第 6 段的分布是每一格自己的次數：數量 2 與 3 落在 `<=5`，8 落在 `<=10`，50 落在最後一格。

### 常見錯誤

- **`AddSource`／`AddMeter` 的名稱和程式裡的不一致**：不會有任何錯誤訊息，只是收不到資料。名稱放在常數裡，兩邊共用；也可以用萬用字元，例如 `AddSource("Shop.*")`。
- **只有 `Build()`，沒有啟動主機**：用 `AddOpenTelemetry()` 時，收集從 `StartAsync`／`Run` 才開始，在那之前的 `StartActivity` 都是 `null`。
- **寫成 `activity.SetTag(...)`**：沒有人收集或沒有被取樣時可能是 `null`，正式環境才丟出 `NullReferenceException`。一律用 `?.`。
- **把編號、網址、錯誤訊息當成指標的標籤**：時間序列暴增，見上方「指標」。這些值放在 span 的標籤或日誌裡。
- **程式結束前沒有正常關閉**：匯出器通常分批送出，直接 `Environment.Exit` 或被強制結束會漏掉最後一批。讓主機正常停止並 `Dispose`。
- **自訂匯出器或處理器丟出例外**：OpenTelemetry 會吞掉它，避免影響主程式，結果只看到資料少了幾筆。先確認自己的程式碼，再懷疑設定。
- **把密碼、權杖或個人資料放進標籤**：遙測資料會送到別的系統，能看的人通常也比較多。
- **每個小方法都開一個 span**：trace 變得難讀，成本也高。只替有意義的步驟開，例如呼叫外部服務、查資料庫、處理一則訊息。
- **用 Debug 組態找效能問題**：沒有最佳化的程式碼，熱點可能完全不同。比較兩種寫法的快慢則用 BenchmarkDotNet，不要用追蹤的時間。

### 資料來源與延伸閱讀

- [Microsoft Learn：使用 OpenTelemetry 的 .NET 可觀測性](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/observability-with-otel)（這一章的主要來源：三種訊號、.NET 與 OpenTelemetry 的分工）
- [Microsoft Learn：新增分散式追蹤檢測](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/distributed-tracing-instrumentation-walkthroughs)（`ActivitySource`、標籤、狀態）
- [Microsoft Learn：分散式追蹤概念](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/distributed-tracing-concepts)
- [Microsoft Learn：網路追蹤](https://learn.microsoft.com/zh-tw/dotnet/fundamentals/networking/telemetry/tracing)（`HttpClient` 內建的追蹤與 .NET 9 的變化）
- [Microsoft Learn：建立指標](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/metrics-instrumentation)（各種計量、標籤、`IMeterFactory`）
- [Microsoft Learn：.NET 執行階段計量](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/built-in-metrics-runtime)
- [Microsoft Learn：使用 OpenTelemetry 搭配 OTLP 和 Aspire 儀表板](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/observability-otlp-example)
- [Microsoft Learn：.NET 診斷工具概觀](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/tools-overview)
- 各工具的說明：[dotnet-counters](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/dotnet-counters)、[dotnet-trace](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/dotnet-trace)、[dotnet-stack](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/dotnet-stack)、[dotnet-gcdump](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/dotnet-gcdump)、[dotnet-dump](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/dotnet-dump)
- Microsoft Learn 的逐步示範：[偵錯高 CPU 使用量](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/debug-highcpu)、[偵錯記憶體洩漏](https://learn.microsoft.com/zh-tw/dotnet/core/diagnostics/debug-memory-leak)
- [OpenTelemetry：.NET](https://opentelemetry.io/docs/languages/dotnet/)、[Sampling](https://opentelemetry.io/docs/concepts/sampling/)（英文）
- [OpenTelemetry .NET（GitHub）](https://github.com/open-telemetry/opentelemetry-dotnet)（英文；`docs/metrics` 說明 2,000 種組合的上限）
- [W3C：Trace Context Level 2](https://www.w3.org/TR/trace-context-2/)（英文；`traceparent` 的格式與旗標）

以上連結皆於 2026-12-31 實際開啟確認。`HttpClient` 自動帶 `traceparent`、取樣結果、基數上限、萬用字元與主機啟動前收不到資料，都在暫存專案以 OpenTelemetry 1.22.0 實際執行確認；診斷工具（11.0.756701 版）的輸出是在 Windows 上對範例的 `load` 模式執行的結果，數字會隨機器改變。`dotnet-counters` 實際執行的是 `collect`，沒有測試 `monitor` 的互動畫面。OTLP 的設定片段確認可以編譯並啟動，沒有實際接上後端；tail sampling、ASP.NET Core 端的自動讀取、當掉時自動留下傾印，以及 Linux／macOS 上的行為依官方文件整理，沒有實測。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。第一次建置時會從 NuGet 下載套件；執行時不需要網路。

```
cd 07-advanced-topics/49-observability
dotnet run
```

---

[← 上一章](../48-caching-and-resilience/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../50-unit-testing/README.zh-TW.md)
