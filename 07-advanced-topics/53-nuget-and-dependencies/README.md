# Chapter 53: NuGet and dependencies: versions, lock files and vulnerability audits

English ｜ [繁體中文](README.zh-TW.md)

One `PackageReference` line lets you use a package someone else wrote, and also brings in every package it depends on. This chapter explains how NuGet decides which version to use, how to keep many projects on the same version, how to make every machine restore the same packages, and how to find and fix packages with known vulnerabilities.

Background: [Chapter 52 MSBuild](../52-msbuild/README.md) (properties, items, `Directory.Build.props`).

### At a glance

- `Version="1.1.0"` means "1.1.0 **or later**", and NuGet picks the **lowest** version that fits
- When several packages need the same transitive dependency, NuGet picks the lowest version that satisfies all of them; a version you reference directly takes precedence
- With many projects, use Central Package Management to keep versions in `Directory.Packages.props`
- For applications, commit `packages.lock.json` and restore with `--locked-mode` in CI
- Restore checks for known vulnerabilities by itself (NU1901–NU1904); find out who brought the package in, then decide what to upgrade
- Don't turn vulnerability warnings off with `NoWarn`

### Concepts

**Analogy:** it's like ordering food for a party. What you order is a direct reference; the ingredients the restaurant buys to make it are transitive dependencies: you didn't order them, but you eat them all the same. A version range says "at least this grade", and a lock file is last time's shopping receipt: follow it and you get the same things. An audit is a food recall notice: even if the problem is in an ingredient you never ordered, you need to know which dish it's in.

#### Packages and restore

A package (`.nupkg`) is a zip file containing compiled DLLs and a `.nuspec` with its name, version and dependencies. `dotnet restore` does three things:

1. Finds all direct and transitive packages in the package sources and decides on a version for each.
2. Downloads and unpacks them into the global packages folder (by default `.nuget/packages` in your user folder), which all projects share.
3. Writes the result to `obj/project.assets.json`, which the compiler step uses to find the DLLs.

`dotnet build` and `dotnet run` restore first automatically. Within one project, each package has only **one** version.

#### Writing versions

| Written as | Meaning | Good for |
| --- | --- | --- |
| `1.1.0` | 1.1.0 or later, lowest first | most cases |
| `[1.1.0]` | exactly 1.1.0 | when you know other versions don't work |
| `[1.1.0,2.0.0)` | from 1.1.0 up to, but not including, 2.0.0 | packages for others, when you know 2.0 is incompatible |
| `1.*` | the latest stable 1.x | together with a lock file |
| `1.*-*` | the latest 1.x, previews included | trying previews |

"Lowest first" sounds odd, but it keeps things stable: when someone publishes a new version, your build doesn't change. To upgrade, you change the version yourself. `1.*`, on the other hand, may restore something different tomorrow.

If the version you ask for doesn't exist, NuGet takes the next higher one and warns with NU1603; if nothing fits, you get error NU1102.

#### Transitive dependencies

Two main rules decide the version, and section 3 of the example shows both:

- **The lowest version that satisfies everyone**: one package needs 1.1.0 or later and another 1.2.0 or later, so you get 1.2.0.
- **Direct references win**: the version in your project file decides. If it's **lower** than what others need, that's a downgrade, which the SDK treats as error NU1605 by default.

Two commands make this visible:

```
dotnet list package --include-transitive
dotnet nuget why <project> <package>
```

The first lists every package; the second answers "who brought this in?".

Your code can use types from a transitive dependency, but don't: it may disappear when the package that brought it in changes. If you need it, add your own `PackageReference`.

#### Central Package Management

As projects multiply, they easily end up with different versions of the same package. Put a `Directory.Packages.props` in the root of the repository (`dotnet new packagesprops` creates one):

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

Project files then give only the name, without a version:

```xml
<PackageReference Include="Microsoft.Extensions.Hosting" />
```

- A `Version` left in a project file is error NU1008. If one project really needs a different version, use `VersionOverride`.
- **By default it only covers direct references.** In section 4, the list says `Shop.Core` 1.2.0, but a project that uses it transitively still gets 1.1.0, until `CentralPackageTransitivePinningEnabled` is turned on.
- As with `Directory.Build.props`, only the file nearest to the project applies.

This repository doesn't use it: each chapter should make sense on its own, and few packages repeat (`Microsoft.Extensions.Hosting` appears in Chapters 43 and 49, for example). The price is changing versions one by one when upgrading, which is exactly what central management solves.

#### Lock files

Add this to the project file or `Directory.Build.props`:

```xml
<RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
```

Restore then creates `packages.lock.json`, which records the exact version and a content hash of every package, transitive ones included. Commit it, and from then on:

- Restore follows the lock file even if the source has newer versions.
- CI uses `dotnet restore --locked-mode`, which fails (NU1004) if the project and the lock file disagree, instead of quietly changing it.
- To update, run `dotnet restore --force-evaluate` and commit the change.

Lock files suit applications. A library's lock file has no effect on the people who use it; their versions are still decided by their own projects.

#### Finding outdated and vulnerable packages

```
dotnet list package --outdated
dotnet list package --deprecated
dotnet list package --vulnerable --include-transitive
```

`--include-transitive` isn't the default; without it you don't see transitive vulnerabilities.

**Restore audits automatically too.** NuGet downloads a list of vulnerabilities from the source and compares it with the packages you use:

| Code | Severity |
| --- | --- |
| NU1901 | low |
| NU1902 | moderate |
| NU1903 | high |
| NU1904 | critical |
| NU1900, NU1905 | not checked: the source can't be reached, or has no vulnerability list |

For .NET 10 and later target frameworks, transitive packages are checked by default; for earlier ones only direct references are, unless you set `<NuGetAuditMode>all</NuGetAuditMode>`.

**Should CI fail on a vulnerability?** The list can change at any time, so code that passed yesterday may fail today. The compromise in the official documentation is to keep warnings in normal builds and have a separate, scheduled pipeline treat them as errors.

```
dotnet restore -p:WarningsAsErrors="NU1903%3BNU1904"
```

(`%3B` is a semicolon; a plain `;` would start the next property.) If a project already uses `TreatWarningsAsErrors`, exclude these codes with `WarningsNotAsErrors`.

#### A real example: the vulnerability behind `JwtBearer`

The project in [Chapter 45](../45-authentication-and-authorization/README.md) needs only `Microsoft.AspNetCore.Authentication.JwtBearer` 11.0.1, but restoring it warns that `Microsoft.Bcl.Cryptography` 10.0.2 has a high-severity vulnerability. `dotnet nuget why` shows who brought it in (one of the paths):

```
Microsoft.AspNetCore.Authentication.JwtBearer@11.0.1 (>= 11.0.1)
└── Microsoft.IdentityModel.Protocols.OpenIdConnect@8.19.2 (>= 8.19.2)
    └── Microsoft.IdentityModel.Protocols@8.19.2 (>= 8.19.2)
        └── Microsoft.IdentityModel.Tokens@8.19.2 (>= 8.19.2)
            └── Microsoft.Bcl.Cryptography@10.0.2 (>= 10.0.2)
```

The official advice is to start with the package **closest to you**. `JwtBearer` is already the latest version, so go further down. All four approaches below were tried, and each makes the warning go away:

| Approach | Result | Trade-off |
| --- | --- | --- |
| Reference `OpenIdConnect` 8.26.0 directly | all the IdentityModel packages move to 8.26.0, and the vulnerable package to 10.0.16 | changes more packages, so test signing in |
| Reference `Microsoft.Bcl.Cryptography` 11.0.1 directly | replaces only the package with the problem | what Chapter 45 does; the smallest change |
| `dotnet package update --vulnerable` | adds a direct reference to 10.0.16, the first version without the vulnerability | least effort; it edits the project file, so review the change |
| Central Package Management with transitive pinning | sets 11.0.1 in one place, project files unchanged | good for many projects |

The extra direct reference is **temporary**: remove it once `JwtBearer` uses a fixed version, or it will keep holding the package at that version.

Only when you're sure you aren't affected and there's no fix yet, skip **that one** advisory with `NuGetAuditSuppress`, and write down why:

```xml
<NuGetAuditSuppress Include="https://github.com/advisories/GHSA-xxxx-xxxx-xxxx" />
```

#### Package sources

Sources are listed in `nuget.config`. If you use both a company source and nuget.org, add **package source mapping** to say which names come from where. Otherwise someone could upload a package to nuget.org with the same name as your internal one and a higher version, and you might install it.

```xml
<packageSourceMapping>
  <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  <packageSource key="company"><package pattern="Company.*" /></packageSource>
</packageSourceMapping>
```

Don't put the user name and password of a source in a `nuget.config` that you commit.

Before adding a package, look at how well it's maintained, its license, and how many transitive dependencies it brings. One package fewer is one thing fewer to keep updated.

### Example code

The example makes a few tiny packages and uses a temporary folder as the source; the vulnerability list comes from a small server it starts itself (listening only on `127.0.0.1`). So it needs no network connection, gives the same result every time, and leaves nothing in your global packages folder.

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

Output:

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

What the output shows, section by section:

1. **A package is a zip file**: this one holds only a `.nuspec` and an empty marker file where a real package has its DLLs.
2. **Which version is chosen**: `1.1.0` gives 1.1.0, not the latest 2.0.0. `1.*` skips the preview `1.3.0-beta.1`; `1.*-*` takes it. 1.1.5 doesn't exist, so the next higher version is used with a warning, and 9.0.0 fails (還原失敗).
3. **Transitive dependencies**: the project lists only `Logging` and `Payments`; `Shop.Core` comes along. Referencing 1.0.0 yourself is a downgrade, so it fails.
4. **Central Package Management**: without transitive pinning, the 1.2.0 in the list has no effect on a transitive dependency. A leftover `Version` fails.
5. **Lock files**: when 1.5.0 appears in the source, only the project without a lock file changes. `--force-evaluate` updates, and `--locked-mode` refuses a mismatch.
6. **Auditing**: with direct references only, the same vulnerability can't be seen at all, but it's still there. Referencing the fixed version clears the warning.

### Common mistakes

- Thinking `Version="1.1.0"` means "exactly 1.1.0"
- Using `1.*` without a lock file, so CI and your machine restore different versions
- Having a lock file but not using `--locked-mode` in CI, so a mismatch just rewrites the lock file
- Assuming that a version in `Directory.Packages.props` also pins transitive dependencies
- Running `dotnet list package --vulnerable` without `--include-transitive` and concluding all is well
- Turning warnings off with `NoWarn` or `NuGetAudit=false`, which hides future vulnerabilities too
- Forgetting to remove a direct reference that was added to fix a vulnerability
- Committing `obj/project.assets.json`; the file to commit is `packages.lock.json`

### Sources and further reading

- [Microsoft Learn: PackageReference in project files](https://learn.microsoft.com/nuget/consume-packages/package-references-in-project-files) (lock files, `PrivateAssets`) and [Package versioning](https://learn.microsoft.com/nuget/concepts/package-versioning) (ranges and floating versions)
- [Microsoft Learn: How NuGet resolves package dependencies](https://learn.microsoft.com/nuget/concepts/dependency-resolution) (lowest applicable version, direct dependency wins)
- [Microsoft Learn: Central Package Management](https://learn.microsoft.com/nuget/consume-packages/central-package-management) (transitive pinning, `VersionOverride`)
- [Microsoft Learn: Auditing package dependencies for security vulnerabilities](https://learn.microsoft.com/nuget/concepts/auditing-packages) (`NuGetAuditMode`, running in CI, what to fix first), [Security best practices](https://learn.microsoft.com/nuget/concepts/security-best-practices) and [Package source mapping](https://learn.microsoft.com/nuget/consume-packages/package-source-mapping)
- [Microsoft Learn: `dotnet package list`](https://learn.microsoft.com/dotnet/core/tools/dotnet-package-list), [`dotnet package update`](https://learn.microsoft.com/dotnet/core/tools/dotnet-package-update), [`dotnet nuget why`](https://learn.microsoft.com/dotnet/core/tools/dotnet-nuget-why) and [`dotnet restore`](https://learn.microsoft.com/dotnet/core/tools/dotnet-restore)
- Codes: [NU1004](https://learn.microsoft.com/nuget/reference/errors-and-warnings/nu1004), [NU1008](https://learn.microsoft.com/nuget/reference/errors-and-warnings/nu1008), [NU1102](https://learn.microsoft.com/nuget/reference/errors-and-warnings/nu1102), [NU1603](https://learn.microsoft.com/nuget/reference/errors-and-warnings/nu1603), [NU1605](https://learn.microsoft.com/nuget/reference/errors-and-warnings/nu1605), [NU1901–NU1904](https://learn.microsoft.com/nuget/reference/errors-and-warnings/nu1901-nu1904)
- [Microsoft Learn: Vulnerability information API](https://learn.microsoft.com/nuget/api/vulnerability-info), [`.nuspec` reference](https://learn.microsoft.com/nuget/reference/nuspec) and [`nuget.config` reference](https://learn.microsoft.com/nuget/reference/nuget-config-file) (the formats the example produces)

All links were opened and checked on 2027-01-01. The `JwtBearer` example was run the same day against nuget.org in a scratch project outside the repository (.NET SDK 11.0.101); only the disappearance of the warning was checked, not how each approach affects signing in, and the result will change as packages are updated. Package source mapping and sources that need credentials follow the official documentation and weren't tested.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs). It calls `dotnet` many times, so it takes ten-odd seconds. It doesn't need a network connection, and deletes its temporary packages and projects at the end.

```
cd 07-advanced-topics/53-nuget-and-dependencies
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../52-msbuild/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../54-publishing-and-deployment/README.md)
