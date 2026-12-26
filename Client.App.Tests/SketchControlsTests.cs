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

// Row B2.12 (TASK-0678): the sketch in the hand, with a real document: the bar of screens.md 2.2, « Contrainte », « Point » and « Percer ».
[Collection(DearImGui.Collection)]
public sealed class SketchControlsTests
{
    public static TheoryData<bool> Devices => [false, true];

    // A plate of 60 by 40 by 10, with a sketch on its top.
    private static (Guid Plate, Guid Sketch) OnPlate(StartScreen screen, bool centred = false)
    {
        var plate = screen.Sent(new CreateBoxCommand { SizeX = 60, SizeY = 40, SizeZ = 10 }, "bodyId");
        screen.Frames(2);
        var (min, max) = screen.Box(plate);
        var (x, y) = centred ? ((min.X + max.X) / 2, (min.Y + max.Y) / 2) : (min.X + 1, min.Y + 1);
        Assert.NotNull(screen.Sketch.CreateOnFace(plate, (x, y, max.Z), (0, 0, 1)));
        screen.Frames(4);
        return (plate, screen.Sketch.Active!.Value);
    }

    private static (Guid Centre, Guid Circle) Round(StartScreen screen, Guid sketch, double x, double y, double radius)
    {
        var centre = screen.Sent(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId");
        var circle = screen.Sent(new AddSketchCircleCommand { SketchId = sketch, CenterPointId = centre, Radius = radius }, "circleId");
        screen.Frames(4);
        return (centre, circle);
    }

    private static void Tool(StartScreen screen, string key)
        => BarHand.Tool(screen.Ui, Space.Draw, key, samples => screen.Frame(samples), screen.Width < 900 ? DeviceKind.Touch : DeviceKind.Mouse);

    private static SketchInfo Read(StartScreen screen, Guid sketch) => screen.Query<SketchInfo>(new GetSketchQuery { SketchId = sketch });

    [Theory]
    [MemberData(nameof(Devices))]
    public void Drill_Makes_A_Hole_And_One_Undo_Gives_The_Circle_Back(bool phone)
    {
        using var screen = new StartScreen(phone);
        var (_, sketch) = OnPlate(screen);
        var (_, circle) = Round(screen, sketch, 20, 15, 4);
        var before = screen.Volume(Assert.Single(screen.Live).Id);

        Tool(screen, "drill-circle");
        screen.Frames(4);

        var part = Assert.Single(screen.Live).Id;
        Assert.Equal(before - (Math.PI * 16 * 10), screen.Volume(part), 6d);
        var hole = Assert.Single(screen.Log().OfType<HoleCommand>());
        Assert.Equal((8d, (double?)null), (hole.Diameter, hole.Depth));
        Assert.Empty(Read(screen, sketch).Circles);
        // Nothing else is in the sketch, so it leaves the hand, and the part with the hole is the selection.
        Assert.Equal((null, part), (screen.Sketch.Active, screen.Actions.Selection));

        screen.Press(TopBar.UndoItem);
        screen.Frames(4);
        Assert.Equal(before, screen.Volume(Assert.Single(screen.Live).Id), 1e-6);
        Assert.Equal(circle, Assert.Single(Read(screen, sketch).Circles).Id);
    }

    // Two circles become two holes, one after the other. The person says which one while there are two.
    [Fact]
    public void Two_Circles_Become_Two_Holes()
    {
        using var screen = new StartScreen(phone: false);
        var (_, sketch) = OnPlate(screen);
        var (first, second) = (Round(screen, sketch, 15, 15, 3).Circle, Round(screen, sketch, -15, 15, 3).Circle);

        Tool(screen, "drill-circle");
        Assert.Empty(screen.Log().OfType<HoleCommand>());
        Assert.Equal((SketchToolKind.Select, true), (screen.Sketch.Tool.Kind, screen.Ui.Pieces.SketchControls.Box is not null));

        screen.Sketch.Tool.Toggle(first);
        Tool(screen, "drill-circle");
        Assert.Equal((sketch, second), (screen.Sketch.Active, Assert.Single(Read(screen, sketch).Circles).Id));
        Tool(screen, "drill-circle");
        Assert.Null(screen.Sketch.Message);
        Assert.Equal((0, 2), (Read(screen, sketch).Circles.Count, screen.Log().OfType<HoleCommand>().Count()));
        Assert.Null(screen.Sketch.Active);
        Assert.Single(screen.Live);
    }

    // The ring on a circle takes this circle, and the ring beside each circle leaves the choice.
    [Fact]
    public void The_Ring_Takes_The_Circle_Under_It()
    {
        using var screen = new StartScreen(phone: false);
        var (plate, sketch) = OnPlate(screen);
        Round(screen, sketch, 15, 15, 3);
        var second = Round(screen, sketch, -15, 15, 3).Circle;
        var frame = Read(screen, sketch).Frame!;
        void Ring(double x, double y)
        {
            var at = screen.Place(frame.Origin.X + (x * frame.U.X) + (y * frame.V.X), frame.Origin.Y + (x * frame.U.Y) + (y * frame.V.Y), screen.Box(plate).Max.Z);
            screen.Sketch.TakeForRing(screen.Camera, at.X, at.Y, screen.Width, screen.Height);
        }

        Ring(-12, 15);
        Assert.Equal(second, Assert.Single(screen.Sketch.Tool.Selection));
        Ring(0, -15);
        Assert.Equal(second, Assert.Single(screen.Sketch.Tool.Selection));
        screen.Do(new DrillCircleAction(second));
        Assert.Single(Read(screen, sketch).Circles);
    }

    // An undo of the sketch itself, with a pad open and then with the list open: the pad and the list leave, and the bar is the bar of the space.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Undo_During_The_Sketch_Leaves_Nothing_Open(bool phone)
    {
        using var screen = new StartScreen(phone);
        OnPlate(screen);
        screen.Ui.Pieces.NumberPad.OpenNextPoint(chainOpen: false);
        screen.Frames(2);
        Assert.NotNull(screen.Ui.Pieces.NumberPad.Pad);
        Assert.Null(screen.Actions.Undo());
        screen.Frames(4);
        Assert.Equal((null, null, null), (screen.Sketch.Active, screen.Ui.Pieces.NumberPad.Pad, screen.Ui.Pieces.SketchControls.Box));
        Assert.Null(screen.Ui.ItemRectangle(SpaceBar.ToolItem("finish")));
        Assert.NotNull(screen.Ui.ItemRectangle(SpaceBar.MoreItem));
    }

    // The centre of two circles stays for the circle that stays.
    [Fact]
    public void A_Shared_Centre_Stays()
    {
        using var screen = new StartScreen(phone: false);
        var (_, sketch) = OnPlate(screen);
        var (centre, small) = Round(screen, sketch, 20, 15, 3);
        var large = screen.Sent(new AddSketchCircleCommand { SketchId = sketch, CenterPointId = centre, Radius = 8 }, "circleId");
        screen.Frames(4);
        screen.Do(new DrillCircleAction(small));
        var left = Read(screen, sketch);
        Assert.Equal((large, centre), (Assert.Single(left.Circles).Id, left.Circles[0].Center));
        Assert.Single(screen.Log().OfType<HoleCommand>());
    }

    // A circle outside the part, and a drawing that already makes a part: the reason shows, and the circle and the part stay.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Refused_Drill_Changes_Nothing(bool used)
    {
        using var screen = new StartScreen(phone: true);
        var (_, sketch) = OnPlate(screen);
        var circle = used ? Round(screen, sketch, 20, 15, 4).Circle : Round(screen, sketch, 500, 500, 4).Circle;
        if (used)
            screen.Send(new ExtrudeCommand { SketchId = sketch, Distance = 5 });
        screen.Frames(4);
        var volumes = screen.Live.Select(body => screen.Volume(body.Id)).ToList();

        screen.Do(new DrillCircleAction(circle));

        Assert.False(string.IsNullOrEmpty(screen.Sketch.Message));
        Assert.Equal((sketch, circle), (screen.Sketch.Active, Assert.Single(Read(screen, sketch).Circles).Id));
        Assert.Equal(volumes, screen.Live.Select(body => screen.Volume(body.Id)));
    }

    // The part moved after the drawing: the hole is in the part, or the reason shows. It is never at another place.
    [Fact]
    public void A_Moved_Part_Never_Gets_A_Hole_At_Another_Place()
    {
        using var screen = new StartScreen(phone: false);
        var (plate, sketch) = OnPlate(screen);
        var (_, circle) = Round(screen, sketch, 20, 15, 4);
        var before = screen.Volume(plate);
        screen.Send(new TranslateCommand { BodyId = plate, Dx = 0, Dy = 0, Dz = 25 });
        screen.Frames(4);
        screen.Do(new DrillCircleAction(circle));

        var drilled = screen.Sketch.Message is not { Length: > 0 };
        Assert.Equal(drilled ? 0 : 1, Read(screen, sketch).Circles.Count);
        Assert.Equal(drilled ? before - (Math.PI * 16 * 10) : before, screen.Volume(Assert.Single(screen.Live).Id), 6d);
    }

    // On a plane of the origin there is no part to drill: the tool says so and sends nothing.
    [Fact]
    public void On_A_Plane_Of_The_Origin_The_Tool_Says_What_To_Do()
    {
        using var screen = new StartScreen(phone: false);
        var sketch = screen.Sketch.Create(Datums.XY.Id)!.Value;
        screen.Frames(4);
        Round(screen, sketch, 20, 15, 4);
        var count = screen.Log().Count;
        Tool(screen, "drill-circle");
        Assert.Equal(WindowTexts.Say("hint.drill-circle"), screen.Ui.Pieces.SpaceBar.HintShown);
        Assert.Equal(count, screen.Log().Count);
    }

    // « Contrainte » opens the list of the constraints that fit the selection, and a touch adds one. The phone has no list before.
    [Theory]
    [MemberData(nameof(Devices))]
    public void Constrain_Opens_The_List_And_One_Touch_Adds_A_Constraint(bool phone)
    {
        using var screen = new StartScreen(phone);
        var sketch = screen.Sketch.Create(Datums.XY.Id)!.Value;
        var points = new[] { (-20d, -10d), (20d, -6d) }.Select(at => screen.Sent(new AddSketchPointCommand { SketchId = sketch, X = at.Item1, Y = at.Item2 }, "pointId")).ToList();
        var line = screen.Sent(new AddSketchLineCommand { SketchId = sketch, StartPointId = points[0], EndPointId = points[1] }, "lineId");
        screen.Frames(4);
        Assert.Equal(!phone, screen.Ui.Pieces.SketchControls.Box is not null);

        Tool(screen, "constraint");
        Assert.Equal(SketchToolKind.Select, screen.Sketch.Tool.Kind);
        screen.Sketch.Tool.Toggle(line);
        screen.Frames(4);
        Assert.NotNull(screen.Ui.Pieces.SketchControls.Box);
        screen.Press(SketchControls.Item("Horizontal"));
        Assert.Equal("horizontal", Assert.Single(Read(screen, sketch).Constraints).Kind);
    }

    // « Point » keeps its pad open when another tool was in the hand: the tool becomes « Ligne ».
    [Theory]
    [MemberData(nameof(Devices))]
    public void Point_Opens_Its_Pad_From_Another_Tool(bool phone)
    {
        using var screen = new StartScreen(phone);
        screen.Sketch.Create(Datums.XY.Id);
        screen.Frames(4);
        screen.Do(new SketchToolAction(SketchToolKind.Circle));
        if (phone)
        {
            // The line is lower in the list, so the finger moves the list first.
            screen.Press(SpaceBar.MoreItem);
            var (low, high) = (screen.Ui.ItemRectangle(SpaceBar.LineItem(7))!.Value, screen.Ui.ItemRectangle(SpaceBar.LineItem(1))!.Value);
            screen.Finger(PointerPhase.Down, new(low.X + 90, low.Y + 20));
            for (var step = 1; step <= 10; step++)
                screen.Finger(PointerPhase.Move, new(low.X + 90, low.Y + 20 + ((high.Y - low.Y) * step / 10)));
            screen.Finger(PointerPhase.Up, new(low.X + 90, high.Y + 20));
            screen.Frames(4);
            screen.Press(SpaceBar.LineItem(screen.Ui.Pieces.SpaceBar.Listed.ToList().IndexOf(WindowTexts.Say("tool.next-point"))));
        }
        else
        {
            Tool(screen, "next-point");
        }

        screen.Frames(4);
        Assert.Equal((SketchToolKind.Line, WindowTexts.Say("tool.next-point")), (screen.Sketch.Tool.Kind, screen.Ui.Pieces.NumberPad.Pad?.Title));
    }

    [VulkanImageFact]
    public void The_Sketch_On_A_Computer_And_On_A_Phone()
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var phone in new[] { false, true })
        {
            using var screen = new StartScreen(phone);
            var (_, sketch) = OnPlate(screen);
            var (_, circle) = Round(screen, sketch, 20, 15, 5);
            screen.Send(new AddSketchConstraintCommand { SketchId = sketch, Kind = "radius", First = circle, Value = 5 });
            screen.Frames(4);
            screen.Picture(device, "sketch");
            Tool(screen, "constraint");
            screen.Sketch.Tool.Toggle(circle);
            screen.Frames(4);
            screen.Picture(device, "sketch-constraint");
            screen.Press(SpaceBar.MoreItem);
            screen.Picture(device, "sketch-more");
        }
    }
}
