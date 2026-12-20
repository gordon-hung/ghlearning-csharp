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

// 6. 輸出成組件、載入並執行（用進階篇 第 4 篇的反射呼叫）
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
