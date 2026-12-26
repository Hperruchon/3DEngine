using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Design.Contracts;

namespace Client.App.Tests;

// Row B2.14 (TASK-0682): the four lines of a section in the menu of the views, by a tap, on a computer and on a phone.
[Collection(DearImGui.Collection)]
public sealed class SectionControlsTests : IDisposable
{
    private static readonly LiveBody Plate = new(Guid.Parse("14000000-0000-0000-0000-000000000002"), "Box", "Plaque", true);

    private readonly CultureInfo _culture = CultureInfo.CurrentUICulture;

    public SectionControlsTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    public void Dispose() => CultureInfo.CurrentUICulture = _culture;

    private static void Frame(WindowUi ui, Vector2 display, params InputSample[] samples)
    {
        ui.Route(samples);
        ui.Frame(1f / 60f, display, Vector2.One, [Plate], null, new DocumentLine("plaque.3de", null));
    }

    private static void Press(WindowUi ui, Vector2 display, string item)
    {
        var box = ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No item {item} at {display}.");
        var at = new Vector2((box.X + box.Z) / 2f, (box.Y + box.W) / 2f);
        Frame(ui, display, new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Down, 0));
        Frame(ui, display, new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Up, 50_000_000));
        Frame(ui, display);
        Frame(ui, display);
    }

    // A line of the menu of the views. On a phone the menu of the bar holds the menu of the views.
    private static void Choose(WindowUi ui, Vector2 display, bool phone, string command)
    {
        if (ui.ItemRectangle(ViewControls.LineItem(command)) is null)
        {
            Press(ui, display, phone ? ViewControls.MoreItem : ViewControls.ViewsItem);
            if (phone)
                Press(ui, display, ViewControls.LineItem("views"));
        }

        Press(ui, display, ViewControls.LineItem(command));
    }

    // A press starts the section, takes the next plane, opens the pad with its French name, turns the side and ends the section.
    [Theory]
    [InlineData(1440, 900, false)]
    [InlineData(384, 823, true)]
    public void Each_Line_Of_The_Section_Does_Its_Work(int width, int height, bool phone)
    {
        var display = new Vector2(width, height);
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        var section = ui.Pieces.SectionControls;
        section.SectionBox = ((-20, 0, 0), (30, 30, 8));
        for (var i = 0; i < 3; i++)
            Frame(ui, display);

        Choose(ui, display, phone, "section");
        Assert.Equal(new SectionState(SectionControls.DefaultSectionPlane, 15, false), section.Section);

        Choose(ui, display, phone, "section-plane");
        Assert.Equal("YZ", section.Section?.Plane.Name);
        Assert.Equal(5, section.Section?.Offset);

        Choose(ui, display, phone, "section-flip");
        Assert.True(section.Section?.Flip);

        Choose(ui, display, phone, "section-offset");
        Assert.Equal("Coupe\u00A0: distance", ui.Pieces.NumberPad.Pad?.Title);
        Press(ui, display, NumberPad.Item("Clear"));
        Frame(ui, display, new TextSample("12", 0));
        Frame(ui, display, new KeySample(InputKey.Enter, true, KeyModifiers.None, 0));
        Frame(ui, display);
        Assert.Null(ui.Pieces.NumberPad.Pad);
        Assert.Equal(12, section.Section?.Offset);

        Choose(ui, display, phone, "section");
        Assert.Null(section.Section);
        Assert.Empty(ui.TakeActions());
    }
}
