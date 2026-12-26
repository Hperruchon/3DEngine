using System.Globalization;
using System.Numerics;
using System.Text.Json.Nodes;
using Client.App.Ui;
using Client.Core.Input;
using Client.Vulkan;
using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row B2.8 (TASK-0673, ADR-0309 items 1 to 3): the ring gives each tool one direction, a slide takes the tool of its direction, and the
// ring stays on the display of each size.
[Collection(DearImGui.Collection)]
public sealed class ToolRingTests
{
    private static readonly Vector2 Desktop = new(1440, 900);

    public ToolRingTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    private static SpaceTool Tool(string key, int? ring, Action? run) => new(Space.Assemble, key, key, "place", 0, run, false, "", ring, null);

    // Each tool of the window, as a frame in which each command is possible.
    private static IReadOnlyList<SpaceTool> All()
    {
        var folder = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(folder, "3DEngine.sln")))
            folder = Path.GetDirectoryName(folder)!;
        var texts = WindowTexts.Of(CultureInfo.CurrentUICulture);
        var keys = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "Client.App", "Texts", "fr.json")))!.AsObject().Select(text => text.Key).Where(key => key.StartsWith("tool.", StringComparison.Ordinal)).Select(key => key[5..]);
        return new SpaceTools(texts).Of([.. keys.Append(texts.Get("fit.open")).Append(texts.Get("strength.open")).Select(key => (key, new Action(() => { })))], [], sketching: true);
    }

    // The faults of the directions: a tool with two directions, or two tools of one ring in one direction. « Cacher » and « Montrer » never show together.
    private static IReadOnlyList<string> Faults(IReadOnlyList<SpaceTool> tools)
    {
        var two = tools.Where(tool => tool.Ring is not null).GroupBy(tool => tool.Key).Where(tool => tool.Select(one => one.Ring).Distinct().Count() > 1).Select(tool => $"{tool.Key} has two directions.");
        var shared = Enum.GetValues<Space>().SelectMany(space => SpaceTools.RingOf(tools, space).Where(tool => tool.Key != "show").DistinctBy(tool => tool.Key).GroupBy(tool => tool.Ring).Where(way => way.Count() > 1)
            .Select(way => $"{space}: {string.Join(", ", way.Select(tool => tool.Key))} have one direction."));
        return [.. two.Concat(shared), .. tools.Where(tool => tool.Ring is < 0 or > 7).Select(tool => $"{tool.Key} has no direction.")];
    }

    [Fact]
    public void One_Tool_Has_One_Direction()
    {
        var all = All();
        Assert.Empty(Faults(all));
        Assert.Equal(["constraint", "drill-circle", "extrude", "fix-here", "function", "hide", "hole", "hollow", "joint", "lid", "motor", "repeat", "round", "show", "snap", "wire"], all.Where(tool => tool.Ring is not null).Select(tool => tool.Key).Distinct().Order(StringComparer.Ordinal));
        Assert.Equal(["circle has two directions.", "Draw: extrude, line have one direction."], Faults([Tool("circle", 2, null) with { Space = Space.Draw }, Tool("extrude", 0, null) with { Space = Space.Draw }, Tool("circle", 0, null) with { Space = Space.Draw }, Tool("line", 0, null) with { Space = Space.Draw }]));
        Assert.NotEmpty(Faults([Tool("snap", 0, null), Tool("joint", 0, null)]));
    }

    // A slide of more than 32 pixels takes the tool of its direction. A short slide keeps the ring open. A slide between two tools, or to no tool, takes none.
    [Fact]
    public void A_Slide_Takes_The_Tool_Of_Its_Direction()
    {
        const double Half = 0.70710678;
        (double X, double Y)[] ways = [(0, -1), (Half, -Half), (1, 0), (Half, Half), (0, 1), (-Half, Half), (-1, 0), (-Half, -Half)];
        var tools = ways.Select((_, way) => Tool($"tool{way}", way, () => { })).ToList();
        for (var way = 0; way < 8; way++)
        {
            Assert.Equal($"tool{way}", Slide(tools, ways[way], 33));
            Assert.Null(Slide(tools, ways[way], 31));
            // 40 degrees beside a tool that has no neighbour is too far for 55 degrees and near for 50.
            Assert.Equal($"tool{way}", Slide([tools[way]], Turned(ways[way], 50), 60));
            Assert.Null(Slide([tools[way]], Turned(ways[way], 55), 60));
            Assert.Null(Slide([tools[way]], Turned(ways[way], 180), 60));
        }

        // A tool that waits does not show, so a slide does not take it.
        Assert.Null(Slide([tools[0], Tool("waits", 2, null)], ways[2], 60));

        static (double X, double Y) Turned((double X, double Y) way, double degrees)
        {
            var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
            return ((way.X * cos) - (way.Y * sin), (way.X * sin) + (way.Y * cos));
        }

        static string? Slide(IReadOnlyList<SpaceTool> tools, (double X, double Y) way, double length)
        {
            var ring = new ToolRing();
            ring.Open(700, 450);
            Assert.Null(ring.Place(Desktop, 90, tools).Taken);
            ring.Aim(700 + (way.X * length), 450 + (way.Y * length));
            Assert.Null(ring.Place(Desktop, 90, tools).Taken);
            var aimed = ring.Aimed;
            ring.End(700 + (way.X * length), 450 + (way.Y * length));
            var taken = ring.Place(Desktop, 90, tools).Taken;
            Assert.Equal(aimed, taken?.Key);
            Assert.Equal(taken is null, ring.Shown);
            return taken?.Key;
        }
    }

    // The disc is complete on the display and over no bar, from each place of the finger. A display with no room has it in the middle.
    [Theory]
    [InlineData(1440, 900)]
    [InlineData(384, 823)]
    [InlineData(360, 640)]
    [InlineData(823, 384)]
    public void The_Ring_Stays_On_The_Display(int width, int height)
    {
        var display = new Vector2(width, height);
        const float Low = 90f;
        var tools = Enumerable.Range(0, 8).Select(way => Tool($"tool{way}", way, () => { })).ToList();
        foreach (var (x, y) in new[] { (0, 0), (width, 0), (0, height), (width, height), (width / 2, height / 2) })
        {
            var ring = new ToolRing();
            ring.Open(x, y);
            var items = ring.Place(display, Low, tools).Ring.ToDictionary(tool => tool.Tool.Key, tool => new Vector4(tool.At, tool.At.X + ToolRing.Size.X, tool.At.Y + ToolRing.Size.Y));
            Assert.Equal(8, items.Count);
            var bottom = height - Low + (height < 400 ? 48f : 0f);
            Assert.All(items, item => Assert.True(item.Value.X >= 0 && item.Value.Y >= 0 && item.Value.Z <= width && item.Value.W <= bottom, $"{item} from {x},{y}"));
            var boxes = items.Values.ToList();
            Assert.All(boxes, box => Assert.DoesNotContain(boxes, other => other != box && box.X < other.Z - 1 && other.X < box.Z - 1 && box.Y < other.W - 1 && other.Y < box.W - 1));
        }
    }

    // A ring with no tool closes, so nothing invisible has the next tap.
    [Fact]
    public void A_Ring_With_No_Tool_Closes()
    {
        var ring = new ToolRing();
        ring.Open(300, 300);
        Assert.True(ring.Covers(300, 300));
        ring.Place(Desktop, 90, [Tool("waits", 2, null), Tool("line", null, () => { })]);
        Assert.False(ring.Shown);
        Assert.False(ring.Covers(300, 300));
    }

    // The ring in the window: the tools of the space act on the part under the finger, and « Cacher » is in each ring.
    [Theory]
    [InlineData(1440, 900, false)]
    [InlineData(384, 823, true)]
    [InlineData(823, 384, true)]
    public Task A_Person_Takes_A_Tool_Of_The_Ring(int width, int height, bool phone) => Walk((uint)width, (uint)height, phone, null);

    [VulkanImageFact]
    public async Task The_Ring_Has_Its_Picture()
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        await Walk(1440, 900, false, device);
        await Walk(384, 823, true, device);
        await Walk(823, 384, true, device);
    }

    private static async Task Walk(uint width, uint height, bool phone, GraphicsDevice? pictures)
    {
        using var screen = await FitScreen.Open(width, height, phone);
        await screen.Wait();
        var pieces = screen.Ui.Pieces;
        screen.Press(SpaceBar.SpaceItem(Space.Assemble));
        if (pieces.PartsList.Open)
            screen.Press(TopBar.PartsItem);
        screen.Select(screen.Lid);
        screen.Frame();
        Assert.True(pieces.RingMay);
        pieces.ToolRing.Open(width / 2.0, height / 2.0);
        screen.Frame();
        // No face is in the hand, so « Placer » waits and is not in the ring.
        Assert.Equal(["function", "joint", "lid", "fix-here", "wire", "hide"], pieces.ToolRing.Tools);
        Look("assemble");
        screen.Press(ToolRing.ToolItem("function"));
        Assert.False(pieces.ToolRing.Shown);
        Assert.Equal(screen.Lid, pieces.FunctionTool.Body);
        Assert.True(screen.Escape());

        // Back closes the ring and nothing more.
        pieces.ToolRing.Open(5, 5);
        screen.Frame();
        screen.Frame(new KeySample(InputKey.Escape, true, KeyModifiers.None, 0));
        screen.Frame(new KeySample(InputKey.Escape, false, KeyModifiers.None, 0));
        Assert.False(pieces.ToolRing.Shown);
        Assert.Equal((Space.Assemble, screen.Lid), (pieces.SpaceBar.Current, screen.Selection));

        // In « Vérifier », « Cacher » is the ring.
        pieces.SpaceBar.Go(Space.Check);
        pieces.ToolRing.Open(width / 2.0, height / 2.0);
        screen.Frame();
        Assert.Equal(["hide"], pieces.ToolRing.Tools);
        var before = screen.Log().Count;
        pieces.ToolRing.Close();
        screen.Frame();
        Assert.Equal(before, screen.Log().Count);

        void Look(string name)
        {
            if (pictures is not null)
                screen.Picture(pictures, $"ring-{name}");
        }
    }

    // The letters of the table, in the space of their tool. A letter with Ctrl, or in a page, is not a tool.
    [Fact]
    public async Task A_Letter_Takes_Its_Tool()
    {
        using var screen = await FitScreen.Open(1440, 900, false);
        await screen.Wait();
        var pieces = screen.Ui.Pieces;
        screen.Select(screen.Lid);
        Key(InputKey.N, KeyModifiers.Control);
        Assert.Null(pieces.FunctionTool.Body);
        Key(InputKey.N);
        Assert.Equal(screen.Lid, pieces.FunctionTool.Body);
        Assert.Equal(Space.Assemble, pieces.SpaceBar.Current);
        screen.Escape();
        var parts = pieces.PartsList.Open;
        Key(InputKey.C);
        Assert.Equal(!parts, pieces.PartsList.Open);
        Assert.Null(pieces.RemoveCard.Shown);
        Key(InputKey.I);
        Assert.Equal(screen.Lid, screen.Ui.Commands.Focus);
        Key(InputKey.I);
        Assert.Null(screen.Ui.Commands.Focus);
        Key(InputKey.Delete);
        await screen.Wait();
        Assert.True(pieces.RemoveCard.Shown is not null || screen.Log()[^1] is RemoveBodyCommand);

        void Key(InputKey key, KeyModifiers with = KeyModifiers.None)
        {
            screen.Frame(new KeySample(key, true, with, 0));
            screen.Frame(new KeySample(key, false, KeyModifiers.None, 0));
            screen.Frame();
        }
    }

    // The second use of a tool from the bar says the faster way, one time, and the device keeps that it did.
    [Fact]
    public async Task The_Faster_Way_Shows_One_Time()
    {
        using var screen = await FitScreen.Open(1440, 900, false);
        await screen.Wait();
        var bar = screen.Ui.Pieces.SpaceBar;
        screen.Press(SpaceBar.SpaceItem(Space.Assemble));
        screen.Select(screen.Lid);
        Use();
        Assert.False(bar.Faster);
        Use();
        Assert.True(bar.Faster);
        Assert.Equal("Plus vite : appuie longtemps au même endroit. Fonction est en haut à droite.", bar.HintShown);
        bar.Faster = true;
        screen.Press(SpaceBar.SpaceItem(Space.Check));
        screen.Press(SpaceBar.SpaceItem(Space.Assemble));
        Use();
        Use();
        Assert.DoesNotContain("Plus vite", bar.HintShown ?? "", StringComparison.Ordinal);

        void Use()
        {
            screen.Press(SpaceBar.ToolItem("function"));
            screen.Escape();
        }
    }
}
