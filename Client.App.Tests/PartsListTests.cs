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
        using var ui = new AppWindow(Document.Millimetre, width < 1000);
        var bodies = Bodies(3);
        ui.Pieces.PartsList.Restore(true);
        Frames(ui, display, bodies);
        var line = ui.ItemRectangle(PartsList.LineItem(bodies[1].Id))!.Value;
        Assert.True(line.W - line.Y >= least, $"The line {line} is lower than {least}.");
        BarHand.Press(ui, PartsList.LineItem(bodies[1].Id), samples => Step(ui, display, bodies, samples), width < 1000 ? DeviceKind.Touch : DeviceKind.Mouse);
        Assert.Contains(new SelectBodyAction(bodies[1].Id), ui.TakeActions());
        Assert.Equal(width >= 1000, ui.Pieces.PartsList.Open);
    }

    private static void Frames(AppWindow ui, Vector2 display, List<LiveBody> bodies)
    {
        for (var i = 0; i < 4; i++)
            Step(ui, display, bodies);
    }

    private static void Step(AppWindow ui, Vector2 display, List<LiveBody> bodies, params InputSample[] samples)
    {
        ui.Route(samples);
        ui.Frame(1f / 60f, display, Vector2.One, bodies, null, new DocumentLine("boite.3de", null));
    }
}
