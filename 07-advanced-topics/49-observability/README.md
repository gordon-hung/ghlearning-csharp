# Chapter 49: Observability and diagnostics (OpenTelemetry, dotnet-counters, dotnet-trace)

English ｜ [繁體中文](README.zh-TW.md)

When a program misbehaves on your own machine, you can set a breakpoint and look around. In production you can't; you have to work out what happened from the data the program leaves behind. This chapter first records traces and metrics with the APIs built into .NET, collects them with OpenTelemetry and links them to the logs. It then uses tools such as `dotnet-counters`, `dotnet-trace` and `dotnet-dump` to examine a running program from the outside.

Background: [Chapter 43 The Generic Host](../43-generic-host/README.md) (dependency injection and structured logging), [Chapter 34 Garbage collection](../34-garbage-collection/README.md), [Chapter 47 `IHttpClientFactory`](../47-ihttpclientfactory/README.md).

### At a glance

- Three signals: **logs** say what happened, **metrics** say how things are overall, **traces** say where one request spent its time
- Your code uses only the built-in `ILogger`, `Meter` and `ActivitySource`; OpenTelemetry collects and sends the data, so changing the backend doesn't touch business logic
- An `Activity` is what OpenTelemetry calls a span. When nobody is collecting, `StartActivity` returns `null`, so always write `activity?.`
- A `traceparent` header continues the same trace in another process: `HttpClient` sends it automatically; for your own queue messages you add it yourself
- Metric tags should only hold values from a limited set; put order IDs and user IDs on spans or in logs
- Diagnostic tools need no code changes: look at the symptoms with `dotnet-counters`, then pick `dotnet-trace` (slow, high CPU), `dotnet-gcdump`/`dotnet-dump` (memory) or `dotnet-stack` (stuck)

### Concepts

**Analogy:** think of the system as a hospital. Metrics are the dashboard on the wall: how many people are waiting and for how long, so you can see at a glance whether today is unusual. A trace is one patient's visit record: how long registration, the blood test, the consultation and the pharmacy each took, and where they got stuck. Logs are the notes written at each stop. All three carry the same record number (the TraceId), which is what lets you go from "waits are long today" to "this patient waited an hour for a blood test because the machine broke". Diagnostic tools are like X-rays and lab tests: not routine, but done on a particular patient when something looks wrong.

#### Three signals

| | Question it answers | .NET API | Volume |
| --- | --- | --- | --- |
| Logs | What happened? | `ILogger<T>` | One record per event |
| Metrics | How are things overall? How many, how fast? | `Meter` | Fixed: aggregated before sending, regardless of the number of requests |
| Traces | Where did this one request spend its time? | `ActivitySource`/`Activity` | A few to dozens per request, often sampled |

A common path is: a metric raises an alert → find a trace with the problem → read that trace's logs.

#### How .NET and OpenTelemetry divide the work

[OpenTelemetry](https://opentelemetry.io/docs/languages/dotnet/) (often shortened to OTel) is an industry standard for what telemetry looks like and how it is sent. In other languages you reference OpenTelemetry's own API; in .NET you use the types built into the platform:

```
your code (ILogger, Meter, ActivitySource) → OpenTelemetry SDK (collect, sample, aggregate) → exporter → backend
```

The benefit is that library authors don't need to reference OpenTelemetry. `HttpClient` and the runtime itself produce data through the same APIs, and you receive it just by registering their names. The names map like this:

| OpenTelemetry | .NET |
| --- | --- |
| Tracer | `ActivitySource` |
| Span | `Activity` |
| Attribute | Tag |

The example's exporter, `ActionExporter`, only hands the data to a delegate, to keep the output readable. In a real program, use the OTLP exporter instead (the `OpenTelemetry.Exporter.OpenTelemetryProtocol` package); most backends, such as Grafana, Jaeger and Azure Monitor, can receive it directly or through a Collector:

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

Set the destination with the `OTEL_EXPORTER_OTLP_ENDPOINT` environment variable. For a graphical view during development you can use the Aspire Dashboard, which also runs on its own as a container.

#### Traces: `ActivitySource` and `Activity`

A **trace** is the whole course of one request, made up of **spans**. Each span has a start and end time, its own SpanId and its parent's SpanId; all spans in a trace share a TraceId.

- Create an `ActivitySource` once and keep it in a `static` field. Its name must be unique (for example, company plus component).
- `using Activity? activity = Source.StartActivity("...")` ends the span when the scope ends. The current span is in `Activity.Current`, which follows `await`, so spans started inside become children automatically and you don't pass anything along.
- **When nobody is collecting, `StartActivity` returns `null`**, which saves creating the object. Always continue with `activity?.SetTag(...)`.
- On failure, mark the span with `SetStatus(ActivityStatusCode.Error, ...)` and attach the exception with `AddException`. Throwing alone doesn't mark a span as failed: in the example, `check stock` throws but sets no status, so its span looks just like a successful one.

#### Linking to logs

When a log is written while a span is active, OpenTelemetry records the current TraceId and SpanId with it; no `ILogger` call has to change. `T1 S1` in part 4 of the example is the same pair as `place order` in part 2. For how to write logs (message templates, levels), see [Chapter 43](../43-generic-host/README.md).

#### Across processes: `traceparent`

When you call another service, the current IDs have to travel with the call so that the other side can continue the same trace. The W3C format is a header called `traceparent`:

```
00-<TraceId, 32 hex digits>-<SpanId, 16 hex digits>-<flags>
```

The lowest flag bit says the trace is sampled and the next one says the TraceId was generated randomly, which is why the example prints `03`.

- **HTTP**: `HttpClient` sends it automatically and ASP.NET Core reads it automatically. Remember to add `System.Net.Http` to `AddSource`: since .NET 9 it fills in the method, URL, status code and other tags itself, so you don't necessarily need `OpenTelemetry.Instrumentation.Http`. If you leave it out, the header is still sent, but its SpanId points to a span that was never exported, and the backend reports a missing parent.
- **Message queues**: many client libraries handle this for you. If yours doesn't, do what the example does: write the IDs into the message headers with `DistributedContextPropagator` and restore them on the other side with `ActivityContext.TryParse`.

#### Metrics: `Meter`

| Kind | Use | Examples |
| --- | --- | --- |
| `Counter` | A total that only grows | Orders, errors |
| `Histogram` | The distribution of values | Response time, items per order |
| `UpDownCounter`/`ObservableUpDownCounter` | Goes up and down, and can be summed | Queue length, connections in use |
| `Gauge`/`ObservableGauge` | A current value that makes no sense to sum | Temperature, CPU usage |

The ones starting with `Observable` call your delegate only at collection time, so the delegate has to be fast. Measure durations with a `Histogram` rather than only an average: an average of 100 ms can mean everyone waited 100 ms, or that a few people waited 10 seconds. With dependency injection, create the `Meter` from `IMeterFactory`, which the host registers for you.

**Keep the set of tag values small (cardinality).** Every combination of tags is a separate time series that takes memory, and backends often charge by it. `result` has a handful of values, which is fine; `order.id` is different for every order and grows without end. OpenTelemetry .NET allows 2,000 combinations per metric by default. In a test with 5,000 different IDs as the tag, only 2,001 points were exported: the extra 3,000 measurements were merged into one point tagged `otel.metric.overflow=true`. The total was still right, but you could no longer tell which was which.

#### Sampling: you don't need every trace

Keeping every trace is too expensive under heavy traffic. `TraceIdRatioBasedSampler(0.1)` keeps about 10%, decided from the TraceId. Wrapping it in `ParentBasedSampler` makes a span follow its parent's decision, so a trace is either complete or absent. In a test, 986 of 10,000 traces were kept, every one of them complete.

Deciding at the start like this is called head sampling, and the cost is that failed traces can be dropped too. To keep every failed trace, use tail sampling in an OpenTelemetry Collector, which decides after the whole trace has finished. Metrics are not affected by sampling, so read totals and error rates from metrics instead of estimating them from the number of traces.

#### Diagnostic tools: examining a running program

These tools connect to a process through a diagnostic channel built into the .NET runtime. The program needs no changes and no restart. Install each with `dotnet tool install --global <name>`.

| Symptom | Start with | Then |
| --- | --- | --- |
| Something is off, but you don't know what | `dotnet-counters`: live CPU, GC, thread pool and custom metrics | See the rows below |
| Slow, high CPU | `dotnet-counters` to confirm | `dotnet-trace`: which method takes the time |
| Memory keeps growing | `dotnet-counters`: heap size after GC | `dotnet-gcdump` (small file) or `dotnet-dump` (most complete) |
| Stuck | `dotnet-stack`: where each thread is stopped | `dotnet-dump`: who holds the lock |
| Crashes | Set environment variables so the runtime writes a dump | `dotnet-dump analyze` |

With the `load` argument, the example keeps using CPU and never lets go of memory, so you can try the tools on it. In one terminal:

```
dotnet run -c Release -- load 60
```

In a second terminal, try these in order:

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

**`dotnet-counters`** can read a custom `Meter` without OpenTelemetry. These are some of the values for one second (saved with `collect --format csv`). CPU time grows by about 0.73 seconds per second, so roughly 0.73 of a core is in use:

```
shop.orders ({order} / 1 sec)[result=ok]                 16
dotnet.process.cpu.time (s / 1 sec)[cpu.mode=user]       0.734375
dotnet.gc.heap.total_allocated (By / 1 sec)              209632
```

The report from **`dotnet-trace`**:

```
Top 5 Functions (Exclusive)                                                  Inclusive           Exclusive
1. WaitHandle.WaitForMultipleObjectsIgnoringSyncContext(int*,int32,bool,i    33.33%              33.33%
2. RuntimeType.GetCorElementType()                                           33.33%              33.33%
3. 49-observability!LoadDemo.BurnCpu()                                       30.08%              30.08%
4. Thread.Sleep(int32)                                                       3.24%               3.24%
5. Stopwatch.get_Elapsed()                                                   0.01%               0.01%
```

The default sampling looks at **elapsed time**, not CPU time, so waiting threads count too. There were 3 threads, each worth 33.33%; of the main thread's 33.33%, 30.08% was in `BurnCpu`, so that is the culprit. Look for your own methods first and don't be put off by waits at the top of the list. You can also open `.nettrace` files in Visual Studio or PerfView, and `--format Speedscope` produces a file you can view as a flame graph in [speedscope](https://www.speedscope.app/).

In **`dotnet-dump`**'s `analyze` prompt, first run `dumpheap -stat` to see which type takes the most space, then `dumpheap -type System.Byte[] -min 10000` to get the addresses of the large arrays, and finally `gcroot <address>` to see what keeps one alive. This run found 238 `byte[]` objects, about 2.4 MB in total, kept alive by a `List<byte[]>` (addresses omitted):

```
-> System.Object[]
-> System.Collections.Generic.List<System.Byte[]>
-> System.Byte[][]
-> System.Byte[]
```

To find who allocates with `dotnet-trace`, and what keeps growing by comparing two `dotnet-gcdump` files, see [Chapter 37](../37-performance-and-memory/README.md).

Take care in production: `dotnet-dump` pauses the program and can write a very large file, and `dotnet-gcdump` triggers a generation 2 collection. A dump contains everything in memory, including passwords and personal data, so treat it as a confidential file.

### Example code

The example has six parts and connects to no external service. TraceIds and SpanIds differ on every run, so they are printed as short names such as `T1` and `S1`. The project references two extra NuGet packages: `Microsoft.Extensions.Hosting` and `OpenTelemetry.Extensions.Hosting`.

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

Output:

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

The output is in Traditional Chinese. Part 1 shows that `StartActivity` returns `null` when nobody is collecting. Parts 2 and 3 list the spans of a successful and a failed order as `[trace] span (父 = parent) name kind tags`, where `無` means no parent, `狀態` the status and `事件` the events. Part 4 lists the logs with the same IDs. Part 5 splits up the `traceparent` in a queued message and continues the trace from it. Part 6 lists the metrics after aggregation (`次數` count, `總和` sum, `分布` buckets).

In part 2, `check stock` is printed before `place order` because a span is exported when it ends, and children always end first. In part 5, `process shipment` is in the same trace, `T1`, as part 2, and its parent is `S3`, the span that sent the message: that is how the two sides are joined. The buckets in part 6 show the count in each bucket: quantities 2 and 3 fall into `<=5`, 8 into `<=10`, and 50 into the last one.

### Common mistakes

- **`AddSource`/`AddMeter` names that don't match the code**: there is no error, just no data. Keep the name in a constant used by both sides. Wildcards such as `AddSource("Shop.*")` also work.
- **Calling `Build()` but never starting the host**: with `AddOpenTelemetry()`, collection starts at `StartAsync`/`Run`. Before that, `StartActivity` returns `null`.
- **Writing `activity.SetTag(...)`**: it can be `null` when nobody is collecting or the trace isn't sampled, and the `NullReferenceException` then shows up only in production. Always use `?.`.
- **Using IDs, URLs or error messages as metric tags**: the number of time series explodes; see "Metrics" above. Put those values in span tags or logs.
- **Not shutting down cleanly**: exporters usually send in batches, so `Environment.Exit` or a forced kill loses the last batch. Let the host stop normally and dispose it.
- **A custom exporter or processor that throws**: OpenTelemetry swallows the exception to protect your program, and all you see is that some data is missing. Check your own code before suspecting the configuration.
- **Putting passwords, tokens or personal data in tags**: telemetry goes to another system, usually with more people able to see it.
- **A span for every small method**: traces become hard to read and expensive. Create spans for meaningful steps, such as calling an external service, querying a database or handling a message.
- **Looking for performance problems in a Debug build**: without optimization the hot spots can be entirely different. To compare two implementations, use BenchmarkDotNet, not trace timings.

### Sources and further reading

- [Microsoft Learn: .NET observability with OpenTelemetry](https://learn.microsoft.com/dotnet/core/diagnostics/observability-with-otel) (the main source for this note: the three signals, and how .NET and OpenTelemetry divide the work)
- [Microsoft Learn: Add distributed tracing instrumentation](https://learn.microsoft.com/dotnet/core/diagnostics/distributed-tracing-instrumentation-walkthroughs) (`ActivitySource`, tags, status)
- [Microsoft Learn: Distributed tracing concepts](https://learn.microsoft.com/dotnet/core/diagnostics/distributed-tracing-concepts)
- [Microsoft Learn: Networking tracing](https://learn.microsoft.com/dotnet/fundamentals/networking/telemetry/tracing) (the tracing built into `HttpClient`, and what changed in .NET 9)
- [Microsoft Learn: Creating metrics](https://learn.microsoft.com/dotnet/core/diagnostics/metrics-instrumentation) (instrument types, tags, `IMeterFactory`)
- [Microsoft Learn: .NET runtime metrics](https://learn.microsoft.com/dotnet/core/diagnostics/built-in-metrics-runtime)
- [Microsoft Learn: Use OpenTelemetry with OTLP and the Aspire Dashboard](https://learn.microsoft.com/dotnet/core/diagnostics/observability-otlp-example)
- [Microsoft Learn: .NET diagnostic tools overview](https://learn.microsoft.com/dotnet/core/diagnostics/tools-overview)
- Reference for each tool: [dotnet-counters](https://learn.microsoft.com/dotnet/core/diagnostics/dotnet-counters), [dotnet-trace](https://learn.microsoft.com/dotnet/core/diagnostics/dotnet-trace), [dotnet-stack](https://learn.microsoft.com/dotnet/core/diagnostics/dotnet-stack), [dotnet-gcdump](https://learn.microsoft.com/dotnet/core/diagnostics/dotnet-gcdump), [dotnet-dump](https://learn.microsoft.com/dotnet/core/diagnostics/dotnet-dump)
- Step-by-step walkthroughs on Microsoft Learn: [Debug high CPU usage](https://learn.microsoft.com/dotnet/core/diagnostics/debug-highcpu), [Debug a memory leak](https://learn.microsoft.com/dotnet/core/diagnostics/debug-memory-leak)
- [OpenTelemetry: .NET](https://opentelemetry.io/docs/languages/dotnet/), [Sampling](https://opentelemetry.io/docs/concepts/sampling/)
- [OpenTelemetry .NET (GitHub)](https://github.com/open-telemetry/opentelemetry-dotnet) (`docs/metrics` describes the limit of 2,000 combinations)
- [W3C: Trace Context Level 2](https://www.w3.org/TR/trace-context-2/) (the format and flags of `traceparent`)

All links were opened and checked on 2026-12-31. `HttpClient` sending `traceparent`, the sampling results, the cardinality limit, wildcards, and nothing being collected before the host starts were all confirmed by running a temporary project with OpenTelemetry 1.22.0. The output of the diagnostic tools (version 11.0.756701) comes from running them on Windows against the example's `load` mode; the numbers vary by machine. For `dotnet-counters`, `collect` was run; the interactive `monitor` screen was not tested. The OTLP configuration was confirmed to compile and start, but was not connected to a backend. Tail sampling, ASP.NET Core reading the header, automatic dumps on a crash, and behavior on Linux and macOS follow the official documentation and were not tested.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs). The first build downloads the packages from NuGet; running it needs no network.

```
cd 07-advanced-topics/49-observability
dotnet run
```

---

[← Previous](../48-caching-and-resilience/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../50-unit-testing/README.md)
