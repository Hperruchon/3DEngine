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

    private static Vector2 Middle(StartScreen screen, string key)
        => screen.Ui.ItemRectangle(key) is { } box ? new Vector2(box.X + box.Z, box.Y + box.W) / 2f : throw new InvalidOperationException($"No label {key}: {string.Join(", ", screen.Ui.Pieces.SizeLabels.Shown())}");

    private static void Type(StartScreen screen, string text)
    {
        screen.Press(NumberPad.Item("Clear"));
        foreach (var sign in text)
            screen.Press(NumberPad.Item(sign.ToString()));
        screen.Press(NumberPad.Item("Apply"));
    }

    private static double Now(StartScreen screen, string key) => screen.Ui.Pieces.SizeLabels.Values.Single(value => value.Key == key).Number;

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
}
