using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Design.Contracts;

namespace Client.App.Tests;

// `docs/design/screens.md` 2.1 and 2.2 (row B2.7, TASK-0672): "Pièces", the one list of the parts.
[Collection(DearImGui.Collection)]
public sealed class PartsListTests
{
    private static readonly Vector2 Wide = new(1440, 900), Phone = new(384, 823);

    public PartsListTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    private static List<LiveBody> Bodies(int count) => [.. Enumerable.Range(1, count).Select(i => new LiveBody(new Guid(i, 0, 0, new byte[8]), "Box", $"Planche {i}", true))];

    // A press on a line takes the part. On a phone the list goes, and the part shows. A line has the room of a finger, or of a pointer.
    [Theory]
    [InlineData(1440, 900, 30f)]
    [InlineData(384, 823, 48f)]
    [InlineData(360, 640, 48f)]
    public void A_Press_On_A_Line_Takes_The_Part(int width, int height, float least)
    {
        var display = new Vector2(width, height);
        using var ui = new WindowUi(string.Empty, Document.Millimetre, width < 1000);
        var bodies = Bodies(3);
        ui.Pieces.PartsList.Restore(true);
        Frames(ui, display, bodies);
        var line = ui.ItemRectangle(PartsList.LineItem(bodies[1].Id))!.Value;
        Assert.True(line.W - line.Y >= least, $"The line {line} is lower than {least}.");
        BarHand.Press(ui, PartsList.LineItem(bodies[1].Id), samples => Step(ui, display, bodies, samples), width < 1000 ? DeviceKind.Touch : DeviceKind.Mouse);
        Assert.Contains(new SelectBodyAction(bodies[1].Id), ui.TakeActions());
        Assert.Equal(width >= 1000, ui.Pieces.PartsList.Open);
    }

    // From 8 parts a field filters the lines, with no regard to the case. The button of the head closes the list, and the device keeps that.
    [Fact]
    public void The_Field_Filters_The_Lines_And_The_List_Closes()
    {
        using var ui = new WindowUi(string.Empty, Document.Millimetre);
        ui.Pieces.PartsList.Restore(true);
        Frames(ui, Wide, Bodies(PartsList.FilterFrom - 1));
        Assert.Null(ui.ItemRectangle(PartsList.FilterItem));
        var bodies = Bodies(12);
        Frames(ui, Wide, bodies);
        Assert.Equal(12, ui.Pieces.PartsList.Shown.Count);
        BarHand.Press(ui, PartsList.FilterItem, samples => Step(ui, Wide, bodies, samples));
        Step(ui, Wide, bodies, new TextSample("planche 1", 0));
        Frames(ui, Wide, bodies);
        Assert.Equal([bodies[0].Id, bodies[9].Id, bodies[10].Id, bodies[11].Id], ui.Pieces.PartsList.Shown.Select(line => line.Id));

        BarHand.Press(ui, PartsList.CloseItem, samples => Step(ui, Wide, bodies, samples));
        Assert.False(ui.Pieces.PartsList.Open);
        Assert.Contains(new KeepListsAction(new OpenLists(false, true, true)), ui.TakeActions());
    }

    // A long list stays over the bars and scrolls; on a PC the scene keeps the room at its right.
    [Fact]
    public void A_Long_List_Stays_Over_The_Bars()
    {
        foreach (var display in new[] { Wide, Phone, new Vector2(823, 384) })
        {
            using var ui = new WindowUi(string.Empty, Document.Millimetre);
            var bodies = Bodies(60);
            ui.Pieces.PartsList.Restore(true);
            Frames(ui, display, bodies);
            var bottom = Enum.GetValues<Space>().Min(space => ui.ItemRectangle(SpaceBar.SpaceItem(space))!.Value.Y);
            var close = ui.ItemRectangle(PartsList.CloseItem)!.Value;
            var middle = close.X - 60f;
            var end = Enumerable.Range(0, (int)display.Y).Last(y => ui.Pieces.PartsList.Covers(middle, y));
            Assert.True(close.Y > 0f && end < (display == Wide ? display.Y - SpaceBar.WideTools : bottom), $"{display}: the list ends at {end}.");
        }

        using var wide = new WindowUi(string.Empty, Document.Millimetre);
        var before = wide.Pieces.Reserve(Vector4.Zero, Wide, home: false, waits: false);
        wide.Pieces.PartsList.Restore(true);
        Assert.Equal(before + new Vector4(PartsList.Room, 0f, 0f, 0f), wide.Pieces.Reserve(Vector4.Zero, Wide, home: false, waits: false));
        Assert.Equal(Vector4.Zero, wide.Pieces.Reserve(Vector4.Zero, Wide, home: true, waits: false));
    }

    private static void Frames(WindowUi ui, Vector2 display, List<LiveBody> bodies)
    {
        for (var i = 0; i < 4; i++)
            Step(ui, display, bodies);
    }

    private static void Step(WindowUi ui, Vector2 display, List<LiveBody> bodies, params InputSample[] samples)
    {
        ui.Route(samples);
        ui.Frame(1f / 60f, display, Vector2.One, bodies, null, new DocumentLine("boite.3de", null));
    }
}
