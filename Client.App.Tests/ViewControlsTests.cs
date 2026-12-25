using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Client.Core.Models;
using Design.Contracts;

namespace Client.App.Tests;

// `docs/design/screens.md` 2.2, C48 and C49 (row B2.7, TASK-0672): what the scene shows and from where the person looks, as controls on a wide window
// and as one menu on each smaller one.
[Collection(DearImGui.Collection)]
public sealed class ViewControlsTests
{
    private static readonly LiveBody Plank = new(new Guid(1, 0, 0, new byte[8]), "Box", "Planche", true);

    public ViewControlsTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    [Theory]
    [InlineData(1440, 900, DeviceKind.Mouse)]
    [InlineData(1024, 768, DeviceKind.Mouse)]
    [InlineData(384, 823, DeviceKind.Touch)]
    [InlineData(360, 640, DeviceKind.Touch)]
    [InlineData(823, 384, DeviceKind.Touch)]
    public void Each_Control_Gives_Its_Action(int width, int height, DeviceKind kind)
    {
        var display = new Vector2(width, height);
        using var ui = new WindowUi(string.Empty, Document.Millimetre);
        void Go(InputSample[] samples) => Step(ui, display, null, samples);
        Go([]);
        ui.TakeActions();
        BarHand.View(ui, "Frame", Go, kind);
        Assert.Equal([new FrameAction()], ui.TakeActions());

        // Each view of « Vues ».
        foreach (var (line, action) in new (string, WindowAction)[] { ("home-view", new HomeViewAction()), ("top-view", new FlatViewAction(FlatView.Top)), ("front-view", new FlatViewAction(FlatView.Front)) })
        {
            Views();
            BarHand.Press(ui, ViewControls.LineItem(line), Go, kind);
            Assert.Equal([action], ui.TakeActions());
            Assert.False(ui.Pieces.ViewControls.MenuOpen);
        }

        // « Couper » is with the views, and the switch of the lines only shows while a flat view is set.
        Views();
        Assert.Contains(ui.Pieces.Texts.Get("view.section"), ui.Pieces.ViewControls.Listed);
        Assert.DoesNotContain(ui.Pieces.Texts.Get("view.lines"), ui.Pieces.ViewControls.Listed);

        void Views()
        {
            if (ui.ItemRectangle(ViewControls.ViewsItem) is null)
                BarHand.Press(ui, ViewControls.MoreItem, Go, kind);
            BarHand.Press(ui, ui.ItemRectangle(ViewControls.ViewsItem) is null ? ViewControls.LineItem("views") : ViewControls.ViewsItem, Go, kind);
        }
    }

    // « Isoler » with no part says what it waits for. With a focus and no part in the hand, it ends the focus.
    [Theory]
    [InlineData(1440, 900)]
    [InlineData(384, 823)]
    public void Isoler_Waits_For_A_Part_And_Ends_A_Focus(int width, int height)
    {
        var display = new Vector2(width, height);
        using var ui = new WindowUi(string.Empty, Document.Millimetre);
        void Go(InputSample[] samples) => Step(ui, display, null, samples);
        Go([]);
        BarHand.View(ui, "Focus", Go);
        Assert.True(ui.Pieces.ViewControls.HintShown);
        Assert.DoesNotContain(ui.TakeActions(), action => action is FocusAction or EndFocusAction);

        ui.Focus = Plank.Id;
        Go([]);
        BarHand.View(ui, "Focus", Go);
        Assert.Equal([new EndFocusAction()], ui.TakeActions());
    }

    // A press beside an open menu closes it, and reaches no part.
    [Fact]
    public void A_Press_Beside_The_Menu_Closes_It()
    {
        var display = new Vector2(384, 823);
        using var ui = new WindowUi(string.Empty, Document.Millimetre);
        void Go(InputSample[] samples) => Step(ui, display, null, samples);
        Go([]);
        BarHand.Press(ui, ViewControls.MoreItem, Go, DeviceKind.Touch);
        Assert.True(ui.Pieces.Covers(60, 700));
        foreach (var phase in new[] { PointerPhase.Down, PointerPhase.Up })
            Go([new PointerSample(DeviceKind.Touch, 1, 3UL, 60, 700, 1, PointerButtons.None, KeyModifiers.None, phase, 0)]);
        Go([]);
        Assert.False(ui.Pieces.ViewControls.MenuOpen);
        Assert.Empty(ui.TakeActions());
    }

    private static void Step(WindowUi ui, Vector2 display, Guid? selection, params InputSample[] samples)
    {
        ui.Route(samples);
        ui.Frame(1f / 60f, display, Vector2.One, [Plank], selection, new DocumentLine("boite.3de", null));
    }
}
