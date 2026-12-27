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
    public ToolRingTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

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

    // The ring in the window: the tools of the space act on the part under the finger, and « Cacher » is in each ring.
    [Theory]
    [InlineData(1440, 900, false)]
    [InlineData(384, 823, true)]
    [InlineData(823, 384, true)]
    public Task A_Person_Takes_A_Tool_Of_The_Ring(int width, int height, bool phone) => Walk((uint)width, (uint)height, phone, null);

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
}
