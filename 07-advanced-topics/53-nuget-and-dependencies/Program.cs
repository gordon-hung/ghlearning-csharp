using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

// 自己做幾個小套件，放在暫存資料夾當成套件來源，觀察 NuGet 怎麼選版本；不連外網，跑完就刪除
using Sandbox box = new();

Console.WriteLine("== 1. 套件就是一個 zip 檔 ==");
foreach (string version in new[] { "1.0.0", "1.1.0", "1.2.0", "1.3.0-beta.1", "2.0.0" })
{
    box.AddPackage("Shop.Core", version);
}

box.AddPackage("Shop.Logging", "1.0.0", ("Shop.Core", "1.1.0"));
string package = box.AddPackage("Shop.Payments", "1.0.0", ("Shop.Core", "1.2.0"));
using (ZipArchive zip = ZipFile.OpenRead(package))
{
    Console.WriteLine($"{Path.GetFileName(package)}：{string.Join("、", zip.Entries.Select(entry => entry.FullName))}");
}

Console.WriteLine();
Console.WriteLine("== 2. 版本的寫法，選到哪一版 ==");
Console.WriteLine("來源有 Shop.Core 1.0.0、1.1.0、1.2.0、1.3.0-beta.1、2.0.0");
foreach (string range in new[] { "1.1.0", "[1.1.0]", "[1.1.0,2.0.0)", "1.*", "1.*-*", "1.1.5", "9.0.0" })
{
    box.ShowRestore($"Version=\"{range}\"", box.NewProject(Reference("Shop.Core", range)));
}

Console.WriteLine();
Console.WriteLine("== 3. 間接相依：沒寫在專案檔裡的套件 ==");
string both = box.NewProject(Reference("Shop.Logging", "1.0.0"), Reference("Shop.Payments", "1.0.0"));
box.ShowRestore("Logging 要 1.1.0 以上，Payments 要 1.2.0 以上", both);
box.ShowRestore("自己直接參考 2.0.0", box.NewProject(Reference("Shop.Logging", "1.0.0"), Reference("Shop.Core", "2.0.0")));
box.ShowRestore("自己直接參考 1.0.0", box.NewProject(Reference("Shop.Logging", "1.0.0"), Reference("Shop.Core", "1.0.0")));
Console.WriteLine("dotnet nuget why：");
Console.WriteLine(box.Why(both, "Shop.Core"));

Console.WriteLine();
Console.WriteLine("== 4. 中央套件管理：版本集中在一個檔案 ==");
foreach (bool pinning in new[] { false, true })
{
    string project = box.NewProject("""<PackageReference Include="Shop.Logging" />""");
    box.Write(project, "Directory.Packages.props", $"""
        <Project>
          <PropertyGroup>
            <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
            <CentralPackageTransitivePinningEnabled>{pinning}</CentralPackageTransitivePinningEnabled>
          </PropertyGroup>
          <ItemGroup>
            <PackageVersion Include="Shop.Logging" Version="1.0.0" />
            <PackageVersion Include="Shop.Core" Version="1.2.0" />
          </ItemGroup>
        </Project>
        """);
    box.ShowRestore($"間接相依固定（transitive pinning）={pinning}", project);
}

string leftover = box.NewProject(Reference("Shop.Logging", "1.0.0"));
box.Write(leftover, "Directory.Packages.props", """
    <Project>
      <PropertyGroup>
        <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
      </PropertyGroup>
    </Project>
    """);
box.ShowRestore("專案檔忘了拿掉 Version", leftover);

Console.WriteLine();
Console.WriteLine("== 5. 鎖定檔：每次還原都一樣 ==");
string locked = box.NewProject(Reference("Shop.Core", "1.*"));
box.ShowRestore("建立 packages.lock.json", locked, "--use-lock-file");
box.AddPackage("Shop.Core", "1.5.0");
Console.WriteLine("（來源多了 Shop.Core 1.5.0）");
box.ShowRestore("沒有鎖定檔的新專案", box.NewProject(Reference("Shop.Core", "1.*")));
box.ShowRestore("有鎖定檔", locked);
box.ShowRestore("明確要求更新", locked, "--force-evaluate");
box.Replace(locked, "1.*", "2.0.0");
box.ShowRestore("改了專案檔，卻用 --locked-mode", locked, "--locked-mode");

Console.WriteLine();
Console.WriteLine("== 6. 稽核：已知弱點 ==");
using (AdvisoryServer server = new("shop.core", "(, 1.2.0)", severity: 2, "https://example.com/advisories/SHOP-1"))
{
    box.UseAuditSource(server.Url);
    string[] reference = [Reference("Shop.Logging", "1.0.0")];
    box.ShowRestore("間接用到有弱點的 1.1.0", box.NewProject(reference));
    box.ShowRestore("只檢查直接參考", box.NewProject(reference), "-p:NuGetAuditMode=direct");
    box.ShowRestore("把這個警告當成錯誤", box.NewProject(reference), "-p:WarningsAsErrors=NU1903");
    box.ShowRestore("直接參考修正版", box.NewProject([.. reference, Reference("Shop.Core", "1.2.0")]));
}

static string Reference(string id, string version) => $"""<PackageReference Include="{id}" Version="{version}" />""";

// ##### 型別 #####

/// <summary>暫存資料夾裡的套件來源與示範專案；套件也解壓縮在這裡，不會進到你的全域套件資料夾。</summary>
sealed partial class Sandbox : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("learn-csharp-53-").FullName;
    private int projects;

    public Sandbox()
    {
        Directory.CreateDirectory(Path.Combine(root, "feed"));
        WriteConfig("");
    }

    // 最小的套件：一個 .nuspec（名稱、版本、相依），加上支援的框架
    public string AddPackage(string id, string version, params (string Id, string Range)[] dependencies)
    {
        string path = Path.Combine(root, "feed", $"{id}.{version}.nupkg");
        using ZipArchive zip = ZipFile.Open(path, ZipArchiveMode.Create);
        string items = string.Concat(dependencies.Select(item => $"""<dependency id="{item.Id}" version="{item.Range}" />"""));
        WriteEntry(zip, $"{id}.nuspec", $"""
            <package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd">
              <metadata>
                <id>{id}</id>
                <version>{version}</version>
                <authors>learn-csharp</authors>
                <description>示範用</description>
                <dependencies><group targetFramework="net8.0">{items}</group></dependencies>
              </metadata>
            </package>
            """);
        WriteEntry(zip, "lib/net8.0/_._", "");   // 空的標記檔，真正的套件在這裡放 DLL
        return path;
    }

    public string NewProject(params string[] references)
    {
        string project = $"P{++projects}";
        Write(project, $"{project}.csproj", $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                {string.Join("\n    ", references)}
              </ItemGroup>
            </Project>
            """);
        return project;
    }

    public void Write(string project, string name, string content)
    {
        Directory.CreateDirectory(Path.Combine(root, project));
        File.WriteAllText(Path.Combine(root, project, name), content);
    }

    public void Replace(string project, string oldText, string newText)
    {
        string file = Path.Combine(root, project, $"{project}.csproj");
        File.WriteAllText(file, File.ReadAllText(file).Replace(oldText, newText));
    }

    public void UseAuditSource(string url) =>
        WriteConfig($"""<add key="demo" value="{url}" allowInsecureConnections="true" />""");

    // 還原後從 obj/project.assets.json 讀出實際選到的版本，再列出 NuGet 的警告與錯誤代碼
    public void ShowRestore(string title, string project, params string[] options)
    {
        (int exitCode, string output) = Run(["restore", project, "--tl:off", .. options]);
        string[] messages = [.. MessagePattern().Matches(output).Select(match => match.Value).Distinct()];
        string result = "還原失敗";
        if (exitCode == 0)
        {
            using JsonDocument assets = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, project, "obj", "project.assets.json")));
            result = string.Join("、", assets.RootElement.GetProperty("libraries").EnumerateObject().Select(library => library.Name.Replace('/', ' ')));
        }

        Console.WriteLine($"{title} → {result}{(messages.Length == 0 ? "" : $"（{string.Join("、", messages)}）")}");
    }

    public string Why(string project, string id)
    {
        (_, string output) = Run(["nuget", "why", project, id]);
        IEnumerable<string> lines = ColorPattern().Replace(output, "").Split('\n').Select(line => line.TrimEnd());
        return string.Join('\n', lines.Where(line => line.Contains("──")));
    }

    private void WriteConfig(string auditSource) => File.WriteAllText(Path.Combine(root, "nuget.config"), $"""
        <configuration>
          <packageSources><clear /><add key="local" value="feed" /></packageSources>
          <auditSources><clear />{auditSource}</auditSources>
        </configuration>
        """);

    private static void WriteEntry(ZipArchive zip, string name, string content)
    {
        using StreamWriter writer = new(zip.CreateEntry(name).Open());
        writer.Write(content);
    }

    private (int ExitCode, string Output) Run(string[] arguments)
    {
        ProcessStartInfo start = new("dotnet", arguments)
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            StandardOutputEncoding = Encoding.UTF8,
        };
        start.Environment["NUGET_PACKAGES"] = Path.Combine(root, "packages");          // 解壓縮後的套件
        start.Environment["NUGET_HTTP_CACHE_PATH"] = Path.Combine(root, "http-cache"); // 下載的快取

        using Process process = Process.Start(start)!;
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output);
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    [GeneratedRegex(@"(warning|error) NU\d{4}")]
    private static partial Regex MessagePattern();

    [GeneratedRegex(@"\x1b\[[0-9;]*m")]
    private static partial Regex ColorPattern();
}

/// <summary>只提供弱點清單的小伺服器，格式和 nuget.org 的 VulnerabilityInfo 相同。</summary>
sealed class AdvisoryServer : IDisposable
{
    private readonly HttpListener listener = new();

    public AdvisoryServer(string packageId, string affectedVersions, int severity, string advisoryUrl)
    {
        using (TcpListener probe = new(IPAddress.Loopback, 0))   // 讓系統挑一個空的埠
        {
            probe.Start();
            Url = $"http://127.0.0.1:{((IPEndPoint)probe.LocalEndpoint).Port}/index.json";
        }

        string root = Url[..^"index.json".Length];
        Dictionary<string, object> pages = new()
        {
            ["/index.json"] = new { version = "3.0.0", resources = new[] { new Dictionary<string, string> { ["@id"] = root + "list.json", ["@type"] = "VulnerabilityInfo/6.7.0" } } },
            ["/list.json"] = new[] { new Dictionary<string, string> { ["@name"] = "base", ["@updated"] = "2027-01-01T00:00:00Z", ["@id"] = root + "base.json" } },
            ["/base.json"] = new Dictionary<string, object> { [packageId] = new[] { new { severity, url = advisoryUrl, versions = affectedVersions } } },
        };

        listener.Prefixes.Add(root);
        listener.Start();
        _ = ServeAsync(pages);
    }

    public string Url { get; }

    private async Task ServeAsync(Dictionary<string, object> pages)
    {
        while (listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync();
            }
            catch (Exception e) when (e is HttpListenerException or ObjectDisposedException)
            {
                return;   // 伺服器關閉了
            }

            byte[] body = JsonSerializer.SerializeToUtf8Bytes(pages[context.Request.Url!.AbsolutePath]);
            context.Response.ContentType = "application/json";
            await context.Response.OutputStream.WriteAsync(body);
            context.Response.Close();
        }
    }

    public void Dispose() => listener.Close();
}
