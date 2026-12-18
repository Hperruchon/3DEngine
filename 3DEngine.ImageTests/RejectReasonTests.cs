using System.Numerics;
using Engine.Contracts;
using ThreeDEngine.Core.Input;
using ThreeDEngine.Desktop;
using ThreeDEngine.Desktop.Ui;

namespace ThreeDEngine.ImageTests;

// ADR-0217 (phase P26, TASK-0526): a reject with a reason. A tap on Reject opens six reasons under its circle, and a tap on a
// reason closes the proposal with that reason and the text of the command line, so a reject costs two taps. With no GPU.
[Collection(DearImGui.Collection)]
public sealed class RejectReasonTests
{
    private static readonly Vector2 Display = new(1440, 900);
    private static readonly Vector2 Low = new(720, 520);
    private static readonly Guid Bracket = Guid.Parse("73000000-0000-0000-0000-000000000001");
    private static readonly LiveBody BracketBody = new(Bracket, "Extrude", "Bracket", true);

    private static ProposalCard Card(string summary = "Widen the bracket to 75 mm") => new(Guid.NewGuid(), summary, ["NoOp 1"]);

    private static void Frame(DesktopUi ui, IReadOnlyList<ProposalCard> cards, Vector2? display = null, params InputSample[] samples)
    {
        var size = display ?? Display;
        ui.Route(samples);
        ui.Frame(1f / 60f, size, Vector2.One, [BracketBody], Bracket, new DocumentLine("bracket", null), ringCentre: size.X < size.Y ? null : Low * (size / Display), proposals: cards);
    }

    private static Vector2 Middle(Vector4 rectangle) => new((rectangle.X + rectangle.Z) / 2, (rectangle.Y + rectangle.W) / 2);

    private static Vector4 Item(DesktopUi ui, string item) => ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No item {item}.");

    private static void Tap(DesktopUi ui, IReadOnlyList<ProposalCard> cards, Vector2 at, Vector2? display = null)
    {
        Frame(ui, cards, display, new PointerSample(DeviceKind.Touch, 1, 3UL, at.X, at.Y, 1, PointerButtons.None, KeyModifiers.None, PointerPhase.Down, 0));
        Frame(ui, cards, display, new PointerSample(DeviceKind.Touch, 1, 3UL, at.X, at.Y, 1, PointerButtons.None, KeyModifiers.None, PointerPhase.Up, 0));
        Frame(ui, cards, display);
    }

    private static void TapItem(DesktopUi ui, IReadOnlyList<ProposalCard> cards, string item, Vector2? display = null) => Tap(ui, cards, Middle(Item(ui, item)), display);

    // Types the text in the command line after Control and K, as CommandLineTests does. While the reasons show, the keys go to
    // the window, so the release of Control and K goes there too.
    private static void Type(DesktopUi ui, IReadOnlyList<ProposalCard> cards, string text)
    {
        Frame(ui, cards, null, new KeySample(InputKey.K, true, KeyModifiers.Control, 0));
        Frame(ui, cards, null, new KeySample(InputKey.K, false, KeyModifiers.None, 0));
        Frame(ui, cards);
        Frame(ui, cards);
        Frame(ui, cards, null, new TextSample(text, 0));
        Frame(ui, cards);
    }

    // Items 2 and 3, the acceptance of row P26 in the window: the person types "keep 70", taps Reject and taps "Wrong value".
    // The reject carries both, the reasons close, and the command line is empty again.
    [Fact]
    public void A_Reject_Costs_Two_Taps_And_Takes_The_Text_Of_The_Command_Line()
    {
        using var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        var card = Card();
        Frame(ui, [card]);
        Frame(ui, [card]);
        Type(ui, [card], "keep 70");
        Assert.Empty(ui.TakeActions());

        TapItem(ui, [card], DesktopUi.ProposalRejectItem);
        Assert.Empty(ui.TakeActions());
        Assert.True(ui.ReasonsOpen);
        TapItem(ui, [card], DesktopUi.ProposalReasonItem("Wrong value"));

        Assert.Equal([new RejectProposalAction(card.Id, "wrong-value", "keep 70")], ui.TakeActions());
        Assert.False(ui.ReasonsOpen);
        Frame(ui, [card]);
        Assert.Null(ui.ItemRectangle(DesktopUi.ProposalReasonsItem));
        Type(ui, [card], "box");
        Assert.NotNull(ui.ItemRectangle(DesktopUi.CommandListItem(DesktopUi.NewBoxLabel)));
    }

    // Item 2: the six reasons in their order, one under the other, each a target of at least 44 pixels in the display; each
    // gives its own value. On a small landscape display and on a portrait display too.
    [Theory]
    [InlineData(1440, 900)]
    [InlineData(1024, 640)]
    [InlineData(640, 360)]
    [InlineData(390, 844)]
    public void Each_Reason_Is_A_Target_In_The_Display_And_Gives_Its_Value(int width, int height)
    {
        var display = new Vector2(width, height);
        Assert.Equal(["Wrong piece", "Wrong value", "Wrong approach", "Split it", "Not now", "No reason"], DesktopUi.RejectReasons.Select(reason => reason.Label));
        foreach (var (label, value) in DesktopUi.RejectReasons)
        {
            using var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
            var card = Card();
            Frame(ui, [card], display);
            Frame(ui, [card], display);
            TapItem(ui, [card], DesktopUi.ProposalRejectItem, display);
            var rows = DesktopUi.RejectReasons.Select(reason => Item(ui, DesktopUi.ProposalReasonItem(reason.Label))).ToList();
            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                Assert.True(row.W - row.Y >= DesktopUi.MinimumControlHeight, $"{width}x{height}: {DesktopUi.RejectReasons[i].Label} {row} is less than 44 pixels high.");
                Assert.True(row.X >= 0 && row.Y >= 0 && row.Z <= display.X && row.W <= display.Y, $"{width}x{height}: {DesktopUi.RejectReasons[i].Label} {row} is out of the display.");
                Assert.True(i == 0 || row.Y >= rows[i - 1].W - 0.5f, $"{width}x{height}: {DesktopUi.RejectReasons[i].Label} is not under the reason before it.");
                Assert.True(ui.OverPanel(Middle(row).X, Middle(row).Y), $"{width}x{height}: a tap on {DesktopUi.RejectReasons[i].Label} reaches the scene.");
            }

            TapItem(ui, [card], DesktopUi.ProposalReasonItem(label), display);
            Assert.Equal([new RejectProposalAction(card.Id, value, null)], ui.TakeActions());
            Assert.Null(ui.Pad);
        }
    }

    // Item 2: the reasons close with no reject on a second tap on Reject, on Escape, on a tap on Accept (which accepts), when
    // another proposal shows, and while the proposal applies.
    [Fact]
    public void The_Reasons_Close_With_No_Reject()
    {
        using var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        var card = Card();
        Frame(ui, [card]);
        Frame(ui, [card]);
        void Open()
        {
            TapItem(ui, [card], DesktopUi.ProposalRejectItem);
            Assert.True(ui.ReasonsOpen);
        }

        Open();
        TapItem(ui, [card], DesktopUi.ProposalRejectItem);
        Assert.False(ui.ReasonsOpen);

        Open();
        Frame(ui, [card], null, new KeySample(InputKey.Escape, true, KeyModifiers.None, 0));
        Frame(ui, [card], null, new KeySample(InputKey.Escape, false, KeyModifiers.None, 0));
        Assert.False(ui.ReasonsOpen);

        Open();
        TapItem(ui, [card], DesktopUi.ProposalAcceptItem);
        Assert.False(ui.ReasonsOpen);
        Assert.Contains(new AcceptProposalAction(card.Id), ui.TakeActions());

        Open();
        var other = Card("Another proposal");
        Frame(ui, [other, card]);
        Frame(ui, [card]);
        Assert.False(ui.ReasonsOpen);

        Open();
        Frame(ui, [card with { Applying = true }]);
        Frame(ui, [card]);
        Assert.False(ui.ReasonsOpen);
        Assert.DoesNotContain(ui.TakeActions(), action => action is RejectProposalAction);
    }

    // Item 3: while the reasons show, the command line says "Add a text, then tap a reason" and lists no command, so a typed
    // word is the text of the reject and runs nothing.
    [Fact]
    public void While_The_Reasons_Show_The_Command_Line_Takes_A_Text_And_Lists_No_Command()
    {
        using var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        var card = Card();
        Frame(ui, [card]);
        Frame(ui, [card]);
        TapItem(ui, [card], DesktopUi.ProposalRejectItem);
        Frame(ui, [card]);
        Assert.Equal(DesktopUi.RejectTextHint, ui.CommandHintShown);

        Type(ui, [card], "box");
        Assert.Null(ui.ItemRectangle(DesktopUi.CommandListItem(DesktopUi.NewBoxLabel)));
        Frame(ui, [card], null, new KeySample(InputKey.Enter, true, KeyModifiers.None, 0));
        Frame(ui, [card], null, new KeySample(InputKey.Enter, false, KeyModifiers.None, 0));
        Assert.Empty(ui.TakeActions());
        Assert.True(ui.ReasonsOpen);
        TapItem(ui, [card], DesktopUi.ProposalReasonItem("Wrong piece"));
        Assert.Equal([new RejectProposalAction(card.Id, "wrong-target", "box")], ui.TakeActions());
        Frame(ui, [card]);
        Assert.Equal(DesktopUi.CommandHint, ui.CommandHintShown);
    }

    // Item 3: the text of a reject has no control character and no space at an end, and at most 280 characters with no half of
    // a pair of surrogates at the cut; an empty text is no text.
    [Fact]
    public void The_Text_Of_A_Reject_Is_Clean_And_At_Most_280_Characters()
    {
        Assert.Null(DesktopUi.RejectText(""));
        Assert.Null(DesktopUi.RejectText("  \t "));
        Assert.Equal("keep 70", DesktopUi.RejectText("  keep\u0007 70 "));
        Assert.Equal(new string('x', 280), DesktopUi.RejectText(new string('x', 300)));
        var pair = new string('x', 279) + "\U0001F600";
        Assert.Equal(new string('x', 279), DesktopUi.RejectText(pair));
    }

    // Item 1: the values of the window are the values of the surface, which the window does not reference, and the limits are
    // equal.
    [Fact]
    public void The_Values_Of_The_Window_Are_The_Values_Of_The_Surface()
    {
        Assert.Equal(Engine.Core.Proposing.ProposalReasons.Known, DesktopUi.RejectReasons.Where(reason => reason.Value is not null).Select(reason => reason.Value!));
        Assert.Null(DesktopUi.RejectReasons[^1].Value);
        Assert.Equal(Engine.Core.Proposing.ProposalReasons.MostText, DesktopUi.MostRejectText);
    }
}
