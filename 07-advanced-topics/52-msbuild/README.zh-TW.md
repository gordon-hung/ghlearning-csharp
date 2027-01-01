# 第 52 章：MSBuild：專案檔、共用設定與增量建置

[English](README.md) ｜ 繁體中文

`dotnet build`、`dotnet test`、`dotnet publish` 背後都是同一個工具：MSBuild，你寫的 `.csproj` 就是給它讀的。平常不必理會，但要讓很多專案共用設定、在建置時多做一件事，或是查「為什麼建置失敗」「為什麼每次都重新編譯」時，就得知道它怎麼運作。

前置知識：[第 1 章](../../01-get-started/01-environment/README.zh-TW.md)（安裝 SDK、用 `dotnet` 指令建立與執行專案）。套件的版本與相依在[第 53 章](../53-nuget-and-dependencies/README.zh-TW.md)。

### 重點摘要

- 專案檔由三種東西組成：**屬性**（單一的值）、**項目**（檔案等的清單）、**目標**（要做的步驟）
- 屬性由最後設定的生效：`Directory.Build.props` → 專案檔 → `Directory.Build.targets`；命令列的 `-p:` 蓋過全部
- 預設值放 `.props`，要看到專案設定之後才決定的事放 `.targets`
- 自訂目標要寫 `Inputs` 與 `Outputs`，沒有變動時才會略過
- 想知道某個值是多少，用 `-getProperty` 直接問，不要猜
- 建置失敗先看第一個錯誤；看不出來再用 `-bl` 存成 binlog

### 觀念講解

**比喻：** 專案檔像一張料理單。屬性是設定（「火力：中」），項目是食材清單，目標是步驟。`Directory.Build.props` 是店裡貼在牆上的預設做法，每張料理單可以改掉其中幾項；`Directory.Build.targets` 是出菜前的最後檢查，不管料理單怎麼寫都會經過。而增量建置就是：食材沒換過，就不用重煮。

#### 專案檔的結構

這個 repo 大部分的章都用這樣的專案檔：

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

這麼短就能建置，是因為第一行的 `Sdk="Microsoft.NET.Sdk"`：它在你的內容**之前**匯入一批 `.props`（預設值），**之後**再匯入一批 `.targets`（編譯、複製、發佈等步驟）。用 `dotnet msbuild -pp:full.xml` 可以把所有匯入的內容展開成一個檔案，範例的小專案展開後將近 1 萬 4 千行（行數依安裝的工作負載而定）。

| 組成 | 寫法 | 取用 | 例子 |
| --- | --- | --- | --- |
| 屬性 | `<PropertyGroup>` 裡的元素 | `$(名稱)` | `$(TargetFramework)`、`$(Configuration)` |
| 項目 | `<ItemGroup>` 裡的元素，用 `Include`、`Remove`、`Update` | `@(名稱)` | `Compile`、`PackageReference` |
| 項目的中繼資料 | 項目的屬性或子元素 | `%(名稱)` | `%(Filename)`、`%(FullPath)` |
| 目標 | `<Target Name="…">`，裡面是要執行的工作（task） | `-t:名稱` | `Build`、`Clean`、`CoreCompile` |

SDK 換一個，預設值和步驟就不同：[第 44 章](../44-aspnet-core-web-api/README.zh-TW.md)的網站用 `Microsoft.NET.Sdk.Web`；[第 54 章](../54-publishing-and-deployment/README.zh-TW.md)的專案檔多一個 `ContainerRepository` 屬性和一個 `ContainerDefaultArgs` 項目，由 SDK 產生容器映像檔的目標讀取。

**不用列出每個 `.cs` 檔**：SDK 預設把專案資料夾底下的 `**/*.cs` 都放進 `Compile`，只略過 `bin/`、`obj/` 等。不想編譯的資料夾用 `<Compile Remove="Drafts/**" />` 拿掉。

#### 先評估，再執行

MSBuild 分成兩個階段：

1. **評估**：由上到下讀完專案檔和所有匯入的檔案，算出屬性與項目，這時還沒有執行任何步驟。
2. **執行**：依相依關係執行目標。

所以屬性的順序很重要。同一個屬性設定兩次，後面的生效；引用還沒設定的屬性，得到的是空字串，**不會報錯**。名稱打錯也一樣安靜，這是 MSBuild 最常見的坑。

環境變數也會變成屬性，不過專案裡有設定就以專案為準。命令列的 `-p:名稱=值` 是全域屬性，專案裡的一般設定蓋不掉它。

#### `Directory.Build.props` 與 `Directory.Build.targets`

把這兩個檔案放在上層資料夾，底下的專案都會自動匯入，不用每個專案重複寫。

| | `Directory.Build.props` | `Directory.Build.targets` |
| --- | --- | --- |
| 匯入時機 | 很早，在專案檔之前 | 很晚，在專案檔與套件的 `.targets` 之後 |
| 專案檔能蓋掉嗎 | 能，所以適合放預設值 | 不能，它蓋過專案檔 |
| 看得到專案檔的設定嗎 | 看不到 | 看得到 |
| 適合放 | `Nullable`、`TreatWarningsAsErrors`、`Company` | 自訂目標、依專案設定決定的值 |

範例第 1 段就是這個差別：`props` 裡的 `$(TargetFramework)` 是空的，`targets` 裡是 `net11.0`。

**只會匯入最近的一個。** MSBuild 從專案資料夾往上找，找到第一個就停。`src/` 和根目錄各有一個時，`src/` 底下的專案看不到根目錄的設定；要兩層都生效，在內層的檔案開頭匯入外層：

```xml
<Import Project="$([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../'))" />
```

**這個 repo 為什麼沒有用？** 每一章都要能單獨讀懂，所以寧可每個專案檔都完整寫出四個屬性。一般的產品專案相反，共用設定集中起來比較好維護。

#### 條件與多目標框架

幾乎每個元素都能加 `Condition`，兩邊都用單引號包起來：

```xml
<PropertyGroup Condition="'$(Configuration)' == 'Release'">
  <DefineConstants>$(DefineConstants);SHIPPING</DefineConstants>
</PropertyGroup>
```

常見的「沒設定才給預設值」是 `Condition="'$(Company)' == ''"`。附加在清單後面時要帶上原來的值（`$(DefineConstants);…`），否則會把前面的都洗掉。

類別庫要同時支援幾個 .NET 版本時，把 `TargetFramework` 改成複數的 `TargetFrameworks`：

```xml
<TargetFrameworks>net10.0;net11.0</TargetFrameworks>
```

MSBuild 會替每個框架各建置一次，再用條件處理差異；程式碼裡用 `#if NET11_0_OR_GREATER`。預設的 C# 版本也跟著框架走，範例第 3 段的 `net10.0` 得到 C# 14。應用程式通常只需要一個框架。

多目標框架有個小陷阱：每個框架的建置會把 `TargetFramework` 當成全域屬性傳進去，所以這時 `Directory.Build.props` **看得到**它；改回單一框架後又變成空的。依框架決定的設定，一律放專案檔或 `.targets` 就不會出錯。

#### 自訂目標與增量建置

目標用 `BeforeTargets` 或 `AfterTargets` 插進既有的流程，例如 `BeforeTargets="CoreCompile"` 就是在編譯之前。

**沒有 `Inputs` 和 `Outputs` 的目標每次都執行。** 有寫時，MSBuild 比較檔案時間，輸出都比輸入新就略過。`Outputs` 如果是從 `Inputs` 轉換來的（`@(Menu->'…%(Filename).menu')`），還能逐一對應，只處理變動過的檔案，也就是範例第 4 段只重做 `drinks` 的原因。

兩件容易漏掉的事：

- **它只看檔案時間，不看屬性。** 輸出內容如果用到專案檔裡的屬性，改了屬性並不會重做；實測改了 `Title`，產生的檔案仍然是舊的。把 `$(MSBuildProjectFile)` 也加進 `Inputs` 就能解決。
- **產生的檔案要登記到 `FileWrites`**，`dotnet clean` 才會刪除它。實測沒登記時，清除後檔案還在。

#### 建置太慢怎麼查

1. **先看有沒有在做白工。** 什麼都不改，連續建置兩次；第二次應該幾乎什麼都不做。如果還在編譯，用 `dotnet build -v:d` 找 `CoreCompile`，它會寫出是哪個檔案比較新。
2. **看時間花在哪裡**：`dotnet build -clp:PerformanceSummary` 列出每個目標與工作花的時間；用 binlog 可以看得更細。
3. **不要習慣性地先 `clean`**，也不要平常就加 `--no-incremental`，兩者都會丟掉增量建置的好處。
4. CI 已經執行過 `dotnet restore` 時，後面用 `dotnet build --no-restore`、`dotnet test --no-build`，避免重複。

把程式拆成幾個專案也有幫助。SDK 會另外產生只含公開介面的**參考組件**，依賴它的專案看的是這一份：實測只改方法裡的內容，依賴的專案略過編譯；加了一個公開方法才會重新編譯。

#### 建置失敗怎麼查

| 情況 | 做法 |
| --- | --- |
| 一長串錯誤 | 先修**第一個**，後面的常常是它造成的 |
| 值和想的不一樣 | `dotnet msbuild -getProperty:名稱`、`-getItem:名稱` |
| 不知道值是哪裡設定的 | `dotnet msbuild -pp:full.xml`，搜尋屬性名稱 |
| 自己的電腦可以、CI 失敗 | 比較兩邊的 `dotnet --version`；用 `global.json` 固定 SDK 版本，像這個 repo 的根目錄 |
| 還是看不出來 | `dotnet build -bl`，再打開 `msbuild.binlog` |

詳細程度用 `-v:`：`q`（quiet）、`m`（minimal）、`n`（normal）、`d`（detailed）、`diag`（diagnostic）。不過與其讀幾萬行文字，不如用 **binlog**：它是結構化的完整記錄，包含每個屬性、項目、目標和花費的時間，用 [MSBuild Structured Log Viewer](https://msbuildlog.com/) 開啟後可以搜尋。

**分享 binlog 之前先想一下內容。** 裡面有專案檔、路徑和命令列參數；實測用 `-p:ApiKey=…` 傳入的值，在 binlog 裡是看得到的明文。密鑰不要用屬性傳給建置。這個 repo 的 `.gitignore` 也排除了 `*.binlog`。

### 範例程式

範例在系統的暫存資料夾建立一個小專案，用 `dotnet` 指令操作它，印出結果後刪除。這樣做是為了不讓示範用的 `Directory.Build.props` 影響 repo 裡的其他專案。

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

執行結果（訊息固定用繁體中文顯示）：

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

- **第 1 段**：`Greeting` 在 `props` 之後又由專案檔設定，專案檔生效；`Farewell` 則由更晚的 `targets` 生效，但命令列還是贏過它。
- **第 2 段**：`Drafts/Idea.cs` 被 `Remove` 拿掉了，所以它不是合法的 C# 也沒關係。
- **第 3 段**：`-getProperty` 只評估、不建置，所以沒有編譯 `net10.0` 就能看到結果。
- **第 4 段**：「略過」表示目標沒有執行。清除後輸出檔不見了，所以兩個都重做。
- **第 5 段**：結束代碼不是 0 就代表失敗，CI 靠的就是它。自訂的 `<Error>` 和編譯器的錯誤一樣有代碼，可以搜尋。

### 常見錯誤

- 屬性名稱打錯或順序不對，得到空字串卻沒有任何訊息，要用 `-getProperty` 確認
- 在 `Directory.Build.props` 裡用 `$(TargetFramework)` 等專案檔才設定的值
- 以為上層的每個 `Directory.Build.props` 都會生效，其實只有最近的一個
- 寫 `<DefineConstants>SHIPPING</DefineConstants>`，忘了帶上 `$(DefineConstants)`
- 自訂目標沒有 `Inputs`、`Outputs`，每次建置都執行
- 檔名的大小寫寫錯：Windows 上沒事，Linux 上找不到 `directory.build.props`
- 把輸出放在專案資料夾裡 `bin/`、`obj/` 以外的地方，裡面的 `.cs` 下次會被收進 `Compile`

### 資料來源與延伸閱讀

- [Microsoft Learn：MSBuild](https://learn.microsoft.com/zh-tw/visualstudio/msbuild/msbuild)、[建置程序概觀](https://learn.microsoft.com/zh-tw/visualstudio/msbuild/build-process-overview)（評估與執行階段）
- [Microsoft Learn：.NET 專案 SDK](https://learn.microsoft.com/zh-tw/dotnet/core/project-sdk/overview)、[.NET SDK 專案的 MSBuild 參考](https://learn.microsoft.com/zh-tw/dotnet/core/project-sdk/msbuild-props)（可用的屬性與項目）
- [Microsoft Learn：依資料夾自訂建置](https://learn.microsoft.com/zh-tw/visualstudio/msbuild/customize-by-directory)（`Directory.Build.props`／`.targets`、匯入順序、多層合併）
- [Microsoft Learn：MSBuild 條件](https://learn.microsoft.com/zh-tw/visualstudio/msbuild/msbuild-conditions)、[MSBuild 屬性](https://learn.microsoft.com/zh-tw/visualstudio/msbuild/msbuild-properties)（環境變數、全域屬性）、[目標框架](https://learn.microsoft.com/zh-tw/dotnet/standard/frameworks)
- [Microsoft Learn：MSBuild 目標](https://learn.microsoft.com/zh-tw/visualstudio/msbuild/msbuild-targets)、[增量建置](https://learn.microsoft.com/zh-tw/visualstudio/msbuild/incremental-builds)、[如何以累加方式建置](https://learn.microsoft.com/zh-tw/visualstudio/msbuild/how-to-build-incrementally)
- [Microsoft Learn：評估屬性與項目](https://learn.microsoft.com/zh-tw/visualstudio/msbuild/evaluate-items-and-properties)（`-getProperty`、`-getItem`）、[取得建置記錄](https://learn.microsoft.com/zh-tw/visualstudio/msbuild/obtaining-build-logs-with-msbuild)（詳細程度、binlog）、[命令列參考](https://learn.microsoft.com/zh-tw/visualstudio/msbuild/msbuild-command-line-reference)
- [Microsoft Learn：global.json](https://learn.microsoft.com/zh-tw/dotnet/core/tools/global-json)

以上連結皆於 2027-01-01 實際開啟確認。標明「實測」的行為、兩層 `Directory.Build.props`、同時建置 `net10.0` 與 `net11.0`，都在 repo 外的暫存專案用 .NET SDK 11.0.101（Windows 11）執行過。Structured Log Viewer 沒有實際操作，binlog 的內容是解壓縮後搜尋確認的；檔名大小寫在 Linux 上的差別依官方文件，沒有另外測試。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。它會多次呼叫 `dotnet`，大約需要十幾秒；不需要網路，結束時會刪除暫存的專案。

```
cd 07-advanced-topics/52-msbuild
dotnet run
```

---

[← 上一章](../51-integration-testing/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md) ｜ [下一章 →](../53-nuget-and-dependencies/README.zh-TW.md)
