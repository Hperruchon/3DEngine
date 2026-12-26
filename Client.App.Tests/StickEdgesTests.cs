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
    public static TheoryData<bool> Devices => [false, true];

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

    // A size that the person types frees the end of the gesture on this axis only, and one Undo sticks it again.
    [Theory]
    [MemberData(nameof(Devices))]
    public void A_Typed_Size_Frees_One_Side(bool phone)
    {
        using var screen = new StartScreen(phone);
        var (block, sketch) = OnRim(screen);
        Look(screen, 300);
        Draw(screen, SketchToolKind.Rectangle, (-52, -32), (52, -30));
        var sides = Read(screen, sketch).Lines.Where(line => StickEdges.Held(Read(screen, sketch), line.Id) is not null).ToList();
        Assert.Equal(2, sides.Count);
        screen.Do(new SetConstraintValueAction(sides[0].Id, [80]));
        Assert.Equal((80d, 2d, -52d, -32d), Size(screen, sketch));
        Assert.Equal(3, Read(screen, sketch).References.Count);
        block.Resize(144, 64);
        Assert.Equal((80d, 2d, -72d, -32d), Size(screen, sketch));

        // The size is now a value as each other one.
        var value = Assert.Single(Read(screen, sketch).Constraints, item => item.Kind == "distance");
        screen.Do(new SetConstraintValueAction(value.Id, [90]));
        Assert.Equal((90d, 2d), Sides(screen, sketch));
        for (var back = 0; back < 3; back++)
            Assert.Null(screen.Actions.Undo());
        screen.Frames(4);
        Assert.Equal((104d, 2d, 4), (Size(screen, sketch).Width, Size(screen, sketch).Height, Read(screen, sketch).References.Count));
    }

    // 12 points on the screen, at each zoom, and the nearest place wins.
    [Theory]
    [InlineData(90)]
    [InlineData(300)]
    [InlineData(900)]
    public void The_Reach_Is_The_Same_At_Each_Zoom(double distance)
    {
        using var screen = new StartScreen(phone: false);
        var plate = screen.Sent(new CreateBoxCommand { SizeX = 104, SizeY = 64, SizeZ = 32 }, "bodyId");
        OnTop(screen, plate);
        Look(screen, distance);
        var frame = Read(screen, screen.Sketch.Active!.Value).Frame!;
        var places = StickEdges.Of(screen.Session, screen.Sketch.Active!.Value);
        Assert.Equal([(0, -52d, false), (0, 0d, true), (0, 52d, false), (1, -32d, false), (1, 0d, true), (1, 32d, false)],
            places.Select(place => (place.Axis, Math.Round(place.At, 6), place.Middle)).Order());
        var pixels = Vector2.Distance(Pixel(screen, (0, 0)), Pixel(screen, (1, 0)));
        StickEdges.Place? At(double miss, StickEdges.Place? taken = null)
            => StickEdges.Nearest(places, 0, (52 + (miss / pixels), 0), taken, frame, screen.Camera, screen.Width, screen.Height);
        Assert.Equal(52, At(11.5)!.At, 6);
        Assert.Null(At(12.5));
        Assert.Null(At(0, places.First(place => place.Axis == 0 && place.At > 51)));
    }

    // Two places at the same distance: the first edge of the face, each time, and an edge before the middle.
    [Fact]
    public void The_Same_Distance_Has_One_Answer()
    {
        using var screen = new StartScreen(phone: false);
        OnTop(screen, screen.Sent(new CreateBoxCommand { SizeX = 104, SizeY = 64, SizeZ = 32 }, "bodyId"));
        Look(screen, 300);
        var frame = Read(screen, screen.Sketch.Active!.Value).Frame!;
        var name = new DatumReference(Guid.NewGuid(), "+x+z", null);
        StickEdges.Place Edge(double at, bool middle = false) => new(0, at, name, middle, (at, 0), (at, 1));
        double? Taken(params StickEdges.Place[] places) => StickEdges.Nearest(places, 0, (0, 0), null, frame, screen.Camera, screen.Width, screen.Height)?.At;
        Assert.Equal((-1d, 1d, 0.5), (Taken(Edge(-1), Edge(1)), Taken(Edge(1), Edge(-1, middle: true)), Taken(Edge(1), Edge(0.5))));
    }

    // From an edge to the middle: half of the box, and it stays the half.
    [Theory]
    [MemberData(nameof(Devices))]
    public void An_End_On_The_Middle_Stays_On_The_Middle(bool phone)
    {
        using var screen = new StartScreen(phone);
        var block = Made(screen, outline: true);
        OnTop(screen, block.Body);
        var sketch = screen.Sketch.Active!.Value;
        Look(screen, 300);
        Assert.Equal("52 × 32, collé à 2 bords, au milieu", Draw(screen, SketchToolKind.Rectangle, (-52, -32), (0, 0), new Vector2(2, -2)));
        Assert.Null(screen.Sketch.Message);
        block.Resize(144, 100);
        Assert.Equal((72d, 50d), Sides(screen, sketch));
        // Only the middle leaves: the outline keeps its corner on the part.
        var wide = Read(screen, sketch).Lines.First(line => StickEdges.Held(Read(screen, sketch), line.Id) is not null);
        screen.Do(new SetConstraintValueAction(wide.Id, [20]));
        Assert.Equal((20d, 50d, -72d, -50d), Size(screen, sketch));
    }

    // One end on an edge and the other one on the grid: the width stays, and the outline follows the edge.
    [Fact]
    public void One_End_On_An_Edge_Keeps_The_Size()
    {
        using var screen = new StartScreen(phone: false);
        var block = Made(screen, outline: true);
        OnTop(screen, block.Body);
        var sketch = screen.Sketch.Active!.Value;
        Look(screen, 300);
        Assert.Equal("20 × 15, collé à 1 bord", Draw(screen, SketchToolKind.Rectangle, (52, 5), (32, 20)));
        block.Resize(144, 64);
        Assert.Equal((20d, 15d, 52d, 5d), Size(screen, sketch));
    }

    // The centre of a circle on an edge follows the edge. On the middle it takes the place, and the window says that it does not follow.
    [Theory]
    [MemberData(nameof(Devices))]
    public void The_Centre_Of_A_Circle_Sticks(bool phone)
    {
        using var screen = new StartScreen(phone);
        var block = Made(screen, outline: true);
        OnTop(screen, block.Body);
        var sketch = screen.Sketch.Active!.Value;
        Look(screen, 300);
        Assert.Equal("R 10, au milieu", Draw(screen, SketchToolKind.Circle, (0, 0), (10, 0), new Vector2(3, 2)));
        Assert.Contains("ne suivra pas", screen.Line.Text, StringComparison.Ordinal);
        Assert.Null(screen.Actions.Undo());
        screen.Frames(4);
        Assert.Empty(Read(screen, sketch).Circles);

        Assert.Equal("R 10, collé à 1 bord", Draw(screen, SketchToolKind.Circle, (52, 13), (42, 13)));
        block.Resize(144, 64);
        var info = Read(screen, sketch);
        Assert.Equal(72, info.Points.First(point => point.Id == Assert.Single(info.Circles).Center).X, 6);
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

    // The part that leaves takes no outline with it: the outline keeps its last place, and the sketch says that an edge is gone. The
    // sketch then has no place to stick to.
    [Fact]
    public void An_Edge_That_Leaves_Keeps_The_Outline()
    {
        using var screen = new StartScreen(phone: false);
        var (block, sketch) = OnRim(screen);
        Look(screen, 300);
        Draw(screen, SketchToolKind.Rectangle, (-52, -32), (52, -30));
        screen.Send(new RemoveBodyCommand { BodyId = Assert.Single(screen.Live).Id });
        Assert.Equal((104d, 2d), Sides(screen, sketch));
        Assert.All(Read(screen, sketch).References, reference => Assert.NotNull(reference.Fault));
        Assert.Empty(StickEdges.Of(screen.Session, sketch));
        Assert.Null(screen.Actions.Undo());
        screen.Frames(4);
        Assert.All(Read(screen, sketch).References, reference => Assert.Null(reference.Fault));
        block.Resize(144, 64);
        Assert.Equal((144d, 2d), Sides(screen, sketch));
    }

    // A cut takes the front wall away: the outline stays where it is, and the front edge is no longer a place.
    [Fact]
    public void An_Edge_That_A_Cut_Takes_Keeps_The_Outline()
    {
        using var screen = new StartScreen(phone: false);
        var (_, sketch) = OnRim(screen);
        Look(screen, 300);
        Draw(screen, SketchToolKind.Rectangle, (-52, -32), (52, -30));
        var tool = screen.Sent(new CreateBoxCommand { SizeX = 200, SizeY = 20, SizeZ = 200 }, "bodyId");
        screen.Send(new PlaceBodyCommand { BodyId = tool, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = -35, Dz = 0 });
        screen.Send(new SubtractCommand { MinuendBodyId = screen.Live.Single(body => body.Id != tool).Id, SubtrahendBodyId = tool });
        Assert.Equal((104d, 2d, -52d, -32d), Size(screen, sketch));
        Assert.DoesNotContain(StickEdges.Of(screen.Session, sketch), place => place.Axis == 1 && place.At < -26);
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

    // The edge belongs to a hole that comes from this sketch, so the sketch cannot follow it: the outline has its place and its sizes, and
    // the window says that it does not follow.
    [Fact]
    public void An_Edge_That_Comes_From_The_Sketch_Gives_A_Loose_Outline()
    {
        using var screen = new StartScreen(phone: true);
        var plate = screen.Sent(new CreateBoxCommand { SizeX = 104, SizeY = 64, SizeZ = 32 }, "bodyId");
        OnTop(screen, plate);
        var sketch = screen.Sketch.Active!.Value;
        Look(screen, 300);
        Draw(screen, SketchToolKind.Rectangle, (-10, -10), (10, 10));
        var pad = screen.Sent(new ExtrudeCommand { SketchId = sketch, Distance = 20 }, "bodyId");
        screen.Sketch.Finish();
        OnTop(screen, pad);
        var datum = Read(screen, screen.Sketch.Active!.Value).DatumId;
        screen.Sketch.Finish();
        var (hole, _) = Outline(screen, datum, 30, 5, 40, 15);
        var tool = screen.Sent(new ExtrudeCommand { SketchId = hole, Distance = -25 }, "bodyId");
        screen.Send(new SubtractCommand { MinuendBodyId = plate, SubtrahendBodyId = tool });
        screen.Sketch.Edit(sketch);
        Look(screen, 200);
        screen.Frames(4);
        Assert.Equal("5 × 10, collé à 3 bords", Draw(screen, SketchToolKind.Rectangle, (30, 5), (25, 15)));
        Assert.Contains("ne peut pas suivre", screen.Line.Text, StringComparison.Ordinal);
        Assert.Empty(Read(screen, sketch).References);
        Assert.Equal(8, Read(screen, sketch).Lines.Count);
        Assert.Contains(Read(screen, sketch).Points, point => point is { X: 25, Y: 15 });
    }

    // A face that turns away: the outline is on the face, not in the space.
    [Fact]
    public void A_Part_That_Turns_Keeps_The_Outline_On_Its_Face()
    {
        using var screen = new StartScreen(phone: false);
        var plate = screen.Sent(new CreateBoxCommand { SizeX = 104, SizeY = 64, SizeZ = 32 }, "bodyId");
        screen.Send(new PlaceBodyCommand { BodyId = plate, Qw = Math.Sqrt(0.5), Qx = 0, Qy = 0, Qz = Math.Sqrt(0.5), Dx = 0, Dy = 0, Dz = 0 });
        var (min, max) = screen.Box(plate);
        Assert.Equal(64, max.X - min.X, 6);
        OnTop(screen, plate);
        var sketch = screen.Sketch.Active!.Value;
        Look(screen, 300);
        var places = StickEdges.Of(screen.Session, sketch);
        Assert.Equal(6, places.Count);
        var (left, low) = (places.Where(place => place.Axis == 0).Min(place => place.At), places.Where(place => place.Axis == 1).Min(place => place.At));
        Assert.EndsWith("collé à 4 bords", Draw(screen, SketchToolKind.Rectangle, (left, low), (-left, -low)), StringComparison.Ordinal);
        Assert.Null(screen.Sketch.Message);
        Assert.Equal((Math.Round(-2 * left, 6), Math.Round(-2 * low, 6)), Sides(screen, sketch));
    }

    // A slip of the finger near an edge draws nothing, and a cancel leaves nothing.
    [Fact]
    public void A_Slip_Draws_Nothing()
    {
        using var screen = new StartScreen(phone: false);
        var (_, sketch) = OnRim(screen);
        Look(screen, 300);
        Draw(screen, SketchToolKind.Rectangle, (-52, -32), (-52, -30));
        Assert.Empty(Read(screen, sketch).Lines);
        Draw(screen, SketchToolKind.Rectangle, (-52, -32), (52, -30), release: false);
        screen.Key(InputKey.Escape);
        Assert.Empty(Read(screen, sketch).References);
    }

    [VulkanImageFact]
    public void The_Outline_On_The_Rim_On_A_Computer_And_On_A_Phone()
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var phone in new[] { false, true })
        {
            using var screen = new StartScreen(phone);
            OnRim(screen);
            (screen.Camera.YawDegrees, screen.Camera.PitchDegrees, screen.Camera.Distance) = (0, 50, phone ? 420 : 260);
            screen.Frames(2);
            var to = Pixel(screen, (52, -30));
            Draw(screen, SketchToolKind.Rectangle, (-52, -32), (52, -30), release: false);
            screen.Picture(device, "stick-during");
            screen.Finger(PointerPhase.Up, to);
            screen.Frames(4);
            screen.Picture(device, "stick-after");
        }
    }
}
