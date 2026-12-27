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
}
