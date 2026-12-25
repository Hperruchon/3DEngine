using Design.Tests.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace Design.Tests.Governance;

// The gate of ADR-0802 (row P0.289, TASK-1604): the new window is made of pieces, and the old window can only become shorter.
//
// Old window. window-old-files.txt gives the lines and the members of each file that holds a part of the class WindowUi. A new file,
// a longer file and a new member fail. A shorter file or a member that is gone also fails until the list has the new state, so the file
// cannot grow again. The gate also holds the total of the first day, so a higher number in the list fails. A changed line that calls
// a piece is permitted, because the file keeps its length. Client.App/Ui/ gets no new file: a new class there grows the old window too.
//
// Pieces. Each file of Client.App/Window/ holds one class with the name of the file, and Client.App.Tests has its test. A piece
// that uses another piece, the frame or the old window fails: only the frame knows the pieces, and the old window can give the state
// of a piece. WindowAction.cs holds the actions that the pieces give to the host, so each piece can use it, and it holds no state.
public class WindowPiecesGateTests
{
    private const string Window = "Client.App/Window/";
    private const string Frame = Window + "WindowFrame.cs";
    private const string Actions = Window + "WindowAction.cs";
    private const string OldFolder = "Client.App/Ui/";
    private const string OldClass = "WindowUi";
    private static readonly string[] ListPath = ["Design.Tests", "Governance", "window-old-files.txt"];

    // The total of the lines on the day of the gate. Never write a higher number.
    private const int FirstLines = 10524;

    // The files of Client.App/Ui/ that are not a part of the old class. Never add one.
    private static readonly string[] Shared = ["SketchText.cs", "Theme.cs", "UiDrawDataConverter.cs", "UiInputRouter.cs"];

    private sealed record OldFile(string Path, int Lines, string[] Members)
    {
        public override string ToString() => $"{Path} | {Lines} | {string.Join(' ', Members)}";
    }

    [Fact]
    public void The_Old_Window_Only_Becomes_Shorter_And_Each_Piece_Stands_Alone()
    {
        var sources = WindowTextGateTests.Sources(["Client.App"]).ToList();
        var models = ConstantStrings.Models(sources);
        var tests = WindowTextGateTests.Sources(["Client.App.Tests"]).Select(file => file.Path).ToHashSet(StringComparer.Ordinal);
        Assert.Contains(sources, file => file.Path == Frame);

        var old = OldFiles(models).ToList();
        Assert.True(old.Sum(file => file.Lines) <= FirstLines, $"The old window has more than its {FirstLines} lines of the first day.");
        var problems = OldProblems(old, RepositoryFiles.Read(ListPath)).Concat(PieceProblems(models, tests)).ToList();
        Assert.True(problems.Count == 0,
            "ADR-0802: new code of the window is a piece of Client.App/Window/, and the old window only becomes shorter.\n  " + string.Join("\n  ", problems));
    }

    private const string Old = "partial class WindowUi\n{\n    int _a;\n    void F() { }\n}\n";

    [Theory]
    [InlineData("Client.App/Ui/WindowUi.A.cs", Old, null)]
    [InlineData("Client.App/Ui/WindowUi.A.cs", "partial class WindowUi\n{\n    int _a;\n    void F() => Piece.Draw();\n}\n", null)]
    [InlineData("Client.App/Ui/WindowUi.A.cs", "partial class WindowUi\n{\n    int _a;\n\n    void F() { }\n}\n", "6 lines")]
    [InlineData("Client.App/Ui/WindowUi.A.cs", "partial class WindowUi\n{\n    void F() { }\n}\n", "4 lines")]
    [InlineData("Client.App/Ui/WindowUi.A.cs", "partial class WindowUi\n{\n    int _a;\n    void F() { } void G() { }\n}\n", "new member G")]
    [InlineData("Client.App/Ui/WindowUi.A.cs", "partial class WindowUi\n{\n    int _a;\n    void F() { } void F(int a) { }\n}\n", "new member F")]
    [InlineData("Client.App/Ui/WindowUi.A.cs", "partial class WindowUi\n{\n    int _a;\n    void F() { void G() { } }\n}\n", "new member G")]
    [InlineData("Client.App/Ui/WindowUi.A.cs", "partial class WindowUi\n{\n    int _a, _b;\n    void F() { }\n}\n", "new member _b")]
    [InlineData("Client.App/Ui/WindowUi.A.cs", "partial class WindowUi\n{\n    int _a;\n    class G { }\n}\n", "new member G")]
    [InlineData("Client.App/Other.cs", "partial class WindowUi { }\n", "is new")]
    [InlineData("Client.App/Ui/WindowUi.A.cs", "partial class WindowUi\n{\n    int _a;\n    void F() { } event Action G { add { } remove { } }\n}\n", "new member G")]
    [InlineData("Client.App/Ui/WindowUi.A.cs", "partial class WindowUi\n{\n    int _a;\n    void F() { } int this[int a] => a;\n}\n", "new member this")]
    public void A_Planted_Growth_Of_The_Old_Window_Is_Found(string path, string text, string? expected)
    {
        var problems = OldProblems(OldFiles(ConstantStrings.Models([(path, text)])), "# a comment\nClient.App/Ui/WindowUi.A.cs | 5 | F _a\n");
        if (expected is null)
            Assert.Empty(problems);
        else
            Assert.Contains(problems, problem => problem.Contains(expected, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("class First { int _mine; int F() => _mine; Tapped G() => new(); }", null)]
    [InlineData("class First { int F(Second other) => other.State; }", "Second")]
    [InlineData("class First { int F(WindowFrame frame) => frame.Second.State; }", "Second")]
    [InlineData("class First { int F(WindowUi ui) => ui.Pieces.Second.State; }", "Second")]
    [InlineData("class First { int F() => Second.Shared; }", "Second")]
    [InlineData("class First { bool F(WindowUi ui) => ui.Old; }", "WindowUi")]
    [InlineData("class First { uint F() => WindowUi.Ink; }", "WindowUi")]
    [InlineData("class First { uint F() => Theme.Accent; record Row(int A); }", null)]
    [InlineData("class Other { }", "one class First")]
    [InlineData("class First { } class Other { }", "one class First")]
    [InlineData("partial class First { }", "one class First")]
    public void A_Planted_Link_Between_Two_Pieces_Is_Found(string first, string? expected)
    {
        var models = ConstantStrings.Models([
            (Window + "First.cs", first),
            (Window + "Second.cs", "class Second { public int State; public static int Shared; }"),
            (Actions, "record WindowAction; record Tapped : WindowAction;"),
            (Frame, "class WindowFrame { public Second Second { get; } = new(); }"),
            ("Client.App/Ui/WindowUi.cs", "partial class WindowUi { public WindowFrame Pieces { get; } = new(); public bool Old => Pieces.Second.State > 0; public const uint Ink = 1; }"),
            ("Client.App/Ui/Theme.cs", "static class Theme { public const uint Accent = 1; }")]);
        var problems = PieceProblems(models, ["Client.App.Tests/FirstTests.cs", "Client.App.Tests/SecondTests.cs"]);
        if (expected is null)
            Assert.Empty(problems);
        else
            Assert.Contains(problems, problem => problem.StartsWith(Window + "First.cs", StringComparison.Ordinal) && problem.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void A_Piece_With_No_Test_Is_Found()
        => Assert.Contains("FirstTests.cs", Assert.Single(PieceProblems(ConstantStrings.Models([(Window + "First.cs", "class First { }")]), [])));

    [Theory]
    [InlineData("Client.App/Ui/WindowUi.Tongue.cs", "class TonguePicture { }", "is new")]
    [InlineData(Frame, "class WindowFrame { } static class PieceState { public static int Open; }", "one class WindowFrame")]
    [InlineData(Actions, "record WindowAction; static class PieceState { public static int Open; }", "only records")]
    [InlineData(Actions, "record WindowAction { public static int Open; }", "only records")]
    [InlineData(Actions, "record WindowAction { public int Open { get; set; } }", "only records")]
    [InlineData(Actions, "record WindowAction; enum Kind { One } record Tapped(int A) : WindowAction { public int B { get; init; } }", null)]
    public void A_Planted_Place_Beside_The_Pieces_Is_Found(string path, string text, string? expected)
    {
        var problems = PieceProblems(ConstantStrings.Models([(path, text)]), []);
        if (expected is null)
            Assert.Empty(problems);
        else
            Assert.Contains(expected, Assert.Single(problems));
    }

    // Each file that holds a part of the old class, whatever its name is.
    private static IEnumerable<OldFile> OldFiles(IEnumerable<SemanticModel> models)
        => from model in models
           let parts = model.SyntaxTree.GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>().Where(type => type.Identifier.ValueText == OldClass).ToList()
           where parts.Count > 0
           select new OldFile(model.SyntaxTree.FilePath, model.SyntaxTree.GetText().ToString().TrimEnd().Split('\n').Length,
               [.. parts.SelectMany(part => part.DescendantNodes()).Select(Name).OfType<string>().Order(StringComparer.Ordinal)]);

    private static string? Name(SyntaxNode node) => node switch
    {
        MethodDeclarationSyntax method => method.Identifier.ValueText,
        LocalFunctionStatementSyntax local => local.Identifier.ValueText,
        PropertyDeclarationSyntax property => property.Identifier.ValueText,
        BaseTypeDeclarationSyntax type => type.Identifier.ValueText,
        VariableDeclaratorSyntax { Parent.Parent: BaseFieldDeclarationSyntax } field => field.Identifier.ValueText,
        ConstructorDeclarationSyntax constructor => constructor.Identifier.ValueText,
        EventDeclarationSyntax happening => happening.Identifier.ValueText,
        DelegateDeclarationSyntax type => type.Identifier.ValueText,
        IndexerDeclarationSyntax => "this",
        BaseMethodDeclarationSyntax => node.Kind().ToString(),
        _ => null,
    };

    private static List<string> OldProblems(IEnumerable<OldFile> files, string list)
    {
        var known = list.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0 && line[0] != '#')
            .Select(line => line.Split('|', StringSplitOptions.TrimEntries))
            .ToDictionary(part => part[0], part => new OldFile(part[0], int.Parse(part[1], System.Globalization.CultureInfo.InvariantCulture),
                part[2].Split(' ', StringSplitOptions.RemoveEmptyEntries)), StringComparer.Ordinal);
        var problems = new List<string>();
        foreach (var file in files)
        {
            if (!known.Remove(file.Path, out var before))
            {
                problems.Add($"{file.Path} is new, and it holds a part of the old class {OldClass}: make a piece of {Window}");
                continue;
            }

            var added = Without(file.Members, before.Members);
            var gone = Without(before.Members, file.Members);
            if (file.Lines > before.Lines)
                problems.Add($"{file.Path} has {file.Lines} lines, and the list gives {before.Lines}: it can only become shorter");
            problems.AddRange(added.Select(name => $"{file.Path} has the new member {name}: put it in a piece of {Window}"));
            if (file.Lines <= before.Lines && added.Count == 0 && (file.Lines < before.Lines || gone.Count > 0))
                problems.Add($"{file.Path} is shorter, {file.Lines} lines: write its new line in the list: {file}");
        }

        problems.AddRange(known.Keys.Select(path => $"{path} is gone: remove its line from the list"));
        return problems;
    }

    // The names of the first list that the second does not have. Two methods with one name count two times.
    private static List<string> Without(IEnumerable<string> names, IEnumerable<string> others)
    {
        var left = names.ToList();
        foreach (var other in others)
            left.Remove(other);
        return left;
    }

    private static List<string> PieceProblems(IReadOnlyList<SemanticModel> models, HashSet<string> tests)
    {
        var problems = new List<string>();
        foreach (var model in models)
        {
            var path = model.SyntaxTree.FilePath;
            var root = model.SyntaxTree.GetRoot();
            if (path.StartsWith(OldFolder, StringComparison.Ordinal) && !Shared.Contains(path[OldFolder.Length..]) && !OldFiles([model]).Any())
                problems.Add($"{path} is new in the folder of the old window: make a piece of {Window}");
            if (path == Actions && (root.DescendantNodes().Any(node => node is TypeDeclarationSyntax and not RecordDeclarationSyntax or FieldDeclarationSyntax)
                || root.DescendantTokens().Any(token => token.Kind() is SyntaxKind.StaticKeyword or SyntaxKind.SetKeyword)))
                problems.Add($"{path} must hold only records and enumerations, with no static member and no value that changes");
            if (!path.StartsWith(Window, StringComparison.Ordinal) || path == Actions)
                continue;

            var name = Path.GetFileNameWithoutExtension(path);
            var types = root.DescendantNodes(node => node is not TypeDeclarationSyntax).OfType<MemberDeclarationSyntax>()
                .Where(member => member is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax).ToList();
            if (types is not [ClassDeclarationSyntax only] || only.Identifier.ValueText != name || only.Modifiers.Any(word => word.ValueText == "partial"))
                problems.Add($"{path} must hold one class {name}, complete in this file");
            if (path == Frame)
                continue;
            if (!tests.Contains($"Client.App.Tests/{name}Tests.cs"))
                problems.Add($"{path} has no test Client.App.Tests/{name}Tests.cs");

            problems.AddRange(root.DescendantNodes().OfType<SimpleNameSyntax>()
                .Select(use => model.GetSymbolInfo(use).Symbol)
                .Select(symbol => symbol as INamedTypeSymbol ?? symbol?.ContainingType)
                .SelectMany(type => type?.DeclaringSyntaxReferences.Select(place => (Type: type.Name, place.SyntaxTree.FilePath)) ?? [])
                .Where(used => used.FilePath != path && used.FilePath != Actions && (used.Type == OldClass || used.FilePath.StartsWith(Window, StringComparison.Ordinal)))
                .Distinct().Select(used => $"{path} uses {used.Type}: a piece never uses another piece, the frame or the old window"));
        }

        return problems;
    }
}
