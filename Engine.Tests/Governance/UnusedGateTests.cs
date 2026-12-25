using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace Engine.Tests.Governance;

// The gate of ADR-0292 (phase P0.284, TASK-0648). The owner, 2026-12-24: no unused code stays, and no unused document stays.
// Until this task no check read this rule, and code stayed that no program names: a catalogue of resources, a second way to open
// a file, the light of a scene that nothing draws.
//
// Code. An item is a type, a method, a property or a field. The gate binds each name of each C# source with the compiler, and it
// follows the names from each start: the start of a program for the first walk, and also each test for the second one. An item
// that the first walk does not reach has no program that uses it. An item that the second walk does not reach has no user at all.
// A test project and a tool of eng/ have the second walk only. What a dead item names stays dead, and a name of an item inside
// itself does not count.
//
// The gate reads no package. A name whose meaning depends on a package has no binding, and it counts for each member with this name
// whose type has another user. So the gate can miss an unused member with a common name. It also does not see a property that code
// only writes, a constructor, an operator, an indexer, an event, a value of an enumeration, a parameter of a record, a local
// function and a script. It calls code unused that only reflection calls. A property that only JSON reads has [JsonInclude].
//
// Documents. A document is a Markdown file, or a .txt or .html file of docs/. Each one has a row in docs/INDEX.md: its own path, or
// its folder for a folder below docs/ and for tasks/.
public class UnusedGateTests
{
    private const string ListPath = "Engine.Tests/Governance/unused-known-cases.txt";

    // The known cases on the day of the gate. A line of the list with no row must be here, so a new name fails in the list. Never
    // add a name. Only a task that renames an item changes its name, here and in the list.
    private static readonly string[] FirstCases =
    [
        "Engine.Api.Http.AgentFork.LastReplay",
        "Engine.Api.Http.AgentFork.Replays",
        "Engine.Core.CommandBus.Document",
        "Engine.Core.CommandRegistry.Registered",
        "Engine.Core.DocumentSession.SaveAs(string, System.Threading.CancellationToken)",
        "Engine.Core.Drawing.SectionCut.CutsOf(System.Guid)",
        "Engine.Core.Drawing.SectionCut.KeptOf(System.Guid)",
        "Engine.Core.Drawing.StandardView",
        "Engine.Core.Drawing.ViewBreps.BuiltOf(System.Guid, System.Guid)",
        "Engine.Core.Drawing.ViewBreps.KeptOf(System.Guid)",
        "Engine.Core.Drawing.ViewEdges.Of(Engine.Contracts.Document, Engine.Core.Drawing.ViewFrame)",
        "Engine.Core.Drawing.ViewFrame.Of(Engine.Core.Drawing.StandardView)",
        "Engine.Core.Exact.LengthTolerance.Holds(Engine.Core.Queries.PairClass)",
        "Engine.Core.Exact.LengthTolerance.Planes",
        "Engine.Core.Exact.LengthTolerance.Relation((double X, double Y, double Z), double, (double X, double Y, double Z), double)",
        "Engine.Core.Export.StepExport.Write(System.Collections.Generic.IReadOnlyList<(System.Guid Body, Engine.Kernel.Brep Brep)>)",
        "Engine.Core.Export.StepExport.Write(System.Collections.Generic.IReadOnlyList<(System.Guid Body, string Name, Engine.Kernel.Brep Brep)>)",
        "Engine.Core.Features.FeatureList.InEffect",
        "Engine.Core.Features.KernelProjection.BooleanStore.Contains((System.Guid Document, System.Guid Step))",
        "Engine.Core.Features.KernelProjection.BooleansKept",
        "Engine.Core.Features.KernelProjection.ForksOpen",
        "Engine.Core.Features.KernelProjection.IsBooleanKept(System.Guid, System.Guid)",
        "Engine.Core.Features.KernelProjection.IsKept(System.Guid, System.Guid)",
        "Engine.Core.Features.KernelProjection.SolidsKept",
        "Engine.Core.Geometry.InProcessMeshBackend",
        "Engine.Core.Persistence.DocumentJournal.ForTest(string, string, System.IO.Stream, System.Func<string, System.IO.FileMode, System.IO.Stream>, System.Action<string>)",
        "Engine.Core.Proposing.Proposals.Accept(System.Guid, System.Threading.CancellationToken)",
        "Engine.Core.Proposing.Proposals.Behind",
        "Engine.Core.Proposing.Proposals.KeptPreviews",
        "Engine.Core.Proposing.Proposals.Stopped",
        "Engine.Core.Proposing.Proposals.WaitersOf(System.Guid)",
        "Engine.Core.Queries.NearestPoints.WorkCount.Over",
        "Engine.Core.QueryRegistry.Registered",
        "Engine.Core.Replay.Checked(System.Collections.Generic.IEnumerable<Engine.Contracts.LogEntry>, Engine.Contracts.Geometry.BackendIdentity)",
        "Engine.Core.Replay.ReplayLog(System.Collections.Generic.IEnumerable<Engine.Contracts.LogEntry>, Engine.Core.CommandRegistry, Engine.Contracts.Geometry.IGeometryBackend, System.Threading.CancellationToken)",
        "Engine.Core.Replay.ReplayLog(System.Collections.Generic.IEnumerable<Engine.Contracts.LogEntry>, Engine.Core.CommandRegistry, Engine.Contracts.Geometry.IGeometryBackend, string, System.Threading.CancellationToken)",
        "Engine.Core.Sketch.FeatureGraph.Of(System.Collections.Generic.IReadOnlyList<Engine.Contracts.LogEntry>)",
        "Engine.Core.Sketch.SketchRebuild.InEffect(System.Collections.Generic.IReadOnlyList<Engine.Contracts.LogEntry>)",
        "Engine.Core.Sketch.SketchSolver.AnalysisWork(Engine.Contracts.Sketch.SketchRecord)",
        "Engine.Core.Sketch.SketchSolver.FixedLengths(Engine.Contracts.Sketch.SketchRecord)",
        "Engine.Core.Sketch.SketchSolver.Linearise(Engine.Contracts.Sketch.SketchRecord)",
        "Engine.Core.Sketch.SketchSolver.StatusWork(Engine.Contracts.Sketch.SketchRecord)",
        "Engine.Geometry.Manifold.ManifoldGeometryBackend.MergeLength(Engine.Contracts.BodyHandle)",
        "Engine.Geometry.Manifold.ManifoldGeometryBackend.Volume(Engine.Contracts.BodyHandle)",
        "Engine.Geometry.Manifold.Native.ManifoldNative.manifold_meshgl64_merge_length(nint)",
        "Engine.Kernel.Brep.Holes",
        "Engine.Kernel.Bsp.ExactSignsOnThisThread",
        "Engine.Kernel.PlanarBoolean.BooleansOnThisThread",
        "Engine.Kernel.PlaneR.Through(Engine.Kernel.Vector3R, Engine.Kernel.Vector3R, Engine.Kernel.Vector3R)",
        "Engine.Kernel.Predicates",
        "ThreeDEngine.Core.Gizmo.TranslateGizmo.Axis(ThreeDEngine.Core.Input.GizmoHandle)",
        "ThreeDEngine.Core.Gizmo.TranslateGizmo.Plane(ThreeDEngine.Core.Input.GizmoHandle)",
        "ThreeDEngine.Core.Gizmo.TranslateGizmo.View.Cross((double X, double Y, double Z), (double X, double Y, double Z))",
        "ThreeDEngine.Desktop.ConstraintScene.Empty",
        "ThreeDEngine.Desktop.DesktopEngineHost.RunSessions(string[], System.Func<string[], string, (ThreeDEngine.Desktop.DesktopSurface Surface, int ExitCode, string Message)>, System.Action<ThreeDEngine.Desktop.DesktopSurface>)",
        "ThreeDEngine.Desktop.OverlapCheck.Overlaps(object, long, System.Func<System.Threading.Tasks.Task<int?>>)",
        "ThreeDEngine.Desktop.PreviewMeshes.Preparing",
        "ThreeDEngine.Desktop.PreviewMeshes.Shown",
        "ThreeDEngine.Desktop.SceneRenderer.Meshes",
        "ThreeDEngine.Desktop.SceneRenderer.PreviewMeshes",
        "ThreeDEngine.Desktop.SceneRenderer.SectionMeshes",
        "ThreeDEngine.Desktop.SceneRenderer.UnionsMade",
        "ThreeDEngine.Desktop.SectionView.Cuts",
        "ThreeDEngine.Desktop.SectionView.ShownOf(System.Guid)",
        "ThreeDEngine.Desktop.SessionBodies.Searches",
        "ThreeDEngine.Desktop.SheetCommandQueue.Drain()",
        "ThreeDEngine.Desktop.SketchOverlay.Cross((double X, double Y, double Z), (double X, double Y, double Z))",
        "ThreeDEngine.Desktop.SketchOverlay.Normal((double X, double Y, double Z))",
        "ThreeDEngine.Desktop.StepTexts.Seed(System.Collections.Generic.IReadOnlyList<string>)",
        "ThreeDEngine.Desktop.TargetLines.IsEmpty",
        "ThreeDEngine.Desktop.TurnActions.Axis",
        "ThreeDEngine.Desktop.Ui.DesktopUi.Chips",
        "ThreeDEngine.Desktop.Ui.DesktopUi.ConstraintMarksOn",
        "ThreeDEngine.Desktop.Ui.DesktopUi.ControlHeight",
        "ThreeDEngine.Desktop.Ui.DesktopUi.Density",
        "ThreeDEngine.Desktop.Ui.DesktopUi.DimensionLines",
        "ThreeDEngine.Desktop.Ui.DesktopUi.DimensionPlates",
        "ThreeDEngine.Desktop.Ui.DesktopUi.ExportOpen",
        "ThreeDEngine.Desktop.Ui.DesktopUi.FileMenuOpen",
        "ThreeDEngine.Desktop.Ui.DesktopUi.Filter",
        "ThreeDEngine.Desktop.Ui.DesktopUi.FixedRectangles",
        "ThreeDEngine.Desktop.Ui.DesktopUi.FontCount",
        "ThreeDEngine.Desktop.Ui.DesktopUi.HasGlyph(char)",
        "ThreeDEngine.Desktop.Ui.DesktopUi.HiddenListOpen",
        "ThreeDEngine.Desktop.Ui.DesktopUi.HiddenTools",
        "ThreeDEngine.Desktop.Ui.DesktopUi.HistoryArcCovers",
        "ThreeDEngine.Desktop.Ui.DesktopUi.HistoryNode",
        "ThreeDEngine.Desktop.Ui.DesktopUi.ImagesRectangle",
        "ThreeDEngine.Desktop.Ui.DesktopUi.ItemRectangles",
        "ThreeDEngine.Desktop.Ui.DesktopUi.Joint",
        "ThreeDEngine.Desktop.Ui.DesktopUi.ListFontSize",
        "ThreeDEngine.Desktop.Ui.DesktopUi.ListTextWidth(string)",
        "ThreeDEngine.Desktop.Ui.DesktopUi.LookColours()",
        "ThreeDEngine.Desktop.Ui.DesktopUi.OpenFileMenu()",
        "ThreeDEngine.Desktop.Ui.DesktopUi.OpenImages()",
        "ThreeDEngine.Desktop.Ui.DesktopUi.OpenPage()",
        "ThreeDEngine.Desktop.Ui.DesktopUi.OpenStructure(bool)",
        "ThreeDEngine.Desktop.Ui.DesktopUi.OpenViews()",
        "ThreeDEngine.Desktop.Ui.DesktopUi.PadKeyNeed(string)",
        "ThreeDEngine.Desktop.Ui.DesktopUi.PageDragging",
        "ThreeDEngine.Desktop.Ui.DesktopUi.PagePlace",
        "ThreeDEngine.Desktop.Ui.DesktopUi.PageSection",
        "ThreeDEngine.Desktop.Ui.DesktopUi.PageView",
        "ThreeDEngine.Desktop.Ui.DesktopUi.PanelRectangles",
        "ThreeDEngine.Desktop.Ui.DesktopUi.PartLevelOfFrame",
        "ThreeDEngine.Desktop.Ui.DesktopUi.PendingValue",
        "ThreeDEngine.Desktop.Ui.DesktopUi.PreviewTexts",
        "ThreeDEngine.Desktop.Ui.DesktopUi.ProposalCovers",
        "ThreeDEngine.Desktop.Ui.DesktopUi.ProposalTexts",
        "ThreeDEngine.Desktop.Ui.DesktopUi.ProposalWords",
        "ThreeDEngine.Desktop.Ui.DesktopUi.QuestionShown",
        "ThreeDEngine.Desktop.Ui.DesktopUi.RemoveCard",
        "ThreeDEngine.Desktop.Ui.DesktopUi.RingInUse(string)",
        "ThreeDEngine.Desktop.Ui.DesktopUi.RingLabels",
        "ThreeDEngine.Desktop.Ui.DesktopUi.RingLayoutOfFrame",
        "ThreeDEngine.Desktop.Ui.DesktopUi.RingTarget(string)",
        "ThreeDEngine.Desktop.Ui.DesktopUi.RingTools",
        "ThreeDEngine.Desktop.Ui.DesktopUi.RingTurnable",
        "ThreeDEngine.Desktop.Ui.DesktopUi.RowHeight",
        "ThreeDEngine.Desktop.Ui.DesktopUi.RowProposals",
        "ThreeDEngine.Desktop.Ui.DesktopUi.RowState(ThreeDEngine.Desktop.LiveBody)",
        "ThreeDEngine.Desktop.Ui.DesktopUi.RowsArea",
        "ThreeDEngine.Desktop.Ui.DesktopUi.SheetPadShown",
        "ThreeDEngine.Desktop.Ui.DesktopUi.ShowSheet(Engine.Contracts.Drawing.SheetRecord)",
        "ThreeDEngine.Desktop.Ui.DesktopUi.ShownBodies",
        "ThreeDEngine.Desktop.Ui.DesktopUi.SketchStatus(Engine.Core.Queries.SketchInfo)",
        "ThreeDEngine.Desktop.Ui.DesktopUi.SketchWindowRectangle",
        "ThreeDEngine.Desktop.Ui.DesktopUi.StructureOpen",
        "ThreeDEngine.Desktop.Ui.DesktopUi.StructureRowFontSize",
        "ThreeDEngine.Desktop.Ui.DesktopUi.StructureTextEnd",
        "ThreeDEngine.Desktop.Ui.DesktopUi.StyleColour(ImGuiCol)",
        "ThreeDEngine.Desktop.Ui.DesktopUi.StyleSizes()",
        "ThreeDEngine.Desktop.Ui.DesktopUi.TextSize(string)",
        "ThreeDEngine.Desktop.Ui.DesktopUi.TextWidths(string)",
        "ThreeDEngine.Desktop.Ui.DesktopUi.TitleParts(ThreeDEngine.Desktop.Ui.DocumentLine)",
        "ThreeDEngine.Desktop.Ui.DesktopUi.ViewCellNeed(string)",
        "ThreeDEngine.Desktop.Ui.DesktopUi.ViewsOpen",
        "ThreeDEngine.Desktop.Ui.Theme.GroundAt(int, int, int, int)",
        "ThreeDEngine.Vulkan.FileDialogState.Waiting",
        "ThreeDEngine.Vulkan.GraphicsDevice.ValidationMessageCount",
        "ThreeDEngine.Vulkan.GraphicsDevice.ValidationMessages",
        "ThreeDEngine.Vulkan.OffscreenTarget",
        "ThreeDEngine.Vulkan.ShaderLibrary.Names",
    ];

    private static readonly Regex Entry = new(@"^(?<name>.+?)(?: : used by row (?<row>\S+))?$", RegexOptions.Compiled);

    // The members that the language calls with no name in the source: foreach, await, using, a deconstruction, fixed and a range.
    private static readonly HashSet<string> CalledByTheLanguage = new(StringComparer.Ordinal)
        { "GetEnumerator", "MoveNext", "Current", "GetAwaiter", "IsCompleted", "GetResult", "Dispose", "DisposeAsync", "Deconstruct", "GetPinnableReference", "Slice" };

    private static readonly SymbolDisplayFormat Format = new(
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
        memberOptions: SymbolDisplayMemberOptions.IncludeContainingType | SymbolDisplayMemberOptions.IncludeParameters,
        parameterOptions: SymbolDisplayParameterOptions.IncludeType,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes);

    private sealed record Unused(string Name, string Place, bool TestsNameIt);

    // An item is the file and the place of its declaration. The place -1 is the code of a file outside each item.
    private readonly record struct Item(string File, int Start);

    // A use of an item. If is null, or the type that something else must use first.
    private readonly record struct Use(Item From, Item To, Item? If = null);

    [Fact]
    public void Each_Item_Of_The_Code_Has_A_Program_That_Uses_It()
    {
        var problems = CodeProblems(Find(Sources()), RepositoryFiles.Read(ListPath.Split('/')), FirstCases, Rows(), DoneRows());

        Assert.True(problems.Count == 0,
            "ADR-0292: code that no program uses leaves the repository, with its tests. A test uses what the program uses.\n  " + string.Join("\n  ", problems));
    }

    [Fact]
    public void Each_Document_Has_A_Row_In_The_Index()
    {
        var documents = Files("*.*").Where(IsDocument).ToList();
        Assert.Contains("docs/CHARTER.md", documents);
        var problems = DocumentProblems(RepositoryFiles.Read("docs", "INDEX.md"), documents);

        Assert.True(problems.Count == 0,
            "ADR-0292: a document with no row in docs/INDEX.md has no reader. Add its row, or remove the document:\n  " + string.Join("\n  ", problems));
    }

    // The planted code. "used" gives no problem, "tests" is code that only a test names, and "nobody" is code that nobody names.
    // Each source is a member of a class of Engine.Core; the program and the test are the bodies of a program and of a test.
    [Theory]
    [InlineData("public static void Planted() { }", "", "", "nobody")]
    [InlineData("public static void Planted() { }", "", "Core.Planted();", "tests")]
    [InlineData("public static void Planted() { }", "Core.Planted();", "", "used")]
    [InlineData("public static void Planted(int n) { if (n > 0) Planted(n - 1); }", "", "", "nobody")]
    [InlineData("public static void Planted() => Other(); private static void Other() => Planted();", "", "", "nobody")]
    [InlineData("public static void Planted() { } public static void Planted(int n) { }", "Core.Planted(1);", "", "nobody")]
    [InlineData("/// <see cref=\"Planted\"/>\n public static void Planted() { } // Planted", "", "", "nobody")]
    [InlineData("public static int Planted => 1;", "", "_ = Core.Planted;", "tests")]
    [InlineData("public const int Planted = 1;", "", "", "nobody")]
    [InlineData("public sealed class Planted { }", "", "_ = new Core.Planted();", "tests")]
    [InlineData("public sealed class Planted { public static Planted Make() => new(); }", "", "", "nobody")]
    [InlineData("public interface Planted { } public sealed class Real : Planted { }", "_ = new Core.Real();", "", "nobody")]
    [InlineData("public interface IShape { void Planted(); } public sealed class Real : IShape { public void Planted() { } }", "Core.IShape s = new Core.Real(); s.Planted();", "", "used")]
    [InlineData("public interface IShape { void Planted(); } public sealed class Real : IShape { public void Planted() { } }", "Core.IShape s = new Core.Real();", "", "nobody")]
    [InlineData("public interface IShape { void Planted(); } public sealed class Real : IShape { public void Planted() { } }", "Core.IShape s = new Core.Real(); new Core.Real().Planted();", "", "used")]
    [InlineData("public interface IShape { Unknown.Size Planted { get; } } public sealed class Real : IShape { public Unknown.Size Planted => default; }", "Core.IShape s = new Core.Real(); _ = s.Planted;", "", "used")]
    [InlineData("public class Base { public virtual void Planted() { } } public sealed class Real : Base { public override void Planted() { } }", "Core.Base b = new Core.Real(); b.Planted();", "", "used")]
    [InlineData("public static void Planted(System.Action a) { }", "System.Action<System.Action> a = Core.Planted;", "", "used")]
    [InlineData("public static void Planted() { }", "Unknown.Of(x => x.Planted());", "", "used")]
    [InlineData("public sealed class Planted { public int Common => 1; }", "Unknown.Of(x => x.Common);", "", "nobody")]
    [InlineData("public sealed class Known { public int Planted => 1; }", "_ = new Core.Known(); _ = Unknown.Planted;", "", "nobody")]
    [InlineData("public interface IShape { void Planted(); } public class Base { public void Planted() { } } public sealed class Real : Base, IShape { }", "Core.IShape s = new Core.Real(); s.Planted();", "", "used")]
    [InlineData("[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] public struct Real { private int Planted; }", "_ = new Core.Real();", "", "used")]
    [InlineData("public sealed class Real { [System.Text.Json.Serialization.JsonInclude] public int Planted => 1; }", "_ = new Core.Real();", "", "used")]
    [InlineData("public sealed class Planted : Unknown.Page { public void Planted2() { } }", "_ = new Core.Planted();", "", "used")]
    public void A_Planted_Item_Fails_When_No_Program_Uses_It(string member, string program, string test, string expected)
    {
        var found = Find(
        [
            ("Engine.Core/Probe.cs", $"namespace Engine.Core; public static class Core {{ public static void Start() {{ }} {member} }}"),
            ("Engine.Cli/Probe.cs", $"using Engine.Core; Core.Start(); {program}"),
            ("Engine.Tests/Probe.cs", $"using Engine.Core; public class ProbeTests {{ [Fact] public void Test() {{ Core.Start(); {test} }} }}"),
        ]).Where(item => item.Name.Contains("Planted", StringComparison.Ordinal)).ToList();

        Assert.Equal(expected, found.Count == 0 ? "used" : found.Any(item => !item.TestsNameIt) ? "nobody" : "tests");
        Assert.Equal(found.Select(item => item.Name).Distinct().Count(), CodeProblems(found, "", [], [], []).Count);
    }

    // A helper of a test project that no test names has no user, and a helper that a test names has one.
    [Fact]
    public void A_Helper_Of_The_Tests_That_No_Test_Names_Fails()
    {
        var found = Find([("Engine.Tests/Probe.cs", "public class ProbeTests { [Fact] public void Test() => Used(); private static void Used() { } private static void Left() { } }")]);

        Assert.Equal("ProbeTests.Left()", Assert.Single(found).Name);
    }

    // The list. The item A.Old() is a first case that only a test names, and A.New() is a new item.
    [Theory]
    [InlineData("A.Old()", "A.Old()", true, null)]
    [InlineData("A.Old()", "", true, "A.Old()")]
    [InlineData("A.Old()", "A.Old()", false, "not even a test")]
    [InlineData("A.New()", "", true, "A.New()")]
    [InlineData("A.New()", "A.New()", true, "can only become shorter")]
    [InlineData("A.New()", "A.New() : used by row B9.1", true, null)]
    [InlineData("A.New()", "A.New() : used by row B9.1", false, null)]
    [InlineData("A.New()", "A.New() : used by row B9.2", true, "is Done")]
    [InlineData("A.New()", "A.New() : used by row B9.3", true, "no row")]
    [InlineData("", "A.Old()", true, "remove the line")]
    [InlineData("", "A.New() : used by row B9.1", true, "remove the line")]
    [InlineData("A.Old()", "A.Old()\nA.Old()", true, "two times")]
    public void The_List_Of_The_Known_Cases_Can_Only_Become_Shorter(string item, string list, bool testsNameIt, string? expected)
    {
        Unused[] found = item.Length == 0 ? [] : [new Unused(item, "A.cs:1", testsNameIt)];

        var problems = CodeProblems(found, "# a comment\n" + list + "\n", ["A.Old()"], ["B9.1", "B9.2"], ["B9.2"]);

        if (expected is null)
            Assert.Empty(problems);
        else
            Assert.Contains(expected, Assert.Single(problems), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("docs/planted.md", false)]
    [InlineData("docs/fr/planted.md", false)]
    [InlineData("docs/planted.txt", false)]
    [InlineData("3DEngine.Core/Documentation/planted.md", false)]
    [InlineData("eng/tool/README.md", false)]
    [InlineData("docs/fr/known.md", true)]
    [InlineData("docs/adr/0001-a.md", true)]
    [InlineData("docs/linked.md", true)]
    [InlineData("eng/tool/known.md", true)]
    public void A_Planted_Document_With_No_Row_Fails(string document, bool passes)
    {
        const string Index = "The folder `docs/fr/` in a text gives no row.\n| Path | Purpose |\n|---|---|\n| `docs/fr/known.md` | A page that names `docs/planted.md`. |\n| `docs/adr/` | The decisions. |\n"
            + "| [linked.md](linked.md) | A page. |\n| `eng/tool/` | A tool. |\n| `eng/tool/known.md` | Its page. |\n| `3DEngine.Core/` | A project. |\n| `docs/` | Too wide. |\n";

        Assert.True(IsDocument(document));
        Assert.Equal(passes, DocumentProblems(Index, [document]).Count == 0);
    }

    private static List<string> CodeProblems(IReadOnlyCollection<Unused> found, string list, string[] first, IReadOnlyCollection<string> rows, IReadOnlyCollection<string> done)
    {
        var problems = new List<string>();
        var known = new HashSet<string>(StringComparer.Ordinal);
        var items = found.GroupBy(item => item.Name, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.ToList(), StringComparer.Ordinal);

        foreach (var line in list.Replace("\r", string.Empty).Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0 && !line.StartsWith('#')))
        {
            var entry = Entry.Match(line);
            var (name, row) = (entry.Groups["name"].Value, entry.Groups["row"].Value);
            if (!known.Add(name))
                problems.Add($"{ListPath} names {name} two times");
            else if (!items.TryGetValue(name, out var item))
                problems.Add($"{ListPath}: a program uses {name} now, or it is gone: remove the line");
            else if (row.Length > 0 && !rows.Contains(row))
                problems.Add($"{ListPath}: {name} waits for {row}, and the plan has no row with this number");
            else if (row.Length > 0 && done.Contains(row))
                problems.Add($"{ListPath}: {name} waits for {row}, which is Done, and no program uses it: remove the code and the line");
            else if (row.Length == 0 && !first.Contains(name))
                problems.Add($"{ListPath}: {name} is a new line, and the list can only become shorter: remove the code, or write \"{name} : used by row X\" if the open row X uses it");
            else if (row.Length == 0 && item.Any(one => !one.TestsNameIt))
                problems.Add($"{ListPath}: nobody names {name} any more, not even a test ({item[0].Place}): remove the code and the line");
        }

        problems.AddRange(items.Where(item => !known.Contains(item.Key)).OrderBy(item => item.Key, StringComparer.Ordinal)
            .Select(item => $"{item.Value[0].Place}: {item.Key}: {(item.Value.All(one => one.TestsNameIt) ? "only a test uses it" : "nobody uses it")}"));
        return problems;
    }

    private static List<string> DocumentProblems(string index, IEnumerable<string> documents)
    {
        // The first cell of each row of a table, with its paths. A link is relative to docs/.
        var cells = index.Replace("\r", string.Empty).Split('\n').Where(line => line.StartsWith('|')).Select(line => line.Split('|')[1]).ToList();
        var paths = cells.SelectMany(cell => Regex.Matches(cell, "`([^`]+)`").Select(match => match.Groups[1].Value))
            .Concat(cells.SelectMany(cell => Regex.Matches(cell, @"\]\(([^)#]+)\)").Select(match => "docs/" + match.Groups[1].Value)))
            .ToHashSet(StringComparer.Ordinal);
        // The row of a folder of code speaks of the code, so it gives no row to a document in it.
        var folders = paths.Where(path => path == "tasks/" || (path.StartsWith("docs/", StringComparison.Ordinal) && path.EndsWith('/') && path != "docs/")).ToList();
        return documents.Where(document => !paths.Contains(document) && !folders.Any(folder => document.StartsWith(folder, StringComparison.Ordinal)))
            .OrderBy(document => document, StringComparer.Ordinal).ToList();
    }

    // A document: each Markdown file, and each text or page of docs/.
    private static bool IsDocument(string path)
        => path.EndsWith(".md", StringComparison.OrdinalIgnoreCase)
        || (path.StartsWith("docs/", StringComparison.Ordinal) && (path.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".html", StringComparison.OrdinalIgnoreCase)));

    // The files of the repository. The folders that start with a dot are not of the project, except .github.
    private static IEnumerable<string> Files(string pattern)
        => Directory.EnumerateDirectories(RepositoryFiles.Root)
            .Where(folder => Path.GetFileName(folder) is var name && (name == ".github" || !name.StartsWith('.')))
            .SelectMany(folder => Directory.EnumerateFiles(folder, pattern, SearchOption.AllDirectories))
            .Concat(Directory.EnumerateFiles(RepositoryFiles.Root, pattern))
            .Select(RepositoryFiles.Relative)
            .Where(path => !path.Split('/').SkipLast(1).Any(part => part is "bin" or "obj" or "node_modules"));

    private static List<(string Path, string Text)> Sources()
    {
        var sources = Files("*.cs").Select(path => (path, RepositoryFiles.Read(path.Split('/')))).ToList();
        Assert.True(sources.Count > 500, $"The gate found {sources.Count} sources only.");
        return sources;
    }

    // The numbers of the rows of the plan, and those that are Done (docs/design/lane/).
    private static HashSet<string> Rows()
        => new[] { "packages-b.js", "packages-s.js" }.SelectMany(file => Regex.Matches(RepositoryFiles.Read("docs", "design", "lane", file), "^\\s*\\[\"([A-Z]+\\d+\\.\\d+)\"", RegexOptions.Multiline))
            .Select(match => match.Groups[1].Value).ToHashSet(StringComparer.Ordinal);

    private static HashSet<string> DoneRows()
        => JsonSerializer.Deserialize<string[]>(RepositoryFiles.Read("docs", "design", "lane", "done.json"))!.ToHashSet(StringComparer.Ordinal);

    // A test project, and a tool of eng/, whose user can be a gate or a test.
    private static bool IsTest(string path) => path.Split('/')[0].EndsWith("Tests", StringComparison.Ordinal);

    private static bool TestsAreUsers(string path) => IsTest(path) || path.StartsWith("eng/", StringComparison.Ordinal);

    private static List<Unused> Find(IEnumerable<(string Path, string Text)> sources)
    {
        var models = ConstantStrings.Models(sources);
        var declared = models.AsParallel().AsOrdered().SelectMany(Declared).ToList();
        var names = declared.ToLookup(item => item.Symbol.Name, item => (item.Key, item.Symbol), StringComparer.Ordinal);
        var uses = models.AsParallel().AsOrdered().SelectMany(model => Uses(model, names)).Concat(declared.AsParallel().AsOrdered().SelectMany(WithTheItem))
            .Distinct().ToLookup(use => use.From);

        HashSet<Item> Reached(Func<string, bool> from)
        {
            var reached = declared.Where(item => item.IsStart && from(item.Key.File)).Select(item => item.Key)
                .Concat(models.Select(model => new Item(model.SyntaxTree.FilePath, -1)).Where(file => from(file.File))).ToHashSet();
            var queue = new Queue<Item>(reached);
            var waiting = new Dictionary<Item, List<Item>>();
            void Reach(Item item)
            {
                if (reached.Add(item))
                    queue.Enqueue(item);
            }
            while (queue.TryDequeue(out var next))
            {
                foreach (var use in uses[next])
                {
                    if (use.If is not { } type || reached.Contains(type))
                        Reach(use.To);
                    else
                        (waiting.TryGetValue(type, out var list) ? list : waiting[type] = []).Add(use.To);
                }
                if (waiting.Remove(next, out var ready))
                    ready.ForEach(Reach);
            }
            return reached;
        }

        var byProgram = Reached(path => !IsTest(path));
        var byAny = Reached(_ => true);
        bool HasUser(Item item) => (TestsAreUsers(item.File) ? byAny : byProgram).Contains(item);
        // The members of an unused type leave with it, so the type stands for them.
        return declared.Where(item => !HasUser(item.Key) && (item.Symbol.ContainingType is not { } type || Places(type).Any(HasUser)))
            .Select(item => new Unused(item.Symbol.ToDisplayString(Format), $"{item.Key.File}:{item.Line}", byAny.Contains(item.Key))).ToList();
    }

    private static bool IsItem(SyntaxNode node)
        => node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax or MethodDeclarationSyntax or PropertyDeclarationSyntax or VariableDeclaratorSyntax { Parent.Parent: FieldDeclarationSyntax };

    private static IEnumerable<(Item Key, ISymbol Symbol, int Line, bool IsStart)> Declared(SemanticModel model)
        => model.SyntaxTree.GetRoot().DescendantNodes().Where(IsItem)
            .Select(node => (Node: node, Symbol: model.GetDeclaredSymbol(node)!))
            .Select(item => (new Item(model.SyntaxTree.FilePath, item.Node.SpanStart), item.Symbol, item.Node.GetLocation().GetLineSpan().StartLinePosition.Line + 1, IsStart(item.Node, item.Symbol, IsTest(model.SyntaxTree.FilePath))));

    // The start of a program: Main, the class Program of the compiler, and an activity of Android. The code outside each item starts too. A start of the tests: a test,
    // and a collection of tests.
    private static bool IsStart(SyntaxNode node, ISymbol symbol, bool test)
        => symbol is IMethodSymbol { Name: "Main", IsStatic: true } or INamedTypeSymbol { Name: "Program", ContainingType: null }
        || (node is MemberDeclarationSyntax member && member.AttributeLists.SelectMany(list => list.Attributes).Select(attribute => attribute.Name.ToString().Split('.')[^1])
            .Any(name => name == "Activity" || (test && (name.EndsWith("Fact", StringComparison.Ordinal) || name.EndsWith("Theory", StringComparison.Ordinal) || name == "CollectionDefinition"))));

    private static IEnumerable<Item> Places(ISymbol symbol) => symbol.DeclaringSyntaxReferences.Select(reference => new Item(reference.SyntaxTree.FilePath, reference.Span.Start));

    // Each name of a file that can mean an item, with the item that holds the name.
    private static IEnumerable<Use> Uses(SemanticModel model, ILookup<string, (Item Key, ISymbol Symbol)> names)
    {
        foreach (var name in model.SyntaxTree.GetRoot().DescendantNodes(node => node is not UsingDirectiveSyntax { Alias: null }).OfType<SimpleNameSyntax>())
        {
            var text = name.Identifier.ValueText;
            var isAttribute = name.Ancestors().TakeWhile(node => node is NameSyntax or AttributeSyntax).OfType<AttributeSyntax>().Any();
            if (!names.Contains(text) && !(isAttribute && names.Contains(text + "Attribute")))
                continue;
            var from = new Item(model.SyntaxTree.FilePath, name.Ancestors().FirstOrDefault(IsItem)?.SpanStart ?? -1);
            var info = model.GetSymbolInfo(name);
            ISymbol[] symbols = info.Symbol is { } symbol ? [symbol] : [.. info.CandidateSymbols];
            // A class that implements an interface does not use it.
            if (symbols is [INamedTypeSymbol { TypeKind: TypeKind.Interface }] && name.FirstAncestorOrSelf<BaseTypeSyntax>() is { } list && list.Type.Span.End == name.Span.End)
                continue;
            foreach (var to in symbols.SelectMany(Meant).SelectMany(Places))
                yield return new Use(from, to);
            // A name with no binding is no evidence for a type: it counts for a member only when something else uses its type.
            if (symbols.Length == 0)
                foreach (var (to, item) in names[text].Where(one => one.Symbol is IMethodSymbol { IsExtensionMethod: true } || !IsOfAPackage(model, name, names)))
                    foreach (var type in item is not IMethodSymbol { IsExtensionMethod: true } && item.ContainingType is { } holder ? Places(holder).Take(1).Cast<Item?>() : [null])
                        yield return new Use(from, to, type);
            foreach (var use in symbols.SelectMany(Implemented))
                yield return use;
        }
    }

    // True for a member of a type of a package: the type has a name, and no item has this name.
    private static bool IsOfAPackage(SemanticModel model, SimpleNameSyntax name, ILookup<string, (Item Key, ISymbol Symbol)> names)
    {
        var owner = name.Parent switch
        {
            MemberAccessExpressionSyntax access when access.Name == name => access.Expression,
            AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax { Parent: ObjectCreationExpressionSyntax made } } set when set.Left == name => made,
            _ => null,
        };
        if (owner is null)
            return false;
        var type = model.GetTypeInfo(owner).Type is { TypeKind: TypeKind.Error, Name: { Length: > 0 } known } ? known
            : owner is SimpleNameSyntax simple && model.GetSymbolInfo(simple) is { Symbol: null, CandidateSymbols.Length: 0 } ? simple.Identifier.ValueText : "";
        return type.Length > 1 && !names.Contains(type);
    }

    // The items that a name means: the item itself, and what it overrides.
    private static IEnumerable<ISymbol> Meant(ISymbol symbol)
    {
        symbol = (symbol as IMethodSymbol)?.ReducedFrom ?? symbol;
        for (ISymbol? each = symbol.OriginalDefinition; each is not null; each = ((each as IMethodSymbol)?.OverriddenMethod ?? (ISymbol?)(each as IPropertySymbol)?.OverriddenProperty)?.OriginalDefinition)
            yield return each;
        if (symbol is IMethodSymbol { MethodKind: MethodKind.Constructor })
            yield return symbol.ContainingType;
    }

    // A name of an implementation is a use of the member of the interface, if something uses the interface.
    private static IEnumerable<Use> Implemented(ISymbol symbol)
        => symbol is IMethodSymbol or IPropertySymbol && symbol.ContainingType is { TypeKind: not TypeKind.Interface } type
            ? type.AllInterfaces.SelectMany(one => one.GetMembers(symbol.Name)).SelectMany(member => Places(member.ContainingType.OriginalDefinition).SelectMany(from => Places(member.OriginalDefinition).Select(to => new Use(from, to))))
            : [];

    // What lives with an item and has no name in the source: the type that holds it, each part of a partial type, and the members
    // that a base type, an interface or the language calls.
    private static IEnumerable<Use> WithTheItem((Item Key, ISymbol Symbol, int Line, bool IsStart) item)
    {
        var with = item.Symbol.ContainingType is { } holder ? Places(holder) : [];
        if (item.Symbol is IMethodSymbol { PartialDefinitionPart: { } or null } method)
            with = with.Concat(new[] { method.PartialDefinitionPart, method.PartialImplementationPart }.OfType<ISymbol>().SelectMany(Places));
        if (item.Symbol is INamedTypeSymbol type)
        {
            // A base type or an interface of a package gives no symbol, so it can call each public or protected member.
            var hasUnknownBase = type.Interfaces.Append(type.BaseType).Any(one => one is { TypeKind: TypeKind.Error });
            // By name: a member whose type comes from a package does not match the member of its interface.
            var implemented = type.AllInterfaces.SelectMany(one => one.GetMembers()).Select(member => member.Name).ToHashSet(StringComparer.Ordinal);
            var hasLayout = type.GetAttributes().Any(one => one.AttributeClass?.Name is "StructLayoutAttribute" or "InlineArrayAttribute");
            for (var below = type.BaseType; below is not null; below = below.BaseType)
                with = with.Concat(below.GetMembers().Where(member => implemented.Contains(member.Name)).SelectMany(Places));
            with = with.Concat(Places(type)).Concat(type.GetMembers()
                .Where(member => (hasLayout && member is IFieldSymbol) || member.GetAttributes().Any(one => one.AttributeClass?.Name == "JsonIncludeAttribute")
                    || member.IsOverride || member is IMethodSymbol { ExplicitInterfaceImplementations.Length: > 0 } or IPropertySymbol { ExplicitInterfaceImplementations.Length: > 0 } || implemented.Contains(member.Name) || CalledByTheLanguage.Contains(member.Name)
                    || (hasUnknownBase && member is IMethodSymbol or IPropertySymbol && member.DeclaredAccessibility is Accessibility.Public or Accessibility.Protected))
                .SelectMany(Places));
        }
        return with.Select(to => new Use(item.Key, to));
    }
}
