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
