using System.Numerics;
using Client.Core.Input;
using Client.Core.Models;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0138 (phase R21b, TASK-0370): the button "Views" opens the net of the flat views; a tap on a view gives it and closes
// the net, and the keys 1, 3, 7 and 0 give the views. With no GPU. ADR-0138 names this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class FlatViewControlsTests
{
    private static readonly LiveBody Body = new(Guid.Parse("7a000000-0000-0000-0000-000000000001"), "Box", "Block", true);

    private static void Frame(WindowUi ui, Vector2 display, Guid? selection, params InputSample[] samples)
    {
        ui.Route(samples);
        ui.Frame(1f / 60f, display, Vector2.One, [Body], selection, new DocumentLine("block", null), ringCentre: selection is null ? null : display / 2f, ringBody: 80f);
    }

    private static Vector4 Item(WindowUi ui, string item) => ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No item {item}.");

    // The keys 1, 3 and 7 give Front, Right and Top, with Control Back, Left and Bottom, and 0 the 3D view; on the home screen
    // they give nothing.
    [Fact]
    public void The_Keys_Give_The_Views()
    {
        var display = new Vector2(1280, 720);
        using var ui = new WindowUi("http://127.0.0.1:5180", Design.Contracts.Document.Millimetre);
        Frame(ui, display, null);
        ui.TakeActions();
        KeySample Key(InputKey key, bool control = false) => new(key, true, control ? KeyModifiers.Control : KeyModifiers.None, 0);
        Frame(ui, display, null, Key(InputKey.Digit1), Key(InputKey.Digit3), Key(InputKey.Digit7), Key(InputKey.Digit1, true), Key(InputKey.Digit3, true), Key(InputKey.Digit7, true), Key(InputKey.Digit0));
        Assert.Equal(
            [new FlatViewAction(FlatView.Front), new FlatViewAction(FlatView.Right), new FlatViewAction(FlatView.Top), new FlatViewAction(FlatView.Back), new FlatViewAction(FlatView.Left), new FlatViewAction(FlatView.Bottom), new FlatViewAction(null)],
            ui.TakeActions().OfType<FlatViewAction>());

        ui.ShowHome(["block"]);
        Frame(ui, display, null, Key(InputKey.Digit1));
        Assert.DoesNotContain(ui.TakeActions(), action => action is FlatViewAction);
    }

    // The review of the branch: in the frame of Control and K and in the two frames after it, before the field takes the keys,
    // a digit gives no view.
    [Fact]
    public void A_Digit_Right_After_Control_K_Gives_No_View()
    {
        var display = new Vector2(1280, 720);
        using var ui = new WindowUi("http://127.0.0.1:5180", Design.Contracts.Document.Millimetre);
        Frame(ui, display, null);
        ui.TakeActions();
        Frame(ui, display, null, new KeySample(InputKey.K, true, KeyModifiers.Control, 0), new KeySample(InputKey.Digit1, true, KeyModifiers.None, 1));
        Frame(ui, display, null, new KeySample(InputKey.Digit3, true, KeyModifiers.None, 2));
        Frame(ui, display, null, new KeySample(InputKey.Digit7, true, KeyModifiers.None, 3));
        Assert.DoesNotContain(ui.TakeActions(), action => action is FlatViewAction);
    }
}
