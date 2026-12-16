using System.Numerics;
using Engine.Contracts;
using Engine.Core.Features;
using Engine.Core.Preview;
using Engine.Core.Queries;
using ThreeDEngine.Core.Input;
using ThreeDEngine.Desktop;
using ThreeDEngine.Desktop.Ui;

namespace ThreeDEngine.ImageTests;

// ADR-0246 items 6, 8 and 9 (phase P25, TASK-0559): "Remove" on the ring of a body after "Hide", the card of a removal with its
// dependants, the rows of the unresolved dependants in the structure view, and the dependants in the panel of a preview and on
// Accept. WindowDispatchTests sends the actions to a session.
[Collection(DearImGui.Collection)]
public sealed class RemoveBodyUiTests
{
    private static readonly Vector2 Display = new(1600, 1000);
    private static readonly LiveBody Back = new(Guid.Parse("88000000-0000-0000-0000-000000000001"), "Box", "Back panel", true);
    private static readonly DependantEntry ToLeft = new(Dependants.Joint, Guid.Parse("88000000-0000-0000-0000-000000000011"), "J1", Back.Id);
    private static readonly DependantEntry Front = new(Dependants.Datum, Guid.Parse("88000000-0000-0000-0000-000000000012"), "Front", Back.Id);
    private static readonly DependantEntry Spacing = new(Dependants.SheetDimension, Guid.Parse("88000000-0000-0000-0000-000000000013"), null, Back.Id,
        Guid.Parse("88000000-0000-0000-0000-000000000014"));

    private static void Step(DesktopUi ui, Guid? selection, params InputSample[] frame)
    {
        ui.Route(frame);
        ui.Frame(1f / 60f, Display, Vector2.One, [Back], selection, new DocumentLine("shelf.3de", null), ringCentre: Display / 2f, ringBody: 80f);
    }

    private static DesktopUi Opened(Guid? selection = null)
    {
        var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        for (var i = 0; i < 3; i++)
            Step(ui, selection ?? Back.Id);
        return ui;
    }

    private static void Tap(DesktopUi ui, string item, Guid? selection = null)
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

    // Item 8: "Remove" is on the ring after "Hide", with an icon, and in the command line; a tap asks the host for the removal.
    [Fact]
    public void Remove_Follows_Hide_On_The_Ring_And_Is_In_The_Command_Line()
    {
        using var ui = Opened();
        var labels = ui.RingLabels.ToList();
        Assert.Equal(labels.IndexOf(DesktopUi.HideLabel) + 1, labels.IndexOf(DesktopUi.RemoveBodyLabel));
        Assert.NotNull(ui.ItemRectangle(DesktopUi.RingIconItem(DesktopUi.RemoveBodyLabel)));
        Tap(ui, DesktopUi.RingItem(DesktopUi.RemoveBodyLabel));
        Assert.Equal([new RemoveBodyAction(Back.Id)], ui.TakeActions());

        var (_, run) = Assert.Single(ui.Commands([Back], Back.Id), command => command.Name == DesktopUi.RemoveBodyLabel);
        run();
        Assert.Equal([new RemoveBodyAction(Back.Id)], ui.TakeActions());
    }

    // Item 8: the card names the body and each dependant. "Remove with its joints" shows only when a joint goes with it; each
    // button gives its action and closes the card, and "Cancel" gives none.
    [Fact]
    public void The_Card_Names_The_Dependants_And_Each_Button_Closes_It()
    {
        using var ui = Opened();
        var lines = new[] { ToLeft, Front, Spacing }.Select(DependantTexts.Of).ToList();
        Assert.Equal(["Joint J1", "Datum Front", DependantTexts.DimensionText], lines);

        ui.ShowRemoveCard(Back.Id, lines, joints: true);
        Step(ui, Back.Id);
        Step(ui, Back.Id);
        Assert.NotNull(ui.ItemRectangle(DesktopUi.RemoveCardItem));
        for (var i = 0; i < lines.Count; i++)
            Assert.NotNull(ui.ItemRectangle(DesktopUi.RemoveCardLineItem(i)));
        Tap(ui, DesktopUi.RemoveCardButtonItem(DesktopUi.RemoveWithJointsLabel));
        Assert.Equal([new ConfirmRemoveAction(Back.Id, true)], ui.TakeActions());
        Assert.Null(ui.RemoveCard);

        ui.ShowRemoveCard(Back.Id, lines[1..], joints: false);
        Step(ui, Back.Id);
        Step(ui, Back.Id);
        Assert.Null(ui.ItemRectangle(DesktopUi.RemoveCardButtonItem(DesktopUi.RemoveWithJointsLabel)));
        Tap(ui, DesktopUi.RemoveCardButtonItem(DesktopUi.RemoveBodyLabel));
        Assert.Equal([new ConfirmRemoveAction(Back.Id, false)], ui.TakeActions());

        ui.ShowRemoveCard(Back.Id, lines, joints: true);
        Step(ui, Back.Id);
        Step(ui, Back.Id);
        Tap(ui, DesktopUi.RemoveCardButtonItem(DesktopUi.CancelRemoveLabel));
        Assert.Empty(ui.TakeActions());
        Assert.Null(ui.RemoveCard);

        // A change of the selection closes the card.
        ui.ShowRemoveCard(Back.Id, lines, joints: true);
        Step(ui, null);
        Assert.Null(ui.RemoveCard);
    }

    // Item 9: the structure view lists each unresolved dependant under the bodies; "Remove" shows for a dependant that a command
    // removes, not for a datum, and not for a joint that a group made.
    [Fact]
    public void The_Structure_View_Lists_The_Unresolved_Dependants()
    {
        using var ui = Opened(None);
        ui.OpenStructure();
        var grouped = new DependantEntry(Dependants.Joint, Guid.Parse("88000000-0000-0000-0000-000000000015"), "J2", Back.Id);
        var rows = DependantTexts.Rows([ToLeft, grouped, Front, Spacing], new HashSet<Guid> { grouped.Id });
        Assert.Equal([true, false, false, true], rows.Select(row => row.Removable));
        ui.ShowUnresolved(rows);
        Step(ui, None);
        Step(ui, None);

        Assert.NotNull(ui.ItemRectangle(DesktopUi.UnresolvedTitle));
        for (var i = 0; i < rows.Count; i++)
        {
            Assert.NotNull(ui.ItemRectangle(DesktopUi.UnresolvedRowItem(i)));
            Assert.Equal(rows[i].Removable, ui.ItemRectangle(DesktopUi.UnresolvedRemoveItem(i)) is not null);
        }

        Tap(ui, DesktopUi.UnresolvedRemoveItem(3), None);
        Assert.Equal([new RemoveDependantAction(Spacing)], ui.TakeActions());

        ui.ShowUnresolved([]);
        Step(ui, None);
        Assert.Null(ui.ItemRectangle(DesktopUi.UnresolvedTitle));
    }

    // Item 6: the panel of a preview lists the dependants of a removal in amber, and Accept counts them after the bodies that go.
    [Fact]
    public void The_Preview_And_Accept_Name_The_Dependants()
    {
        var proposal = Guid.Parse("88000000-0000-0000-0000-0000000000a1");
        var removed = new BodyRecord(new BodyHandle(Back.Id), "Box", "Back panel", true, Guid.NewGuid());
        var card = new PreviewCard(proposal, 3, true, null, null, null, new BodyDifferences([], [removed], []), [], [], [], [], 0)
        {
            Dependants = [ToLeft, Spacing],
        };

        Assert.Equal(["Accept", "· 1 body goes", "· 2 become unresolved"], DesktopUi.AcceptLines(card));
        Assert.Equal(["Accept", "· 1 body goes"], DesktopUi.AcceptLines(card with { Dependants = [] }));
        Assert.Equal("· 1 becomes unresolved", DesktopUi.UnresolvedCount(1));

        var lines = DesktopUi.PreviewLinesOf(card, new ProposalCard(proposal, "Remove the back panel", ["RemoveBody"]), [Back], "mm");
        Assert.Equal(DesktopUi.BecomeUnresolvedText, Assert.Single(lines, line => line.Item == "Preview:unresolved").Text);
        Assert.Equal(["Joint J1", DependantTexts.DimensionText],
            lines.Where(line => line.Item.StartsWith("Preview:unresolved:", StringComparison.Ordinal)).Select(line => line.Text));
        Assert.All(lines.Where(line => line.Item.StartsWith("Preview:unresolved:", StringComparison.Ordinal)), line => Assert.True(line.Amber));
    }
}
