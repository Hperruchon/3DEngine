using System.Text;

namespace Design.Tests.Diagnostics;

[Trait("Systems", "Linux")]
public class DiagnosticsRegistryGateTests
{
    [Fact]
    public void All_Diagnostic_Codes_In_Design_Sources_Are_Registered()
    {
        var repoRoot = DiagnosticsScanner.FindRepoRoot(AppContext.BaseDirectory);
        var registry = DiagnosticsScanner.ParseRegistry(
            File.ReadAllText(Path.Combine(repoRoot, "docs", "diagnostics.md")));

        var sources = DiagnosticsScanner.EnumerateDesignSources(repoRoot)
            .Select(sourcePath => (Path: Path.GetRelativePath(repoRoot, sourcePath).Replace('\\', '/'), Text: File.ReadAllText(sourcePath)))
            .ToList();
        var uses = sources.SelectMany(source => DiagnosticsScanner.ExtractCodes(source.Text).Select(code => (source.Path, Code: code)))
            .Concat(DiagnosticsScanner.ConstantCodes(sources));

        var found = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        foreach (var (path, code) in uses)
        {
            if (!found.TryGetValue(code, out var refs))
            {
                refs = new SortedSet<string>(StringComparer.Ordinal);
                found[code] = refs;
            }
            refs.Add(path);
        }

        var unregistered = found.Where(kv => !registry.Contains(kv.Key)).ToList();
        if (unregistered.Count == 0)
            return;

        var message = new StringBuilder();
        message.AppendLine("Diagnostic code(s) used in source but not registered in docs/diagnostics.md:");
        foreach (var (code, refs) in unregistered)
        {
            message.Append("  ").AppendLine(code);
            foreach (var path in refs)
                message.Append("    ").AppendLine(path);
        }
        message.AppendLine("Add the code to docs/diagnostics.md before merging.");
        Assert.Fail(message.ToString());
    }

    // Finding T143 of the codebase review of 2026-12-13 (TASK-0633, answer 5 B of the owner of 2026-12-20): each value that the
    // compiler sends to a property or a field of type string whose name ends in Code, in an Engine project, is a registered code
    // or a value that comes from one. CodeFlow gives the walk. A code that the program builds, as a severity from an enumeration
    // or an index joined to the rest of a code, holds no constant part, so the test above does not see it.
    [Fact]
    public void Each_Value_That_Becomes_A_Code_Is_A_Registered_Code()
    {
        var repoRoot = DiagnosticsScanner.FindRepoRoot(AppContext.BaseDirectory);
        var registry = DiagnosticsScanner.ParseRegistry(File.ReadAllText(Path.Combine(repoRoot, "docs", "diagnostics.md")));
        var files = DiagnosticsScanner.EnumerateDesignSources(repoRoot)
            .Select(path => (Path: Path.GetRelativePath(repoRoot, path).Replace('\\', '/'), Text: File.ReadAllText(path)))
            .ToList();
        var (findings, values) = CodeFlow.Check(Design.Tests.Governance.ConstantStrings.Models(files), registry.Contains);

        Assert.True(values > 400, $"The walk read {values} values only; it lost its roots.");
        Assert.True(findings.Count == 0,
            "Each value that becomes the code of a diagnostic must be a registered code, or come from one:\n"
            + string.Join("\n", findings.Select(f => $"  {f.Path}:{f.Line}: {f.Reason}: {f.Text}")));
    }

    [Fact]
    public void Registry_Parser_Extracts_All_Seed_Codes()
    {
        var repoRoot = DiagnosticsScanner.FindRepoRoot(AppContext.BaseDirectory);
        var registry = DiagnosticsScanner.ParseRegistry(
            File.ReadAllText(Path.Combine(repoRoot, "docs", "diagnostics.md")));

        Assert.Contains("E-CMD-UNKNOWN", registry);
        Assert.Contains("E-CMD-VERSION-STALE", registry);
        Assert.Contains("E-CMD-BUS-BUSY", registry);
        Assert.Contains("E-QRY-UNKNOWN", registry);
    }

    [Fact]
    public void Scanner_Extracts_Code_From_Sample_Source()
    {
        const string sample = """
            namespace Sample;
            public static class Codes { public const string X = "E-FOO-BAR"; }
            """;

        var codes = DiagnosticsScanner.ExtractCodes(sample).ToList();
        Assert.Contains("E-FOO-BAR", codes);
    }

    [Theory]
    [InlineData("E-foo-bar")]
    [InlineData("EE-CMD-XX")]
    [InlineData("E--CMD-XX")]
    [InlineData("CMD-XX")]
    [InlineData("E-CMD-")]
    public void Scanner_Ignores_Tokens_That_Do_Not_Match_Code_Shape(string token)
    {
        var sample = $"// reference: {token} end";
        Assert.DoesNotContain(token, DiagnosticsScanner.ExtractCodes(sample));
    }

    [Fact]
    public void Source_Enumeration_Skips_Bin_And_Obj()
    {
        var repoRoot = DiagnosticsScanner.FindRepoRoot(AppContext.BaseDirectory);
        var sources = DiagnosticsScanner.EnumerateDesignSources(repoRoot).ToList();

        Assert.NotEmpty(sources);
        Assert.Contains(sources, p =>
            p.EndsWith(Path.Combine("Design.Core", "CommandBus.cs"), StringComparison.Ordinal));

        foreach (var path in sources)
        {
            var segments = Path.GetRelativePath(repoRoot, path)
                .Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            Assert.NotEqual("bin", segments[1]);
            Assert.NotEqual("obj", segments[1]);
        }
    }

    // Finding T81 of the codebase review of 2026-10-29 (TASK-0107): a folder bin/ below the
    // root of a project is a folder that MSBuild compiles, so the scanner reads it.
    [Fact]
    public void Source_Enumeration_Reads_A_Bin_Folder_Below_The_Root_Of_A_Project()
    {
        var root = Directory.CreateTempSubdirectory("diagnostics-").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "Design.Probe", "Sketch", "bin"));
            Directory.CreateDirectory(Path.Combine(root, "Design.Probe", "bin"));
            File.WriteAllText(Path.Combine(root, "Design.Probe", "Design.Probe.csproj"), "<Project />");
            File.WriteAllText(Path.Combine(root, "Design.Probe", "Sketch", "bin", "ProbeHidden.cs"), "class A { }");
            File.WriteAllText(Path.Combine(root, "Design.Probe", "bin", "Output.cs"), "class B { }");

            var sources = DiagnosticsScanner.EnumerateDesignSources(root).Select(path => Path.GetRelativePath(root, path).Replace('\\', '/'));

            Assert.Equal(["Design.Probe/Sketch/bin/ProbeHidden.cs"], sources);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    // Finding T91 of the codebase review of 2026-10-30 (TASK-0114): no engine source holds a part
    // of a code, so no code is built at run time.
    [Fact]
    public void No_Design_Source_Holds_A_Part_Of_A_Code()
    {
        var repoRoot = DiagnosticsScanner.FindRepoRoot(AppContext.BaseDirectory);
        var sources = DiagnosticsScanner.EnumerateDesignSources(repoRoot)
            .Select(sourcePath => (Path: Path.GetRelativePath(repoRoot, sourcePath).Replace('\\', '/'), Text: File.ReadAllText(sourcePath)));

        var parts = DiagnosticsScanner.PartsOfCodes(sources).Select(part => $"{part.Path}:{part.Line} holds '{part.Value}'").ToList();

        Assert.True(parts.Count == 0, "Write each diagnostic code as one constant (finding T91):\n  " + string.Join("\n  ", parts));
    }

    [Theory]
    [InlineData("static class P { static readonly string Tag = \"HIDDEN\"; static string Code() => \"E-SKETCH-\" + Tag; }")]
    [InlineData("static class P { static string Code() => string.Concat(\"W-SKETCH-\", \"JOINED\"); }")]
    [InlineData("static class P { const string Start = \"I-SKETCH\"; }")]
    // The forms of finding T99 (TASK-0123).
    [InlineData("static class P { static readonly string Tag = \"HIDDEN\"; static string Code() => $\"E-SKETCH-{Tag}\"; }")]
    [InlineData("static class P { static readonly string Tag = \"HIDDEN\"; static string Code() => \"E\" + (\"-SKETCH-\" + Tag); }")]
    [InlineData("static class P { static readonly string Tag = \"HIDDEN\"; static string Code() => string.Join(\"-\", \"I\", \"SKETCH\", Tag); }")]
    [InlineData("static class P { static string Code() => \"e-sketch-hidden\".ToUpperInvariant(); }")]
    // The forms of finding T109 (TASK-0132).
    [InlineData("static class P { static readonly string Tag = \"HIDDEN\"; static string Code() => string.Join(\"-\", new[] { \"E\", \"SKETCH\", Tag }); }")]
    [InlineData("static class P { const string Sev = \"E\"; static readonly string Tag = \"HIDDEN\"; static string Code() => string.Join(\"-\", Sev, \"SKETCH\", Tag); }")]
    [InlineData("static class P { static string Code() => string.Concat(\"E\", \"-\", \"SKETCH-X\"); }")]
    [InlineData("static class P { static readonly string Sev = \"x\"; static readonly string Tag = \"HIDDEN\"; static string Code() => $\"{Sev}-SKETCH{\"-\"}{Tag}\"; }")]
    [InlineData("static class P { static readonly string Tag = \"HIDDEN\"; static string Code() => 'E' + \"-x\" + Tag; }")]
    // The form of finding T116 (TASK-0143): a severity in a const char.
    [InlineData("static class P { const char S = 'E'; static readonly string Tag = \"HIDDEN\"; static string Code() => S + \"-x\" + Tag; }")]
    // The forms of finding T120 of the codebase review of 2026-10-31 (c) (TASK-0150): a severity in a
    // const char in an interpolation and in a call.
    [InlineData("static class P { const char S = 'E'; static readonly string Tag = \"HIDDEN\"; static string Code() => $\"{S}-{\"SKETCH\"}-{Tag}\"; }")]
    [InlineData("static class P { const char S = 'W'; static readonly string Tag = \"HIDDEN\"; static string Code() => string.Concat(S, \"-\", \"SKETCH\", \"-\", Tag); }")]
    // The forms of finding T126 of the codebase review of 2026-11-01 (TASK-0161): a severity that the compiler
    // does not fold, in an interpolation. The rest of the code comes from a parameter, so the severity is the only
    // constant part.
    [InlineData("static class P { static string Code(string rest) => $\"{char.ToUpperInvariant('e')}{rest}\"; }")]
    [InlineData("static class P { static string Code(string rest) => $\"{\"EWI\"[0]}{rest}\"; }")]
    // The forms of finding T128 of the codebase review of 2026-11-03 (TASK-0170): a severity through ToString, an
    // array and new string, which the fix of T126 lost.
    [InlineData("static class P { const char S = 'E'; static string Code(string rest) => $\"{S.ToString()}{rest}\"; }")]
    [InlineData("static class P { const char S = 'W'; static string Code(string rest) => S.ToString() + rest; }")]
    [InlineData("static class P { static string Code(string rest) => new string(new[] { 'E' }) + rest; }")]
    [InlineData("static class P { static string Code(string rest) => new System.String(new char[] { 'I' }) + rest; }")]
    [InlineData("static class P { static string Code(string rest) => $\"{char.ToUpperInvariant('e').ToString()}{rest}\"; }")]
    // The forms of finding T131 of the second codebase review of 2026-11-03 (TASK-0177): a collection expression, a
    // ToString with an argument, a static ToString, and an insert into a StringBuilder.
    [InlineData("static class P { static string Code(string rest) => new string(['E']) + rest; }")]
    [InlineData("static class P { const char S = 'E'; static string Code(string rest) => S.ToString(System.Globalization.CultureInfo.InvariantCulture) + rest; }")]
    [InlineData("static class P { const char S = 'W'; static string Code(string rest) => char.ToString(S) + rest; }")]
    [InlineData("static class P { const char S = 'I'; static string Code(string rest) => System.Convert.ToString(S) + rest; }")]
    [InlineData("static class P { const char S = 'E'; static string Code(string rest) => new System.Text.StringBuilder(rest).Insert(0, S).ToString(); }")]
    // The forms of finding T134 of the codebase review of 2026-11-05 (TASK-0182): a string call after ToString, a
    // StringBuilder of the node, a pad, a repeat and string.Create.
    [InlineData("static class P { const char S = 'E'; static string Code(string rest) => S.ToString().ToUpperInvariant() + rest; }")]
    [InlineData("static class P { const char S = 'W'; static string Code(string rest) => S.ToString().Trim() + rest; }")]
    [InlineData("static class P { const char S = 'I'; static string Code(string rest) => S.ToString().Insert(1, rest); }")]
    [InlineData("static class P { const char S = 'E'; static string Code(string rest) => new System.Text.StringBuilder(S.ToString()).Append(rest).ToString(); }")]
    [InlineData("static class P { const char S = 'W'; static string Code(string rest) => rest.PadLeft(rest.Length + 1, S); }")]
    [InlineData("static class P { const char S = 'I'; static string Code(string rest) => string.Concat(System.Linq.Enumerable.Repeat(S, 1)) + rest; }")]
    [InlineData("static class P { const char S = 'E'; static string Code(string rest) => string.Create(1, S, (span, c) => span[0] = c) + rest; }")]
    // Finding T137 of the codebase review of 2026-11-05 (b) (TASK-0192): six more spellings that the walk of JoinsText missed.
    [InlineData("static class P { const char S = 'E'; static string Code(string rest) { var s = S.ToString(); return s + rest; } }")]
    [InlineData("static class P { const char S = 'W'; static string Code(string rest) => (\"X\" + rest).Replace('X', S); }")]
    [InlineData("static class P { const char S = 'I'; static string Code(string rest) => string.Concat(System.Linq.Enumerable.Prepend(rest, S)); }")]
    [InlineData("static class P { const char S = 'E'; static string Code(string rest) => string.Concat(System.Linq.Enumerable.Concat(new[] { S }, rest)); }")]
    [InlineData("static class P { const char S = 'W'; static string Code(string rest) { char[] a = [S]; return new string(a) + rest; } }")]
    [InlineData("static class P { const char S = 'I'; static string Code(string rest, bool b) => (b ? S : S).ToString() + rest; }")]
    public void A_Part_Of_A_Code_Is_An_Offence(string source)
    {
        Assert.NotEmpty(DiagnosticsScanner.PartsOfCodes([("Design.Core/Probe.cs", source)]));
        Assert.Empty(DiagnosticsScanner.PartsOfCodes([("Design.Core/Probe.cs", "static class P { const string Code = \"E-SKETCH-HIDDEN\"; }")]));
    }

    // Finding T126: a comparison with a constant char of a severity, as in a parser of numbers, is not a part of a code.
    [Fact]
    public void A_Comparison_With_A_Severity_Char_Is_Not_A_Part()
    {
        const string Parser = "static class P { const char Exponent = 'E'; static bool IsExponent(char c) => c == 'E' || c == Exponent || char.ToUpperInvariant(c) == 'E'; }";

        Assert.Empty(DiagnosticsScanner.PartsOfCodes([("Design.Core/Probe.cs", Parser)]));
    }

    // Finding T110 of the codebase review of 2026-10-31 (b) (TASK-0143): the scanner parses with no
    // preprocessor symbol, and the build defines NET, so a code inside #if NET was invisible to the
    // gate. A file with disabled text fails each reader of constants.
    [Fact]
    public void Code_That_A_Preprocessor_Condition_Hides_Fails_The_Scanner()
    {
        const string Hidden = "static class P {\n#if NET\n    internal const string Code = \"E-CLI-\" + \"HIDDEN\";\n#endif\n}\n";

        var error = Assert.Throws<InvalidOperationException>(() => DiagnosticsScanner.ConstantCodes([("Design.Cli/Probe.cs", Hidden)]).ToList());
        Assert.Contains("Design.Cli/Probe.cs:3", error.Message, StringComparison.Ordinal);
        Assert.Throws<InvalidOperationException>(() => DiagnosticsScanner.PartsOfCodes([("Design.Cli/Probe.cs", Hidden)]).ToList());
        Assert.Contains("E-CLI-HIDDEN", DiagnosticsScanner.ConstantCodes([("Design.Cli/Probe.cs", Hidden.Replace("#if NET\n", string.Empty, StringComparison.Ordinal).Replace("#endif\n", string.Empty, StringComparison.Ordinal))]).Select(use => use.Code));
    }

    // Finding T90 of the codebase review of 2026-10-30 (TASK-0114): two internal types of one name
    // in two projects made the one compilation ambiguous, and a joined code passed. Each file binds
    // in the compilation of its own project.
    [Fact]
    public void A_Type_Of_The_Same_Name_In_Another_Project_Hides_No_Code()
    {
        (string, string)[] files =
        [
            ("Design.Core/ProbeShared.cs", "namespace Design.Probe; internal static class Shared { internal const string Part = \"E-SKETCH\"; }"),
            ("Design.Cli/ProbeShared.cs", "namespace Design.Probe; internal static class Shared { internal const string Part = \"X\"; }"),
            ("Design.Core/ProbeCode.cs", "namespace Design.Probe; internal static class Codes { internal const string Duplicate = Shared.Part + \"-DUP\"; }"),
        ];

        Assert.Contains("E-SKETCH-DUP", DiagnosticsScanner.ConstantCodes(files).Select(use => use.Code));
    }

    // Finding T97 of the codebase review of 2026-10-30 (b) (TASK-0123): the same form through a
    // project that the project of the code references. The files of both projects went into one
    // compilation, and the two types gave error CS0101 there.
    [Fact]
    public void A_Type_Of_The_Same_Name_In_A_Referenced_Project_Hides_No_Code()
    {
        (string, string)[] files =
        [
            ("Design.Cli/ProbeShared.cs", "namespace Design.Probe; internal static class Shared { internal const string Part = \"E\"; }"),
            ("Design.Cli/ProbeCode.cs", "namespace Design.Probe; internal static class Codes { internal const string Duplicate = Shared.Part + \"-SKETCH-DUPX\"; }"),
            ("Design.Core/ProbeShared.cs", "namespace Design.Probe; internal static class Shared { internal const string Part = \"X\"; }"),
        ];

        Assert.Contains("E-SKETCH-DUPX", DiagnosticsScanner.ConstantCodes(files).Select(use => use.Code));
    }

    // Finding T98 (TASK-0123): the references of a project come from each file that MSBuild reads
    // for it, not from its project file only. A reference in a Directory.Build.props file is one.
    [Fact]
    public void A_Reference_In_Another_File_Of_MsBuild_Is_A_Reference()
    {
        var props = Path.Combine(Path.GetTempPath(), "t98-" + Guid.NewGuid().ToString("N") + ".props");
        File.WriteAllText(props, "<Project><ItemGroup><ProjectReference Include=\"../Design.Core/Design.Core.csproj\" /></ItemGroup></Project>");
        try
        {
            Assert.Contains("Design.Core", Design.Tests.Governance.ConstantStrings.References("Design.Cli", file => file.EndsWith("Design.Cli.csproj", StringComparison.Ordinal) ? [props] : []));
            Assert.Empty(Design.Tests.Governance.ConstantStrings.References("Design.Cli", _ => []));
        }
        finally
        {
            File.Delete(props);
        }
    }

    // Finding T104 of the codebase review of 2026-10-31 (TASK-0132): a name that only an implicit using
    // of the SDK binds gave no constant, so the joined code passed.
    [Fact]
    public void A_Name_Of_An_Implicit_Using_Hides_No_Code()
    {
        (string, string)[] files = [("Design.Core/ProbeZ1.cs", "static class Z { const string Code = \"E\" + (\"-SKETCH\" + (\"-\" + nameof(GC))); }")];

        Assert.Contains("E-SKETCH-GC", DiagnosticsScanner.ConstantCodes(files).Select(use => use.Code));
    }

    // Finding T105 (TASK-0132): each compilation granted its internals to each project, so an internal
    // and a public type of one name were ambiguous, and the build, which grants Design.Core to
    // Design.Tests only, takes the public one.
    [Fact]
    public void A_Grant_That_The_Build_Does_Not_Give_Hides_No_Code()
    {
        (string, string)[] files =
        [
            ("Design.Core/ProbeZA.cs", "namespace Design.Core.ProbeZA; internal static class Tag { internal const string Part = \"X\", Mid = \"-Y\", End = \"-Z\"; }"),
            ("Design.Core/ProbeZB.cs", "namespace Design.Core.ProbeZB; public static class Tag { public const string Part = \"E\", Mid = \"-SKETCH\", End = \"-AMBIG\"; }"),
            ("Design.Cli/ProbeZC.cs", "using Design.Core.ProbeZA; using Design.Core.ProbeZB; static class C { const string Code = Tag.Part + Tag.Mid + Tag.End; }"),
        ];

        Assert.Contains("E-SKETCH-AMBIG", DiagnosticsScanner.ConstantCodes(files).Select(use => use.Code));
    }

    // Finding T81: the compiler joins a code from two strings and from a constant of another
    // file, and the scanner reads the value.
    [Fact]
    public void Scanner_Reads_A_Code_That_The_Compiler_Joins()
    {
        (string, string)[] files =
        [
            ("Design.Core/Probe.cs", "static class P { const string A = \"E-SKETCH-\" + \"HIDDEN\"; const string B = Q.Part + \"-ALSO\"; }"),
            ("Design.Core/Other.cs", "static class Q { internal const string Part = \"W-SKETCH\"; }"),
        ];

        var codes = DiagnosticsScanner.ConstantCodes(files).Select(use => use.Code).ToHashSet();

        Assert.Superset(new HashSet<string> { "E-SKETCH-HIDDEN", "W-SKETCH-ALSO" }, codes);
    }
}
