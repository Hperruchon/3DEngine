using Design.Tests.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace Design.Tests.Governance;

// The gate of ADR-0802 (row P0.289, TASK-1604): the window is made of pieces. The old window left with row B2.15 (TASK-0683).
//
// Each file of Client.App/Window/ holds one class with the name of the file, and Client.App.Tests has its test. A piece that uses
// another piece, the frame or the head of the window fails: only the frame knows the pieces, and the head gives them their state.
// WindowAction.cs holds the actions that the pieces give to the host, so each piece can use it, and it holds no state.
//
// Client.App/Ui/ holds the head (the context of ImGui, the commands and the fonts) and what the pieces share. It gets no new file: a new
// part of the window is a piece.
public class WindowPiecesGateTests
{
    private const string Window = "Client.App/Window/";
    private const string Frame = Window + "WindowFrame.cs";
    private const string Actions = Window + "WindowAction.cs";
    private const string Folder = "Client.App/Ui/";

    // The head of the window. A piece never uses it. Never add a file here or in Shared.
    private static readonly string[] Head = ["AppWindow.cs", "LibraryContext.cs", "WindowCommands.cs"];
    private static readonly string[] Shared = ["SketchText.cs", "Theme.cs", "UiDrawDataConverter.cs", "UiInputRouter.cs"];

    [Fact]
    public void Each_Piece_Of_The_Window_Stands_Alone()
    {
        var sources = WindowTextGateTests.Sources(["Client.App"]).ToList();
        var models = ConstantStrings.Models(sources);
        var tests = WindowTextGateTests.Sources(["Client.App.Tests"]).Select(file => file.Path).ToHashSet(StringComparer.Ordinal);
        Assert.Contains(sources, file => file.Path == Frame);

        var problems = PieceProblems(models, tests);
        Assert.True(problems.Count == 0, "ADR-0802: a part of the window is a piece of Client.App/Window/.\n  " + string.Join("\n  ", problems));
    }

    [Theory]
    [InlineData("class First { int _mine; int F() => _mine; Tapped G() => new(); }", null)]
    [InlineData("class First { int F(Second other) => other.State; }", "Second")]
    [InlineData("class First { int F(WindowFrame frame) => frame.Second.State; }", "Second")]
    [InlineData("class First { int F(AppWindow ui) => ui.Pieces.Second.State; }", "Second")]
    [InlineData("class First { int F() => Second.Shared; }", "Second")]
    [InlineData("class First { bool F(AppWindow ui) => ui.Old; }", "AppWindow")]
    [InlineData("class First { uint F() => AppWindow.Ink; }", "AppWindow")]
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
            ("Client.App/Ui/AppWindow.cs", "class AppWindow { public WindowFrame Pieces { get; } = new(); public bool Old => Pieces.Second.State > 0; public const uint Ink = 1; }"),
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
    [InlineData("Client.App/Ui/TonguePicture.cs", "class TonguePicture { }", "is new")]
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

    private static List<string> PieceProblems(IReadOnlyList<SemanticModel> models, HashSet<string> tests)
    {
        var problems = new List<string>();
        foreach (var model in models)
        {
            var path = model.SyntaxTree.FilePath;
            var root = model.SyntaxTree.GetRoot();
            if (path.StartsWith(Folder, StringComparison.Ordinal) && !Shared.Concat(Head).Contains(path[Folder.Length..]))
                problems.Add($"{path} is new in {Folder}: make a piece of {Window}");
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
                .Where(used => used.FilePath != path && used.FilePath != Actions && (Head.Any(file => used.FilePath == Folder + file) || used.FilePath.StartsWith(Window, StringComparison.Ordinal)))
                .Distinct().Select(used => $"{path} uses {used.Type}: a piece never uses another piece, the frame or the head of the window"));
        }

        return problems;
    }
}
