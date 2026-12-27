using System.Numerics;
using Design.Contracts.Sketch;
using Design.Core.Queries;
using Client.Core.Sketching;
using Client.Core.Input;
using Client.Core.Numeric;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// The pad in the panel of the desktop (ADR-0032 items 3 to 6, TASK-0094), with no GPU: the
// buttons that open it, a tap and a click on its buttons, the keyboard that gives the same
// states, the keys that it takes while it is open, and the size of its controls.
[Collection(DearImGui.Collection)]
public sealed class NumberPadTests
{
    private static readonly Vector2 Display = new(720, 1280);

    private static readonly LiveBody Body = new(Guid.Parse("22222222-0000-0000-0000-000000000000"), "Box", null, true);

    // A body of the kind Extrude, which the panel lists only while it is the selection, so each
    // other test draws the panel of one body (ADR-0049 item 8).
    private static readonly LiveBody Extruded = new(Guid.Parse("44444444-0000-0000-0000-000000000000"), "Extrude", null, true);

    private static IReadOnlyList<InputSample> Step(AppWindow ui, Guid? selection, params InputSample[] frame)
    {
        var intents = ui.Route(frame);
        ui.Frame(1f / 60f, Display, Vector2.One, selection == Extruded.Id ? [Body, Extruded] : [Body], selection);
        return intents;
    }

    private static AppWindow Opened(Guid? selection = null, string unit = Design.Contracts.Document.Millimetre)
    {
        var ui = new AppWindow(unit);
        Step(ui, selection);
        Step(ui, selection);
        Step(ui, selection);
        return ui;
    }

    private static (double X, double Y) Centre(AppWindow ui, string item)
    {
        var rectangle = ui.ItemRectangle(item) ?? throw new InvalidOperationException($"The panel has no control {item}.");
        return ((rectangle.X + rectangle.Z) / 2, (rectangle.Y + rectangle.W) / 2);
    }

    private static void Tap(AppWindow ui, DeviceKind kind, string item, Guid? selection = null)
    {
        var at = Centre(ui, item);
        var (pointer, buttons) = kind == DeviceKind.Mouse ? (0UL, PointerButtons.Left) : (3UL, PointerButtons.None);
        Step(ui, selection, new PointerSample(kind, 1, pointer, at.X, at.Y, 1, buttons, KeyModifiers.None, PointerPhase.Down, 0));
        Step(ui, selection, new PointerSample(kind, 1, pointer, at.X, at.Y, 1, buttons, KeyModifiers.None, PointerPhase.Up, 0));
        Step(ui, selection);
        Step(ui, selection);
    }

    // Phase K5b (ADR-0076 item 7, TASK-0244): a tap on the list "New", and then a tap on its entry. ADR-0174 item 2 (TASK-0419):
    // a tap on "New" of the ring of the part, and then on the kind of its second level.
    private static void OpenFromNew(AppWindow ui, string entry, Guid? selection = null)
    {
        ui.Commands.OpenNew(entry);
        Step(ui, selection);
        Step(ui, selection);
    }

    // Row B2.17: a press elsewhere applies a typed number and does nothing else; a wrong number stays with its reason.
    [Theory]
    [InlineData(DeviceKind.Mouse)]
    [InlineData(DeviceKind.Touch)]
    public void A_Press_Elsewhere_Applies_A_Typed_Number_And_Keeps_A_Wrong_One_With_Its_Reason(DeviceKind kind)
    {
        using var ui = WithNewBoxPad();
        IReadOnlyList<InputSample> Elsewhere()
        {
            var (pointer, buttons) = kind == DeviceKind.Mouse ? (0UL, PointerButtons.Left) : (3UL, PointerButtons.None);
            var down = Step(ui, null, new PointerSample(kind, 1, pointer, 360, 1150, 1, buttons, KeyModifiers.None, PointerPhase.Down, 0));
            return [.. down, .. Step(ui, null, new PointerSample(kind, 1, pointer, 360, 1150, 1, buttons, KeyModifiers.None, PointerPhase.Up, 0))];
        }

        Step(ui, null, new TextSample("+", 0));
        Assert.DoesNotContain(Elsewhere(), sample => sample is PointerSample { Phase: PointerPhase.Down });
        Assert.Empty(ui.TakeActions());
        Assert.NotNull(ui.Pieces.NumberPad.Pad!.Message);

        Step(ui, null, new TextSample("2", 0));
        Assert.DoesNotContain(Elsewhere(), sample => sample is PointerSample { Phase: PointerPhase.Down });
        Assert.IsType<CreateBoxAction>(Assert.Single(ui.TakeActions()));
        ui.Pieces.NumberPad.End(null);
        Assert.Contains(Elsewhere(), sample => sample is PointerSample { Phase: PointerPhase.Down });
    }

    private static AppWindow WithNewBoxPad()
    {
        var ui = Opened();
        OpenFromNew(ui, WindowCommands.NewBoxLabel);
        Assert.NotNull(ui.Pieces.NumberPad.Pad);
        Step(ui, null);
        return ui;
    }

    [Fact]
    public void New_Box_Opens_The_Pad_And_An_Apply_Gives_The_Typed_Sizes()
    {
        using var ui = WithNewBoxPad();

        foreach (var label in new[] { "Clear", "2", "5", "Next", "Clear", "2", "*", "pi", "Apply" })
            Tap(ui, DeviceKind.Touch, NumberPad.Item(label));

        Assert.Equal([new CreateBoxAction(25, 2 * Math.PI, 10)], ui.TakeActions());
        Assert.NotNull(ui.Pieces.NumberPad.Pad);
        ui.Pieces.NumberPad.End(null);
        Assert.Null(ui.Pieces.NumberPad.Pad);
    }
}
