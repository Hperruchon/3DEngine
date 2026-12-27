using System.Globalization;
using Client.App.Ui;
using Client.Vulkan;
using System.Numerics;

namespace Client.App.Tests;

// `docs/design/screens.md` 2.1, 2.2 and 4.6, and annex 6, part B (row B2.7, TASK-0672): the five spaces and the bar of their tools, as
// a person uses them on a PC and on a phone.
[Collection(DearImGui.Collection)]
public sealed class SpaceBarTests
{
    public SpaceBarTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    [Theory]
    [InlineData(1440, 900, false)]
    [InlineData(1024, 768, false)]
    [InlineData(384, 823, true)]
    [InlineData(384, 700, true)]
    [InlineData(360, 640, true)]
    [InlineData(823, 384, true)]
    public async Task A_Person_Changes_The_Space(int width, int height, bool phone) => await Walk((uint)width, (uint)height, phone, null);

    // The top bar says how many checks nobody verified. It says it in each space.
    [Fact]
    public async Task The_Top_Bar_Says_What_Is_Not_Verified()
    {
        using var screen = await FitScreen.Open(1440, 900, false);
        await screen.Wait();
        var count = screen.Ui.Pieces.CheckList.Summary?.Count;
        Assert.True(count > 0, $"{count} lines.");
        Assert.Contains(WindowTexts.Say("summary.not-verified", count), screen.Ui.Pieces.TopBar.Shown.State);
    }

    private static async Task Walk(uint width, uint height, bool phone, GraphicsDevice? pictures)
    {
        using var screen = await FitScreen.Open(width, height, phone, functions: true);
        var pieces = screen.Ui.Pieces;
        pieces.SpaceBar.Go(Space.Draw);
        await screen.Wait();
        screen.Frame();
        Look("draw");
        Assert.False(pieces.PartsList.Open);
        screen.Press(SpaceBar.MoreItem);
        Look("draw-more");
        screen.Press(SpaceBar.CloseItem);

        screen.Press(SpaceBar.SpaceItem(Space.Assemble));
        Assert.Equal(Space.Assemble, pieces.SpaceBar.Current);
        screen.Select(screen.Lid);
        screen.Frame();
        Look("assemble-lid");
        screen.Select(null);

        screen.Press(SpaceBar.SpaceItem(Space.Animate));
        Assert.Empty(pieces.SpaceBar.Shown);
        Look("animate");

        screen.Press(SpaceBar.SpaceItem(Space.Check));
        await screen.Wait();
        Look("check");

        screen.Press(SpaceBar.SpaceItem(Space.Make));
        Assert.True(pieces.PartsList.Open);
        Look("make");

        // The list of the parts, and Back of a phone, which closes the front thing first and the space last.
        if (!pieces.PartsList.Open)
            screen.Press(phone && screen.Ui.ItemRectangle(TopBar.PartsItem) is null ? ViewControls.MoreItem : TopBar.PartsItem);
        Assert.True(pieces.PartsList.Open);
        Look("parts");

        void Look(string name)
        {
            for (var i = 0; i < 3; i++)
                screen.Frame();
            if (pictures is not null)
                screen.Picture(pictures, "space-" + name);
        }
    }
}
