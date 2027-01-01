# Chapter 53: The Roslyn SDK (syntax trees, semantic models, analyzers and source generators)

English ｜ [繁體中文](README.zh-TW.md)

Roslyn, the C# compiler, isn't just a black box that turns code into an executable. It exposes every step of compilation as an API: a program can parse C# text into a syntax tree, ask "what type is this `var`, really?", find code written in a problematic way, and even generate code automatically at compile time. The error hints and refactorings in Visual Studio and all kinds of code-analysis rules are built on this .NET Compiler Platform SDK. This note takes a small piece of code from its syntax tree all the way to a custom analyzer and a source generator.

Background: [Chapter 21 C# 1.0–6](../../03-whats-new/21-csharp-versions-1-to-6/README.md) (C# 6 and open-sourcing Roslyn), [Chapter 30: Reflection and attributes](../../07-advanced-topics/30-reflection-and-attributes/README.md), [Chapter 33: Expression trees](../../07-advanced-topics/33-expression-trees/README.md).

### At a glance

- Roslyn exposes its APIs in layers that follow the compiler pipeline: syntax trees (parsing), compilations and semantic models (binding), output (Emit), plus Workspaces for whole solutions
- A syntax tree is immutable and keeps every character of the source text, including whitespace and comments; it only describes what the code "looks like"
- A `Compilation` combines syntax trees, referenced assemblies and compiler options; only the `SemanticModel` you get from it knows what each name "actually refers to"
- An analyzer derives from `DiagnosticAnalyzer`, inspects code during compilation and reports diagnostics; it's usually packaged with code fixes in one project
- A source generator adds new code to the compilation at compile time; it can only add, never modify existing code, and new generators use `IIncrementalGenerator`
- Analyzers and generators you actually ship belong in a separate project targeting `netstandard2.0`; for demonstration, this note runs them directly inside a console app
- The package you need is `Microsoft.CodeAnalysis.CSharp`

### Concepts

**Analogy:** the compiler is a translation agency. The syntax tree is a breakdown of the manuscript into subjects, verbs and objects, sentence by sentence, looking only at grammar. The semantic model is the annotation added after checking the dictionary, so it knows who every "it" refers to. An analyzer is a proofreader who sticks a note on any poor phrasing. A source generator is an assistant who adds an appendix based on the manuscript before it goes to print, but never changes the manuscript itself.

#### Syntax trees: what the code looks like

Section 1 of the example parses a piece of text into a syntax tree with `CSharpSyntaxTree.ParseText`, finds every class with `DescendantNodes().OfType<ClassDeclarationSyntax>()`, and uses a `switch` expression (the type patterns from [Chapter 4](../../01-get-started/04-conditionals/README.md)) to tell properties from methods.

The official docs describe three properties of syntax trees:

- **Full fidelity**: the tree keeps every token of the source text, including whitespace, comments and preprocessor directives (called trivia), so you can reproduce the exact source from the tree.
- **Immutable**: once created, a tree never changes. "Changing" code means producing a new tree.
- **A full tree even with syntax errors**: the parser fills in missing tokens or skips what it can't understand, so an IDE can keep analyzing while you're halfway through typing.

A syntax tree only knows structure. Seeing `var tea`, it doesn't know what type `tea` is; seeing `tea.PriceWithTax()`, it doesn't know which method is being called.

#### Compilations and semantic models: what names actually refer to

`CSharpCompilation.Create` puts the syntax trees, referenced assemblies and compiler options together into one "compilation". The example uses `TRUSTED_PLATFORM_ASSEMBLIES` to reference every assembly of the current runtime, so that types like `string` and `decimal` can be resolved.

Once you get a `SemanticModel` from the compilation, you can ask semantic questions:

- `GetDeclaredSymbol` returns the symbol for a declaration. Section 2 of the example uses it to learn that the actual type of `var tea` is `Shop.Product`.
- `GetSymbolInfo` returns the symbol an expression refers to. `tea.PriceWithTax()` calls `Product.PriceWithTax`, which returns `decimal`.

A symbol represents every element declared in a program: namespaces, types, methods, properties, fields, parameters and local variables each have one. This is similar to reflection in [Chapter 30](../../07-advanced-topics/30-reflection-and-attributes/README.md); the difference is that reflection queries already-compiled assemblies at run time, while the semantic model analyzes a program that is still source code, at compile time.

#### Diagnostics: the compiler's errors and warnings

Section 3 of the example gets the compiler's own diagnostics with `compilation.GetDiagnostics()`. The source's `int n = 0;` assigns a value that is never used, so the compiler reports warning CS0219 on line 16. The red and green squiggles in an IDE are these diagnostics.

#### Analyzers: custom rules

An analyzer lets you add rules the compiler doesn't have. The example's `ShortNameAnalyzer`:

- Derives from `DiagnosticAnalyzer` and is marked `[DiagnosticAnalyzer(LanguageNames.CSharp)]`.
- Defines its rule with a `DiagnosticDescriptor`: the ID `DEMO001`, a message format and a severity.
- Registers in `Initialize` with `RegisterSyntaxNodeAction`, checking the name length of every local variable declaration it sees.

Section 4 of the example runs it with `compilation.WithAnalyzers`, and it catches `n`, whose name is only 1 character long. The official docs explain that analyzers use static analysis only and never run the code, and that they're usually packaged in one project together with "code fixes" that offer a one-click fix in the IDE.

#### Source generators: generating code at compile time

A source generator reads the contents of the whole compilation at compile time and then adds new source code to it. By design it is "additive only": it can produce new files, but it can't modify code the user wrote.

The example's `ClassListGenerator` implements `IIncrementalGenerator`:

- In `CreateSyntaxProvider`, the `predicate` picks out every class declaration and the `transform` extracts the class name.
- `Collect()` gathers all the names into one array.
- `RegisterSourceOutput` uses that array to produce `ClassList.g.cs` with `AddSource`.

An incremental generator splits generation into a chain of steps and caches results between them, so steps whose input hasn't changed don't run again. That keeps the IDE fast even though it has to regenerate on every keystroke, and it is why incremental generators replaced the first-version `ISourceGenerator`.

Section 5 of the example runs the generator with `CSharpGeneratorDriver` and prints the generated code. Section 6 emits the compilation, now including the generated file, into an assembly, loads it, calls `Store.Run()` through reflection, and reads the generated constant `Product, Store`.

#### Where analyzers and generators go in a real project

To show the whole flow inside one console app, this note runs the analyzer and generator directly with `WithAnalyzers` and `CSharpGeneratorDriver`. Doing that triggers three reminders, RS1036, RS1041 and RS2008, so the example turns them off with `#pragma warning disable` and a comment. When you actually ship them:

- Put analyzers and generators in a separate class library targeting `netstandard2.0`. The RS1041 rule explains that compiler extensions should only be declared in assemblies targeting `netstandard2.0`, because more specific target frameworks are only available in some compilation scenarios and the feature may behave unpredictably.
- The projects that use them reference that class library, or install it as a NuGet package, and the compiler loads and runs it on every build.
- To see what the syntax tree of a piece of code looks like, use the Syntax Visualizer in Visual Studio.

### Example code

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

// 6. 輸出成組件、載入並執行（用第 30 章的反射呼叫）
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

The output, in order:

- **Section 1**: `類別 Product：屬性 Name、屬性 Price、方法 PriceWithTax` and `類別 Store：方法 Run`.
- **Section 2**: `var tea 的實際型別：Shop.Product`; `tea.PriceWithTax() 呼叫的是 Product.PriceWithTax，回傳 decimal`.
- **Section 3**: `編譯器：CS0219，第 16 行`.
- **Section 4**: `分析器：DEMO001 區域變數 'n' 只有 1 個字元，請取有意義的名字`.
- **Section 5**: the generated `ClassList.g.cs`, which contains `public const string Names = "Product, Store";`.
- **Section 6**: `編譯成功嗎？True`, `執行 Store.Run()：紅茶 含稅 36.75 元` and `產生器產生的常數：Product, Store`.

### Common mistakes

- **Drawing conclusions from the syntax tree alone**: the syntax tree knows nothing about types or symbols. `var`, overloaded methods and extension methods all need the semantic model to tell them apart.
- **Expecting to modify a syntax tree**: syntax trees are immutable. Methods such as `ReplaceNode` and `WithXxx` return a new tree and leave the original unchanged.
- **Creating a `Compilation` without references**: without the runtime's assemblies even `object` and `string` have no definition, the diagnostics are full of CS0518 (predefined type not defined), and types from the semantic model come back as `TypeKind.Error`.
- **Trying to modify user code with a source generator**: generators can only add. The usual approach is to have the user declare the class `partial`, and the generator produces another part of the same class.
- **Writing a new generator with `ISourceGenerator`**: first-version generators have no caching between steps and rerun completely whenever the input changes, which can slow down the IDE on a large project. Use `IIncrementalGenerator`, which replaced it.
- **Targeting `net11.0` for an analyzer or generator**: the RS1041 rule explains that target frameworks more specific than `netstandard2.0` are only available in some compilation scenarios, and the feature may behave unpredictably. Target `netstandard2.0`.

### Sources and further reading

- [Microsoft Learn: The .NET Compiler Platform SDK (Roslyn APIs)](https://learn.microsoft.com/dotnet/csharp/roslyn-sdk/) (the main source for this note, including analyzers and source generators)
- [Microsoft Learn: Understand the .NET Compiler Platform SDK model](https://learn.microsoft.com/dotnet/csharp/roslyn-sdk/compiler-api-model)
- [Microsoft Learn: Work with syntax](https://learn.microsoft.com/dotnet/csharp/roslyn-sdk/work-with-syntax) (full fidelity, immutability, syntax errors)
- [Microsoft Learn: Work with semantics](https://learn.microsoft.com/dotnet/csharp/roslyn-sdk/work-with-semantics) (compilations, symbols, semantic models)
- [Microsoft Learn: Get started with syntax analysis](https://learn.microsoft.com/dotnet/csharp/roslyn-sdk/get-started/syntax-analysis)
- [Microsoft Learn: Get started with semantic analysis](https://learn.microsoft.com/dotnet/csharp/roslyn-sdk/get-started/semantic-analysis)
- [Microsoft Learn: Write your first analyzer and code fix](https://learn.microsoft.com/dotnet/csharp/roslyn-sdk/tutorials/how-to-write-csharp-analyzer-code-fix)
- [Microsoft Learn: Explore code with the Roslyn syntax visualizer](https://learn.microsoft.com/dotnet/csharp/roslyn-sdk/syntax-visualizer)
- [Microsoft Learn: Overview of .NET source code analysis](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/overview)
- [dotnet/roslyn: Incremental Generators](https://github.com/dotnet/roslyn/blob/main/docs/features/incremental-generators.md) (incremental generators replace the first version; caching between steps)
- [dotnet/roslyn: Source Generators Cookbook](https://github.com/dotnet/roslyn/blob/main/docs/features/incremental-generators.cookbook.md) (generators can add code but may not modify user code)
- [dotnet/roslyn: RS1041 rule](https://github.com/dotnet/roslyn/blob/main/docs/roslyn-analyzers/rules/RS1041.md) (compiler extensions target `netstandard2.0`)
- [dotnet/roslyn GitHub repository](https://github.com/dotnet/roslyn)

All links were opened and checked on 2026-12-21. CS0518 and `TypeKind.Error` were confirmed by running a scratch project outside the repository. The example uses `Microsoft.CodeAnalysis.CSharp` version 5.13.0, the latest stable release on NuGet when checked on 2026-12-21.

### Run the example

This folder is a runnable console project; the example code is in [`Program.cs`](Program.cs). Unlike the other examples, its project file references the `Microsoft.CodeAnalysis.CSharp` package, so the first run downloads it.

```
cd 08-roslyn-sdk/53-roslyn-sdk
dotnet run
```

---

[← Previous](../../07-advanced-topics/52-publishing-and-deployment/README.md) ｜ [Contents](../../README.md)
