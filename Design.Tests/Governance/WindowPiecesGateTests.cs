using Design.Tests.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace Design.Tests.Governance;

// The gate of ADR-0802 (row P0.289, TASK-1604): the new window is made of pieces, and the old window can only become shorter.
//
// Old window. window-old-files.txt gives the lines and the members of each file that holds a part of the class WindowUi. A new file,
// a longer file and a new member fail. A shorter file or a member that is gone also fails until the list has the new state, so the file
// cannot grow again. A changed line that calls a piece is permitted, because the file keeps its length.
//
// Pieces. Each file of Client.App/Window/ holds one class with the name of the file, and Client.App.Tests has its test. A piece
// that uses another piece, directly or through the frame, fails: only the frame knows the pieces. WindowAction.cs holds the
// actions that the pieces give to the host, so each piece can use it.
public class WindowPiecesGateTests
{
    private const string Window = "Client.App/Window/";
    private const string Frame = Window + "WindowFrame.cs";
    private const string Actions = Window + "WindowAction.cs";
    private const string OldClass = "WindowUi";
    private static readonly string[] ListPath = ["Design.Tests", "Governance", "window-old-files.txt"];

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

        var problems = OldProblems(OldFiles(models), RepositoryFiles.Read(ListPath)).Concat(PieceProblems(models, tests)).ToList();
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
            ("Client.App/Ui/WindowUi.cs", "partial class WindowUi { public WindowFrame Pieces { get; } = new(); }")]);
        var problems = PieceProblems(models, ["Client.App.Tests/FirstTests.cs", "Client.App.Tests/SecondTests.cs"]);
        if (expected is null)
            Assert.Empty(problems);
        else
            Assert.Contains(problems, problem => problem.StartsWith(Window + "First.cs", StringComparison.Ordinal) && problem.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void A_Piece_With_No_Test_Is_Found()
        => Assert.Contains("FirstTests.cs", Assert.Single(PieceProblems(ConstantStrings.Models([(Window + "First.cs", "class First { }")]), [])));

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
            if (!path.StartsWith(Window, StringComparison.Ordinal) || path is Frame or Actions)
                continue;

            var root = model.SyntaxTree.GetRoot();
            var name = Path.GetFileNameWithoutExtension(path);
            var types = root.DescendantNodes(node => node is not TypeDeclarationSyntax).OfType<MemberDeclarationSyntax>()
                .Where(member => member is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax).ToList();
            if (types is not [ClassDeclarationSyntax only] || only.Identifier.ValueText != name || only.Modifiers.Any(word => word.ValueText == "partial"))
                problems.Add($"{path} must hold one class {name}, complete in this file");
            if (!tests.Contains($"Client.App.Tests/{name}Tests.cs"))
                problems.Add($"{path} has no test Client.App.Tests/{name}Tests.cs");

            problems.AddRange(root.DescendantNodes().OfType<SimpleNameSyntax>()
                .Select(use => model.GetSymbolInfo(use).Symbol)
                .Select(symbol => symbol as INamedTypeSymbol ?? symbol?.ContainingType)
                .SelectMany(type => type?.DeclaringSyntaxReferences.Select(place => (Type: type.Name, place.SyntaxTree.FilePath)) ?? [])
                .Where(used => used.FilePath != path && used.FilePath != Actions && used.FilePath.StartsWith(Window, StringComparison.Ordinal))
                .Distinct().Select(used => $"{path} uses {used.Type}: a piece never uses another piece or the frame"));
        }

        return problems;
    }
}
