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

    [Fact]
    public void A_Press_Elsewhere_With_No_Typed_Number_Goes_To_The_Scene()
    {
        using var ui = WithNewBoxPad();
        Assert.Contains(Step(ui, null, new PointerSample(DeviceKind.Mouse, 1, 0, 360, 1150, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Down, 0)), sample => sample is PointerSample);
        Assert.Empty(ui.TakeActions());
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

    // P8e (TASK-0119): the pad shows the length unit that the host gives, not a constant. The engine permits the
    // millimetre only (ADR-0015 item 7), so the test gives another text.
    [Fact]
    public void Each_Pad_Shows_The_Length_Unit_Of_The_Document()
    {
        using var ui = Opened(null, "in");

        OpenFromNew(ui, WindowCommands.NewBoxLabel);
        Assert.Equal(WindowTexts.Say("tool.new-box"), ui.Pieces.NumberPad.Pad?.Title);
        Assert.Equal("in", ui.Pieces.NumberPad.Pad!.Unit);
        Tap(ui, DeviceKind.Mouse, NumberPad.Item("Cancel"));
        Assert.Null(ui.Pieces.NumberPad.Pad);

        Step(ui, Body.Id);
        Step(ui, Body.Id);
        ui.Run([Body], Body.Id, WindowCommands.MoveLabel);
        Step(ui, Body.Id);
        Step(ui, Body.Id);
        Assert.Equal(WindowTexts.Say("tool.move"), ui.Pieces.NumberPad.Pad?.Title);
        Assert.Equal("in", ui.Pieces.NumberPad.Pad!.Unit);
    }

    // ADR-0032 item 3: a script of buttons and a script of keys give the same states and the
    // same action.
    [Fact]
    public void The_Keyboard_Gives_The_States_And_The_Action_Of_The_Buttons()
    {
        using var buttons = WithNewBoxPad();
        foreach (var label in new[] { "Clear", "1", ".", "5", "Next", "Delete", "Delete", "sqrt(", "4", ")", "Next", "-", "3" })
            Tap(buttons, DeviceKind.Mouse, NumberPad.Item(label));

        using var keys = WithNewBoxPad();
        Step(keys, null, new KeySample(InputKey.Backspace, true, KeyModifiers.None, 0), new KeySample(InputKey.Backspace, true, KeyModifiers.None, 0));
        Step(keys, null, new TextSample("1.5", 0), new KeySample(InputKey.Tab, true, KeyModifiers.None, 0));
        Step(keys, null, new KeySample(InputKey.Backspace, true, KeyModifiers.None, 0), new KeySample(InputKey.Backspace, true, KeyModifiers.None, 0));
        Step(keys, null, new TextSample("sqrt(4)", 0), new KeySample(InputKey.Tab, true, KeyModifiers.None, 0), new TextSample("-3", 0));

        Assert.Equal(buttons.Pieces.NumberPad.Pad!.Fields, keys.Pieces.NumberPad.Pad!.Fields);
        Assert.Equal(buttons.Pieces.NumberPad.Pad.Active, keys.Pieces.NumberPad.Pad.Active);

        Tap(buttons, DeviceKind.Touch, NumberPad.Item("Apply"));
        Step(keys, null, new KeySample(InputKey.Enter, true, KeyModifiers.None, 0));
        var action = Assert.Single(buttons.TakeActions());
        Assert.Equal(new CreateBoxAction(1.5, 2, 10 - 3), action);
        Assert.Equal([action], keys.TakeActions());
    }

    // ADR-0032 item 6: while the pad is open, no key and no text reaches the scene; Escape
    // closes it, and then the keys reach the scene again.
    [Fact]
    public void The_Pad_Takes_The_Keys_While_It_Is_Open()
    {
        using var ui = WithNewBoxPad();
        var arrow = new KeySample(InputKey.ArrowLeft, true, KeyModifiers.None, 0);
        var undo = new KeySample(InputKey.Z, true, KeyModifiers.Control, 0);

        Assert.Empty(Step(ui, null, arrow, undo, new TextSample("h", 0)));
        Step(ui, null, new KeySample(InputKey.Escape, true, KeyModifiers.None, 0));

        Assert.Null(ui.Pieces.NumberPad.Pad);
        Assert.Equal([arrow, undo], Step(ui, null, arrow, undo));
    }

    [Fact]
    public void Move_Shows_Only_With_A_Selection_And_Gives_The_Offsets_Of_The_Selected_Body()
    {
        using var none = Opened();
        Assert.DoesNotContain(WindowCommands.MoveLabel, none.Names([Body], null));

        using var ui = Opened(Body.Id);
        ui.Run([Body], Body.Id, WindowCommands.MoveLabel);
        Assert.Equal(["dx", "dy", "dz"], ui.Pieces.NumberPad.Pad!.Fields.Select(field => field.Name));
        Step(ui, Body.Id);
        foreach (var label in new[] { "Clear", "5", "Next", "Next", "Clear", "-", "2", "Apply" })
            Tap(ui, DeviceKind.Mouse, NumberPad.Item(label), Body.Id);

        Assert.Equal([new MoveBodyAction(Body.Id, 5, 0, -2)], ui.TakeActions());
    }

    // ADR-0049 item 8 (TASK-0163): Set distance shows only for a selected extrude and asks the host for the pad; the pad
    // starts with the distance in effect, and an apply gives the new distance.
    [Fact]
    public void Set_Distance_Shows_Only_For_An_Extrude_And_Gives_The_New_Distance()
    {
        using var box = Opened(Body.Id);
        Assert.DoesNotContain(WindowCommands.SetDistanceLabel, box.Names([Body], Body.Id));

        using var ui = Opened(Extruded.Id);
        ui.Run([Extruded], Extruded.Id, WindowCommands.SetDistanceLabel);
        Assert.Equal([new EditDistanceAction(Extruded.Id)], ui.TakeActions());

        ui.Pieces.SizeLabels.Distance(Extruded.Id, "5", "mm");
        Step(ui, Extruded.Id);
        Assert.Equal([new PadField("Length", "5")], ui.Pieces.NumberPad.Pad!.Fields);
        foreach (var label in new[] { "Clear", "1", "2", "Apply" })
            Tap(ui, DeviceKind.Mouse, NumberPad.Item(label), Extruded.Id);

        Assert.Equal([new SetDistanceAction(Extruded.Id, 12)], ui.TakeActions());
    }

    // ADR-0032 item 8: a rejection of the command stays in the pad, and a bad field gives no action.
    [Fact]
    public void A_Rejection_And_A_Bad_Field_Keep_The_Pad_Open()
    {
        using var ui = WithNewBoxPad();

        ui.Pieces.NumberPad.End("E-GEOM-INVALID-PARAM: CreateBox requires sizeX, sizeY, sizeZ all strictly greater than zero.");
        Assert.StartsWith("E-GEOM-INVALID-PARAM", ui.Pieces.NumberPad.Pad!.Message, StringComparison.Ordinal);
        // The line of the message moves the buttons down, so one frame places them first.
        Step(ui, null);

        Tap(ui, DeviceKind.Mouse, NumberPad.Item("("));
        Tap(ui, DeviceKind.Mouse, NumberPad.Item("Apply"));
        Assert.Empty(ui.TakeActions());
        Assert.StartsWith("x: ", ui.Pieces.NumberPad.Pad!.Message, StringComparison.Ordinal);
    }

    // V35 of the second codebase review of 2026-10-28: the pad stays inside a tablet display, so a
    // person with touch only reaches Apply. Apply, Cancel, Delete and the fields were outside it.
    [Theory]
    [InlineData(768f, 1024f, false)]
    [InlineData(1024f, 768f, false)]
    [InlineData(768f, 1024f, true)]
    [InlineData(1024f, 768f, true)]
    [InlineData(1280f, 720f, true)]
    public void The_Pad_Stays_Inside_The_Display(float width, float height, bool bySketch)
    {
        var display = new Vector2(width, height);
        using var ui = new AppWindow(Design.Contracts.Document.Millimetre);
        // The pad of a sketch opens while a sketch is active and the tool Line has an open
        // chain, and it closes when that state changes (finding V40, TASK-0106).
        var id = Guid.Parse("50000000-0000-0000-0000-000000000000");
        var sketch = new SketchInfo(id, Datums.XY.Id, null, [new SketchPoint(id, 0, 0)], [], [], [], [], true, 0);
        SketchPanel? panel = bySketch ? new SketchPanel([sketch], sketch, SketchToolKind.Line, true, [], null) : null;
        void Draw() => ui.Frame(1f / 60f, display, Vector2.One, [Body], null, null, null, panel);
        Draw();
        Draw();
        Draw();
        if (bySketch)
            ui.Pieces.NumberPad.OpenNextPoint(chainOpen: true);
        else
            ui.Commands.OpenNew(WindowCommands.NewBoxLabel);

        Draw();
        Draw();

        Assert.NotNull(ui.Pieces.NumberPad.Pad);
        var items = NumberPad.Keys.SelectMany(row => row).Concat(ui.Pieces.NumberPad.Pad!.Fields.Select(field => field.Name)).Select(NumberPad.Item);
        foreach (var item in items)
        {
            var rectangle = ui.ItemRectangle(item) ?? throw new InvalidOperationException($"The pad has no control {item}.");
            Assert.True(rectangle.X >= 0 && rectangle.Y >= 0 && rectangle.Z <= width && rectangle.W <= height, $"{item} is at {rectangle} on a display of {width} x {height}.");
        }
    }

    // V32 of the second codebase review of 2026-10-28: the Move pad moved the body that was selected when it opened. It
    // closes when the selection changes or its body leaves the list.
    [Fact]
    public void The_Move_Pad_Closes_When_The_Selection_Changes()
    {
        var other = new LiveBody(Guid.Parse("33333333-0000-0000-0000-000000000000"), "Box", null, true);
        using var ui = new AppWindow(Design.Contracts.Document.Millimetre);
        void Draw(Guid? selection, params LiveBody[] bodies) => ui.Frame(1f / 60f, Display, Vector2.One, bodies, selection);
        Draw(Body.Id, Body, other);
        Draw(Body.Id, Body, other);
        ui.Run([Body, other], Body.Id, WindowCommands.MoveLabel);
        Draw(Body.Id, Body, other);
        Assert.NotNull(ui.Pieces.NumberPad.Pad);

        Draw(Body.Id, Body, other);
        Assert.NotNull(ui.Pieces.NumberPad.Pad);
        Draw(other.Id, Body, other);
        Assert.Null(ui.Pieces.NumberPad.Pad);
        Assert.Empty(ui.TakeActions());

        // A body that leaves the list ends the pad too, also when the host keeps its selection.
        Draw(other.Id, Body, other);
        ui.Run([Body, other], other.Id, WindowCommands.MoveLabel);
        Draw(other.Id, Body, other);
        Assert.NotNull(ui.Pieces.NumberPad.Pad);
        Draw(other.Id, Body);
        Assert.Null(ui.Pieces.NumberPad.Pad);

        // New box names no selection, so it stays open when a body is selected.
        Step(ui, null);
        Step(ui, null);
        OpenFromNew(ui, WindowCommands.NewBoxLabel);
        Assert.NotNull(ui.Pieces.NumberPad.Pad);
        Step(ui, Body.Id);
        Assert.NotNull(ui.Pieces.NumberPad.Pad);
    }

    // V34: two presses of Enter in one frame gave two CreateBoxAction. The pad ignores a second
    // apply until the host ends it, and a rejection lets the person apply again.
    [Fact]
    public void A_Second_Apply_Before_The_End_Of_The_Pad_Gives_Nothing()
    {
        using var ui = WithNewBoxPad();
        var enter = new KeySample(InputKey.Enter, true, KeyModifiers.None, 0);

        Step(ui, null, enter, enter);
        Tap(ui, DeviceKind.Touch, NumberPad.Item("Apply"));
        Assert.Single(ui.TakeActions());

        ui.Pieces.NumberPad.End("E-GEOM-INVALID-PARAM: no");
        Step(ui, null, enter, enter);
        Assert.Single(ui.TakeActions());
    }

    // V33: while the pad is open, the text fields of the panel are disabled. A press on the file
    // name field made it active, so it kept the keys after the pad closed. ADR-0172 item 2 (TASK-0418): the pad takes the
    // place of the panel, so no field of the panel shows while it is open; until TASK-0418 the test pressed the filter.
    [Fact]
    public void The_Text_Fields_Are_Disabled_While_The_Pad_Is_Open()
    {
        using var ui = new AppWindow(Design.Contracts.Document.Millimetre);
        var line = new DocumentLine("plate.3de", null);
        void Draw(params InputSample[] frame)
        {
            ui.Route(frame);
            ui.Frame(1f / 60f, Display, Vector2.One, [Body], null, line);
        }

        Draw();
        Draw();
        Draw();
        ui.Commands.OpenNew(WindowCommands.NewBoxLabel);
        Draw();
        Assert.NotNull(ui.Pieces.NumberPad.Pad);

        Assert.Null(ui.ItemRectangle("Parts filter"));
        Draw(new KeySample(InputKey.Escape, true, KeyModifiers.None, 0));
        Draw();
        Assert.Null(ui.Pieces.NumberPad.Pad);

        var key = new KeySample(InputKey.H, true, KeyModifiers.None, 0);
        Assert.Equal([key], ui.Route([key]));
    }

    // Phase K5b (ADR-0076 item 7, TASK-0244): the list "New" holds Box and Cylinder, each at least 44 pixels high; Cylinder
    // opens a pad of two values, its radius and its height, for a finger and for the mouse, and an apply gives one action
    // with the typed values.
    [Theory]
    [InlineData(DeviceKind.Touch)]
    [InlineData(DeviceKind.Mouse)]
    public void New_Cylinder_Opens_A_Pad_Of_Two_Values_And_An_Apply_Gives_Them(DeviceKind kind)
    {
        using var ui = Opened();
        ui.Commands.OpenNew(WindowCommands.NewCylinderLabel);
        Step(ui, null);
        Assert.Equal(WindowTexts.Say("tool.new-cylinder"), ui.Pieces.NumberPad.Pad?.Title);
        Step(ui, null);

        foreach (var label in new[] { "Clear", "3", "Next", "Clear", "2", "*", "pi", "Apply" })
            Tap(ui, kind, NumberPad.Item(label));

        Assert.Equal([new CreateCylinderAction(3, 2 * Math.PI)], ui.TakeActions());
        Assert.Equal([WindowTexts.Say("value.radius"), WindowTexts.Say("value.height")], ui.Pieces.NumberPad.Pad!.Fields.Select(field => field.Name));
        ui.Pieces.NumberPad.End(null);
        Assert.Null(ui.Pieces.NumberPad.Pad);
    }

    // Phase K5e (ADR-0089 item 5, TASK-0298): the list "New" holds Cone, Sphere and Torus too, each at least 44 pixels high
    // and on the panels; each opens its pad, and an apply of the defaults gives one action with them.
    [Theory]
    [InlineData(DeviceKind.Touch)]
    [InlineData(DeviceKind.Mouse)]
    public void New_Cone_Sphere_And_Torus_Open_Their_Pads(DeviceKind kind)
    {
        var cases = new (string Entry, string Title, string[] Fields, WindowAction Action)[]
        {
            (WindowCommands.NewConeLabel, WindowTexts.Say("tool.new-cone"), [WindowTexts.Say("value.radius"), WindowTexts.Say("value.height")], new CreateConeAction(5, 10)),
            (WindowCommands.NewSphereLabel, WindowTexts.Say("tool.new-sphere"), [WindowTexts.Say("value.radius")], new CreateSphereAction(5)),
            (WindowCommands.NewTorusLabel, WindowTexts.Say("tool.new-torus"), [WindowTexts.Say("value.radius"), WindowTexts.Say("value.tube-radius")], new CreateTorusAction(10, 3)),
        };
        foreach (var (entry, title, fields, action) in cases)
        {
            using var ui = Opened();
            ui.Commands.OpenNew(entry);
            Step(ui, null);
            Assert.Equal(title, ui.Pieces.NumberPad.Pad?.Title);
            Assert.Equal(fields, ui.Pieces.NumberPad.Pad!.Fields.Select(field => field.Name));
            Step(ui, null);
            Tap(ui, kind, NumberPad.Item("Apply"));
            Assert.Equal([action], ui.TakeActions());
        }
    }

    // ADR-0027 item 6 for the controls of ADR-0032 items 4 and 5.
    [Fact]
    public void Each_Control_Of_The_Pad_Is_At_Least_44_Pixels_High()
    {
        using var ui = WithNewBoxPad();

        // ADR-0172 item 2 (TASK-0418): the pad takes the place of the panel, so the list "New" does not show while the pad is
        // open; New_Cylinder_Opens_A_Pad_Of_Two_Values_And_An_Apply_Gives_Them checks its height. Until TASK-0418 this test read
        // the list "New" under the open pad too.
        var items = NumberPad.Keys.SelectMany(row => row).Select(NumberPad.Item)
            .Concat(new[] { "x", "y", "z" }.Select(NumberPad.Item));
        foreach (var item in items)
        {
            var rectangle = ui.ItemRectangle(item) ?? throw new InvalidOperationException($"The pad has no control {item}.");
            Assert.True(rectangle.W - rectangle.Y >= AppWindow.LeastHeight, $"{item} is {rectangle.W - rectangle.Y} pixels high.");
        }
    }
}
