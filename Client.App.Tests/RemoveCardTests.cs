using System.Numerics;
using Design.Contracts;
using Design.Core.Features;
using Design.Core.Preview;
using Design.Core.Queries;
using Client.Core.Input;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0246 items 6, 8 and 9 (phase P25, TASK-0559): "Remove", the card of a removal with its
// dependants, the rows of the unresolved dependants in the structure view, and the dependants in the panel of a preview and on
// Accept. WindowDispatchTests sends the actions to a session.
[Collection(DearImGui.Collection)]
public sealed class RemoveCardTests
{
    public RemoveCardTests() => System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en");

    private static readonly Vector2 Display = new(1600, 1000);
    private static readonly LiveBody Back = new(Guid.Parse("88000000-0000-0000-0000-000000000001"), "Box", "Back panel", true);
    private static readonly DependantEntry ToLeft = new(Dependants.Joint, Guid.Parse("88000000-0000-0000-0000-000000000011"), "J1", Back.Id);
    private static readonly DependantEntry Front = new(Dependants.Datum, Guid.Parse("88000000-0000-0000-0000-000000000012"), "Front", Back.Id);
    private static readonly DependantEntry Spacing = new(Dependants.SheetDimension, Guid.Parse("88000000-0000-0000-0000-000000000013"), null, Back.Id,
        Guid.Parse("88000000-0000-0000-0000-000000000014"));

    private static void Step(AppWindow ui, Guid? selection, params InputSample[] frame)
    {
        ui.Route(frame);
        ui.Frame(1f / 60f, Display, Vector2.One, [Back], selection, new DocumentLine("shelf.3de", null));
    }

    private static AppWindow Opened(Guid? selection = null)
    {
        var ui = new AppWindow(Document.Millimetre);
        for (var i = 0; i < 3; i++)
            Step(ui, selection ?? Back.Id);
        return ui;
    }

    private static void Tap(AppWindow ui, string item, Guid? selection = null)
    {
        selection ??= Back.Id;
        var box = ui.ItemRectangle(item) ?? throw new InvalidOperationException($"The window has no control {item}.");
        var at = new Vector2((box.X + box.Z) / 2f, (box.Y + box.W) / 2f);
        Step(ui, selection, new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Down, 0));
        Step(ui, selection, new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Up, 50_000_000));
        Step(ui, selection);
    }

    // Item 9: the structure view shows while no body is selected; a selected body shows its rows in its place.
    private static readonly Guid None = Guid.Empty;

    // Item 8: the card names the body and each dependant. "Remove with its joints" shows only when a joint goes with it; each
    // button gives its action and closes the card, and "Cancel" gives none.
    [Fact]
    public void The_Card_Names_The_Dependants_And_Each_Button_Closes_It()
    {
        using var ui = Opened();
        var lines = new[] { ToLeft, Front, Spacing }.Select(DependantTexts.Of).ToList();
        Assert.Equal(["Joint J1", "Datum Front", "Dimension on a sheet"], lines);

        ui.Pieces.RemoveCard.Ask(Back.Id, lines, joints: true);
        Step(ui, Back.Id);
        Step(ui, Back.Id);
        Assert.NotNull(ui.ItemRectangle(RemoveCard.CardItem));
        for (var i = 0; i < lines.Count; i++)
            Assert.NotNull(ui.ItemRectangle(RemoveCard.LineItem(i)));
        Tap(ui, RemoveCard.WithJointsItem);
        Assert.Equal([new ConfirmRemoveAction(Back.Id, true)], ui.TakeActions());
        Assert.Null(ui.Pieces.RemoveCard.Shown);

        ui.Pieces.RemoveCard.Ask(Back.Id, lines[1..], joints: false);
        Step(ui, Back.Id);
        Step(ui, Back.Id);
        Assert.Null(ui.ItemRectangle(RemoveCard.WithJointsItem));
        Tap(ui, RemoveCard.RemoveItem);
        Assert.Equal([new ConfirmRemoveAction(Back.Id, false)], ui.TakeActions());

        ui.Pieces.RemoveCard.Ask(Back.Id, lines, joints: true);
        Step(ui, Back.Id);
        Step(ui, Back.Id);
        Tap(ui, RemoveCard.CancelItem);
        Assert.Empty(ui.TakeActions());
        Assert.Null(ui.Pieces.RemoveCard.Shown);

        // A change of the selection closes the card.
        ui.Pieces.RemoveCard.Ask(Back.Id, lines, joints: true);
        Step(ui, null);
        Assert.Null(ui.Pieces.RemoveCard.Shown);
    }
}
