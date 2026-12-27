using System.Numerics;
using Design.Contracts.Sketch;
using Design.Core.Queries;
using Client.Core.Input;
using Client.Core.Numeric;
using Client.Core.Sketching;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0128 (phase R18h, TASK-0357): a value typed in the command line goes to the pad of its value, through the evaluator,
// with no GPU. ADR-0128 names this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class TypedValueTests
{
    private static readonly Vector2 Display = new(1440, 900);
    private static readonly Guid Body = Guid.Parse("71000000-0000-0000-0000-00000000000b");
    private static readonly Guid Sketch = Guid.Parse("71000000-0000-0000-0000-00000000000c");
    private static readonly Guid Constraint = Guid.Parse("71000000-0000-0000-0000-00000000000d");

    // The distance of an extrude and the length "C3" of its sketch, as two chips on its edges.
    private static readonly IReadOnlyList<EdgeValues.Value> BodyValues =
    [
        new(EdgeValues.DistanceKey(Body), "3.000 mm", new Vector2(700, 300), 3, Body, null, null, "Distance"),
        new(EdgeValues.ConstraintKey(Constraint), "60.000 mm", new Vector2(800, 420), 60, Body, Sketch, Constraint, "Width", Name: "C3"),
    ];

    private sealed record State(IReadOnlyList<EdgeValues.Value>? Values, Guid? Selection, SketchPanel? Sketch, IReadOnlyList<EdgeValues.Value>? SketchValues);

    private static void Frame(AppWindow ui, State state, params InputSample[] samples)
    {
        ui.Route(samples);
        LiveBody[] bodies = state.Selection is { } body ? [new LiveBody(body, "Extrude", "Plate", true)] : [];
        ui.Frame(1f / 60f, Display, Vector2.One, bodies, state.Selection, null, sketchPanel: state.Sketch, values: state.Values, sketchValues: state.SketchValues);
    }

    private static KeySample Key(InputKey key, bool down = true) => new(key, down, KeyModifiers.None, 0);

    // Types the text after Control and K, then each key with its release, one frame each.
    private static void Type(AppWindow ui, State state, string text, params InputKey[] keys)
    {
        Frame(ui, state, new KeySample(InputKey.K, true, KeyModifiers.Control, 0));
        // The focus of ImGui takes the field in a frame after the request, and the field is active in the frame after that.
        Frame(ui, state);
        Frame(ui, state);
        Frame(ui, state);
        Frame(ui, state, new TextSample(text, 0));
        Frame(ui, state);
        foreach (var key in keys)
        {
            Frame(ui, state, Key(key));
            Frame(ui, state, Key(key, false));
        }

        Frame(ui, state);
    }

    // Item 1: a typed expression lists each value of the frame with its result, and Enter opens the pad of the first one with
    // the typed text; Enter in the pad applies the result, as a tap on the chip and the pad would.
    [Fact]
    public void A_Typed_Expression_Opens_The_Pad_Of_A_Value_With_The_Text()
    {
        using var ui = new AppWindow(Design.Contracts.Document.Millimetre);
        var state = new State(BodyValues, Body, null, null);
        Frame(ui, state);
        Frame(ui, state);

        Assert.Equal(["Distance = 75.000 mm", "C3 = 75.000 mm"], ui.Commands.Values("40+35").Select(command => command.Key));

        Type(ui, state, "40+35", InputKey.Enter);
        Assert.Equal([new PadField("Length", "40+35")], ui.Pieces.NumberPad.Pad!.Fields);
        Assert.Equal(EdgeValues.DistanceKey(Body), ui.Pieces.SizeLabels.Pending);
        Frame(ui, state, Key(InputKey.Enter));
        Frame(ui, state, Key(InputKey.Enter, false));
        Assert.Equal([new SetDistanceAction(Body, 75)], ui.TakeActions());
    }
}
