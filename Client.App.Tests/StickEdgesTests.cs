using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Client.Core.Sketching;
using Client.Vulkan;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row B2.11 (TASK-0679; screens.md 2.2, « Un contour se colle »): an outline that a finger or a mouse draws on a face sticks to the part.
[Collection(DearImGui.Collection)]
public sealed class StickEdgesTests
{
    private static SketchInfo Read(StartScreen screen, Guid sketch) => screen.Query<SketchInfo>(new GetSketchQuery { SketchId = sketch });

    // A block from an outline with its two sizes, or a box with its three numbers.
    private sealed record Block(Guid Body, Action<double, double> Resize);

    private static Block Made(StartScreen screen, bool outline)
    {
        if (!outline)
        {
            var body = screen.Sent(new CreateBoxCommand { SizeX = 104, SizeY = 64, SizeZ = 32 }, "bodyId");
            return new Block(body, (x, y) => screen.Send(new SetBoxSizeCommand { BoxId = body, SizeX = x, SizeY = y, SizeZ = 32 }));
        }

        var (sketch, lines) = Outline(screen, Datums.XY.Id, -52, -32, 52, 32);
        foreach (var (line, index) in lines.Select((line, index) => (line, index)))
            screen.Send(new AddSketchConstraintCommand { SketchId = sketch, Kind = index % 2 == 0 ? "horizontal" : "vertical", First = line });
        // The origin is the middle, as in a box: half of the size to the left side and to the low side.
        Guid Value(Guid first, Guid? second, double value)
            => screen.Sent(new AddSketchConstraintCommand { SketchId = sketch, Kind = "distance", First = first, Second = second, Value = value }, "constraintId");
        var (wide, deep, left, low) = (Value(lines[0], null, 104), Value(lines[1], null, 64), Value(sketch, lines[3], 52), Value(sketch, lines[0], 32));
        return new Block(screen.Sent(new ExtrudeCommand { SketchId = sketch, Distance = 32 }, "bodyId"), (x, y) =>
        {
            var group = Guid.NewGuid();
            foreach (var (constraint, value) in new[] { (wide, x), (deep, y), (left, x / 2), (low, y / 2) })
                screen.Send(new SetSketchConstraintValueCommand { SketchId = sketch, ConstraintId = constraint, Value = value, GroupId = group });
        });
    }

    private static (Guid Sketch, Guid[] Lines) Outline(StartScreen screen, Guid datum, double x1, double y1, double x2, double y2)
    {
        var sketch = screen.Sent(new CreateSketchCommand { DatumId = datum }, "sketchId");
        Guid[] points = [.. new[] { (x1, y1), (x2, y1), (x2, y2), (x1, y2) }.Select(at => screen.Sent(new AddSketchPointCommand { SketchId = sketch, X = at.Item1, Y = at.Item2 }, "pointId"))];
        return (sketch, [.. Enumerable.Range(0, 4).Select(side => screen.Sent(new AddSketchLineCommand { SketchId = sketch, StartPointId = points[side], EndPointId = points[(side + 1) % 4] }, "lineId"))]);
    }

    // The box of screens.md: 104 by 64 with walls of 2, open at the top, and a sketch on its rim.
    private static (Block Block, Guid Sketch) OnRim(StartScreen screen, bool outline = true, double moved = 0)
    {
        var block = Made(screen, outline);
        OnTop(screen, block.Body);
        var top = screen.Sketch.Active!.Value;
        var datum = Read(screen, top).DatumId;
        screen.Sketch.Finish();
        var (hollow, _) = Outline(screen, datum, -50, -30, 50, 30);
        var tool = screen.Sent(new ExtrudeCommand { SketchId = hollow, Distance = -30 }, "bodyId");
        if (moved != 0)
            screen.Send(new PlaceBodyCommand { BodyId = tool, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = moved, Dz = 0 });
        screen.Send(new SubtractCommand { MinuendBodyId = block.Body, SubtrahendBodyId = tool });
        var body = Assert.Single(screen.Live).Id;
        var (min, max) = screen.Box(body);
        Assert.NotNull(screen.Sketch.CreateOnFace(body, (min.X + 1, min.Y + 1, max.Z), (0, 0, 1)));
        screen.Frames(4);
        return (block, screen.Sketch.Active!.Value);
    }

    private static void OnTop(StartScreen screen, Guid body)
    {
        var (min, max) = screen.Box(body);
        Assert.NotNull(screen.Sketch.CreateOnFace(body, ((min.X + max.X) / 2, (min.Y + max.Y) / 2, max.Z), (0, 0, 1)));
        screen.Frames(4);
    }

    private static void Look(StartScreen screen, double distance)
    {
        (screen.Camera.YawDegrees, screen.Camera.PitchDegrees, screen.Camera.Distance) = (0, 80, (float)distance);
        screen.Frames(2);
    }

    // The gesture between two points of the sketch, each with a miss in pixels. It gives the label at the end of the gesture.
    private static string? Draw(StartScreen screen, SketchToolKind kind, (double X, double Y) from, (double X, double Y) to, Vector2 miss = default, bool release = true)
    {
        screen.Sketch.Tool.Kind = kind;
        screen.Frames(2);
        var (a, b) = (Pixel(screen, from) + miss, Pixel(screen, to) + miss);
        screen.Finger(PointerPhase.Down, a);
        screen.Finger(PointerPhase.Move, (a + b) / 2f);
        screen.Finger(PointerPhase.Move, b);
        var label = screen.Preview;
        if (release)
        {
            screen.Finger(PointerPhase.Up, b);
            screen.Frames(4);
        }

        return label;
    }

    private static Vector2 Pixel(StartScreen screen, (double X, double Y) at)
        => SketchOverlay.Pixel(Read(screen, screen.Sketch.Active!.Value), screen.Camera, screen.Width, screen.Height, at)!.Value;

    // The box of the lines that are not references, in the sketch.
    private static (double Width, double Height, double X, double Y) Size(StartScreen screen, Guid sketch)
    {
        var info = Read(screen, sketch);
        var driven = info.References.Select(reference => reference.Line).ToHashSet();
        var ends = info.Lines.Where(line => !driven.Contains(line.Id)).SelectMany(line => new[] { line.Start, line.End }).ToHashSet();
        List<SketchPoint> points = [.. info.Points.Where(point => ends.Contains(point.Id))];
        var (x, y) = (points.Min(point => point.X), points.Min(point => point.Y));
        return (Math.Round(points.Max(point => point.X) - x, 6), Math.Round(points.Max(point => point.Y) - y, 6), Math.Round(x, 6), Math.Round(y, 6));
    }

    private static (double, double) Sides(StartScreen screen, Guid sketch) => Size(screen, sketch) is var (width, height, _, _) ? (width, height) : default;

    // The row: 104 by 2 in one gesture, 144 by 2 when the box grows, for the two forms of a box.
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void A_Rectangle_On_The_Front_Wall_Follows_The_Box(bool phone, bool outline)
    {
        using var screen = new StartScreen(phone);
        var (block, sketch) = OnRim(screen, outline);
        Look(screen, 300);
        var log = screen.Log().Count;
        Assert.Equal("104 × 2, collé à 4 bords", Draw(screen, SketchToolKind.Rectangle, (-52, -32), (52, -30), new Vector2(1, 1)));
        Assert.Null(screen.Sketch.Message);
        Assert.Equal((104d, 2d), Sides(screen, sketch));
        // The commands that an agent sends: the four edges, the outline and its constraints, in one group.
        var sent = screen.Log().Skip(log).ToList();
        Assert.Single(sent.Select(command => command.GroupId).Distinct());
        Assert.Equal((4, 4, 0), (sent.OfType<AddSketchReferenceCommand>().Count(), sent.OfType<AddSketchConstraintCommand>().Count(item => item.Kind == "pointOn"),
            sent.OfType<AddSketchConstraintCommand>().Count(item => item.Kind == "distance")));

        block.Resize(144, 64);
        Assert.Equal((144d, 2d), Sides(screen, sketch));
        // The outline is a part of its own, with nothing of the edges in it.
        var wall = screen.Sent(new ExtrudeCommand { SketchId = sketch, Distance = 5 }, "bodyId");
        Assert.Equal(144 * 2 * 5, screen.Volume(wall), 1e-3);
    }

    // One Undo takes the whole gesture. A second outline on the same edges uses the same references.
    [Fact]
    public void One_Undo_Takes_The_Gesture_And_A_Second_Outline_Uses_The_Same_Edges()
    {
        // On the phone no list covers the back wall.
        using var screen = new StartScreen(phone: true);
        var (_, sketch) = OnRim(screen);
        Look(screen, 300);
        Draw(screen, SketchToolKind.Rectangle, (-52, -32), (52, -30));
        Draw(screen, SketchToolKind.Rectangle, (-52, 32), (52, 30));
        Assert.Equal((6, 14), (Read(screen, sketch).References.Count, Read(screen, sketch).Lines.Count));
        screen.Press(TopBar.UndoItem);
        screen.Frames(4);
        Assert.Equal((4, 8), (Read(screen, sketch).References.Count, Read(screen, sketch).Lines.Count));
        screen.Press(TopBar.UndoItem);
        screen.Frames(4);
        Assert.Equal((0, 0, 1), (Read(screen, sketch).References.Count, Read(screen, sketch).Lines.Count, Read(screen, sketch).Points.Count));
    }

    // The hollow comes from a part that a person moved: the outline is where the drawing showed it, or it is not there.
    [Fact]
    public void An_Outline_On_A_Hollow_That_Moved_Is_Where_The_Drawing_Showed_It()
    {
        using var screen = new StartScreen(phone: false);
        var (_, sketch) = OnRim(screen, moved: 3);
        Look(screen, 300);
        Assert.Equal("104 × 5, collé à 4 bords", Draw(screen, SketchToolKind.Rectangle, (-52, -32), (52, -27)));
        Assert.Equal((104d, 5d, -52d, -32d), Size(screen, sketch));
        Assert.Equal(4, Read(screen, sketch).References.Count);
    }
}
