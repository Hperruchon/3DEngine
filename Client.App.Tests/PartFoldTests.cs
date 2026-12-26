using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Design.Contracts;

namespace Client.App.Tests;

// Row B2.15 (TASK-0683): the fold of the selected part, at the upper left, on the PC and on the phone.
[Collection(DearImGui.Collection)]
public sealed class PartFoldTests
{
    private static readonly Vector2 Wide = new(1280, 720), Phone = new(384, 823);
    private static readonly Guid Plate = Guid.Parse("62000000-0000-0000-0000-000000000000");
    private static readonly Guid Sketch = Guid.Parse("62000000-0000-0000-0000-000000000001");
    private static readonly Guid Width = Guid.Parse("62000000-0000-0000-0000-000000000002");
    private static readonly LiveBody Body = new(Plate, "Extrude", "Plate", true);
    private static readonly LiveBody Failed = Body with { Visible = false, Fault = new BodyFault("E-FEATURE-REBUILD", "The profile is open.") };

    private static readonly IReadOnlyList<HistoryStep> History =
    [
        new(Plate, "Extrude", "Plate", "correct", null, HistoryTap.None),
        new(Sketch, "CreateSketch", "Plate on XY", "correct", null, HistoryTap.EditSketch, MadeFrom: true),
    ];

    private static readonly IReadOnlyList<EdgeValues.Value> Values =
    [
        new(EdgeValues.DistanceKey(Plate), "10 mm", new Vector2(200, 500), 10, Plate, null, null, "Distance"),
        new(EdgeValues.ConstraintKey(Width), "60 mm", new Vector2(200, 560), 60, Plate, Sketch, Width, "Length"),
    ];

    private sealed class Window(Vector2 display, LiveBody? body, Vector4 inset = default) : IDisposable
    {
        public AppWindow Ui { get; } = new(Document.Millimetre, phone: display.X < 500);

        public PartFold Fold => Ui.Pieces.PartFold;

        public IReadOnlyList<HistoryStep> Steps { get; set; } = History;

        public IReadOnlyList<EdgeValues.Value> Sizes { get; set; } = Values;

        public FaceLine? Face { get; set; }

        public List<InputSample> Scene { get; } = [];

        public Window Step(params InputSample[] samples)
        {
            Scene.AddRange(Ui.Route(samples));
            Ui.Frame(1f / 60f, display, Vector2.One, body is null ? [] : [body], body?.Id, null, face: Face, size: "Size 60 x 40 x 10 mm", safeInsets: inset, values: body is null ? null : Sizes, history: Steps);
            return this;
        }

        public Vector4 Item(string item) => Ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No item {item}.");

        public Window Press(string item, DeviceKind kind = DeviceKind.Mouse)
        {
            var place = Item(item);
            var (pointer, buttons) = kind == DeviceKind.Mouse ? (0UL, PointerButtons.Left) : (3UL, PointerButtons.None);
            foreach (var phase in new[] { PointerPhase.Down, PointerPhase.Up })
                Step(new PointerSample(kind, 1, pointer, (place.X + place.Z) / 2, (place.Y + place.W) / 2, 1, buttons, KeyModifiers.None, phase, 0));
            return Step().Step();
        }

        public void Dispose() => Ui.Dispose();
    }

    private static Window Shown(Vector2 display, LiveBody? body = null, bool open = false, Vector4 inset = default)
    {
        var window = new Window(display, body ?? Body, inset);
        window.Fold.Open = open;
        return window.Step().Step();
    }

    private static Vector2 Size(bool phone) => phone ? Phone : Wide;

    private static KeySample Key(InputKey key, bool down = true) => new(key, down, KeyModifiers.None, 0);

    // The fold does not cover the part: closed, it is one line with the name. The sizes are on the part.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Fold_Is_Closed_And_One_Line_High(bool phone)
    {
        using var window = Shown(Size(phone));
        Assert.False(window.Fold.Open);
        var box = window.Fold.Box!.Value;
        Assert.InRange(box.W - box.Y, 44f, 48f);
        Assert.True(box.Y < 120f && box.Z - box.X < 220f, $"The closed fold {box} is large.");
        Assert.Null(window.Ui.ItemRectangle(PartFold.RowItem(Values[0].Key)));
        Assert.NotNull(window.Ui.ItemRectangle(Values[0].Key));
    }

    // Open, it holds the drawing and each size, each line is high enough for a finger, all is on the display, and no press reaches the scene.
    [Theory]
    [InlineData(false, DeviceKind.Mouse)]
    [InlineData(true, DeviceKind.Touch)]
    public void A_Press_Opens_The_Fold_And_Its_Lines_Are_On_The_Display(bool phone, DeviceKind kind)
    {
        using var window = Shown(Size(phone));
        window.Press(PartFold.OpenItem, kind);
        Assert.True(window.Fold.Open);
        var box = window.Fold.Box!.Value;
        Assert.True(box.X >= 0f && box.Z <= Size(phone).X && box.W <= Size(phone).Y, $"The fold {box} leaves the display.");
        foreach (var item in new[] { PartFold.MadeFromItem, PartFold.RowItem(Values[0].Key), PartFold.RowItem(Values[1].Key) })
        {
            var line = window.Item(item);
            Assert.True(line.W - line.Y >= 44f && line.X >= box.X && line.Z <= box.Z, $"The line {item} is {line} in {box}.");
            Assert.True(window.Fold.Covers((line.X + line.Z) / 2, (line.Y + line.W) / 2));
        }

        Assert.Empty(window.Scene);
        window.Press(PartFold.OpenItem, kind);
        Assert.False(window.Fold.Open);
    }

    [Fact]
    public void The_Fold_Keeps_The_Safe_Area_And_Needs_A_Selection()
    {
        using var window = Shown(Wide, inset: new Vector4(30f, 40f, 24f, 0f));
        using var plain = Shown(Wide);
        Assert.Equal(new Vector2(30f, 40f), new Vector2(window.Fold.Box!.Value.X - plain.Fold.Box!.Value.X, window.Fold.Box!.Value.Y - plain.Fold.Box!.Value.Y));
        using var none = new Window(Wide, null);
        none.Step().Step();
        Assert.Null(none.Fold.Box);
        Assert.False(none.Fold.Covers(40, 100));
    }

    [Theory]
    [InlineData(DeviceKind.Mouse)]
    [InlineData(DeviceKind.Touch)]
    public void A_Size_Opens_Its_Pad_And_The_Fold_Gives_Its_Place(DeviceKind kind)
    {
        using var window = Shown(Wide, open: true);
        window.Press(PartFold.RowItem(Values[0].Key), kind);
        Assert.Equal([new EditDistanceAction(Plate)], window.Ui.TakeActions());
        window.Press(PartFold.RowItem(Values[1].Key), kind);
        Assert.Equal("Length", window.Ui.Pieces.NumberPad.Pad?.Title);
        Assert.Equal(Values[1].Key, window.Ui.Pieces.SizeLabels.Pending);
        Assert.Empty(window.Ui.TakeActions());
        Assert.Null(window.Fold.Box);
    }

    [Theory]
    [InlineData(DeviceKind.Mouse)]
    [InlineData(DeviceKind.Touch)]
    public void Made_From_Opens_The_Drawing_Of_The_Part(DeviceKind kind)
    {
        using var window = Shown(Wide, open: true);
        window.Press(PartFold.MadeFromItem, kind);
        Assert.Equal([new EditSketchAction(Sketch)], window.Ui.TakeActions());
        Assert.Empty(window.Scene);
        window.Steps = [History[0]];
        window.Step().Step();
        Assert.Null(window.Ui.ItemRectangle(PartFold.MadeFromItem));
    }

    [Fact]
    public void Enter_Renames_The_Part_And_Closes_The_Field()
    {
        using var window = Shown(Wide);
        window.Press(PartFold.TitleItem);
        Assert.NotNull(window.Ui.ItemRectangle(PartFold.RenameItem));
        window.Step(new TextSample("Bracket", 0)).Step(Key(InputKey.Enter)).Step(Key(InputKey.Enter, false)).Step();
        Assert.Equal([new RenameBodyAction(Plate, "Bracket")], window.Ui.TakeActions());
        Assert.Null(window.Ui.ItemRectangle(PartFold.RenameItem));
    }

    // Row B2.17: a card that takes the place of the fold loses no typed name. The part goes with the same function.
    [Fact]
    public void A_Typed_Name_Is_Applied_When_Another_Thing_Takes_The_Place_Of_The_Fold()
    {
        using var window = Shown(Phone);
        window.Press(PartFold.TitleItem);
        window.Step(new TextSample("Bracket", 0)).Step();
        var actions = new List<WindowAction>();
        window.Fold.Hide(actions);
        window.Fold.Hide(actions);
        Assert.Equal([new RenameBodyAction(Plate, "Bracket")], actions);
    }

    [Fact]
    public void Escape_Closes_The_Field_With_No_Command_And_The_Keys_Go_Back_To_The_Scene()
    {
        using var window = Shown(Wide);
        window.Press(PartFold.TitleItem, DeviceKind.Touch);
        window.Step(new TextSample("Other", 0)).Step(Key(InputKey.Escape)).Step(Key(InputKey.Escape, false)).Step();
        Assert.Empty(window.Ui.TakeActions());
        Assert.Null(window.Ui.ItemRectangle(PartFold.RenameItem));
        Assert.Contains(window.Ui.Route([Key(InputKey.H)]), sample => sample is KeySample { Key: InputKey.H });
    }

    // No word says that a part is good (ADR-0307, item 8). A fault is red, with its code, and the open fold gives its reason.
    [Fact]
    public void A_Fault_Is_Red_With_Its_Code_And_Its_Reason()
    {
        using var window = Shown(Phone, Failed, open: true);
        Assert.Empty(window.Fold.State(Body));
        Assert.Equal([("failed E-FEATURE-REBUILD", Theme.Wrong), (WindowTexts.Say("body.hidden"), Theme.BarQuiet)], window.Fold.State(Failed));
        Assert.True(window.Item("Part:fault").Y >= window.Item(PartFold.TitleItem).W - 0.5f);
    }

    // The lines of the face, the edge and the size of the box, one under the other. The size shows with the outer sizes only.
    [Fact]
    public void The_Open_Fold_Gives_The_Face_The_Edge_And_The_Size()
    {
        using var window = Shown(Wide, open: true);
        window.Face = new FaceLine("Face +z of Plate", true, [], "Edge 3 of Plate");
        window.Step().Step();
        Assert.Null(window.Ui.ItemRectangle(WindowCommands.SizeLabel));
        window.Ui.Commands.Dimensions = true;
        window.Step().Step();
        var below = window.Item(PartFold.RowItem(Values[1].Key)).W;
        foreach (var item in new[] { PartFold.HiddenTooItem, WindowCommands.FaceLabel, WindowCommands.EdgeLabel, WindowCommands.SizeLabel })
        {
            Assert.True(window.Item(item).Y >= below - 0.5f, $"The line {item} is not under {below}.");
            below = window.Item(item).W;
        }
    }

    // A long list of sizes stays inside the display.
    [Fact]
    public void The_Free_Part_Is_Below_An_Open_Fold_On_An_Upright_Phone()
    {
        using var window = Shown(Phone, open: true);
        var details = window.Fold.Box!.Value;
        var top = (1.0 - window.Ui.FreePart().Y1) / 2.0 * Phone.Y;
        Assert.True(details.W > Phone.Y * 0.2f && top >= details.W, $"The fold ends at {details.W} and the free part starts at {top}.");
    }

    [Fact]
    public void A_Long_List_Stays_On_The_Display()
    {
        using var window = Shown(Phone, open: true);
        window.Sizes = [.. Enumerable.Range(0, 30).Select(i => Values[1] with { Key = $"value {i}" })];
        window.Step().Step();
        Assert.True(window.Fold.Box!.Value.W <= Phone.Y - 16f, $"The fold {window.Fold.Box} leaves the display.");
    }
}
