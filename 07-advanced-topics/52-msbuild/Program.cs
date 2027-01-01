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
