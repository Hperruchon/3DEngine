using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;

namespace Client.App.Tests;

// `docs/design/screens.md` 2.1, 2.2 and 4.6 (row B2.7, TASK-0672): what the frame of the window does between its pieces: Escape and Back, the lists
// that a space opens, the lists that the device keeps, and the room of the bars.
[Collection(DearImGui.Collection)]
public sealed class WindowFrameTests
{
    private static readonly KeySample Down = new(InputKey.Escape, true, KeyModifiers.None, 0), Up = new(InputKey.Escape, false, KeyModifiers.None, 0);

    public WindowFrameTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    // Back of a phone is Escape. It closes one thing at a time: the open menu, then the part in the hand, then the space.
    [Theory]
    [InlineData(1440, 900, false)]
    [InlineData(384, 823, true)]
    public async Task Back_Closes_One_Thing_At_A_Time(int width, int height, bool phone)
    {
        using var screen = await FitScreen.Open((uint)width, (uint)height, phone);
        var pieces = screen.Ui.Pieces;
        screen.Press(SpaceBar.SpaceItem(Space.Assemble));
        screen.Select(screen.Lid);
        screen.Frame();
        screen.Press(SpaceBar.MoreItem);
        Assert.True(pieces.SpaceBar.MenuOpen);
        Back();
        Assert.Equal((false, screen.Lid, Space.Assemble), (pieces.SpaceBar.MenuOpen, screen.Selection, pieces.SpaceBar.Current));

        // The old window closes the part: the frame leaves the space alone.
        Back();
        Assert.Equal(Space.Assemble, pieces.SpaceBar.Current);
        screen.Select(null);
        screen.Frame();
        Back();
        Assert.Equal(Space.Draw, pieces.SpaceBar.Current);

        // The list of the parts is a sheet on a phone, so Back closes it. On a PC it is a column, and it stays.
        screen.Press(SpaceBar.SpaceItem(Space.Make));
        Assert.True(pieces.PartsList.Open);
        Back();
        Assert.Equal((!phone, phone ? Space.Make : Space.Draw), (pieces.PartsList.Open || !phone, pieces.SpaceBar.Current));

        void Back()
        {
            screen.Frame(Down);
            screen.Frame(Up);
            screen.Frame();
        }
    }

    // « Fabriquer » opens the parts and « Vérifier » opens the checks. A second press closes the list, and the space opens it closed the next time.
    [Theory]
    [InlineData(1440, 900, false)]
    [InlineData(384, 823, true)]
    public async Task A_Space_Opens_Its_List_And_The_Person_Can_Close_It(int width, int height, bool phone)
    {
        using var screen = await FitScreen.Open((uint)width, (uint)height, phone);
        var pieces = screen.Ui.Pieces;
        await screen.Wait();
        if (pieces.SpaceBar.Current == Space.Check)
            screen.Press(SpaceBar.SpaceItem(Space.Draw));
        screen.Press(SpaceBar.SpaceItem(Space.Check));
        Assert.True(pieces.CheckList.Open);
        screen.Press(SpaceBar.SpaceItem(Space.Make));
        Assert.True(pieces.PartsList.Open);
        screen.Press(SpaceBar.SpaceItem(Space.Make));
        Assert.False(pieces.PartsList.Open);
        screen.Press(SpaceBar.SpaceItem(Space.Draw));
        screen.Press(SpaceBar.SpaceItem(Space.Make));
        Assert.False(pieces.PartsList.Open);
        screen.Press(SpaceBar.SpaceItem(Space.Check));
        screen.Press(SpaceBar.SpaceItem(Space.Check));
        Assert.False(pieces.CheckList.Open);
    }

    // The device keeps the lists in its own file, beside the place of the card. A file with a wrong value gives the first lists.
    [Fact]
    public void The_Device_Keeps_The_Lists()
    {
        var file = Path.Combine(Path.GetTempPath(), $"b27-{Guid.NewGuid():N}.json");
        try
        {
            Assert.Equal(new OpenLists(false, true, true), new DeviceSettings(file).OpenLists);
            new DeviceSettings(file).AnswerCard = (AnswerPlace.Bottom, true);
            new DeviceSettings(file).OpenLists = new OpenLists(true, false, false);
            Assert.Equal(new OpenLists(true, false, false), new DeviceSettings(file).OpenLists);
            Assert.Equal((AnswerPlace.Bottom, true), new DeviceSettings(file).AnswerCard);
            File.WriteAllText(file, "{\"openLists\":{\"parts\":\"yes\"}}");
            Assert.Equal(new OpenLists(false, true, true), new DeviceSettings(file).OpenLists);
        }
        finally
        {
            File.Delete(file);
        }

        var pieces = new WindowFrame(WindowTexts.Of(CultureInfo.CurrentUICulture));
        pieces.RestoreLists(new OpenLists(true, true, false));
        Assert.Equal((true, false, false), (pieces.PartsList.Open, pieces.CheckList.Open, pieces.PartsList.Changed));
    }

    // The bars wait on a phone with an open pad, and on a short phone or a phone on its side with a proposal. A PC keeps them.
    [Fact]
    public void The_Bars_Wait_Only_Where_There_Is_No_Room()
    {
        Vector2 wide = new(1440, 900), phone = new(384, 823), low = new(384, 640), side = new(823, 384);
        Assert.Equal([false, true, true, true], new[] { wide, phone, low, side }.Select(display => WindowFrame.Waits(display, pad: true, proposal: false)));
        Assert.Equal([false, false, true, true], new[] { wide, phone, low, side }.Select(display => WindowFrame.Waits(display, pad: false, proposal: true)));
        Assert.DoesNotContain(true, new[] { wide, phone, low, side }.Select(display => WindowFrame.Waits(display, pad: false, proposal: false)));
        var pieces = new WindowFrame(WindowTexts.Of(CultureInfo.CurrentUICulture));
        Assert.Equal(new Vector4(0f, 52f, 0f, 114f), pieces.Reserve(Vector4.Zero, phone, home: false, waits: false));
        Assert.Equal(new Vector4(0f, 52f, 0f, 60f), pieces.Reserve(Vector4.Zero, side, home: false, waits: false));
        Assert.Equal(new Vector4(0f, 64f, 0f, 78f), pieces.Reserve(Vector4.Zero, wide, home: false, waits: false));
        Assert.Equal(new Vector4(1f, 2f, 3f, 4f), pieces.Reserve(new Vector4(1f, 2f, 3f, 4f), phone, home: false, waits: true));
    }
}
