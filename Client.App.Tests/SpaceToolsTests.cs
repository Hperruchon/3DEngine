using System.Globalization;
using Client.App.Ui;

namespace Client.App.Tests;

// `docs/design/annex.md` 6, part B (row B2.7, TASK-0672): each command of the window has one home, a tool that cannot act says what it waits
// for, and the tools say it in the language of the person.
[Collection(DearImGui.Collection)]
public sealed class SpaceToolsTests
{
    public SpaceToolsTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    // The commands of the bar at the top and of the menu of the views. They are in no space.
    private static readonly string[] Fixed =
    [
        "undo", "redo", "start", "frame", "open-project", "save", "save-as", "dimensions", "hidden-too", "home-view", "focus", "joints", "colours", "lines",
        "section", "top-view", "bottom-view", "front-view", "back-view", "left-view", "right-view", "3d-view", "circle-here",
    ];

    // The commands that need a state that the window of this test does not make: a joint in the hand, a sheet, a primitive, a flat view.
    private static readonly string[] Others =
    [
        "Fixed", "Pivot", "Slider", "Turning slide", "Ball", "Slide", "Joint limits", "Slide limits", "Status", "Set size", "Snap", "Show", "Scale the sheet views", "Export PDF", "Export SVG", "Export DXF", "Add view to sheet",
        "Images", "Save", "Edit sketch", "Circle here", "Lines", "Section", "Joints", "Colours", "Sheet page", "Hidden too",
    ];

    [Theory]
    [InlineData("fr")]
    [InlineData("en")]
    public async Task Each_Command_Has_One_Home(string language)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
        using var screen = await FitScreen.Open(1440, 900, false);
        var tools = new SpaceTools(screen.Ui.Pieces.Texts);
        var seen = new HashSet<string>(Others);
        screen.Select(null);
        See();
        screen.Select(screen.Lid);
        See();
        Assert.True(seen.Count > Others.Length + 25, $"The window gave {seen.Count} commands only.");
        bool HasHome(string command) => Fixed.Contains(tools.KeyOf(command)) || tools.Of([(command, () => { })], [], false).Any(tool => tool.Run is not null && tool.Key == tools.KeyOf(command));
        Assert.All(seen, command => Assert.True(HasHome(command), $"{command} has no home."));
        Assert.False(HasHome("A command with no home"));
        // Row B2.9: the command field shows a command only with a text.
        Assert.All(seen.Where(command => command != "Circle here"), command => Assert.True(WindowFrame.TextOf(tools.KeyOf(command)) is not null, $"{command} has no text."));

        void See() => seen.UnionWith(screen.Ui.Commands.Of([new LiveBody(screen.Lid, "Extrude", "Couvercle", true), new LiveBody(screen.Box, "Extrude", "Boîte", true)], screen.Selection).Select(command => command.Name));
    }

    // Each tool of a sketch is in « Dessiner », so a phone has them all in the bar and in "Plus".
    [Fact]
    public void Each_Tool_Of_A_Sketch_Is_In_Dessiner()
    {
        var texts = WindowTexts.Of(CultureInfo.CurrentUICulture);
        var controls = new SketchControls(texts);
        var sketch = new Design.Core.Queries.SketchInfo(Guid.NewGuid(), Guid.NewGuid(), null, [], [], [new(Guid.NewGuid(), Guid.NewGuid(), 4)], [], [], true, 0);
        controls.Take(new SketchPanel([sketch], sketch, Client.Core.Sketching.SketchToolKind.Line, true, [], null), small: true);
        var commands = controls.Commands([], "mm", _ => { }).ToList();
        Assert.Equal(["Rectangle", "Line", "Select", "Circle", "Arc", "Finish", "Next point", "End line", "Close contour", "Constraint", "Extrude", "Drill circle"], commands.Select(command => command.Name));

        foreach (var (small, contour, bar) in new[]
        {
            (false, false, "rectangle circle line arc constraint extrude finish"),
            (false, true, "rectangle circle line arc constraint extrude finish"),
            (true, false, "extrude constraint rectangle finish"),
            (true, true, "line arc constraint finish"),
        })
        {
            var all = new SpaceTools(texts).Of(commands, [], sketching: true, parts: true, small, contour).Where(tool => tool.Space == Space.Draw).ToList();
            Assert.Equal(commands.Count, all.Count(tool => tool.Run is not null));
            Assert.Equal(bar, string.Join(' ', all.Where(tool => tool.Slot > 0).OrderBy(tool => tool.Slot).Select(tool => tool.Key)));
            Assert.Equal("constraint drill-circle extrude", string.Join(' ', all.Where(tool => tool.Ring is not null).Select(tool => tool.Key).Order()));
        }
    }

    // A tool of a bar that cannot act stays in its place and says what it waits for. A tool of "Plus" that cannot act does not show.
    [Fact]
    public void A_Tool_That_Cannot_Act_Says_What_It_Waits_For()
    {
        var texts = WindowTexts.Of(CultureInfo.CurrentUICulture);
        var tools = new SpaceTools(texts).Of([], [], sketching: false);
        Assert.Equal(["rectangle", "circle", "extrude", "hole", "repeat", "named-sizes", "round", "hollow", "snap", "function", "joint", "lid", "fix-here", "wire", "balance", "strength", "export-stl", "sheet-page", "standard-views", "materials"], tools.Select(tool => tool.Key));
        Assert.All(tools, tool => Assert.True(tool.Run is null && tool.Slot > 0 && tool.Hint.Length > 10, $"{tool.Key} says nothing."));
        Assert.Equal(texts.Get("hint.extrude"), tools.Single(tool => tool.Key == "extrude").Hint);

        // While a sketch is open, a tool of a part waits for its end.
        Assert.Equal(texts.Get("hint.finish"), new SpaceTools(texts).Of([], [], sketching: true).Single(tool => tool.Key == "function").Hint);
    }

    // « Cercle » with no sketch opens a sketch on the ground, waits for it, and then takes the tool. It waits for 120 frames at most.
    [Fact]
    public void Cercle_Opens_A_Sketch_And_Then_Takes_Its_Tool()
    {
        var (opened, circles, onFace) = (0, 0, 0);
        (string, Action) ground = ("Sketch XY", () => opened++), circle = ("Circle", () => circles++), face = ("Circle here", () => onFace++);
        var tools = new SpaceTools(WindowTexts.Of(CultureInfo.CurrentUICulture));
        Circle([ground]).Run!();
        Assert.Equal((1, 0), (opened, circles));
        Circle([ground]);
        Circle([circle]);
        Assert.Equal((1, 1), (opened, circles));
        Circle([circle]);
        Assert.Equal(1, circles);

        // A face in the hand comes before the ground.
        Circle([ground, face]).Run!();
        Assert.Equal((1, 1), (opened, onFace));
        for (var frame = 0; frame < 120; frame++)
            Circle([ground]);
        Circle([circle]);
        Assert.Equal(1, circles);

        SpaceTool Circle((string, Action)[] commands) => tools.Of(commands, [], false).Single(tool => tool.Key == "circle");
    }
}
