# 第 53 章：NuGet 與相依管理：版本、鎖定檔與弱點稽核

[English](README.md) ｜ 繁體中文

加一行 `PackageReference` 就能用別人寫好的套件，但同時也帶進了它依賴的所有套件。這一章說明 NuGet 怎麼決定用哪一版、怎麼讓很多專案用同一版、怎麼確保每台機器還原出來的都一樣，以及套件有已知弱點時怎麼找、怎麼修。

前置知識：[第 52 章 MSBuild](../52-msbuild/README.zh-TW.md)（屬性、項目、`Directory.Build.props`）。

### 重點摘要

- `Version="1.1.0"` 的意思是「1.1.0 **以上**」，NuGet 會選符合條件的**最低**版本
- 多個套件都要同一個間接相依時，選滿足所有人的最低版本；自己直接參考的版本優先
- 專案多了就用中央套件管理，把版本集中在 `Directory.Packages.props`
- 應用程式把 `packages.lock.json` 簽入版控，CI 用 `--locked-mode` 還原
- 還原時會自動檢查已知弱點（NU1901–NU1904）；先查是誰帶進來的，再決定升級哪一個
- 不要用 `NoWarn` 關掉弱點警告

### 觀念講解

**比喻：** 像辦聚餐時訂餐。你點的是直接參考，餐廳為了做那道菜另外進的食材是間接相依：你沒點，但一樣會吃進去。版本範圍是「至少要這個等級」，鎖定檔是上次的採購明細，照著買就會得到一樣的東西。稽核則是食品召回通知：就算問題出在你沒點的食材，也要知道它在哪道菜裡。

#### 套件與還原

套件（`.nupkg`）是一個 zip 檔，裡面有編譯好的 DLL 和一份 `.nuspec`，寫著名稱、版本和它依賴誰。`dotnet restore` 做三件事：

1. 從套件來源找出所有直接與間接的套件，決定每個套件用哪一版。
2. 下載並解壓縮到全域套件資料夾（預設是使用者資料夾下的 `.nuget/packages`），所有專案共用。
3. 把結果寫進 `obj/project.assets.json`，編譯時照著它找 DLL。

`dotnet build`、`dotnet run` 會自動先還原。一個專案裡，同一個套件只會有**一個**版本。

#### 版本的寫法

| 寫法 | 意思 | 適合 |
| --- | --- | --- |
| `1.1.0` | 1.1.0 以上，選最低的 | 一般情況 |
| `[1.1.0]` | 剛好 1.1.0 | 確定其他版本不能用 |
| `[1.1.0,2.0.0)` | 1.1.0 以上、不到 2.0.0 | 做套件給別人用，知道 2.0 不相容 |
| `1.*` | 最新的 1.x 正式版 | 搭配鎖定檔 |
| `1.*-*` | 最新的 1.x，包含預覽版 | 試用預覽版 |

「選最低的」聽起來很奇怪，卻是為了穩定：別人發佈新版，你的建置結果不會跟著變。想升級就自己改版本。相反地，`1.*` 今天和明天可能還原出不同的東西。

指定的版本不存在時，NuGet 會選下一個更高的並警告 NU1603；完全找不到符合的就是錯誤 NU1102。

#### 間接相依

選版本有兩條主要規則，範例第 3 段都看得到：

- **滿足所有人的最低版本**：一個套件要 1.1.0 以上，另一個要 1.2.0 以上，結果是 1.2.0。
- **直接參考優先**：專案檔自己寫的版本說了算。寫得比別人要求的**低**，就是降級，SDK 預設當成錯誤 NU1605。

兩個指令可以看清楚：

```
dotnet list package --include-transitive
dotnet nuget why <專案> <套件>
```

第一個列出全部的套件，第二個回答「是誰把它帶進來的」。

間接相依的型別在程式裡也能直接使用，但不要這麼做：帶它進來的套件改版後，它可能就不見了。真的要用，就自己寫一行 `PackageReference`。

#### 中央套件管理

專案一多，同一個套件在不同專案寫了不同版本，是很常見的麻煩。在 repo 根目錄放一個 `Directory.Packages.props`（可以用 `dotnet new packagesprops` 產生）：

```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>
  <ItemGroup>
    <PackageVersion Include="Microsoft.Extensions.Hosting" Version="11.0.1" />
  </ItemGroup>
</Project>
```

專案檔就只寫名稱，不寫版本：

```xml
<PackageReference Include="Microsoft.Extensions.Hosting" />
```

- 專案檔還留著 `Version` 會得到錯誤 NU1008。某個專案真的需要不同版本時，用 `VersionOverride`。
- **它預設只管直接參考。** 範例第 4 段在清單裡寫了 `Shop.Core` 1.2.0，間接用到它的專案還是 1.1.0；加上 `CentralPackageTransitivePinningEnabled` 才會一起固定。
- 和 `Directory.Build.props` 一樣，只有離專案最近的一個生效。

這個 repo 沒有使用：每一章要能單獨讀懂，而且重複的套件很少（例如 `Microsoft.Extensions.Hosting` 出現在第 43 和 49 章）。代價是升級時要逐一修改，這正是中央管理要解決的事。

#### 鎖定檔

在專案檔或 `Directory.Build.props` 加上：

```xml
<RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
```

還原時會產生 `packages.lock.json`，記下每個套件（包含間接的）實際的版本和內容的雜湊值。把它簽入版控，之後：

- 就算來源有新版，也照著鎖定檔還原。
- CI 用 `dotnet restore --locked-mode`：專案檔和鎖定檔對不上就失敗（NU1004），不會偷偷改掉。
- 要更新時用 `dotnet restore --force-evaluate`，再把變更一起提交。

鎖定檔適合應用程式。類別庫的鎖定檔不會影響使用它的人，他們仍然依自己的專案決定版本。

#### 查過期與有弱點的套件

```
dotnet list package --outdated
dotnet list package --deprecated
dotnet list package --vulnerable --include-transitive
```

`--include-transitive` 不是預設，漏掉它就看不到間接的弱點。

**還原時也會自動稽核。** NuGet 從來源下載弱點清單，比對你用到的套件：

| 代碼 | 嚴重性 |
| --- | --- |
| NU1901 | 低 |
| NU1902 | 中 |
| NU1903 | 高 |
| NU1904 | 重大 |
| NU1900、NU1905 | 沒有查成：連不上，或來源沒有提供弱點清單 |

目標框架是 .NET 10 以上時，預設連間接的一起檢查；更早的框架預設只檢查直接參考，要自己設定 `<NuGetAuditMode>all</NuGetAuditMode>`。

**CI 要不要因為弱點而失敗？** 弱點清單隨時會更新，昨天通過的程式碼今天可能就失敗。官方文件建議的折衷是：一般的建置保持警告，另外用一條定期執行的流程把它當成錯誤。

```
dotnet restore -p:WarningsAsErrors="NU1903%3BNU1904"
```

（`%3B` 是分號，直接寫 `;` 會被當成下一個屬性。）已經開了 `TreatWarningsAsErrors` 的專案，用 `WarningsNotAsErrors` 把這幾個代碼排除。

#### 真實的例子：`JwtBearer` 帶進來的弱點

[第 45 章](../45-authentication-and-authorization/README.zh-TW.md)的專案只參考 `Microsoft.AspNetCore.Authentication.JwtBearer` 11.0.1，還原時卻警告 `Microsoft.Bcl.Cryptography` 10.0.2 有高風險弱點。用 `dotnet nuget why` 看是誰帶進來的（節錄其中一條）：

```
Microsoft.AspNetCore.Authentication.JwtBearer@11.0.1 (>= 11.0.1)
└── Microsoft.IdentityModel.Protocols.OpenIdConnect@8.19.2 (>= 8.19.2)
    └── Microsoft.IdentityModel.Protocols@8.19.2 (>= 8.19.2)
        └── Microsoft.IdentityModel.Tokens@8.19.2 (>= 8.19.2)
            └── Microsoft.Bcl.Cryptography@10.0.2 (>= 10.0.2)
```

官方建議從**離自己最近**的開始試。`JwtBearer` 已經是最新版，所以往下看。四種做法都實際試過，警告都會消失：

| 做法 | 結果 | 取捨 |
| --- | --- | --- |
| 直接參考 `OpenIdConnect` 8.26.0 | 整組 IdentityModel 升到 8.26.0，弱點套件變 10.0.16 | 動到的套件比較多，要測試登入流程 |
| 直接參考 `Microsoft.Bcl.Cryptography` 11.0.1 | 只換掉有問題的那一個 | 第 45 章的做法，影響最小 |
| `dotnet package update --vulnerable` | 自動加上直接參考，選第一個沒有弱點的 10.0.16 | 最省事，會改專案檔，要檢查差異 |
| 中央套件管理＋間接相依固定 | 集中指定 11.0.1，專案檔不用動 | 適合很多專案 |

多出來的直接參考是**暫時的**：等 `JwtBearer` 改用修正版，就要拿掉，否則以後會一直被它固定住。

確定不受影響、又還沒有修正版時，才用 `NuGetAuditSuppress` 略過**那一則**公告，並寫下原因：

```xml
<NuGetAuditSuppress Include="https://github.com/advisories/GHSA-xxxx-xxxx-xxxx" />
```

#### 套件來源

來源寫在 `nuget.config`。同時用公司內部和 nuget.org 兩個來源時，要加上**套件來源對應**，指定哪些名稱從哪裡來；否則別人在 nuget.org 上傳一個和你內部套件同名、版本更高的套件，就可能被你裝進去。

```xml
<packageSourceMapping>
  <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  <packageSource key="company"><package pattern="Company.*" /></packageSource>
</packageSourceMapping>
```

來源的帳號密碼不要寫進會簽入版控的 `nuget.config`。

加新套件之前，先看它的維護狀況、授權和帶進多少間接相依。少一個套件，就少一個要更新的東西。

### 範例程式

範例自己產生幾個小套件，放在暫存資料夾當成來源；弱點清單也由程式自己開的小伺服器提供（只聽 `127.0.0.1`）。所以不需要網路，結果每次相同，也不會在你的全域套件資料夾留下東西。

```csharp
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
```

執行結果：

```
== 1. 套件就是一個 zip 檔 ==
Shop.Payments.1.0.0.nupkg：Shop.Payments.nuspec、lib/net8.0/_._

== 2. 版本的寫法，選到哪一版 ==
來源有 Shop.Core 1.0.0、1.1.0、1.2.0、1.3.0-beta.1、2.0.0
Version="1.1.0" → Shop.Core 1.1.0
Version="[1.1.0]" → Shop.Core 1.1.0
Version="[1.1.0,2.0.0)" → Shop.Core 1.1.0
Version="1.*" → Shop.Core 1.2.0
Version="1.*-*" → Shop.Core 1.3.0-beta.1
Version="1.1.5" → Shop.Core 1.2.0（warning NU1603）
Version="9.0.0" → 還原失敗（error NU1102）

== 3. 間接相依：沒寫在專案檔裡的套件 ==
Logging 要 1.1.0 以上，Payments 要 1.2.0 以上 → Shop.Core 1.2.0、Shop.Logging 1.0.0、Shop.Payments 1.0.0
自己直接參考 2.0.0 → Shop.Core 2.0.0、Shop.Logging 1.0.0
自己直接參考 1.0.0 → 還原失敗（error NU1605）
dotnet nuget why：
  ├── Shop.Logging@1.0.0 (>= 1.0.0)
  │   └── Shop.Core@1.2.0 (>= 1.1.0)
  └── Shop.Payments@1.0.0 (>= 1.0.0)
      └── Shop.Core@1.2.0 (>= 1.2.0)

== 4. 中央套件管理：版本集中在一個檔案 ==
間接相依固定（transitive pinning）=False → Shop.Core 1.1.0、Shop.Logging 1.0.0
間接相依固定（transitive pinning）=True → Shop.Core 1.2.0、Shop.Logging 1.0.0
專案檔忘了拿掉 Version → 還原失敗（error NU1008）

== 5. 鎖定檔：每次還原都一樣 ==
建立 packages.lock.json → Shop.Core 1.2.0
（來源多了 Shop.Core 1.5.0）
沒有鎖定檔的新專案 → Shop.Core 1.5.0
有鎖定檔 → Shop.Core 1.2.0
明確要求更新 → Shop.Core 1.5.0
改了專案檔，卻用 --locked-mode → 還原失敗（error NU1004）

== 6. 稽核：已知弱點 ==
間接用到有弱點的 1.1.0 → Shop.Core 1.1.0、Shop.Logging 1.0.0（warning NU1903）
只檢查直接參考 → Shop.Core 1.1.0、Shop.Logging 1.0.0
把這個警告當成錯誤 → 還原失敗（error NU1903）
直接參考修正版 → Shop.Core 1.2.0、Shop.Logging 1.0.0
```

- **第 2 段**：`1.1.0` 選到 1.1.0，不是最新的 2.0.0。`1.*` 略過預覽版 `1.3.0-beta.1`，`1.*-*` 才會選它。
- **第 3 段**：專案檔只寫了 `Logging` 和 `Payments`，`Shop.Core` 是跟著進來的。自己參考 1.0.0 等於降級，所以失敗。
- **第 4 段**：沒有開啟間接相依固定時，清單裡的 1.2.0 對間接相依沒有作用。
- **第 5 段**：來源多了 1.5.0，只有沒鎖定的專案受影響。
- **第 6 段**：同一個弱點，設成只檢查直接參考就完全看不到，但它還在。

### 常見錯誤

- 以為 `Version="1.1.0"` 是「剛好 1.1.0」
- 用 `1.*` 卻沒有鎖定檔，CI 和自己的電腦還原出不同版本
- 有鎖定檔，CI 卻沒有加 `--locked-mode`，對不上時鎖定檔會被直接改掉
- 以為寫進 `Directory.Packages.props` 就會連間接相依一起固定
- 執行 `dotnet list package --vulnerable` 沒加 `--include-transitive`，就以為沒有問題
- 用 `NoWarn` 或 `NuGetAudit=false` 關掉警告，以後的新弱點也一起看不到
- 為了修弱點加的直接參考，之後忘了拿掉
- 把 `obj/project.assets.json` 簽入版控；該簽入的是 `packages.lock.json`

### 資料來源與延伸閱讀

- [Microsoft Learn：專案檔中的 PackageReference](https://learn.microsoft.com/zh-tw/nuget/consume-packages/package-references-in-project-files)（鎖定檔、`PrivateAssets`）、[套件版本控制](https://learn.microsoft.com/zh-tw/nuget/concepts/package-versioning)（範圍與浮動版本）
- [Microsoft Learn：NuGet 如何解析套件相依性](https://learn.microsoft.com/zh-tw/nuget/concepts/dependency-resolution)（最低適用版本、直接相依優先）
- [Microsoft Learn：中央套件管理](https://learn.microsoft.com/zh-tw/nuget/consume-packages/central-package-management)（間接相依固定、`VersionOverride`）
- [Microsoft Learn：稽核套件相依性的安全性弱點](https://learn.microsoft.com/zh-tw/nuget/concepts/auditing-packages)（`NuGetAuditMode`、在 CI 執行、修正的順序）、[安全性最佳做法](https://learn.microsoft.com/zh-tw/nuget/concepts/security-best-practices)、[套件來源對應](https://learn.microsoft.com/zh-tw/nuget/consume-packages/package-source-mapping)
- [Microsoft Learn：`dotnet package list`](https://learn.microsoft.com/zh-tw/dotnet/core/tools/dotnet-package-list)、[`dotnet package update`](https://learn.microsoft.com/zh-tw/dotnet/core/tools/dotnet-package-update)、[`dotnet nuget why`](https://learn.microsoft.com/zh-tw/dotnet/core/tools/dotnet-nuget-why)、[`dotnet restore`](https://learn.microsoft.com/zh-tw/dotnet/core/tools/dotnet-restore)
- 錯誤代碼：[NU1004](https://learn.microsoft.com/zh-tw/nuget/reference/errors-and-warnings/nu1004)、[NU1008](https://learn.microsoft.com/zh-tw/nuget/reference/errors-and-warnings/nu1008)、[NU1102](https://learn.microsoft.com/zh-tw/nuget/reference/errors-and-warnings/nu1102)、[NU1603](https://learn.microsoft.com/zh-tw/nuget/reference/errors-and-warnings/nu1603)、[NU1605](https://learn.microsoft.com/zh-tw/nuget/reference/errors-and-warnings/nu1605)、[NU1901–NU1904](https://learn.microsoft.com/zh-tw/nuget/reference/errors-and-warnings/nu1901-nu1904)
- [Microsoft Learn：弱點資訊 API](https://learn.microsoft.com/zh-tw/nuget/api/vulnerability-info)、[`.nuspec` 參考](https://learn.microsoft.com/zh-tw/nuget/reference/nuspec)、[`nuget.config` 參考](https://learn.microsoft.com/zh-tw/nuget/reference/nuget-config-file)（範例產生的格式）

以上連結皆於 2027-01-01 實際開啟確認。`JwtBearer` 的例子於同一天在 repo 外的暫存專案對 nuget.org 實際執行（.NET SDK 11.0.101），只確認警告消失，沒有測試各種做法對登入流程的影響；之後套件更新，結果會不同。套件來源對應與需要帳號密碼的來源依官方文件，沒有實測。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。它會多次呼叫 `dotnet`，大約需要十幾秒；不需要網路，結束時會刪除暫存的套件與專案。

```
cd 07-advanced-topics/53-nuget-and-dependencies
dotnet run
```

---

[← 上一章](../52-msbuild/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../54-publishing-and-deployment/README.zh-TW.md)
