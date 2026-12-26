using System.Numerics;
using Design.Contracts;
using Design.Core.Queries;
using Client.Core.Input;
using Client.Core.Numeric;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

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
    private static readonly FaceLine OfCollar = Plain with { Primitive = new FacePrimitive(Collar, PartSizes.Cylinder) };

    private static void Step(AppWindow ui, FaceLine? face, params InputSample[] frame)
    {
        ui.Route(frame);
        ui.Frame(1f / 60f, Display, Vector2.One, [Knob], Knob.Id, new DocumentLine("lamp.3de", null), face: face);
    }

    private static AppWindow Opened(FaceLine? face)
    {
        var ui = new AppWindow(Document.Millimetre);
        for (var i = 0; i < 3; i++)
            Step(ui, face);
        return ui;
    }

    private static void Tap(AppWindow ui, FaceLine? face, string item)
    {
        var box = ui.ItemRectangle(item) ?? throw new InvalidOperationException($"The window has no control {item}.");
        var at = new Vector2((box.X + box.Z) / 2f, (box.Y + box.W) / 2f);
        Step(ui, face, new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Down, 0));
        Step(ui, face, new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Up, 50_000_000));
        Step(ui, face);
    }

    // Item 7: a body has "Set size" only when the selected face comes from a box or a cylinder; it asks the host for the
    // pad of that feature, which is not the selected body.
    [Fact]
    public void Set_Size_Shows_Only_For_A_Face_Of_A_Box_Or_A_Cylinder()
    {
        using var plain = Opened(Plain);
        using var none = Opened(null);
        Assert.DoesNotContain(WindowCommands.SetSizeLabel, none.Names([Knob], Knob.Id));

        using var ui = Opened(OfCollar);
        Assert.DoesNotContain(plain.Commands.Of([Knob], Knob.Id), command => command.Name == WindowCommands.SetSizeLabel);
        var (_, run) = Assert.Single(ui.Commands.Of([Knob], Knob.Id), command => command.Name == WindowCommands.SetSizeLabel);
        run();
        Assert.Equal([new EditSizeAction(Collar)], ui.TakeActions());
    }

    // Item 7: the pad of a box has its three sizes; the pad of a cylinder shows the diameter and sends half of it as the radius.
    [Fact]
    public void The_Pad_Starts_With_The_Size_In_Effect_And_A_Cylinder_Shows_Its_Diameter()
    {
        var box = Guid.NewGuid();
        using var ui = Opened(OfCollar);
        ui.Pieces.NumberPad.OpenSize(box, PartSizes.Box, new Dictionary<string, double> { ["sizeX"] = 10, ["sizeY"] = 20, ["sizeZ"] = 30 });
        Step(ui, OfCollar);
        Assert.Equal("Size", ui.Pieces.NumberPad.Pad!.Title);
        Assert.Equal([new PadField("Width", "10"), new PadField("Depth", "20"), new PadField("Height", "30")], ui.Pieces.NumberPad.Pad.Fields);
        foreach (var label in new[] { "Clear", "1", "2", "Apply" })
            Tap(ui, OfCollar, NumberPad.Item(label));
        Assert.Equal([new SetBoxSizeAction(box, 12, 20, 30)], ui.TakeActions());

        ui.Pieces.NumberPad.OpenSize(Collar, PartSizes.Cylinder, new Dictionary<string, double> { ["radius"] = 6, ["height"] = 5 });
        Step(ui, OfCollar);
        Assert.Equal([new PadField("Diameter", "12"), new PadField("Height", "5")], ui.Pieces.NumberPad.Pad!.Fields);
        foreach (var label in new[] { "Clear", "2", "0", "Apply" })
            Tap(ui, OfCollar, NumberPad.Item(label));
        Assert.Equal([new SetCylinderSizeAction(Collar, 10, 5)], ui.TakeActions());

        // ADR-0313: a cone has the pad of a cylinder, and a ball has its diameter only.
        ui.Pieces.NumberPad.OpenSize(Collar, PartSizes.Cone, new Dictionary<string, double> { ["radius"] = 6, ["height"] = 5 });
        Step(ui, OfCollar);
        Assert.Equal([new PadField("Diameter", "12"), new PadField("Height", "5")], ui.Pieces.NumberPad.Pad!.Fields);
        foreach (var label in new[] { "Clear", "2", "0", "Apply" })
            Tap(ui, OfCollar, NumberPad.Item(label));
        Assert.Equal([new SetConeSizeAction(Collar, 10, 5)], ui.TakeActions());

        ui.Pieces.NumberPad.OpenSize(Collar, PartSizes.Sphere, new Dictionary<string, double> { ["radius"] = 6 });
        Step(ui, OfCollar);
        Assert.Equal([new PadField("Diameter", "12")], ui.Pieces.NumberPad.Pad!.Fields);
        foreach (var label in new[] { "Clear", "2", "0", "Apply" })
            Tap(ui, OfCollar, NumberPad.Item(label));
        Assert.Equal([new SetSphereSizeAction(Collar, 10)], ui.TakeActions());

        // The text of the step of each edit.
        Assert.Equal("Diameter = 20", StepTexts.SphereSizeText(10));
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
        Assert.Equal($"Size set · overlaps not checked", SizeNote.Of([ab], null, Name));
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
}
