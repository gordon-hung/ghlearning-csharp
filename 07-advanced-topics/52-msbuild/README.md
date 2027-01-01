# Chapter 52: MSBuild: project files, shared settings and incremental builds

English ｜ [繁體中文](README.zh-TW.md)

`dotnet build`, `dotnet test` and `dotnet publish` all run the same tool underneath: MSBuild, and your `.csproj` is what it reads. Most days you can ignore it, but you need to know how it works to share settings between many projects, add a step to the build, or find out why a build fails or recompiles every time.

Background: [Chapter 1](../../01-get-started/01-environment/README.md) (installing the SDK, creating and running a project with `dotnet`). Package versions and dependencies are in [Chapter 53](../53-nuget-and-dependencies/README.md).

### At a glance

- A project file is made of three things: **properties** (single values), **items** (lists, usually of files) and **targets** (steps to run)
- The last value set for a property wins: `Directory.Build.props` → project file → `Directory.Build.targets`; `-p:` on the command line beats them all
- Put defaults in `.props`, and anything that depends on the project's own settings in `.targets`
- Give custom targets `Inputs` and `Outputs`, so they're skipped when nothing changed
- To find out what a value is, ask with `-getProperty` instead of guessing
- When a build fails, read the first error; if that isn't enough, save a binlog with `-bl`

### Concepts

**Analogy:** a project file is like a recipe card. Properties are settings ("heat: medium"), items are the ingredients and targets are the steps. `Directory.Build.props` is the house style pinned to the kitchen wall, which any card may change; `Directory.Build.targets` is the final check before a dish goes out, whatever the card says. An incremental build means: if the ingredients haven't changed, don't cook it again.

#### What's in a project file

Most chapters in this repository use this project file:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

</Project>
```

It can be this short because of `Sdk="Microsoft.NET.Sdk"` in the first line, which imports a set of `.props` files (defaults) **before** your content and a set of `.targets` files (compile, copy, publish and so on) **after** it. `dotnet msbuild -pp:full.xml` expands every import into one file; for the small project in the example that's almost 14,000 lines (the number depends on the workloads you have installed).

| Part | Written as | Used as | Examples |
| --- | --- | --- | --- |
| Property | an element in `<PropertyGroup>` | `$(Name)` | `$(TargetFramework)`, `$(Configuration)` |
| Item | an element in `<ItemGroup>`, with `Include`, `Remove` or `Update` | `@(Name)` | `Compile`, `PackageReference` |
| Item metadata | an attribute or child element of an item | `%(Name)` | `%(Filename)`, `%(FullPath)` |
| Target | `<Target Name="…">` containing tasks | `-t:Name` | `Build`, `Clean`, `CoreCompile` |

A different SDK brings different defaults and steps: the website in [Chapter 44](../44-aspnet-core-web-api/README.md) uses `Microsoft.NET.Sdk.Web`, and the project file in [Chapter 54](../54-publishing-and-deployment/README.md) has an extra `ContainerRepository` property and `ContainerDefaultArgs` item, which are read by the SDK target that builds container images.

**You don't list each `.cs` file**: the SDK puts every `**/*.cs` under the project folder into `Compile`, leaving out `bin/`, `obj/` and a few others. Take out a folder you don't want compiled with `<Compile Remove="Drafts/**" />`.

#### Evaluate first, then execute

MSBuild works in two phases:

1. **Evaluation** reads the project file and everything it imports from top to bottom and works out the properties and items. No step has run yet.
2. **Execution** runs the targets in dependency order.

So order matters for properties. If one is set twice, the later value wins; referring to one that isn't set yet gives an empty string, **with no error**. A misspelled name is just as silent, which makes this the most common trap in MSBuild.

Environment variables also become properties, but a value set in the project takes precedence. `-p:Name=value` on the command line is a global property, which ordinary settings in the project can't override.

#### `Directory.Build.props` and `Directory.Build.targets`

Put these two files in a parent folder and every project below imports them automatically, so you don't repeat yourself in each project.

| | `Directory.Build.props` | `Directory.Build.targets` |
| --- | --- | --- |
| Imported | very early, before the project file | very late, after the project file and the `.targets` of packages |
| Can the project file override it? | yes, so it suits defaults | no, it overrides the project file |
| Can it see the project's settings? | no | yes |
| Good for | `Nullable`, `TreatWarningsAsErrors`, `Company` | custom targets, values that depend on the project |

Section 1 of the example shows this: `$(TargetFramework)` is empty in the `props` file and `net11.0` in the `targets` file.

**Only the nearest one is imported.** MSBuild searches upwards from the project folder and stops at the first match. If both `src/` and the root have one, projects under `src/` don't see the root's settings. To apply both, import the outer file at the top of the inner one:

```xml
<Import Project="$([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../'))" />
```

**Why doesn't this repository use them?** Each chapter should make sense on its own, so every project file spells out its properties. A typical product is the opposite: shared settings are easier to maintain in one place.

#### Conditions and multi-targeting

Almost every element accepts a `Condition`, with single quotes around both sides:

```xml
<PropertyGroup Condition="'$(Configuration)' == 'Release'">
  <DefineConstants>$(DefineConstants);SHIPPING</DefineConstants>
</PropertyGroup>
```

The usual way to say "set a default only if there's no value" is `Condition="'$(Company)' == ''"`. When adding to a list, include the old value (`$(DefineConstants);…`), or you wipe out what was there.

When a library has to support several .NET versions, change `TargetFramework` to the plural `TargetFrameworks`:

```xml
<TargetFrameworks>net10.0;net11.0</TargetFrameworks>
```

MSBuild builds once per framework. Handle the differences with conditions, and with `#if NET11_0_OR_GREATER` in code. The default C# version follows the framework too: `net10.0` in section 3 gives C# 14. Applications usually need only one framework.

Multi-targeting has a small trap: each framework's build receives `TargetFramework` as a global property, so here `Directory.Build.props` **can** see it, and it becomes empty again when you go back to a single framework. Keep settings that depend on the framework in the project file or in `.targets`, and it always works.

#### Custom targets and incremental builds

A target joins the existing flow with `BeforeTargets` or `AfterTargets`; `BeforeTargets="CoreCompile"`, for example, means before compilation.

**A target without `Inputs` and `Outputs` runs every time.** With them, MSBuild compares file times and skips the target if every output is newer than its inputs. If `Outputs` is a transformation of `Inputs` (`@(Menu->'…%(Filename).menu')`), it can match them one by one and process only the files that changed, which is why section 4 redoes only `drinks`.

Two things are easy to miss:

- **It looks only at file times, not at properties.** If the output uses a property from the project file, changing the property doesn't trigger the target; in a test, the generated file kept its old content after `Title` changed. Adding `$(MSBuildProjectFile)` to `Inputs` fixes that.
- **Register generated files in `FileWrites`**, or `dotnet clean` won't delete them. In a test, an unregistered file was still there after cleaning.

#### When builds are slow

1. **Check for wasted work first.** Build twice without changing anything; the second build should do almost nothing. If it still compiles, find `CoreCompile` in `dotnet build -v:d`, which names the file that was newer.
2. **See where the time goes**: `dotnet build -clp:PerformanceSummary` lists the time of each target and task; a binlog shows more detail.
3. **Don't `clean` out of habit**, and don't use `--no-incremental` every day. Both throw away the benefit of incremental builds.
4. If CI has already run `dotnet restore`, follow it with `dotnet build --no-restore` and `dotnet test --no-build` to avoid repeating work.

Splitting a program into projects helps too. The SDK also produces a **reference assembly** with only the public surface, and dependent projects look at that one: in a test, changing only a method body left the dependent project's compilation skipped, while adding a public method recompiled it.

#### When builds fail

| Situation | What to do |
| --- | --- |
| A long list of errors | fix the **first** one; the rest are often caused by it |
| A value isn't what you expect | `dotnet msbuild -getProperty:Name`, `-getItem:Name` |
| You don't know where a value is set | `dotnet msbuild -pp:full.xml`, then search for the property |
| Works on your machine, fails in CI | compare `dotnet --version`; pin the SDK with `global.json`, as the root of this repository does |
| Still unclear | `dotnet build -bl`, then open `msbuild.binlog` |

`-v:` sets the verbosity: `q` (quiet), `m` (minimal), `n` (normal), `d` (detailed), `diag` (diagnostic). Rather than reading tens of thousands of lines, use a **binlog**: a complete, structured record of every property, item, target and duration, which you can search in the [MSBuild Structured Log Viewer](https://msbuildlog.com/).

**Think about what's in a binlog before sharing it.** It contains project files, paths and command-line arguments; in a test, a value passed as `-p:ApiKey=…` was there in plain text. Don't pass secrets to a build as properties. The `.gitignore` of this repository excludes `*.binlog` too.

### Example code

The example creates a small project in the system's temporary folder, works on it with `dotnet` commands, prints the results and deletes it. That keeps the demonstration's `Directory.Build.props` from affecting other projects in the repository.

```csharp
using System.Diagnostics;
using System.Text;
using System.Text.Json;

// 在系統的暫存資料夾建立一個小專案，再用 dotnet 指令觀察 MSBuild 怎麼處理它；跑完就刪除
using Sandbox box = new();

box.Write("Directory.Build.props", """
    <Project>
      <PropertyGroup>
        <Company>咖啡店</Company>
        <Greeting>來自 props</Greeting>
        <SeenInProps>[$(TargetFramework)]</SeenInProps>
      </PropertyGroup>
    </Project>
    """);

box.Write("Directory.Build.targets", """
    <Project>
      <PropertyGroup>
        <Farewell>來自 targets</Farewell>
        <SeenInTargets>[$(TargetFramework)]</SeenInTargets>
      </PropertyGroup>

      <!-- 整個資料夾共用的規則：沒有設定 Company 就讓建置失敗 -->
      <Target Name="CheckCompany" BeforeTargets="CoreCompile">
        <Error Condition="'$(Company)' == ''" Code="SHOP001" Text="請設定 Company 屬性" />
      </Target>
    </Project>
    """);

box.Write("App/App.csproj", """
    <Project Sdk="Microsoft.NET.Sdk">

      <PropertyGroup>
        <OutputType>Exe</OutputType>
        <TargetFramework>net11.0</TargetFramework>
        <ImplicitUsings>enable</ImplicitUsings>
        <Nullable>enable</Nullable>
        <Greeting>來自 csproj</Greeting>
        <Farewell>來自 csproj</Farewell>
      </PropertyGroup>

      <PropertyGroup Condition="'$(Configuration)' == 'Release'">
        <DefineConstants>$(DefineConstants);SHIPPING</DefineConstants>
      </PropertyGroup>

      <ItemGroup>
        <Compile Remove="Drafts/**" />
        <Menu Include="menus/*.txt" />
      </ItemGroup>

      <!-- 有 Inputs 與 Outputs，MSBuild 才知道什麼時候可以略過 -->
      <Target Name="PrepareMenus" BeforeTargets="CoreCompile"
              Inputs="@(Menu)" Outputs="@(Menu->'$(IntermediateOutputPath)%(Filename).menu')">
        <Message Importance="high" Text="PrepareMenus：@(Menu->'%(Filename)', '、')" />
        <Copy SourceFiles="@(Menu)" DestinationFiles="@(Menu->'$(IntermediateOutputPath)%(Filename).menu')" />
        <ItemGroup>
          <FileWrites Include="@(Menu->'$(IntermediateOutputPath)%(Filename).menu')" />
        </ItemGroup>
      </Target>

    </Project>
    """);

box.Write("App/Program.cs", "Console.WriteLine(\"歡迎光臨\");");
box.Write("App/Models/Coffee.cs", "public record Coffee(string Name, decimal Price);");
box.Write("App/Drafts/Idea.cs", "這裡還不是 C# 程式碼");
box.Write("App/menus/drinks.txt", "拿鐵");
box.Write("App/menus/desserts.txt", "布丁");

Console.WriteLine("== 1. 屬性：最後設定的生效 ==");
Dictionary<string, string> properties = box.GetProperties([], "Company", "Greeting", "Farewell", "SeenInProps", "SeenInTargets");
Console.WriteLine($"Company（只在 props）：{properties["Company"]}");
Console.WriteLine($"Greeting（props 之後 csproj 又設）：{properties["Greeting"]}");
Console.WriteLine($"Farewell（csproj 之後 targets 又設）：{properties["Farewell"]}");
Console.WriteLine($"props 看到的 TargetFramework：{properties["SeenInProps"]}");
Console.WriteLine($"targets 看到的 TargetFramework：{properties["SeenInTargets"]}");
properties = box.GetProperties(["-p:Farewell=來自命令列"], "Farewell", "Greeting");
Console.WriteLine($"加上 -p:Farewell=來自命令列：{properties["Farewell"]}");

Console.WriteLine();
Console.WriteLine("== 2. 項目：檔案的清單 ==");
Console.WriteLine($"Compile：{string.Join("、", box.GetItems("Compile"))}");
Console.WriteLine($"Menu：{string.Join("、", box.GetItems("Menu"))}");

Console.WriteLine();
Console.WriteLine("== 3. 條件：同一個專案檔，不同的結果 ==");
foreach (string[] options in new string[][] { ["-p:Configuration=Debug"], ["-p:Configuration=Release"], ["-p:TargetFramework=net10.0"] })
{
    properties = box.GetProperties(options, "DefineConstants", "Optimize", "LangVersion");
    Console.WriteLine($"{options[0]}：Optimize={properties["Optimize"]}，C# {properties["LangVersion"]}，{properties["DefineConstants"]}");
}

Console.WriteLine();
Console.WriteLine("== 4. 增量建置：沒變的就略過 ==");
box.ShowBuild("第一次");
box.ShowBuild("什麼都沒改");
box.Write("App/menus/drinks.txt", "拿鐵、美式");
box.ShowBuild("改了 drinks.txt");
box.ShowBuild("清除後再建置", clean: true);

Console.WriteLine();
Console.WriteLine("== 5. 建置失敗：結束代碼、錯誤與 binlog ==");
box.ShowBuild("沒有設定 Company", "-p:Company=");
box.Write("App/Models/Coffee.cs", "public record Coffee(string Name, decimal Price) { string Label => Nmae; }");
box.ShowBuild("程式碼打錯字", "-bl:build.binlog");
Console.WriteLine($"產生了 build.binlog：{box.Exists("App/build.binlog")}");

// ##### 型別 #####

/// <summary>暫存資料夾裡的示範專案，以及對它執行 dotnet 指令的方法。</summary>
sealed class Sandbox : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("learn-csharp-52-").FullName;

    private string ProjectDirectory => Path.Combine(root, "App");

    public void Write(string path, string content)
    {
        string file = Path.Combine(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
    }

    public bool Exists(string path) => File.Exists(Path.Combine(root, path));

    // -getProperty 只評估專案，不會建置；查兩個以上的屬性時輸出 JSON
    public Dictionary<string, string> GetProperties(string[] options, params string[] names)
    {
        (_, string output) = Run(["msbuild", .. options, .. names.Select(name => $"-getProperty:{name}")]);
        using JsonDocument json = JsonDocument.Parse(output);
        return json.RootElement.GetProperty("Properties").EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value.GetString()!);
    }

    public string[] GetItems(string name)
    {
        (_, string output) = Run(["msbuild", $"-getItem:{name}"]);
        using JsonDocument json = JsonDocument.Parse(output);
        return [.. json.RootElement.GetProperty("Items").GetProperty(name).EnumerateArray()
            .Select(item => item.GetProperty("Identity").GetString()!.Replace('\\', '/'))
            .Order(StringComparer.Ordinal)];
    }

    // 只印出自訂目標的訊息與錯誤
    public void ShowBuild(string title, string? option = null, bool clean = false)
    {
        if (clean)
        {
            Run(["clean"]);
        }

        (int exitCode, string output) = Run(["build", "--tl:off", .. option is null ? Array.Empty<string>() : [option]]);
        string[] lines = [.. output.Split('\n', StringSplitOptions.TrimEntries)
            .Where(line => line.StartsWith("PrepareMenus") || line.Contains("error "))
            .Select(Shorten)
            .Distinct()];
        Console.WriteLine($"{title}：結束代碼 {exitCode}，{(lines.Length == 0 ? "PrepareMenus 略過" : string.Join("；", lines))}");
    }

    // 去掉暫存資料夾的路徑與結尾的專案檔，輸出才會每次相同
    private string Shorten(string line)
    {
        int project = line.LastIndexOf(" [", StringComparison.Ordinal);
        string text = project > 0 ? line[..project] : line;
        int path = text.IndexOf(ProjectDirectory, StringComparison.OrdinalIgnoreCase);
        text = path >= 0 ? text[(path + ProjectDirectory.Length + 1)..] : text[Math.Max(0, text.IndexOf("error ", StringComparison.Ordinal))..];
        return text.Replace('\\', '/');
    }

    private (int ExitCode, string Output) Run(string[] arguments)
    {
        ProcessStartInfo start = new("dotnet", arguments)
        {
            WorkingDirectory = ProjectDirectory,
            RedirectStandardOutput = true,
            StandardOutputEncoding = Encoding.UTF8,
        };
        start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "zh-Hant";   // 訊息固定用繁體中文
        start.Environment.Remove("Company");                       // 環境變數也會變成屬性，避免干擾

        using Process process = Process.Start(start)!;
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output);
    }

    public void Dispose() => Directory.Delete(root, recursive: true);
}
```

Output:

```
== 1. 屬性：最後設定的生效 ==
Company（只在 props）：咖啡店
Greeting（props 之後 csproj 又設）：來自 csproj
Farewell（csproj 之後 targets 又設）：來自 targets
props 看到的 TargetFramework：[]
targets 看到的 TargetFramework：[net11.0]
加上 -p:Farewell=來自命令列：來自命令列

== 2. 項目：檔案的清單 ==
Compile：Models/Coffee.cs、Program.cs
Menu：menus/desserts.txt、menus/drinks.txt

== 3. 條件：同一個專案檔，不同的結果 ==
-p:Configuration=Debug：Optimize=false，C# 15.0，TRACE;DEBUG
-p:Configuration=Release：Optimize=true，C# 15.0，TRACE;SHIPPING;RELEASE
-p:TargetFramework=net10.0：Optimize=false，C# 14.0，TRACE;DEBUG

== 4. 增量建置：沒變的就略過 ==
第一次：結束代碼 0，PrepareMenus：desserts、drinks
什麼都沒改：結束代碼 0，PrepareMenus 略過
改了 drinks.txt：結束代碼 0，PrepareMenus：drinks
清除後再建置：結束代碼 0，PrepareMenus：desserts、drinks

== 5. 建置失敗：結束代碼、錯誤與 binlog ==
沒有設定 Company：結束代碼 1，error SHOP001: 請設定 Company 屬性
程式碼打錯字：結束代碼 1，Models/Coffee.cs(1,68): error CS0103: 名稱 'Nmae' 不存在於目前的內容中
產生了 build.binlog：True
```

What the output shows, section by section:

1. **Properties, last one wins**: the project file sets `Greeting` after the `props` file, so its value is used; `Farewell` comes from the later `targets` file, but the command line still beats it. The `props` file sees an empty `TargetFramework`.
2. **Items**: `Drafts/Idea.cs` was taken out with `Remove`, so it doesn't matter that it isn't valid C#.
3. **Conditions**: `Release` turns on optimization and adds `SHIPPING`; `net10.0` gives C# 14. `-getProperty` only evaluates, so nothing was compiled.
4. **Incremental builds**: the first build handles both files, the second skips (略過) the target, changing one file redoes only that one, and after a clean both are done again.
5. **Failures**: an exit code other than 0 means failure, which is what CI relies on. The custom `<Error>` has a code just like a compiler error, and `-bl` writes the binlog.

### Common mistakes

- Misspelling a property or using it too early, which silently gives an empty string; check with `-getProperty`
- Using values set in the project file, such as `$(TargetFramework)`, in `Directory.Build.props`
- Assuming every `Directory.Build.props` up the tree applies, when only the nearest one does
- Writing `<DefineConstants>SHIPPING</DefineConstants>` without `$(DefineConstants)`
- Custom targets without `Inputs` and `Outputs`, which run on every build
- Wrong case in the file name: Windows doesn't mind, but Linux won't find `directory.build.props`
- Writing output inside the project folder but outside `bin/` and `obj/`; any `.cs` files there end up in `Compile` next time

### Sources and further reading

- [Microsoft Learn: MSBuild](https://learn.microsoft.com/visualstudio/msbuild/msbuild) and [Build process overview](https://learn.microsoft.com/visualstudio/msbuild/build-process-overview) (evaluation and execution)
- [Microsoft Learn: .NET project SDKs](https://learn.microsoft.com/dotnet/core/project-sdk/overview) and [MSBuild reference for .NET SDK projects](https://learn.microsoft.com/dotnet/core/project-sdk/msbuild-props) (available properties and items)
- [Microsoft Learn: Customize the build by folder](https://learn.microsoft.com/visualstudio/msbuild/customize-by-directory) (`Directory.Build.props`/`.targets`, import order, merging levels)
- [Microsoft Learn: MSBuild conditions](https://learn.microsoft.com/visualstudio/msbuild/msbuild-conditions), [MSBuild properties](https://learn.microsoft.com/visualstudio/msbuild/msbuild-properties) (environment variables, global properties) and [Target frameworks](https://learn.microsoft.com/dotnet/standard/frameworks)
- [Microsoft Learn: MSBuild targets](https://learn.microsoft.com/visualstudio/msbuild/msbuild-targets), [Incremental builds](https://learn.microsoft.com/visualstudio/msbuild/incremental-builds) and [How to build incrementally](https://learn.microsoft.com/visualstudio/msbuild/how-to-build-incrementally)
- [Microsoft Learn: Evaluate items and properties](https://learn.microsoft.com/visualstudio/msbuild/evaluate-items-and-properties) (`-getProperty`, `-getItem`), [Obtain build logs](https://learn.microsoft.com/visualstudio/msbuild/obtaining-build-logs-with-msbuild) (verbosity, binlogs) and the [command-line reference](https://learn.microsoft.com/visualstudio/msbuild/msbuild-command-line-reference)
- [Microsoft Learn: global.json](https://learn.microsoft.com/dotnet/core/tools/global-json)

All links were opened and checked on 2027-01-01. Everything described as tested, the two levels of `Directory.Build.props`, and a build for both `net10.0` and `net11.0` were run in scratch projects outside the repository with .NET SDK 11.0.101 on Windows 11. The Structured Log Viewer wasn't used; the binlog's content was checked by decompressing and searching it. The effect of file name case on Linux follows the official documentation and wasn't tested.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs). It calls `dotnet` many times, so it takes ten-odd seconds. It doesn't need a network connection, and deletes its temporary project at the end.

```
cd 07-advanced-topics/52-msbuild
dotnet run
```

Comments, prompts and output in the example code are in Traditional Chinese.

---

[← Previous](../51-integration-testing/README.md) ｜ [Contents](../../README.md) ｜ [Next →](../53-nuget-and-dependencies/README.md)
