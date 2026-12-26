using System.Globalization;
using Design.Contracts.Sketch;
using System.Numerics;
using Client.App.Ui;
using Client.Vulkan;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row B2.12 (TASK-0678): each size of a part and of a sketch is read and changed on its label, on a computer and on a phone.
[Collection(DearImGui.Collection)]
public sealed class SizeLabelsTests
{
    public static TheoryData<bool> Devices => [false, true];

    private sealed record Plate(Guid Body, Guid Sketch, IReadOnlyList<(string Key, double Value)> Sizes);

    // A plate of 60 by 40 by 10: its height and two lengths.
    private static Plate Made(StartScreen screen)
    {
        var sketch = screen.Sent(new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        (double X, double Y)[] corners = [(-30, -20), (30, -20), (30, 20), (-30, 20)];
        var points = corners.Select(at => screen.Sent(new AddSketchPointCommand { SketchId = sketch, X = at.X, Y = at.Y }, "pointId")).ToList();
        var lines = points.Select((point, i) => screen.Sent(new AddSketchLineCommand { SketchId = sketch, StartPointId = point, EndPointId = points[(i + 1) % 4] }, "lineId")).ToList();
        foreach (var (line, i) in lines.Select((line, i) => (line, i)))
            screen.Send(new AddSketchConstraintCommand { SketchId = sketch, Kind = i % 2 == 0 ? "horizontal" : "vertical", First = line });
        Guid Size(string kind, Guid item, double value) => screen.Sent(new AddSketchConstraintCommand { SketchId = sketch, Kind = kind, First = item, Value = value }, "constraintId");
        var (width, depth) = (Size("distance", lines[0], 60), Size("distance", lines[1], 40));
        var body = screen.Sent(new ExtrudeCommand { SketchId = sketch, Distance = 10 }, "bodyId");
        return new(body, sketch, [(EdgeValues.DistanceKey(body), 10), (EdgeValues.ConstraintKey(width), 60), (EdgeValues.ConstraintKey(depth), 40)]);
    }

    // A disc: its height and its radius.
    private static Plate Disc(StartScreen screen)
    {
        var sketch = screen.Sent(new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        var middle = screen.Sent(new AddSketchPointCommand { SketchId = sketch, X = 0, Y = 0 }, "pointId");
        var circle = screen.Sent(new AddSketchCircleCommand { SketchId = sketch, CenterPointId = middle, Radius = 20 }, "circleId");
        var radius = screen.Sent(new AddSketchConstraintCommand { SketchId = sketch, Kind = "radius", First = circle, Value = 20 }, "constraintId");
        var body = screen.Sent(new ExtrudeCommand { SketchId = sketch, Distance = 10 }, "bodyId");
        return new(body, sketch, [(EdgeValues.DistanceKey(body), 10), (EdgeValues.ConstraintKey(radius), 20)]);
    }

    private static Vector2 Middle(StartScreen screen, string key)
        => screen.Ui.ItemRectangle(key) is { } box ? new Vector2(box.X + box.Z, box.Y + box.W) / 2f : throw new InvalidOperationException($"No label {key}: {string.Join(", ", screen.Ui.Pieces.SizeLabels.Shown())}");

    private static void Type(StartScreen screen, string text)
    {
        screen.Press(NumberPad.Item("Clear"));
        foreach (var sign in text)
            screen.Press(NumberPad.Item(sign.ToString()));
        screen.Press(NumberPad.Item("Apply"));
    }

    // The labels are places for a finger, inside the room of the window, and none is on another one. No drawing is on the part.
    private static void Clear(StartScreen screen, Guid? part)
    {
        var labels = screen.Ui.Pieces.SizeLabels;
        foreach (var (zone, i) in labels.Places.Select((zone, i) => (zone, i)))
        {
            Assert.True(zone.X >= 0 && zone.Y >= 0 && zone.Z <= screen.Width && zone.W <= screen.Height && zone.W - zone.Y >= SizeLabels.Least, $"{zone}");
            foreach (var other in labels.Places.Skip(i + 1))
                Assert.True(zone.X >= other.Z || other.X >= zone.Z || zone.Y >= other.W || other.Y >= zone.W, $"{zone} is on {other}.");
        }

        if (part is null)
            return;
        foreach (var (key, _, _, pill) in labels.Lines)
        {
            for (var step = 0; step <= 10; step++)
            {
                var x = pill.X + ((pill.Z - pill.X) * step / 10f);
                Assert.False(labels.OnPart!(x, pill.Y) || labels.OnPart(x, pill.W), $"{key} at {pill} is on the part.");
            }
        }
    }

    private static double Now(StartScreen screen, string key) => screen.Ui.Pieces.SizeLabels.Values.Single(value => value.Key == key).Number;

    // Each size of the part has its label, and a new number typed there changes the document. One undo gives the old size back.
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Each_Size_Of_A_Part_Is_Read_And_Changed(bool phone, bool round)
    {
        using var screen = new StartScreen(phone);
        var plate = round ? Disc(screen) : Made(screen);
        // The list holds each size that a command can change.
        Assert.Equal(plate.Sizes.Select(size => size.Value).Order(), PartSizes.Of(screen.Session, plate.Body).Select(size => Math.Abs(size.Value)).Order());
        screen.Do(new SelectBodyAction(plate.Body));
        Assert.Equal(plate.Sizes.Select(size => size.Key).Order(), screen.Ui.Pieces.SizeLabels.Shown().Select(label => label.Key).Order());
        Clear(screen, plate.Body);

        foreach (var (key, value) in plate.Sizes)
        {
            screen.Tap(Middle(screen, key));
            Assert.True(screen.Ui.Pieces.NumberPad.Pad is not null && screen.Ui.Pieces.SizeLabels.Pending == key, $"{key}: no pad.");
            Type(screen, (value + 2).ToString(CultureInfo.InvariantCulture));
            Assert.Null(screen.Ui.Pieces.NumberPad.Pad);
            Assert.Equal(value + 2, Now(screen, key), 6);
            Clear(screen, plate.Body);
            screen.Do(new UndoAction());
            Assert.Equal(value, Now(screen, key), 6);
        }
    }

    [Theory]
    [MemberData(nameof(Devices))]
    public void Each_Size_Of_A_Drawing_Is_Read_And_Changed(bool phone)
    {
        using var screen = new StartScreen(phone);
        screen.Drag(-30, -20, 30, 20);
        var keys = screen.Ui.Pieces.SizeLabels.Shown().Select(label => label.Key).ToList();
        Assert.Equal(2, keys.Count);
        foreach (var key in keys)
        {
            Clear(screen, null);
            var before = Now(screen, key);
            screen.Tap(Middle(screen, key));
            Type(screen, "33");
            Assert.Equal(33, Now(screen, key), 6);
            screen.Do(new UndoAction());
            Assert.Equal(before, Now(screen, key), 6);
        }
    }

    // A box and a cylinder have their sizes in one pad.
    [Theory]
    [MemberData(nameof(Devices))]
    public void The_Sizes_Of_A_Box_And_Of_A_Cylinder_Are_In_One_Pad(bool phone)
    {
        using var screen = new StartScreen(phone);
        foreach (var part in new[] { screen.Sent(new CreateBoxCommand { SizeX = 10, SizeY = 20, SizeZ = 30 }, "bodyId"), screen.Sent(new CreateCylinderCommand { Radius = 6, Height = 5 }, "bodyId") })
        {
            screen.Do(new EditSizeAction(part));
            var fields = screen.Ui.Pieces.NumberPad.Pad!.Fields.Select(field => field.Name).ToList();
            Assert.Equal(PartSizes.Of(screen.Session, part).Count, fields.Count);
            foreach (var field in fields)
            {
                screen.Press(NumberPad.Item(field));
                screen.Press(NumberPad.Item("Clear"));
                screen.Press(NumberPad.Item("8"));
            }

            screen.Press(NumberPad.Item("Apply"));
            Assert.Null(screen.Ui.Pieces.NumberPad.Pad);
            Assert.All(PartSizes.Of(screen.Session, part), size => Assert.Equal(size.Round ? 4 : 8, Math.Abs(size.Value), 6));
        }
    }

    // A size that is refused stays in the pad with its reason, and the part does not change.
    [Fact]
    public void A_Refused_Size_Stays_In_The_Pad()
    {
        using var screen = new StartScreen(phone: true);
        foreach (var plate in new[] { Made(screen), Disc(screen) })
        {
            screen.Do(new SelectBodyAction(plate.Body));
            var before = screen.Volume(plate.Body);
            var key = plate.Sizes[0].Key;
            screen.Tap(Middle(screen, key));
            Type(screen, "0");
            Assert.False(string.IsNullOrEmpty(screen.Ui.Pieces.NumberPad.Pad?.Message), $"{key}");
            screen.Press(NumberPad.Item("Cancel"));
            Assert.Null(screen.Ui.Pieces.NumberPad.Pad);
            Assert.Equal(before, screen.Volume(plate.Body), 6);
        }
    }

    // The size goes away under the open pad: the pad goes too, or its number is refused, and no other size changes.
    [Fact]
    public void An_Undo_During_The_Edit_Changes_No_Other_Size()
    {
        using var screen = new StartScreen(phone: true);
        var plate = Made(screen);
        screen.Do(new SelectBodyAction(plate.Body));
        screen.Tap(Middle(screen, plate.Sizes[2].Key));
        screen.Do(new UndoAction(), new UndoAction());
        Assert.DoesNotContain(screen.Live, body => body.Id == plate.Body);
        if (screen.Ui.Pieces.NumberPad.Pad is not null)
            Type(screen, "9");
        var sketch = Assert.Single(screen.Sketches);
        Assert.Equal([60d], sketch.Constraints.SelectMany(constraint => constraint.Values).Order());
    }

    // A copy and a mirrored part have the sizes of their source, so a label never says a size that a tap would not change there.
    [Fact]
    public void A_Copy_And_A_Mirrored_Part_Follow_Their_Source()
    {
        using var screen = new StartScreen(phone: true);
        var plate = Made(screen);
        var copy = screen.Sent(new AddInstanceCommand { SourceId = plate.Body, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 60, Dz = 0 }, "bodyId");
        var mirrored = screen.Sent(new MirrorBodyCommand { BodyId = plate.Body, Mode = MirrorBodyCommand.NewPart, Plane = "xy" }, "bodyId");
        foreach (var other in new[] { copy, mirrored })
        {
            screen.Do(new SelectBodyAction(other));
            Assert.Empty(screen.Ui.Pieces.SizeLabels.Shown());
        }

        screen.Do(new SelectBodyAction(plate.Body));
        screen.Tap(Middle(screen, plate.Sizes[1].Key));
        Type(screen, "50");
        Assert.All(new[] { plate.Body, copy, mirrored }, body => Assert.Equal(50, screen.Box(body).Max.X - screen.Box(body).Min.X, 6));
    }

    // Outside the drawing of a label, a part wins. On the drawing, the label wins.
    [Fact]
    public void A_Part_Wins_Around_A_Label()
    {
        using var screen = new StartScreen(phone: true);
        var plate = Made(screen);
        screen.Do(new SelectBodyAction(plate.Body));
        var labels = screen.Ui.Pieces.SizeLabels;
        var pill = labels.Lines[0].Pill;
        var (inside, around) = (new Vector2(pill.X + 2, pill.Y + 2), new Vector2((pill.X + pill.Z) / 2, pill.W + 3));
        labels.OnPart = (_, _) => false;
        Assert.True(labels.Covers(inside.X, inside.Y) && labels.Covers(around.X, around.Y));
        labels.OnPart = (_, _) => true;
        Assert.True(labels.Covers(inside.X, inside.Y) && !labels.Covers(around.X, around.Y));
    }

    [VulkanImageFact]
    public void The_Sizes_On_A_Computer_And_On_A_Phone()
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var phone in new[] { false, true })
        {
            using var screen = new StartScreen(phone);
            var plate = Made(screen);
            screen.Do(new SelectBodyAction(plate.Body));
            screen.Picture(device, "sizes");
            screen.Tap(Middle(screen, plate.Sizes[1].Key));
            screen.Picture(device, "sizes-pad");
        }
    }
}
