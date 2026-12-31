# 第 48 章：Roslyn SDK（語法樹、語意模型、分析器與原始碼產生器）

[English](README.md) ｜ 繁體中文

C# 編譯器 Roslyn 不只是把程式碼變成執行檔的黑盒子，它把編譯的每一個步驟都開放成 API：程式可以把一段 C# 文字解析成語法樹、問「這個 `var` 實際是什麼型別」、找出寫法有問題的地方，甚至在編譯時自動產生程式碼。Visual Studio 的錯誤提示、重構功能、各種程式碼分析規則，都建立在這套 .NET Compiler Platform SDK 上。這一章用一段小程式碼，從語法樹一路走到自己寫的分析器和原始碼產生器。

前置知識：[第 17 章 C# 1.0–6](../../03-whats-new/17-csharp-versions-1-to-6/README.zh-TW.md)（C# 6 與 Roslyn 開源）、[第 26 章：反射與屬性標記](../../07-advanced-topics/26-reflection-and-attributes/README.zh-TW.md)、[第 29 章：表達式樹](../../07-advanced-topics/29-expression-trees/README.zh-TW.md)。

### 重點摘要

- Roslyn 依照編譯器的流程分層開放 API：語法樹（剖析）、編譯與語意模型（繫結）、輸出（Emit），以及管理整個方案的 Workspaces
- 語法樹是不可變的，完整保留原始文字的每個字元（包括空白和註解），只描述程式碼「長什麼樣子」
- `Compilation` 結合語法樹、參考的組件與編譯選項；從它取得 `SemanticModel`，才知道每個名字「實際指的是什麼」
- 分析器繼承 `DiagnosticAnalyzer`，在編譯時檢查程式碼並回報診斷；常和程式碼修正（code fix）放在同一個專案
- 原始碼產生器在編譯時把新的程式碼加進編譯，只能新增、不能修改既有的程式碼；新寫的產生器用 `IIncrementalGenerator`
- 真正要發佈的分析器與產生器放在目標為 `netstandard2.0` 的獨立專案；這一章為了示範，直接在主控台程式裡執行
- 需要的套件是 `Microsoft.CodeAnalysis.CSharp`

### 觀念講解

**比喻：** 編譯器像一間翻譯社。語法樹是把原稿逐句拆成主詞、動詞、受詞的分析表，只看文法；語意模型是查過字典之後的註解，知道每個「它」指的是誰；分析器像校對員，看到不好的寫法就貼便利貼；原始碼產生器像助理，在付印前依照原稿自動多補一頁附錄，但不會改動原稿。

#### 語法樹：程式碼長什麼樣子

範例第 1 段用 `CSharpSyntaxTree.ParseText` 把一段文字解析成語法樹，再用 `DescendantNodes().OfType<ClassDeclarationSyntax>()` 找出所有類別，用 `switch` 運算式（[第 4 章](../../01-get-started/04-conditionals/README.zh-TW.md)的型別模式）分辨成員是屬性還是方法。

官方文件說明語法樹的三個特性：

- **完整保真**：樹裡保留原始文字的每一個語彙單元，包括空白、註解和前置處理器指示詞（這些叫 trivia），所以可以從樹還原出一字不差的原始碼。
- **不可變**：建立後就不會再改變。要「修改」程式碼，是產生一棵新的樹。
- **即使有語法錯誤也有完整的樹**：剖析器會補上缺少的語彙單元或跳過看不懂的部分，IDE 才能在你打字打到一半時照樣分析。

語法樹只知道結構。看到 `var tea`，它不知道 `tea` 是什麼型別；看到 `tea.PriceWithTax()`，它也不知道呼叫的是哪個方法。

#### 編譯與語意模型：名字實際指的是什麼

`CSharpCompilation.Create` 把語法樹、參考的組件和編譯選項放在一起，形成一次「編譯」。範例用 `TRUSTED_PLATFORM_ASSEMBLIES` 取得目前執行階段的所有組件當參考，這樣 `string`、`decimal` 這些型別才找得到定義。

從編譯取得 `SemanticModel` 之後，就能問語意上的問題：

- `GetDeclaredSymbol` 取得宣告對應的符號（symbol）。範例第 2 段由此得知 `var tea` 的實際型別是 `Shop.Product`。
- `GetSymbolInfo` 取得一個運算式參考的符號。`tea.PriceWithTax()` 呼叫的是 `Product.PriceWithTax`，回傳 `decimal`。

符號代表程式裡宣告的每個元素：命名空間、型別、方法、屬性、欄位、參數、區域變數，都有對應的符號。這和[第 26 章](../../07-advanced-topics/26-reflection-and-attributes/README.zh-TW.md)的反射很像，差別是反射在執行時查詢已經編譯好的組件，語意模型在編譯時分析還是原始碼的程式。

#### 診斷：編譯器的錯誤與警告

範例第 3 段用 `compilation.GetDiagnostics()` 取得編譯器自己的診斷。原始碼裡的 `int n = 0;` 指定了值卻從沒用到，編譯器回報 CS0219 警告，位置在第 16 行。IDE 裡紅色和綠色的波浪底線，就是這些診斷。

#### 分析器：自訂的檢查規則

分析器讓你加上編譯器本身沒有的規則。範例的 `ShortNameAnalyzer`：

- 繼承 `DiagnosticAnalyzer`，標上 `[DiagnosticAnalyzer(LanguageNames.CSharp)]`。
- 用 `DiagnosticDescriptor` 定義規則：代碼 `DEMO001`、訊息格式、嚴重性。
- 在 `Initialize` 裡用 `RegisterSyntaxNodeAction` 註冊：每遇到一個區域變數宣告，就檢查名稱長度。

範例第 4 段用 `compilation.WithAnalyzers` 執行它，抓到名稱只有 1 個字元的 `n`。官方文件說明分析器只做靜態分析，不會執行程式碼；通常會和「程式碼修正」一起放在同一個專案，在 IDE 裡提供一鍵修正。

#### 原始碼產生器：編譯時多產生程式碼

原始碼產生器在編譯時讀取整個編譯的內容，再把新的原始碼加進編譯。設計上它「只能新增」：可以產生新的檔案，但不能修改使用者寫的程式碼。

範例的 `ClassListGenerator` 實作 `IIncrementalGenerator`：

- `CreateSyntaxProvider` 的 `predicate` 先挑出所有類別宣告，`transform` 取出類別名稱。
- `Collect()` 把所有名稱收集成一個陣列。
- `RegisterSourceOutput` 依照這個陣列，用 `AddSource` 產生 `ClassList.g.cs`。

增量產生器把產生的過程拆成一連串步驟，並在步驟之間快取結果：輸入沒變的步驟就不重跑，IDE 裡每打一個字都要重新產生時才不會變慢。這是它取代第一版 `ISourceGenerator` 的原因。

範例第 5 段用 `CSharpGeneratorDriver` 執行產生器，印出產生的程式碼；第 6 段把加上產生檔案的編譯輸出成組件，載入後用反射呼叫 `Store.Run()`，並讀到產生器產生的常數 `Product, Store`。

#### 實際專案怎麼放分析器與產生器

這一章為了在一個主控台程式裡看到完整流程，直接用 `WithAnalyzers` 和 `CSharpGeneratorDriver` 執行。這樣寫會得到 RS1036、RS1041、RS2008 三個提醒，所以範例用 `#pragma warning disable` 關掉並加上註解。真正要發佈時：

- 分析器與產生器放在目標為 `netstandard2.0` 的獨立類別庫。RS1041 規則說明，編譯器擴充功能只應宣告在目標為 `netstandard2.0` 的組件，因為更新的目標框架只在部分編譯情境可用，功能可能表現得無法預期。
- 要使用的專案參照這個類別庫，或把它包成 NuGet 套件，由編譯器在每次建置時載入執行。
- 想看某段程式碼的語法樹長什麼樣子，可以用 Visual Studio 的 Syntax Visualizer。

### 範例程式

```csharp
using System.Collections.Immutable;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Emit;

// 要分析的程式碼：對 Roslyn 來說只是一段文字
const string source = """
    namespace Shop;

    public class Product
    {
        public string Name { get; set; } = "";
        public decimal Price { get; set; }

        public decimal PriceWithTax() => Price * 1.05m;
    }

    public static class Store
    {
        public static string Run()
        {
            var tea = new Product { Name = "紅茶", Price = 35 };
            int n = 0;
            return $"{tea.Name} 含稅 {tea.PriceWithTax()} 元";
        }
    }
    """;

// 1. 語法樹：把文字解析成樹，只看「長什麼樣子」
SyntaxTree tree = CSharpSyntaxTree.ParseText(source);
CompilationUnitSyntax root = tree.GetCompilationUnitRoot();
foreach (ClassDeclarationSyntax type in root.DescendantNodes().OfType<ClassDeclarationSyntax>())
{
    var members = type.Members.Select(member => member switch
    {
        PropertyDeclarationSyntax property => $"屬性 {property.Identifier.Text}",
        MethodDeclarationSyntax method => $"方法 {method.Identifier.Text}",
        _ => member.Kind().ToString()
    });
    Console.WriteLine($"類別 {type.Identifier.Text}：{string.Join("、", members)}");
}

// 2. 編譯與語意模型：知道每個名字「實際指的是什麼」
string[] platformAssemblies = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
MetadataReference[] references = [.. platformAssemblies.Select(path => MetadataReference.CreateFromFile(path))];
CSharpCompilation compilation = CSharpCompilation.Create(
    "Shop", [tree], references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
SemanticModel model = compilation.GetSemanticModel(tree);

VariableDeclaratorSyntax teaDeclaration = root.DescendantNodes().OfType<VariableDeclaratorSyntax>().First(v => v.Identifier.Text == "tea");
var teaSymbol = (ILocalSymbol)model.GetDeclaredSymbol(teaDeclaration)!;
Console.WriteLine($"var tea 的實際型別：{teaSymbol.Type.ToDisplayString()}");

InvocationExpressionSyntax call = root.DescendantNodes().OfType<InvocationExpressionSyntax>().First();
var calledMethod = (IMethodSymbol)model.GetSymbolInfo(call).Symbol!;
Console.WriteLine($"{call} 呼叫的是 {calledMethod.ContainingType.Name}.{calledMethod.Name}，回傳 {calledMethod.ReturnType}");

// 3. 編譯器自己的診斷：沒用到的變數 n 會得到警告
foreach (Diagnostic diagnostic in compilation.GetDiagnostics().Where(d => d.Severity >= DiagnosticSeverity.Warning))
{
    Console.WriteLine($"編譯器：{diagnostic.Id}，第 {diagnostic.Location.GetLineSpan().StartLinePosition.Line + 1} 行");
}

// 4. 自己寫的分析器：找出名稱太短的區域變數
CompilationWithAnalyzers withAnalyzer = compilation.WithAnalyzers([new ShortNameAnalyzer()]);
foreach (Diagnostic diagnostic in await withAnalyzer.GetAnalyzerDiagnosticsAsync())
{
    Console.WriteLine($"分析器：{diagnostic.Id} {diagnostic.GetMessage()}");
}

// 5. 自己寫的原始碼產生器：編譯時多產生一個檔案
GeneratorDriver driver = CSharpGeneratorDriver.Create(new ClassListGenerator());
driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation updated, out _);
foreach (SyntaxTree generated in driver.GetRunResult().GeneratedTrees)
{
    Console.WriteLine($"產生的檔案 {Path.GetFileName(generated.FilePath)}：");
    Console.WriteLine(generated.GetText().ToString().TrimEnd());
}

// 6. 輸出成組件、載入並執行（用第 26 章的反射呼叫）
using MemoryStream stream = new MemoryStream();
EmitResult result = updated.Emit(stream);
Console.WriteLine($"編譯成功嗎？{result.Success}");
Assembly assembly = Assembly.Load(stream.ToArray());
string output = (string)assembly.GetType("Shop.Store")!.GetMethod("Run")!.Invoke(null, null)!;
string classNames = (string)assembly.GetType("Shop.Generated.ClassList")!.GetField("Names")!.GetValue(null)!;
Console.WriteLine($"執行 Store.Run()：{output}");
Console.WriteLine($"產生器產生的常數：{classNames}");

// 真正要發佈的分析器與產生器，要放在目標為 netstandard2.0 的獨立專案（見筆記）。
// 這裡為了示範，直接在主控台程式裡用 WithAnalyzers 和 GeneratorDriver 執行，所以關掉提醒這件事的規則。
#pragma warning disable RS1036, RS1041, RS2008

// 分析器：每看到一個區域變數宣告就檢查名稱長度
[DiagnosticAnalyzer(LanguageNames.CSharp)]
sealed class ShortNameAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        id: "DEMO001",
        title: "區域變數名稱太短",
        messageFormat: "區域變數 '{0}' 只有 {1} 個字元，請取有意義的名字",
        category: "Naming",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeLocal, SyntaxKind.LocalDeclarationStatement);
    }

    private static void AnalyzeLocal(SyntaxNodeAnalysisContext context)
    {
        var declaration = (LocalDeclarationStatementSyntax)context.Node;
        foreach (VariableDeclaratorSyntax variable in declaration.Declaration.Variables)
        {
            string name = variable.Identifier.Text;
            if (name.Length < 3)
                context.ReportDiagnostic(Diagnostic.Create(Rule, variable.Identifier.GetLocation(), name, name.Length));
        }
    }
}

// 增量原始碼產生器：收集所有類別名稱，產生一個常數
[Generator]
sealed class ClassListGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValueProvider<ImmutableArray<string>> names = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => node is ClassDeclarationSyntax,
                transform: static (ctx, _) => ((ClassDeclarationSyntax)ctx.Node).Identifier.Text)
            .Collect();

        context.RegisterSourceOutput(names, static (output, classNames) =>
        {
            string joined = string.Join(", ", classNames.Order());
            output.AddSource("ClassList.g.cs", $$"""
                namespace Shop.Generated;

                public static class ClassList
                {
                    public const string Names = "{{joined}}";
                }
                """);
        });
    }
}

#pragma warning restore RS1036, RS1041, RS2008
```

執行後依序是：

- **第 1 段**：`類別 Product：屬性 Name、屬性 Price、方法 PriceWithTax` 和 `類別 Store：方法 Run`。
- **第 2 段**：`var tea 的實際型別：Shop.Product`；`tea.PriceWithTax() 呼叫的是 Product.PriceWithTax，回傳 decimal`。
- **第 3 段**：`編譯器：CS0219，第 16 行`。
- **第 4 段**：`分析器：DEMO001 區域變數 'n' 只有 1 個字元，請取有意義的名字`。
- **第 5 段**：印出產生的 `ClassList.g.cs`，裡面是 `public const string Names = "Product, Store";`。
- **第 6 段**：`編譯成功嗎？True`、`執行 Store.Run()：紅茶 含稅 36.75 元`、`產生器產生的常數：Product, Store`。

### 常見錯誤

- **只看語法樹就下結論**：語法樹不知道型別和符號。`var`、多載方法、擴充方法，都要用語意模型才分得清楚。
- **以為可以改語法樹**：語法樹是不可變的。`ReplaceNode`、`WithXxx` 這類方法回傳的是新的樹，原本的樹不變。
- **建立 `Compilation` 卻沒有加參考**：缺少執行階段的組件參考，連 `object`、`string` 都找不到定義，診斷裡全是 CS0518（未定義預先定義的型別），語意模型查到的型別也會是 `TypeKind.Error`。
- **想用原始碼產生器修改使用者的程式碼**：產生器只能新增。常見的做法是讓使用者把類別宣告成 `partial`，產生器再產生同一個類別的另一部分。
- **新寫的產生器還用 `ISourceGenerator`**：第一版的產生器沒有步驟之間的快取，輸入一變就整個重跑，專案大了在 IDE 裡容易拖慢速度。改用取代它的 `IIncrementalGenerator`。
- **把分析器或產生器的目標框架設成 `net11.0`**：RS1041 規則說明，比 `netstandard2.0` 更新的目標框架只在部分編譯情境可用，功能可能表現得無法預期。目標設為 `netstandard2.0`。

### 資料來源與延伸閱讀

- [Microsoft Learn：.NET Compiler Platform SDK（Roslyn API）](https://learn.microsoft.com/zh-tw/dotnet/csharp/roslyn-sdk/)（這一章的主要來源，包含分析器與原始碼產生器的說明）
- [Microsoft Learn：了解 .NET Compiler Platform SDK 模型](https://learn.microsoft.com/zh-tw/dotnet/csharp/roslyn-sdk/compiler-api-model)
- [Microsoft Learn：使用語法](https://learn.microsoft.com/zh-tw/dotnet/csharp/roslyn-sdk/work-with-syntax)（完整保真、不可變、語法錯誤）
- [Microsoft Learn：使用語意](https://learn.microsoft.com/zh-tw/dotnet/csharp/roslyn-sdk/work-with-semantics)（編譯、符號、語意模型）
- [Microsoft Learn：開始使用語法分析](https://learn.microsoft.com/zh-tw/dotnet/csharp/roslyn-sdk/get-started/syntax-analysis)
- [Microsoft Learn：開始使用語意分析](https://learn.microsoft.com/zh-tw/dotnet/csharp/roslyn-sdk/get-started/semantic-analysis)
- [Microsoft Learn：撰寫第一個分析器與程式碼修正](https://learn.microsoft.com/zh-tw/dotnet/csharp/roslyn-sdk/tutorials/how-to-write-csharp-analyzer-code-fix)
- [Microsoft Learn：使用 Syntax Visualizer 探索程式碼](https://learn.microsoft.com/zh-tw/dotnet/csharp/roslyn-sdk/syntax-visualizer)
- [Microsoft Learn：.NET 原始碼分析概觀](https://learn.microsoft.com/zh-tw/dotnet/fundamentals/code-analysis/overview)
- [dotnet/roslyn：Incremental Generators（英文）](https://github.com/dotnet/roslyn/blob/main/docs/features/incremental-generators.md)（增量產生器取代第一版產生器、步驟之間的快取）
- [dotnet/roslyn：Source Generators Cookbook（英文）](https://github.com/dotnet/roslyn/blob/main/docs/features/incremental-generators.cookbook.md)（產生器只能新增、不能修改使用者的程式碼）
- [dotnet/roslyn：RS1041 規則說明（英文）](https://github.com/dotnet/roslyn/blob/main/docs/roslyn-analyzers/rules/RS1041.md)（編譯器擴充功能的目標框架是 `netstandard2.0`）
- [dotnet/roslyn GitHub 儲存庫（英文）](https://github.com/dotnet/roslyn)

以上連結皆於 2026-12-21 實際開啟確認。CS0518 與 `TypeKind.Error` 在 repo 外的暫存專案實際執行確認過。範例用的 `Microsoft.CodeAnalysis.CSharp` 版本是 5.13.0（2026-12-21 查詢 NuGet 時的最新正式版）。

### 執行範例

這個資料夾就是一個可執行的主控台專案，範例程式放在 [`Program.cs`](Program.cs)。和其他範例不同，專案檔多了 `Microsoft.CodeAnalysis.CSharp` 套件的參考，第一次執行時 `dotnet` 會先下載套件。

```
cd 08-roslyn-sdk/48-roslyn-sdk
dotnet run
```

---

[← 上一章](../../07-advanced-topics/47-publishing-and-deployment/README.zh-TW.md) ｜ [目錄](../../README.zh-TW.md)
