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
}
