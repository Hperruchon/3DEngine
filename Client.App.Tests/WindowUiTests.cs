using System.Numerics;
using Client.Core.Input;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// The panel of the desktop with the library and no GPU (ADR-0027 items 4 to 8, TASK-0084): a
// tap and a click give the same action, typed text reaches the text field, a gesture over the
// panel does not move the camera, and each control is large enough for a finger. These tests
// live here because only this verifier may reference the host; they run on each runner.
//
// Dear ImGui spreads a press and a release of one frame over later frames, so a tap here is a
// frame with the press, a frame with the release, and two frames with no sample.
[Collection(DearImGui.Collection)]
public class WindowUiTests
{
    // ADR-0131 item 1 (phase R18k, TASK-0360): on this portrait display the panel shows with no selected body, and the rows of
    // a selected body show under the part, with the ring of the body under them. Until TASK-0360 the panel kept the controls
    // of the selected body on a portrait display.
    private static readonly Vector2 Display = new(720, 1280);

    private static readonly LiveBody[] Bodies =
    [
        new(Guid.Parse("11111111-0000-0000-0000-000000000000"), "Box", null, true),
        new(Guid.Parse("22222222-0000-0000-0000-000000000000"), "Solid", null, true),
        .. Enumerable.Range(1, 6).Select(i => new LiveBody(Guid.Parse($"cccccccc-0000-0000-0000-{i:D12}"), "Cone", null, true)),
    ];

    private static IReadOnlyList<InputSample> Step(WindowUi ui, params InputSample[] frame) => StepWith(ui, null, frame);

    // One frame with this selection (ADR-0029 item 7).
    private static IReadOnlyList<InputSample> StepWith(WindowUi ui, Guid? selection, params InputSample[] frame)
        => StepOf(ui, Bodies, selection, frame);

    private static IReadOnlyList<InputSample> StepOf(WindowUi ui, IReadOnlyList<LiveBody> bodies, Guid? selection, params InputSample[] frame)
    {
        var intents = ui.Route(frame);
        ui.Frame(1f / 60f, Display, Vector2.One, bodies, selection, ringCentre: Display / 2f, ringBody: 120f);
        return intents;
    }

    // The bodies with the first one hidden, so the window gives "Show all" (ADR-0174 item 3).
    private static LiveBody[] FirstHidden => [Bodies[0] with { Visible = false }, .. Bodies[1..]];

    // Three frames, so that the window has its layout and its rectangles.
    private static WindowUi Opened()
    {
        var ui = new WindowUi("http://127.0.0.1:5180", Design.Contracts.Document.Millimetre);
        Step(ui);
        Step(ui);
        Step(ui);
        return ui;
    }

    private static PointerSample Pointer(DeviceKind kind, (double X, double Y) at, PointerPhase phase)
        => new(kind, 1, kind == DeviceKind.Mouse ? 0UL : 3UL, at.X, at.Y, 1,
            kind == DeviceKind.Mouse ? PointerButtons.Left : PointerButtons.None, KeyModifiers.None, phase, 0);

    private static (double X, double Y) Centre(WindowUi ui, string label)
    {
        var rectangle = ui.ItemRectangle(label) ?? throw new InvalidOperationException($"The panel has no control {label}.");
        return ((rectangle.X + rectangle.Z) / 2, (rectangle.Y + rectangle.W) / 2);
    }

    private static void Tap(WindowUi ui, DeviceKind kind, (double X, double Y) at, Guid? selection = null)
    {
        StepWith(ui, selection, Pointer(kind, at, PointerPhase.Down));
        StepWith(ui, selection, Pointer(kind, at, PointerPhase.Up));
        StepWith(ui, selection);
        StepWith(ui, selection);
    }

    [Theory]
    [InlineData(DeviceKind.Mouse)]
    [InlineData(DeviceKind.Touch)]
    public void A_Drag_Over_A_Bar_Does_Not_Move_The_Camera_And_A_Drag_Outside_Does(DeviceKind kind)
    {
        using var ui = Opened();
        var inside = Centre(ui, SpaceBar.SpaceItem(Space.Draw));
        (double X, double Y) outside = (360, 500);

        Assert.Empty(Drag(ui, kind, inside).OfType<OrbitIntent>());
        Assert.NotEmpty(Drag(ui, kind, outside).OfType<OrbitIntent>());
    }

    private static List<Intent> Drag(WindowUi ui, DeviceKind kind, (double X, double Y) from)
    {
        var machine = new IntentMachine();
        var intents = new List<Intent>();
        intents.AddRange(machine.Step(Step(ui, Pointer(kind, from, PointerPhase.Down))));
        for (var step = 1; step <= 5; step++)
            intents.AddRange(machine.Step(Step(ui, Pointer(kind, (from.X + 20 * step, from.Y), PointerPhase.Move))));
        intents.AddRange(machine.Step(Step(ui, Pointer(kind, (from.X + 100, from.Y), PointerPhase.Up))));
        return intents;
    }

    [Fact]
    public void A_Frame_Gives_Draw_Data_That_Names_The_Font_Texture()
    {
        using var ui = Opened();
        ui.SetFontTexture(7);

        var data = ui.Frame(1f / 60f, Display, Vector2.One, Bodies);

        Assert.True(UiDrawDataConverter.VertexLayoutAgrees);
        Assert.NotEmpty(data.Vertices);
        Assert.NotEmpty(data.Commands);
        Assert.All(data.Commands, command => Assert.Equal(7UL, command.Texture));
        Assert.All(data.Commands, command => Assert.True(command.FirstIndex + command.IndexCount <= data.Indices.Length));
        Assert.True(data.Indices.Max() < data.Vertices.Length);
        Assert.Equal(Display, data.DisplaySize);
    }

    // ADR-0029 item 7: a row gives the name, or the kind and a short identifier, and "hidden".
    [Fact]
    public void A_Row_Gives_The_Name_Or_The_Kind_And_The_Word_Hidden()
    {
        var id = Guid.Parse("33333333-0000-0000-0000-000000000000");

        Assert.Equal("Box  33333333", WindowUi.RowText(new LiveBody(id, "Box", null, true)));
        Assert.Equal("Plate", WindowUi.RowText(new LiveBody(id, "Box", "Plate", true)));
        Assert.Equal("Plate  (hidden)", WindowUi.RowText(new LiveBody(id, "Box", "Plate", false)));
    }

    // ADR-0037 item 6 (K0c, TASK-0109): a body whose last rebuild failed has the word "fault" in
    // its row, and the selected body gives the reason; a body with no fault gives none. ADR-0131 item 1 (phase R18k,
    // TASK-0360): the first row of the rows of the selected body gives "failed" and the code in red, and a pointer over it
    // gives the reason. Until TASK-0360 the panel gave a line "Fault" on a portrait display.
    [Fact]
    public void A_Body_With_A_Fault_Shows_The_Word_And_The_Reason()
    {
        var id = Guid.Parse("44444444-0000-0000-0000-000000000000");
        var fault = new Design.Contracts.BodyFault("W-SKETCH-REBUILD-FAILED", "The extrude keeps its last solid: the lines are open.");

        Assert.Equal("Plate  (fault)", WindowUi.RowText(new LiveBody(id, "Extrude", "Plate", true, fault)));
        Assert.Equal("Plate  (hidden)  (fault)", WindowUi.RowText(new LiveBody(id, "Extrude", "Plate", false, fault)));

        LiveBody[] faulty = [new(id, "Extrude", "Plate", true, fault)];
        LiveBody[] sound = [new(id, "Extrude", "Plate", true)];
        using var withFault = new WindowUi("http://127.0.0.1:5180", Design.Contracts.Document.Millimetre);
        using var withNone = new WindowUi("http://127.0.0.1:5180", Design.Contracts.Document.Millimetre);
        for (var frame = 0; frame < 2; frame++)
        {
            withFault.Frame(1f / 60f, Display, Vector2.One, faulty, id);
            withNone.Frame(1f / 60f, Display, Vector2.One, sound, id);
        }

        Assert.NotNull(withFault.ItemRectangle(WindowUi.RowsTitleItem));
        Assert.NotNull(withNone.ItemRectangle(WindowUi.RowsTitleItem));
        Assert.Contains(withFault.RowTitle(faulty[0]).State, part => part.Red && part.Text.StartsWith("failed W-SKETCH", StringComparison.Ordinal));
        Assert.DoesNotContain(withNone.RowTitle(sound[0]).State, part => part.Red || part.Text.StartsWith("failed", StringComparison.Ordinal));
    }

    // The controls of the selected body give a rename, a hide and a show all, and the panel
    // changes nothing itself. ADR-0131 item 1 (phase R18k, TASK-0360): a tap on the first row of the rows opens the name
    // field, Hide is a segment of the ring, and Show all is a tool. Until TASK-0360 the panel gave
    // the name field, Rename and Hide on a portrait display.
    [Fact]
    public void The_Controls_Of_The_Selected_Body_Give_A_Rename_A_Hide_And_A_Show_All()
    {
        using var ui = Opened();
        var selected = Bodies[0].Id;
        StepWith(ui, selected);
        StepWith(ui, selected);

        Rename(ui, "Plate", selected);
        Tap(ui, DeviceKind.Mouse, Centre(ui, WindowUi.RingItem(WindowUi.HideLabel)), selected);
        ui.Commands(FirstHidden, null).Single(command => command.Name == WindowUi.ShowAllLabel).Run();

        Assert.Equal(
            [new RenameBodyAction(selected, "Plate"), new SetVisibleAction(selected, false), new ShowAllAction()],
            ui.TakeActions());
        Assert.Empty(ui.TakeActions());
    }

    // ADR-0099 item 2: a tap on the first row of the rows opens the name field; the text and Enter rename the body. The focus
    // of ImGui takes the field in a frame after the request, and the field is active in the frame after that.
    private static void Rename(WindowUi ui, string text, Guid selection)
    {
        Tap(ui, DeviceKind.Touch, Centre(ui, WindowUi.RowsTitleItem), selection);
        StepWith(ui, selection);
        if (text.Length > 0)
            StepWith(ui, selection, new TextSample(text, 0));
        StepWith(ui, selection, new KeySample(InputKey.Enter, true, KeyModifiers.None, 0));
        StepWith(ui, selection, new KeySample(InputKey.Enter, false, KeyModifiers.None, 0));
        StepWith(ui, selection);
    }

    // ADR-0027 item 6 for the controls of ADR-0029 item 7. ADR-0131 item 1 (phase R18k, TASK-0360): with a selected body the first row of the rows, the list of a cut and the
    // segment Hide of the ring are at least 44 pixels high.
    [Fact]
    public void Each_Control_Of_The_Selection_Is_At_Least_44_Pixels_High()
    {
        using var ui = Opened();
        var selected = Bodies[0].Id;
        StepWith(ui, selected);
        StepWith(ui, selected);
        foreach (var (label, rectangle) in new[] { (WindowUi.RowsTitleItem, ui.ItemRectangle(WindowUi.RowsTitleItem)), (WindowUi.CutLabel, ui.ItemRectangle(WindowUi.CutLabel)), (WindowUi.HideLabel, ui.RingTarget(WindowUi.HideLabel)) })
        {
            var shown = rectangle ?? throw new InvalidOperationException($"The window has no control {label}.");
            Assert.True(shown.W - shown.Y >= WindowUi.MinimumControlHeight, $"{label} is {shown.W - shown.Y} pixels high.");
        }
    }

    [Fact]
    public void The_Font_Atlas_Is_Rgba_With_White_Glyphs()
    {
        using var ui = Opened();

        var (width, height, rgba) = ui.FontAtlas();

        Assert.Equal((int)(width * height * 4), rgba.Length);
        Assert.Contains(Enumerable.Range(0, rgba.Length / 4), pixel => rgba[pixel * 4 + 3] == 255 && rgba[pixel * 4] == 255);
    }

    // Finding V26 of the codebase review of 2026-10-28 (TASK-0090): a click on the scene ends
    // the text field, so the next key goes to the scene and not to the field.
    [Fact]
    public void A_Click_On_The_Scene_Ends_The_Text_Field_And_The_Next_Key_Goes_To_The_Scene()
    {
        using var ui = Opened();
        var body = Bodies[0].Id;
        StepWith(ui, body);
        StepWith(ui, body);
        Tap(ui, DeviceKind.Touch, Centre(ui, WindowUi.RowsTitleItem), body);
        StepWith(ui, body, new TextSample("a", 0));
        Assert.NotNull(ui.ItemRectangle(WindowUi.RenameItem));

        Tap(ui, DeviceKind.Mouse, (360, 300), body);
        var key = new KeySample(InputKey.H, true, KeyModifiers.None, 0);
        var intents = StepWith(ui, body, key);

        Assert.Contains(key, intents);
    }

    // Finding V26: a name typed for one body and a click on another body gives no rename of
    // the second body with the typed name. ADR-0131 item 1 (phase R18k, TASK-0360): the name field is in the rows; the click
    // on the scene closes it with no command. Until TASK-0360 the panel had the name field on a portrait display.
    [Fact]
    public void A_Name_Typed_For_One_Body_Does_Not_Rename_The_Body_That_A_Click_Selects()
    {
        using var ui = Opened();
        var first = Bodies[0].Id;
        var second = Bodies[1].Id;
        StepWith(ui, first);
        StepWith(ui, first);
        Tap(ui, DeviceKind.Touch, Centre(ui, WindowUi.RowsTitleItem), first);
        StepWith(ui, first);
        StepWith(ui, first, new TextSample("X", 0));
        StepWith(ui, first);

        Tap(ui, DeviceKind.Mouse, (360, 300), first);
        Assert.Null(ui.ItemRectangle(WindowUi.RenameItem));
        StepWith(ui, second);
        StepWith(ui, second);
        Rename(ui, string.Empty, second);

        Assert.Equal([new RenameBodyAction(second, string.Empty)], ui.TakeActions());
    }
}
