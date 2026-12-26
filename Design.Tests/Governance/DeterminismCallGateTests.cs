using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Design.Tests.Governance;

// The gate for determinism rules 1, 3, 4 and 5 in CLAUDE.md. Finding T2 of the
// codebase review of 2026-09-23: no gate scanned for the calls that the rules
// forbid, and the rules review of 2026-09-25 made it finding F20. Rules 2 and 6
// need judgement and stay as text.
//
// Rule 1 forbids a transcendental function in code that writes to the log.
// Rule 3 forbids Math.FusedMultiplyAdd. Rule 4 forbids the five functions
// whose guarantee covers one process only. Rule 5 forbids a 32-bit x86
// runtime identifier. The names below are the rule; CLAUDE.md gives the
// reason for each one.
//
// The gate compiles the sources of the log path with the C# compiler (Roslyn),
// with no build and no run, and binds each name of the list below. A name that
// binds to a method of the framework (a namespace System, System.Numerics or
// System.Runtime.Intrinsics) is an offence, whatever its form: Math.Sin,
// Double.Sin, an alias of System.Math, a method group, a static import or a
// generic method of an interface of System.Numerics. A name of the list that
// does not bind to a symbol is also an offence, because the gate cannot see what
// it calls. Until TASK-0066 the gate matched a call as text, and eight forms
// that compile passed it (finding T45 of the codebase review of 2026-10-12). It
// still refuses a static import of System.Math as text (codebase review of
// 2026-09-30, finding T4).
//
// Finding T49 of the codebase review of 2026-10-13 showed five more forms that
// compile and passed the gate: code that a preprocessor condition hid, a file in
// a folder obj/ below the root of a project, a Compile item from outside the
// project, a creator of System.Numerics that calls a transcendental function, and
// reflection on Math. Since TASK-0073 the gate refuses each one.
//
// ADR-0811 (row S7.10): work that starts in parallel is an offence, except in the file that keeps each result by the number of its run, in the file of the
// fronts of the strength calculation, whose sums have one order, in the two files that start one worker beside the document, and in the file that waits before it
// writes an asset again. ADR-0822: and in the file that gives a long walk a new stack, where the caller waits. A sum in a parallel loop has
// other last digits in each run.
public class DeterminismCallGateTests
{
    // The projects whose code writes to the log or computes what the log
    // records. The render side is presentation and may use an angle.
    private static readonly string[] LogPathProjects =
        ["Design.Contracts", "Design.Core", "Design.Electric", "Design.Geometry.Manifold", "Design.Kernel", "Design.Making", "Design.Mechanics", "Design.Values"];

    private const string LibraryReader = "Design.Values/Library/SheetLibrary.cs";

    // The files that may start work in parallel, each with the one thing that it uses (ADR-0811).
    private static readonly HashSet<(string Path, string Uses)> ParallelStarts =
    [
        ("Design.Mechanics/ParallelRuns.cs", "System.Threading.Tasks.Parallel"),
        ("Design.Mechanics/Solid/Front.cs", "System.Threading.Tasks.Task.Factory"),
        ("Design.Mechanics/Solid/Front.cs", "System.Threading.Tasks.TaskFactory"),
        ("Design.Core/Analysis/CalculationRunner.cs", "System.Threading.Thread"),
        ("Design.Core/Assets/AssetStore.cs", "System.Threading.Tasks.Task.Delay"),
        ("Design.Core/Features/DeepWalk.cs", "System.Threading.Thread"),
        ("Design.Core/Proposing/Proposals.Preview.cs", "System.Threading.Tasks.Task.Run"),
    ];

    // The types and the methods of the framework that start work beside the present one, or that continue it on another thread. A generic type has its name with no argument.
    private static readonly HashSet<string> StartersOfWork = new(StringComparer.Ordinal)
    {
        "System.Threading.Tasks.Parallel", "System.Linq.ParallelEnumerable", "System.Threading.Thread", "System.Threading.ThreadPool", "System.Threading.Timer",
        "System.Threading.PeriodicTimer", "System.Timers.Timer", "System.Threading.Tasks.TaskFactory", "System.Threading.Tasks.Task.Run", "System.Threading.Tasks.Task.Start",
        "System.Threading.Tasks.Task.ContinueWith", "System.Threading.Tasks.Task.Factory", "System.ComponentModel.BackgroundWorker",
        "System.Threading.Tasks.Task.Yield", "System.Threading.Tasks.Task.Delay", "System.Threading.Tasks.TaskScheduler", "System.Progress", "System.Threading.SynchronizationContext",
        "System.Threading.CancellationToken.Register", "System.Threading.CancellationToken.UnsafeRegister",
    };

    // Rule 1: each transcendental function, and each function whose result is an
    // estimate or is not one correctly rounded result. Rule 3: FusedMultiplyAdd.
    // Rule 4: the five functions whose guarantee covers one process only.
    private static readonly HashSet<string> ForbiddenMethods = new(StringComparer.Ordinal)
    {
        "Sin", "Cos", "Tan", "Asin", "Acos", "Atan", "Atan2", "Sinh", "Cosh", "Tanh", "Asinh", "Acosh",
        "Atanh", "SinCos", "SinPi", "CosPi", "TanPi", "AsinPi", "AcosPi", "AtanPi", "Atan2Pi", "SinCosPi",
        "Exp", "Exp2", "Exp10", "ExpM1", "Exp2M1", "Exp10M1", "Log", "Log2", "Log10", "LogP1", "Log2P1",
        "Log10P1", "Pow", "Cbrt", "Hypot", "RootN", "ReciprocalEstimate", "ReciprocalSqrtEstimate",
        "FusedMultiplyAdd",
        "MultiplyAddEstimate", "MinNative", "MaxNative", "ShuffleNative", "ConvertToIntegerNative",

        // The members of System.Numerics that call a transcendental function
        // inside the framework (T49).
        "CreateRotation", "CreateRotationX", "CreateRotationY", "CreateRotationZ", "CreateFromAxisAngle",
        "CreateFromYawPitchRoll", "CreateSkew", "CreatePerspectiveFieldOfView",
        "CreatePerspectiveFieldOfViewLeftHanded", "Slerp", "FromPolarCoordinates", "Phase",

        // Reflection, which calls a method that the source does not name (T49).
        "GetMethod", "GetMethods", "GetMember", "GetMembers", "FindMembers", "GetRuntimeMethod",
        "GetRuntimeMethods", "GetDeclaredMethod", "GetDeclaredMethods", "InvokeMember", "CreateDelegate",
        "GetMethodFromHandle", "Call",
    };

    private static readonly Regex StaticImport = new(
        @"\busing\s+static\s+(global::)?System\.(Math|MathF)\s*;", RegexOptions.Compiled);

    private static readonly Regex BlockComment = new(@"/\*[\s\S]*?\*/", RegexOptions.Compiled);

    private static readonly Regex LineComment = new(@"//[^\n]*", RegexOptions.Compiled);

    private static readonly Regex RuntimeIdentifier = new(
        @"<RuntimeIdentifiers?(\s[^>]*)?>(?<value>[^<]*)</RuntimeIdentifiers?>", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    [Fact]
    public void No_Source_In_The_Log_Path_Calls_A_Function_That_The_Determinism_Rules_Forbid()
    {
        var sources = new List<(string Path, string Source)>();

        foreach (var project in LogPathProjects)
        {
            var directory = RepositoryFiles.Path(project);
            Assert.True(Directory.Exists(directory), $"{project} was not found.");

            foreach (var file in Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories))
            {
                var relative = RepositoryFiles.Relative(file);
                if (IsCompiled(project, relative))
                    sources.Add((relative, File.ReadAllText(file)));
            }
        }

        var offences = CallOffences(sources);

        Assert.True(
            offences.Count == 0,
            "CLAUDE.md, section \"Determinism rules\": a replay must give the same result on each "
            + "platform, and these functions do not. Use +, -, *, / and sqrt, or record the number "
            + "that the client computed. Offences:\n  " + string.Join("\n  ", offences));
    }

    // The forms of finding T49 that a source holds. Each one passed the gate of
    // main and must be an offence (TASK-0073).
    [Theory]
    [InlineData("internal static class H\n{\n#if NET\n    internal static double F(double x) => Math.Sin(x);\n#endif\n}\n", "Probe.cs:4 holds code that a preprocessor condition hides")]
    [InlineData("using System.Numerics;\ninternal static class C { internal static Matrix4x4 R() => Matrix4x4.CreateRotationZ(1f); }", "calls System.Numerics.Matrix4x4.CreateRotationZ")]
    [InlineData("using System.Numerics;\ninternal static class C { internal static Complex P() => Complex.FromPolarCoordinates(1, 2); }", "calls System.Numerics.Complex.FromPolarCoordinates")]
    [InlineData("using System.Numerics;\ninternal static class C { internal static double A() => new Complex(1, 1).Phase; }", "calls System.Numerics.Complex.Phase")]
    [InlineData("internal static class R { internal static object? S() => typeof(Math).GetMethod(\"Sin\")!.Invoke(null, [1.0]); }", "calls System.Type.GetMethod")]
    // The six forms of finding T57 of the codebase review of 2026-10-17 (TASK-0078).
    [InlineData("using System.Runtime.Intrinsics;\nusing System.Runtime.Intrinsics.X86;\ninternal static class I { internal static Vector128<float> S(Vector128<float> v) => Sse.ReciprocalSqrt(v); }", "an intrinsic of one platform")]
    [InlineData("using System.Runtime.Intrinsics;\nusing System.Runtime.Intrinsics.X86;\ninternal static class I { internal static Vector128<float> F(Vector128<float> a) => Fma.MultiplyAdd(a, a, a); }", "an intrinsic of one platform")]
    [InlineData("using System.Runtime.Intrinsics;\ninternal static class I { internal static Vector128<int> C(Vector128<float> v) => Vector128.ConvertToInt32Native(v); }", "whose result can differ between processes")]
    [InlineData("internal static class I { internal static double C(double x) => double.ClampNative(x, 0, 1); }", "whose result can differ between processes")]
    [InlineData("using System.Reflection;\ninternal static class R { internal static object? S() => typeof(Math).GetTypeInfo().DeclaredMethods.First(m => m.Name == \"Sin\").Invoke(null, [1.0]); }", "which is reflection")]
    [InlineData("using System.Runtime.InteropServices;\ninternal static class N { [DllImport(\"libm\", EntryPoint = \"sin\")] internal static extern double Sine(double x); }", "imports native code outside the Manifold binding")]
    [InlineData("using System.Linq.Expressions;\ninternal static class R { internal static Expression E() => Expression.Call(typeof(Math), \"Cos\", null, Expression.Constant(1.0)); }", "calls System.Linq.Expressions.Expression.Call")]
    public void Each_Form_Of_Finding_T49_In_A_Source_Is_An_Offence(string source, string expected)
    {
        var offences = CallOffences([("Probe.cs", source)]);

        Assert.True(
            offences.Any(o => o.Contains(expected, StringComparison.Ordinal)),
            $"Expected an offence with '{expected}'. Offences:\n  " + string.Join("\n  ", offences));
    }

    // MSBuild leaves out the folders obj/ and bin/ at the root of the project
    // only. Until TASK-0073 the gate skipped such a folder at each depth, and a
    // file Geometry/obj/Trig.cs compiled with no check (T49).
    [Fact]
    public void A_Folder_Obj_Below_The_Root_Of_A_Project_Is_Read()
    {
        Assert.True(IsCompiled("Design.Core", "Design.Core/Geometry/obj/Trig.cs"));
        Assert.True(IsCompiled("Design.Core", "Design.Core/Geometry/bin/Trig.cs"));
        Assert.False(IsCompiled("Design.Core", "Design.Core/obj/Debug/Design.Core.AssemblyInfo.cs"));
        Assert.False(IsCompiled("Design.Core", "Design.Core/bin/Trig.cs"));
    }

    // Each way to start work in parallel is an offence in each file with no permission, and a file with a permission has it for one way only (ADR-0811).
    [Theory]
    [InlineData("Design.Mechanics/ParallelRuns.cs", "Parallel.For(0, 9, i => F())", null)]
    [InlineData("Design.Core/Analysis/CalculationRunner.cs", "new Thread(F)", null)]
    [InlineData("Design.Core/Proposing/Proposals.Preview.cs", "Task.Run(F)", null)]
    [InlineData("Design.Core/Features/DeepWalk.cs", "new Thread(F)", null)]
    [InlineData("Design.Core/Features/DeepWalk.cs", "Task.Run(F)", "System.Threading.Tasks.Task.Run")]
    [InlineData("Design.Mechanics/Ground/GroundRun.cs", "Parallel.For(0, 9, i => F())", "System.Threading.Tasks.Parallel")]
    [InlineData("Design.Mechanics/ParallelRuns.cs", "Task.Run(F)", "System.Threading.Tasks.Task.Run")]
    [InlineData("Design.Mechanics/ParallelRuns.cs", "new[] { 0.1 }.AsParallel().Sum()", "System.Linq.ParallelEnumerable")]
    [InlineData("Design.Core/Other.cs", "new Thread(F)", "System.Threading.Thread")]
    [InlineData("Design.Core/Other.cs", "ThreadPool.QueueUserWorkItem(_ => F())", "System.Threading.ThreadPool")]
    [InlineData("Design.Core/Other.cs", "Task.Factory.StartNew(F)", "System.Threading.Tasks.Task")]
    [InlineData("Design.Core/Other.cs", "Task.CompletedTask.ContinueWith(_ => F())", "System.Threading.Tasks.Task.ContinueWith")]
    [InlineData("Design.Core/Other.cs", "System.Threading.Tasks.Parallel.ForEach(new[] { 1 }, i => F())", "System.Threading.Tasks.Parallel")]
    [InlineData("Design.Core/Assets/AssetStore.cs", "Task.Delay(1)", null)]
    [InlineData("Design.Core/Other.cs", "Task.Delay(1)", "System.Threading.Tasks.Task.Delay")]
    [InlineData("Design.Core/Other.cs", "Task.FromResult(1).ContinueWith(_ => F())", "System.Threading.Tasks.Task.ContinueWith")]
    [InlineData("Design.Core/Other.cs", "Task<int>.Factory.StartNew(() => 1)", "System.Threading.Tasks.Task.Factory")]
    [InlineData("Design.Core/Other.cs", "Task.Yield()", "System.Threading.Tasks.Task.Yield")]
    [InlineData("Design.Core/Other.cs", "new Progress<int>(_ => F())", "System.Progress")]
    [InlineData("Design.Core/Other.cs", "new CancellationTokenSource(1).Token.Register(F)", "System.Threading.CancellationToken.Register")]
    [InlineData("Design.Core/Other.cs", "((Func<object?>)(() => { new SynchronizationContext().Post(_ => F(), null); return null; }))()", "System.Threading.SynchronizationContext")]
    public void Work_In_Parallel_Starts_In_Its_Own_Files_Only(string path, string call, string? expected)
    {
        var offences = CallOffences([(path, $"internal static class L {{ private static void F() {{ }} internal static object? G() => {call}; }}")]);

        if (expected is null)
            Assert.Empty(offences);
        else
            Assert.True(offences.Any(o => o.Contains($"uses {expected}", StringComparison.Ordinal) && o.Contains("ADR-0811", StringComparison.Ordinal)), "Offences:\n  " + string.Join("\n  ", offences));
    }

    // The one exception for reflection (row B5.4, TASK-1207): the library reads an embedded file. The same call in another file, and each other
    // use of reflection in the file of the library, stay offences.
    [Theory]
    [InlineData(LibraryReader, "GetManifestResourceStream(\"a\")", null)]
    [InlineData("Design.Values/Library/Other.cs", "GetManifestResourceStream(\"a\")", "Assembly.GetManifestResourceStream, which is reflection")]
    [InlineData("Design.Core/Library/SheetLibrary.cs", "GetManifestResourceStream(\"a\")", "Assembly.GetManifestResourceStream, which is reflection")]
    [InlineData(LibraryReader, "GetManifestResourceNames()", "Assembly.GetManifestResourceNames, which is reflection")]
    [InlineData(LibraryReader, "CreateInstance(\"System.Math\")", "Assembly.CreateInstance, which is reflection")]
    [InlineData(LibraryReader, "EntryPoint", "Assembly.EntryPoint, which is reflection")]
    [InlineData(LibraryReader, "GetType(\"System.Math\")!.GetMethod(\"Sin\")", "calls System.Type.GetMethod")]
    [InlineData(LibraryReader, "GetHashCode() + Math.Sin(1)", "calls System.Math.Sin")]
    public void Only_The_Library_Reads_An_Embedded_File(string path, string call, string? expected)
    {
        var offences = CallOffences([(path, $"internal static class L {{ internal static object? F() => typeof(L).Assembly.{call}; }}")]);

        if (expected is null)
            Assert.Empty(offences);
        else
            Assert.True(offences.Any(o => o.Contains(expected, StringComparison.Ordinal)), $"Expected an offence with '{expected}'. Offences:\n  " + string.Join("\n  ", offences));
    }

    private static bool IsCompiled(string project, string relative)
        => !relative.StartsWith($"{project}/obj/", StringComparison.Ordinal)
        && !relative.StartsWith($"{project}/bin/", StringComparison.Ordinal);

    // Each offence of the sources: a static import of Math, code that a
    // preprocessor condition hides, and a name of the list that binds to a member
    // of the framework or binds to nothing.
    private static List<string> CallOffences(IEnumerable<(string Path, string Source)> sources)
    {
        var offences = new List<string>();
        var trees = new List<SyntaxTree>();
        var options = new CSharpParseOptions(LanguageVersion.Preview);

        foreach (var (relative, source) in sources)
        {
            var tree = CSharpSyntaxTree.ParseText(source, options, path: relative);
            trees.Add(tree);

            // The gate parses with no preprocessor symbol, and the build defines
            // several. Code that a condition leaves out of the parse is code that
            // the gate cannot read; until TASK-0073 a call inside #if NET passed
            // (T49).
            foreach (var hidden in tree.GetRoot().DescendantTrivia().Where(t => t.IsKind(SyntaxKind.DisabledTextTrivia)))
                offences.Add($"{relative}:{tree.GetLineSpan(hidden.Span).StartLinePosition.Line + 1} holds code that a preprocessor condition hides from the gate");

            var text = WithoutComments(source.Replace("\r", string.Empty));
            foreach (Match match in StaticImport.Matches(text))
                offences.Add($"{relative}:{LineOf(text, match.Index)} imports System.{match.Groups[2].Value} statically");
        }

        // The global usings that the SDK writes for a project with
        // ImplicitUsings, which each project of the log path enables. Without
        // them, Math and Double do not bind.
        trees.Add(CSharpSyntaxTree.ParseText(
            "global using System; global using System.Collections.Generic; global using System.IO; "
            + "global using System.Linq; global using System.Net.Http; global using System.Threading; "
            + "global using System.Threading.Tasks;",
            options,
            path: "ImplicitUsings.g.cs"));

        // One compilation of the three projects, with the assemblies of the
        // framework that runs the gate. It does not need to succeed: an error, for
        // example a method that a source generator completes, does not stop the
        // binding of the other names.
        var compilation = CSharpCompilation.Create(
            "LogPath",
            trees,
            FrameworkReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));

        foreach (var tree in trees)
        {
            var model = compilation.GetSemanticModel(tree);
            var binding = tree.FilePath.StartsWith("Design.Geometry.Manifold/", StringComparison.Ordinal);
            foreach (var name in tree.GetRoot().DescendantNodes().OfType<SimpleNameSyntax>())
            {
                var text = name.Identifier.ValueText;
                var info = model.GetSymbolInfo(name);
                ISymbol[] symbols = info.Symbol is { } symbol ? [symbol] : [.. info.CandidateSymbols];
                var line = tree.GetLineSpan(name.Span).StartLinePosition.Line + 1;

                if (ForbiddenMethods.Contains(text))
                {
                    if (symbols.Length == 0)
                        offences.Add($"{tree.FilePath}:{line} names {text}, which the gate cannot bind");
                    else if (symbols.Where(s => s is IMethodSymbol or IPropertySymbol).FirstOrDefault(IsFrameworkMember) is { } member)
                        offences.Add($"{tree.FilePath}:{line} calls {member.ContainingType.ToDisplayString()}.{member.Name}");
                    continue;
                }

                // Since TASK-0078 the gate also binds each other name (finding T57 of the
                // codebase review of 2026-10-17): a member of the framework whose name
                // ends in Native gives a result that can differ between processes, an
                // intrinsic of one platform gives a result of that platform, reflection
                // calls a method that the source does not name, and a native import
                // calls code that the gate cannot read. The Manifold binding of the log
                // path imports its library by design (ADR-0014), so the last rule leaves
                // it out.
                if (symbols.FirstOrDefault(s => s is IMethodSymbol or IPropertySymbol or IFieldSymbol or INamedTypeSymbol && IsFrameworkMember(s)) is not { } used)
                    continue;

                var space = used.ContainingNamespace?.ToDisplayString() ?? string.Empty;
                var owner = used is INamedTypeSymbol type ? type.ToDisplayString() : $"{used.ContainingType?.ToDisplayString()}.{used.Name}";
                var plain = $"{space}.{(used as INamedTypeSymbol ?? used.ContainingType)?.Name}";
                var starter = StartersOfWork.Contains(plain) ? plain : StartersOfWork.Contains($"{plain}.{used.Name}") ? $"{plain}.{used.Name}" : null;
                if (starter is not null && !ParallelStarts.Contains((tree.FilePath, starter)))
                    offences.Add($"{tree.FilePath}:{line} uses {starter}, which starts work in parallel outside its own files (ADR-0811)");
                else if (text.EndsWith("Native", StringComparison.Ordinal) && used is IMethodSymbol or IPropertySymbol)
                    offences.Add($"{tree.FilePath}:{line} calls {owner}, whose result can differ between processes");
                else if (PlatformIntrinsics.Any(prefix => space == prefix || space.StartsWith(prefix + ".", StringComparison.Ordinal)))
                    offences.Add($"{tree.FilePath}:{line} uses {owner}, an intrinsic of one platform");
                // The library of the data sheets reads its embedded files (ADR-0604 item 9). This one method gives bytes and calls no code, so
                // it is permitted in this one file.
                else if (tree.FilePath == LibraryReader && used is IMethodSymbol && owner == "System.Reflection.Assembly.GetManifestResourceStream")
                    continue;
                // The name of a type or of a member calls no code, so it stays permitted.
                else if ((space == "System.Reflection" || space.StartsWith("System.Reflection.", StringComparison.Ordinal))
                    && used is not IPropertySymbol { Name: "Name" or "FullName" or "Namespace" })
                    offences.Add($"{tree.FilePath}:{line} uses {owner}, which is reflection");
                else if (!binding && used is INamedTypeSymbol { Name: "DllImportAttribute" or "LibraryImportAttribute" or "NativeLibrary" } or IMethodSymbol { ContainingType.Name: "DllImportAttribute" or "LibraryImportAttribute" or "NativeLibrary" } or IPropertySymbol { ContainingType.Name: "NativeLibrary" })
                    offences.Add($"{tree.FilePath}:{line} uses {owner}, which imports native code outside the Manifold binding");
            }
        }

        return offences;
    }

    // A Compile item adds a source that the gate does not read, and an Analyzer
    // item adds a source generator whose output the gate does not see. Each file
    // that MSBuild reads for a project of the log path must hold neither. Until
    // TASK-0073 a Compile Include of a file outside the project passed (T49).
    [Fact]
    public void No_File_That_MsBuild_Reads_For_The_Log_Path_Adds_A_Source()
    {
        var offences = new List<string>();

        foreach (var project in LogPathProjects)
        {
            var projectFile = RepositoryFiles.Path(project, $"{project}.csproj");
            Assert.True(File.Exists(projectFile), $"{project}.csproj was not found.");

            foreach (var file in DependencyDirectionGateTests.FilesThatMsBuildReads(projectFile))
                offences.AddRange(SourceItemOffences(RepositoryFiles.Relative(file), XDocument.Load(file)));
        }

        Assert.True(
            offences.Count == 0,
            "CLAUDE.md, section \"Determinism rules\": the gate reads the files *.cs in the folder of each "
            + "project of the log path, and nothing else. Put the source in that folder. Offences:\n  "
            + string.Join("\n  ", offences));
    }

    // The form of finding T49 that a project file holds (TASK-0073).
    [Theory]
    [InlineData("<Project><ItemGroup><Compile Include=\"..\\docs\\Outside.cs\" /></ItemGroup></Project>", "adds the item Compile")]
    [InlineData("<Project><ItemGroup><Analyzer Include=\"..\\docs\\Generator.dll\" /></ItemGroup></Project>", "adds the item Analyzer")]
    [InlineData("<Project><Target Name=\"T\"><CreateItem Include=\"x.cs\"><Output TaskParameter=\"Include\" ItemName=\"Compile\" /></CreateItem></Target></Project>", "makes Compile items")]
    // Finding T55 of the codebase review of 2026-10-17: the same forms in lower case (TASK-0078).
    [InlineData("<Project><itemgroup><compile include=\"..\\docs\\Outside.cs\" /></itemgroup></Project>", "adds the item compile")]
    [InlineData("<Project><Target Name=\"T\"><CreateItem Include=\"x.cs\"><output TaskParameter=\"Include\" itemname=\"compile\" /></CreateItem></Target></Project>", "makes compile items")]
    public void Each_Form_Of_Finding_T49_In_A_Project_File_Is_An_Offence(string project, string expected)
    {
        var offences = SourceItemOffences("Probe.csproj", XDocument.Parse(project));

        Assert.True(
            offences.Any(o => o.Contains(expected, StringComparison.Ordinal)),
            $"Expected an offence with '{expected}'. Offences:\n  " + string.Join("\n  ", offences));
    }

    private static IEnumerable<string> SourceItemOffences(string relative, XDocument document)
    {
        foreach (var element in document.Descendants())
        {
            // With no regard to case, as MSBuild reads names (finding T55, TASK-0078).
            var name = element.Name.LocalName;
            var include = DependencyDirectionGateTests.Value(element, "Include");
            var itemName = DependencyDirectionGateTests.Value(element, "ItemName");
            if ((DependencyDirectionGateTests.Is(element, "Compile") || DependencyDirectionGateTests.Is(element, "Analyzer")) && include is not null)
                yield return $"{relative} adds the item {name} {include}";
            else if (DependencyDirectionGateTests.Is(element, "Output")
                && (string.Equals(itemName, "Compile", StringComparison.OrdinalIgnoreCase) || string.Equals(itemName, "Analyzer", StringComparison.OrdinalIgnoreCase)))
                yield return $"{relative} makes {itemName} items in a task";
        }
    }

    [Fact]
    public void No_Project_Ships_A_32_Bit_Runtime_Identifier()
    {
        var offences = RuntimeIdentifierOffences(RepositoryFiles.Root).ToList();

        Assert.True(
            offences.Count == 0,
            "CLAUDE.md, determinism rule 5: do not ship a 32-bit x86 runtime identifier. Offences:\n  "
            + string.Join("\n  ", offences));
    }

    private static IEnumerable<string> RuntimeIdentifierOffences(string root)
    {
        // Each MSBuild file and not each project file only: a Directory.Build.props
        // with the identifier passed until TASK-0047 (codebase review of
        // 2026-10-04, finding T9).
        var files = new[] { "*.csproj", "*.props", "*.targets" }
            .SelectMany(pattern => Directory.EnumerateFiles(root, pattern, SearchOption.AllDirectories));

        foreach (var file in files)
        {
            // Finding T81 of the codebase review of 2026-10-29 (TASK-0107): the check left out
            // bin/ and obj/ at each depth, and Design.Cli imported Build/bin/rid.props with
            // win-x86. MSBuild leaves them out at the root of a project only.
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (DependencyDirectionGateTests.IsOutOfScope(relative, directory => Directory.EnumerateFiles(Path.Combine(root, directory), "*.csproj").Any()))
                continue;

            foreach (Match match in RuntimeIdentifier.Matches(File.ReadAllText(file)))
            {
                foreach (var identifier in match.Groups["value"].Value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (identifier.EndsWith("-x86", StringComparison.OrdinalIgnoreCase))
                        yield return $"{relative} names the runtime identifier {identifier}";
                }
            }
        }
    }

    [Fact]
    public void A_Runtime_Identifier_In_A_Bin_Folder_Below_The_Root_Of_A_Project_Is_An_Offence()
    {
        var root = Directory.CreateTempSubdirectory("runtime-identifier-").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "Design.Cli", "Build", "bin"));
            Directory.CreateDirectory(Path.Combine(root, "Design.Cli", "bin"));
            File.WriteAllText(Path.Combine(root, "Design.Cli", "Design.Cli.csproj"), "<Project />");
            File.WriteAllText(Path.Combine(root, "Design.Cli", "Build", "bin", "rid.props"), "<Project><PropertyGroup><RuntimeIdentifier>win-x86</RuntimeIdentifier></PropertyGroup></Project>");
            File.WriteAllText(Path.Combine(root, "Design.Cli", "bin", "output.props"), "<Project><PropertyGroup><RuntimeIdentifier>win-x86</RuntimeIdentifier></PropertyGroup></Project>");

            Assert.Equal(["Design.Cli/Build/bin/rid.props names the runtime identifier win-x86"], RuntimeIdentifierOffences(root));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    // A member of each namespace of the framework. Until TASK-0073 the list held
    // System, System.Numerics and System.Runtime.Intrinsics; reflection and
    // System.Linq.Expressions are in other namespaces (T49).
    // The namespaces of the intrinsics of one platform (T57, TASK-0078).
    private static readonly string[] PlatformIntrinsics =
        ["System.Runtime.Intrinsics.X86", "System.Runtime.Intrinsics.Arm", "System.Runtime.Intrinsics.Wasm"];

    private static bool IsFrameworkMember(ISymbol member)
    {
        var space = member.ContainingNamespace?.ToDisplayString() ?? string.Empty;
        return space == "System" || space.StartsWith("System.", StringComparison.Ordinal);
    }

    // The assemblies of the framework that runs the gate, from the list of the
    // host. A source of the judged checkout cannot change this list.
    private static IEnumerable<MetadataReference> FrameworkReferences()
        => ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Where(path => Path.GetFileName(path) is var name
                && (name.StartsWith("System.", StringComparison.Ordinal) || name is "mscorlib.dll" or "netstandard.dll"))
            .Select(path => MetadataReference.CreateFromFile(path));

    // Each comment becomes blank, and each line break stays, so that a line
    // number in a report is the line number in the file.
    private static string WithoutComments(string text)
    {
        text = BlockComment.Replace(text, m => new string('\n', m.Value.Count(c => c == '\n')));
        return LineComment.Replace(text, string.Empty);
    }

    private static int LineOf(string text, int index)
        => text.AsSpan(0, index).Count('\n') + 1;
}
