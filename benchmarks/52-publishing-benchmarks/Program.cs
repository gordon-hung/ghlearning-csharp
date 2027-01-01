using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;
using BenchmarkDotNet.Running;

// 用 Release 組態執行：dotnet run -c Release
// 先用每一種模式發佈第 52 章的範例（原生 AOT 需要 C++ 連結工具），再量啟動時間；發佈的檔案放在暫存資料夾，跑完刪除
try
{
    PublishModes.PublishAll();
    BenchmarkRunner.Run<StartupBenchmarks>();
}
finally
{
    if (Directory.Exists(PublishModes.Root))
        Directory.Delete(PublishModes.Root, recursive: true);
}

/// <summary>啟動一個新的處理序：建立網站、回應第一個請求、結束。每次都是全新的處理序，所以量得到 JIT 的成本。</summary>
[SimpleJob(RunStrategy.Monitoring, warmupCount: 3, iterationCount: 20)]
public class StartupBenchmarks
{
    [ParamsSource(nameof(Modes))]
    public string Mode { get; set; } = "";

    public static IEnumerable<string> Modes => PublishModes.All.Select(mode => mode.Name);

    [Benchmark]
    public void StartAndRespond()
    {
        using Process process = Process.Start(new ProcessStartInfo(PublishModes.ExecutableOf(Mode), "startup") { UseShellExecute = false })!;
        process.WaitForExit();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"{Mode} 的結束代碼是 {process.ExitCode}");
    }
}

public static class PublishModes
{
    private const string App = "52-publishing-and-deployment";
    public static readonly string Root = Path.Combine(Path.GetTempPath(), "learn-csharp-52-publish");
    private static readonly string Rid = RuntimeInformation.RuntimeIdentifier;

    public static readonly (string Name, string Options)[] All =
    [
        ("1 framework-dep.", ""),
        ("2 self-contained", $"-r {Rid} --self-contained"),
        ("3 single-file", $"-r {Rid} --self-contained -p:PublishSingleFile=true"),
        ("4 trimmed", $"-r {Rid} --self-contained -p:PublishSingleFile=true -p:PublishTrimmed=true"),
        ("5 trimmed + R2R", $"-r {Rid} --self-contained -p:PublishSingleFile=true -p:PublishTrimmed=true -p:PublishReadyToRun=true"),
        ("6 native AOT", $"-r {Rid} -p:PublishAot=true"),
    ];

    private static string FolderOf(string name) => Path.Combine(Root, name[..1]);

    public static string ExecutableOf(string name) =>
        Path.Combine(FolderOf(name), OperatingSystem.IsWindows() ? App + ".exe" : App);

    public static void PublishAll([CallerFilePath] string source = "")
    {
        string project = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!, "..", "..", "07-advanced-topics", App));
        StringBuilder report = new();
        report.AppendLine($"{Rid}, {RuntimeInformation.FrameworkDescription}, debug symbols (.pdb/.dbg) excluded");
        report.AppendLine();
        report.AppendLine("| Mode | Files | Size (MB) |");
        report.AppendLine("|--- |---: |---: |");
        foreach ((string name, string options) in All)
        {
            Console.WriteLine($"發佈 {name} ...");
            string arguments = $"publish \"{project}\" -c Release -o \"{FolderOf(name)}\" --artifacts-path \"{Path.Combine(Root, "obj", name[..1])}\" {options}";
            using Process process = Process.Start(new ProcessStartInfo("dotnet", arguments) { UseShellExecute = false })!;
            process.WaitForExit();
            if (process.ExitCode != 0)
                throw new InvalidOperationException($"{name} 發佈失敗");

            FileInfo[] files = [.. new DirectoryInfo(FolderOf(name)).EnumerateFiles("*", SearchOption.AllDirectories)
                .Where(file => file.Extension is not (".pdb" or ".dbg"))];
            report.AppendLine($"| {name} | {files.Length} | {files.Sum(file => file.Length) / 1_000_000.0:F1} |");
        }

        string results = Path.Combine("BenchmarkDotNet.Artifacts", "results");
        Directory.CreateDirectory(results);
        File.WriteAllText(Path.Combine(results, "PublishSize-report-github.md"), report.ToString());
        Console.WriteLine(report);
    }
}
