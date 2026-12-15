using System.Numerics;
using Engine.Contracts;
using Engine.Core.Queries;
using ThreeDEngine.Core.Input;
using ThreeDEngine.Core.Numeric;
using ThreeDEngine.Desktop;
using ThreeDEngine.Desktop.Ui;

namespace ThreeDEngine.ImageTests;

// ADR-0245 items 7 and 8 (phase P12, TASK-0558): "Set size" on the ring of a body when the selected face comes from a box or a
// cylinder, the pad of the size in effect (the diameter of a cylinder), and the note of the status line that says what an edit of
// a size changed in the overlaps. WindowDispatchTests sends the actions of the pad to a session.
[Collection(DearImGui.Collection)]
public sealed class PrimitiveSizeUiTests
{
    private static readonly Vector2 Display = new(1600, 1000);
    private static readonly LiveBody Knob = new(Guid.Parse("87000000-0000-0000-0000-000000000001"), "Union", "Knob", true);
    private static readonly Guid Collar = Guid.Parse("87000000-0000-0000-0000-000000000002");
    private static readonly FaceLine Plain = new("Face +y of Knob", true, [], Name: "Face +y");
    private static readonly FaceLine OfCollar = Plain with { Primitive = new FacePrimitive(Collar, DesktopUi.CylinderKind) };

    private static void Step(DesktopUi ui, FaceLine? face, params InputSample[] frame)
    {
        ui.Route(frame);
        ui.Frame(1f / 60f, Display, Vector2.One, [Knob], Knob.Id, new DocumentLine("lamp.3de", null), face: face, ringCentre: Display / 2f, ringBody: 80f);
    }

    private static DesktopUi Opened(FaceLine? face)
    {
        var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        for (var i = 0; i < 3; i++)
            Step(ui, face);
        return ui;
    }

    private static void Tap(DesktopUi ui, FaceLine? face, string item)
    {
        var box = ui.ItemRectangle(item) ?? throw new InvalidOperationException($"The window has no control {item}.");
        var at = new Vector2((box.X + box.Z) / 2f, (box.Y + box.W) / 2f);
        Step(ui, face, new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Down, 0));
        Step(ui, face, new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Up, 50_000_000));
        Step(ui, face);
    }

    // Item 7: the ring has "Set size", with the short text "Size", only when the selected face comes from a box or a cylinder; a tap
    // asks the host for the pad of that feature, which is not the body of the ring.
    [Fact]
    public void Set_Size_Shows_Only_For_A_Face_Of_A_Box_Or_A_Cylinder()
    {
        using var plain = Opened(Plain);
        Assert.Null(plain.ItemRectangle(DesktopUi.RingItem(DesktopUi.SetSizeLabel)));
        using var none = Opened(null);
        Assert.Null(none.ItemRectangle(DesktopUi.RingItem(DesktopUi.SetSizeLabel)));

        using var ui = Opened(OfCollar);
        Assert.NotNull(ui.ItemRectangle(DesktopUi.RingItem(DesktopUi.SetSizeLabel)));
        Assert.Equal("Size", DesktopUi.RingText(DesktopUi.SetSizeLabel));
        Tap(ui, OfCollar, DesktopUi.RingItem(DesktopUi.SetSizeLabel));
        Assert.Equal([new EditSizeAction(Collar)], ui.TakeActions());

        // The command line has the same command, with the same face.
        Assert.DoesNotContain(plain.Commands([Knob], Knob.Id), command => command.Name == DesktopUi.SetSizeLabel);
        var (_, run) = Assert.Single(ui.Commands([Knob], Knob.Id), command => command.Name == DesktopUi.SetSizeLabel);
        run();
        Assert.Equal([new EditSizeAction(Collar)], ui.TakeActions());
    }

    // Item 7: the pad of a box has its three sizes; the pad of a cylinder shows the diameter and sends half of it as the radius.
    [Fact]
    public void The_Pad_Starts_With_The_Size_In_Effect_And_A_Cylinder_Shows_Its_Diameter()
    {
        var box = Guid.NewGuid();
        using var ui = Opened(OfCollar);
        ui.OpenSizePad(box, DesktopUi.BoxKind, new Dictionary<string, double> { ["sizeX"] = 10, ["sizeY"] = 20, ["sizeZ"] = 30 });
        Step(ui, OfCollar);
        Assert.Equal(DesktopUi.SetSizeLabel, ui.Pad!.Title);
        Assert.Equal([new PadField("x", "10"), new PadField("y", "20"), new PadField("z", "30")], ui.Pad.Fields);
        foreach (var label in new[] { "Clear", "1", "2", "Apply" })
            Tap(ui, OfCollar, DesktopUi.PadItem(label));
        Assert.Equal([new SetBoxSizeAction(box, 12, 20, 30)], ui.TakeActions());

        ui.OpenSizePad(Collar, DesktopUi.CylinderKind, new Dictionary<string, double> { ["radius"] = 6, ["height"] = 5 });
        Step(ui, OfCollar);
        Assert.Equal([new PadField("diameter", "12"), new PadField("height", "5")], ui.Pad!.Fields);
        foreach (var label in new[] { "Clear", "2", "0", "Apply" })
            Tap(ui, OfCollar, DesktopUi.PadItem(label));
        Assert.Equal([new SetCylinderSizeAction(Collar, 10, 5)], ui.TakeActions());

        // The text of the step of each edit.
        Assert.Equal("Size = 12 x 20 x 30", StepTexts.BoxSizeText(12, 20, 30));
        Assert.Equal("Diameter = 20, height = 5", StepTexts.CylinderSizeText(10, 5));
    }

    // Item 8: the text of the note from the overlaps before and after the edit.
    [Fact]
    public void The_Note_Names_The_New_Overlaps_And_Counts_The_Others()
    {
        Guid Id(int n) => Guid.Parse($"88000000-0000-0000-0000-00000000000{n}");
        string Name(Guid id) => $"B{id.ToString()[^1]}";
        var (ab, ac, bc, cd) = (OverlapPair.Of(Id(2), Id(1)), OverlapPair.Of(Id(1), Id(3)), OverlapPair.Of(Id(2), Id(3)), OverlapPair.Of(Id(3), Id(4)));

        Assert.Equal(OverlapPair.Of(Id(1), Id(2)), ab);
        Assert.Equal("Size set · no new overlap", SizeNote.Of([ab], [ab], Name));
        Assert.Equal("Size set · 1 new overlap: B1 and B3", SizeNote.Of([ab], [ab, ac], Name));
        Assert.Equal("Size set · 1 overlap gone", SizeNote.Of([ab, ac], [ab], Name));
        Assert.Equal("Size set · 3 new overlaps: B1 and B3, B2 and B3, 1 more · 1 overlap gone", SizeNote.Of([ab], [ac, bc, cd], Name));
        Assert.Equal("Size set · 1 new overlap: B1 and B2", SizeNote.Of(null, [ab], Name));
        Assert.Equal($"Size set · {DesktopUi.NotCheckedText}", SizeNote.Of([ab], null, Name));
    }

    // Item 8: the note waits for the first check that starts after the edit, compares it with the last check that ended before the
    // edit, and stays until the next check ends.
    [Fact]
    public void The_Note_Waits_For_The_Check_After_The_Edit_And_Leaves_At_The_Next()
    {
        var (a, b) = (Guid.Parse("89000000-0000-0000-0000-000000000001"), Guid.Parse("89000000-0000-0000-0000-000000000002"));
        static string Name(Guid id) => id.ToString()[^1] == '1' ? "Knob" : "Bracket";
        var session = new object();
        var check = new OverlapCheck();
        var note = new SizeNote(check);
        Assert.Null(note.Text(Name));

        Assert.Equal(0, check.Check(session, 1, () => Task.FromResult<IReadOnlyList<OverlapPair>?>([])));
        Assert.Equal(0, check.Check(session, 1, () => throw new InvalidOperationException("the same version")));
        Assert.Equal(1, check.Ended);

        // A check that started before the edit and ends after it gives no note.
        var before = new TaskCompletionSource<IReadOnlyList<OverlapPair>?>();
        check.Check(session, 2, () => before.Task);
        note.Start();
        before.SetResult([]);
        check.Check(session, 2, () => throw new InvalidOperationException("the same version"));
        Assert.Equal(2, check.Ended);
        Assert.Null(note.Text(Name));

        // The first check after the edit gives the note, and the note stays while no other check ends.
        var after = new TaskCompletionSource<IReadOnlyList<OverlapPair>?>();
        check.Check(session, 3, () => after.Task);
        Assert.Null(note.Text(Name));
        after.SetResult([OverlapPair.Of(a, b)]);
        Assert.Equal(1, check.Check(session, 3, () => throw new InvalidOperationException("the same version")));
        Assert.Equal([OverlapPair.Of(a, b)], check.Pairs);
        Assert.Equal("Size set · 1 new overlap: Knob and Bracket", note.Text(Name));
        Assert.Equal("Size set · 1 new overlap: Knob and Bracket", note.Text(Name));

        check.Check(session, 4, () => Task.FromResult<IReadOnlyList<OverlapPair>?>([OverlapPair.Of(a, b)]));
        check.Check(session, 4, () => throw new InvalidOperationException("the same version"));
        Assert.Null(note.Text(Name));
    }

    // Item 8: the status line gives the note after the state.
    [Fact]
    public void The_Status_Line_Gives_The_Note_After_The_State()
    {
        using var ui = Opened(null);
        ui.ShowStatus(new SessionStatus(12, false, null, null, 1) { Change = "Size set · 1 new overlap: Knob and Bracket" });
        Assert.Equal("log 12 · 1 overlap · Size set · 1 new overlap: Knob and Bracket", ui.StatusText([Knob], address: false));
        ui.ShowStatus(new SessionStatus(12, false, null, null, 1));
        Assert.Equal("log 12 · 1 overlap", ui.StatusText([Knob], address: false));
    }
}
