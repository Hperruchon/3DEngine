using Engine.Api.Http;
using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Joints;
using Engine.Contracts.Sketch;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using ThreeDEngine.Core.Input;
using ThreeDEngine.Core.Models;
using ThreeDEngine.Desktop;

namespace ThreeDEngine.ImageTests;

// ADR-0266 (phase R29, TASK-0582): the drag of a face as a change of the value that owns it, with no GPU. The camera looks along -z
// at the origin, so a drag to the right is a shift along +x. The native backend runs the commands.
public class FaceDragTests
{
    private const double Width = 800;
    private const double Height = 600;

    private static Camera Front() => new() { Target = (0, 0, 0), Distance = 10, YawDegrees = 0, PitchDegrees = 0 };

    private static double PerPoint => 2 * 10 * Math.Tan(Math.PI / 6) / Height;

    private static async Task<Guid> Applied(EngineHost host, Command command, string key = "bodyId")
    {
        var result = await host.Session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(key, out var id) ? id : Guid.Empty;
    }

    private static async Task<FaceEntry> Face(EngineHost host, Guid body, string element)
        => (await host.Session.Query<FacesInfo>(new GetFacesQuery { BodyId = body })).Result!.Faces.Single(face => face.Reference.Element == element);

    private static async Task<Aabb> Box(EngineHost host, Guid body) => ((Aabb)(await host.Session.Query<object>(new GetBoundingBoxQuery { BodyId = body })).Result!);

    private static async Task<FaceDrag.Target> Target(EngineHost host, BodyActions actions, Guid body, string element)
    {
        var kind = await host.Session.Read((document, _) => document.Bodies.Single(b => b.Handle.Id == body).Kind);
        var target = FaceDrag.Of(body, await Face(host, body, element), actions.Size, kind, kind == "Extrude" ? actions.Distance(body) : null);
        Assert.NotNull(target);
        return target;
    }

    // A drag of the arrow of the target by the points to the right, through FaceDrag and BodyActions.ResizeFace.
    private static string? Drag(BodyActions actions, FaceDrag.Target target, double points, bool end = true)
    {
        var drag = new FaceDrag();
        var arrow = FaceDrag.Arrow(target, Front(), Width, Height)!.Value;
        var (x, y) = ((double)arrow.Tip.X, (double)arrow.Tip.Y);
        Intent[] intents = [new GizmoStartIntent(GizmoHandle.Face, x, y), new GizmoMoveIntent(x + (points / 2), y), end ? new GizmoEndIntent(x + points, y) : new GizmoCancelIntent()];
        string? last = null;
        foreach (var intent in intents)
        {
            Assert.True(drag.Apply(intent, target, Front(), Width, Height, (shown, next) => actions.ResizeFace(shown, next), out var rejection));
            last = rejection ?? last;
        }

        Assert.Null(drag.Active);
        return last;
    }

    // Item 1: the targets: each face of a box, the flat faces of a cylinder, the end of the selected extrude; not the side of a
    // cylinder, and not a face of a body that the face does not name as its feature.
    [Fact]
    public async Task Each_Face_That_A_Value_Owns_Has_A_Target()
    {
        using var host = new EngineHost(new ManifoldGeometryBackend());
        var actions = new BodyActions(host.Session);
        var box = await Applied(host, new CreateBoxCommand { SizeX = 2, SizeY = 3, SizeZ = 4 });
        Assert.Equal(("box", "sizeY", 3.0), Fields(await Target(host, actions, box, "-y")));
        var cylinder = await Applied(host, new CreateCylinderCommand { Radius = 1, Height = 5 });
        Assert.Equal(("cylinder", "height", 5.0), Fields(await Target(host, actions, cylinder, "+z")));
        Assert.Null(FaceDrag.Of(cylinder, await Face(host, cylinder, "side"), actions.Size, "Cylinder", null));

        var sketch = await Applied(host, new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        (double X, double Y)[] corners = [(0, 0), (1, 0), (1, 1), (0, 1)];
        var points = new Guid[corners.Length];
        for (var i = 0; i < points.Length; i++)
            points[i] = await Applied(host, new AddSketchPointCommand { SketchId = sketch, X = corners[i].X, Y = corners[i].Y }, "pointId");
        for (var i = 0; i < points.Length; i++)
            await Applied(host, new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Length] }, "lineId");
        var extrude = await Applied(host, new ExtrudeCommand { SketchId = sketch, Distance = 6 });
        Assert.Equal(("extrude", "distance", 6.0), Fields(await Target(host, actions, extrude, "end")));
        Assert.Null(FaceDrag.Of(extrude, await Face(host, extrude, "start"), actions.Size, "Extrude", 5));

        static (string, string, double) Fields(FaceDrag.Target target) => (target.Kind, target.Field, target.Value);
    }

    // Items 2 and 3: a drag of the face +x of a box by 30 points makes it longer by the shift, and the face -x stays, with one step
    // of Undo. A drag that gives no size above zero sends nothing and says why, and a cancel sends nothing.
    [Fact]
    public async Task A_Drag_Of_A_Box_Face_Moves_That_Face_And_Keeps_The_Opposite_Face()
    {
        using var host = new EngineHost(new ManifoldGeometryBackend());
        var actions = new BodyActions(host.Session);
        var box = await Applied(host, new CreateBoxCommand { SizeX = 2, SizeY = 2, SizeZ = 2 });
        var log = await host.Session.Read((document, _) => document.Log.Count);

        Assert.Null(Drag(actions, await Target(host, actions, box, "+x"), 30));
        var shift = 30 * PerPoint;
        var after = await Box(host, box);
        Assert.Equal((-1.0, Math.Round(1 + shift, 5)), (Math.Round(after.MinX, 5), Math.Round(after.MaxX, 5)));
        Assert.Equal((-1.0, 1.0), (Math.Round(after.MinY, 5), Math.Round(after.MaxY, 5)));

        // The face -x, dragged to the left, moves to the left and the face +x stays.
        Assert.Null(Drag(actions, await Target(host, actions, box, "-x"), -15));
        after = await Box(host, box);
        Assert.Equal((Math.Round(-1 - (15 * PerPoint), 5), Math.Round(1 + shift, 5)), (Math.Round(after.MinX, 5), Math.Round(after.MaxX, 5)));

        await host.Session.Apply(new UndoCommand());
        await host.Session.Apply(new UndoCommand());
        Assert.Equal(new Aabb(-1, -1, -1, 1, 1, 1), await Box(host, box));

        Assert.NotNull(Drag(actions, await Target(host, actions, box, "+x"), -1000));
        Assert.Null(Drag(actions, await Target(host, actions, box, "+x"), 30, end: false));
        Assert.Equal(log + 6, await host.Session.Read((document, _) => document.Log.Count));
    }

    // Item 3: a box that a Translate moved keeps its opposite face; the result of a cut changes its size about the centre and does not
    // move, because a move would move the hole too.
    [Fact]
    public async Task A_Moved_Box_Keeps_The_Opposite_Face_And_A_Cut_Does_Not_Move()
    {
        using var host = new EngineHost(new ManifoldGeometryBackend());
        var actions = new BodyActions(host.Session);
        var box = await Applied(host, new CreateBoxCommand { SizeX = 2, SizeY = 2, SizeZ = 2 });
        var moved = await Applied(host, new TranslateCommand { BodyId = box, Dx = 5, Dy = 0, Dz = 0 });
        Assert.True(actions.MovesOf(moved, box));
        Assert.Null(Drag(actions, await Target(host, actions, moved, "+x"), 30));
        var after = await Box(host, moved);
        Assert.Equal((4.0, Math.Round(6 + (30 * PerPoint), 5)), (Math.Round(after.MinX, 5), Math.Round(after.MaxX, 5)));

        var plate = await Applied(host, new CreateBoxCommand { SizeX = 2, SizeY = 2, SizeZ = 2 });
        var tool = await Applied(host, new CreateCylinderCommand { Radius = 0.25, Height = 4 });
        var cut = await Applied(host, new SubtractCommand { MinuendBodyId = plate, SubtrahendBodyId = tool });
        Assert.False(actions.MovesOf(cut, plate));
        Assert.Null(Drag(actions, await Target(host, actions, cut, "+x"), 30));
        after = await Box(host, cut);
        var half = Math.Round(1 + (15 * PerPoint), 5);
        Assert.Equal((-half, half), (Math.Round(after.MinX, 5), Math.Round(after.MaxX, 5)));
    }

    // Item 3: a drag of the end of an extrude changes its distance and moves nothing; a drag of the top of a cylinder keeps its
    // bottom; a body that a tight joint holds changes its size only, because the joint places it.
    [Fact]
    public async Task An_Extrude_Grows_From_Its_Sketch_And_A_Held_Body_Does_Not_Move()
    {
        using var host = new EngineHost(new ManifoldGeometryBackend());
        var actions = new BodyActions(host.Session);
        var cylinder = await Applied(host, new CreateCylinderCommand { Radius = 1, Height = 2 });
        var top = await Target(host, actions, cylinder, "+z");
        var commands = FaceDrag.Commands(top, 3, BodyPlacement.Identity, keep: true, Guid.NewGuid());
        Assert.Equal(["SetCylinderSize", "PlaceBody"], commands.Select(command => command.Name));
        Assert.Equal((1.0, 3.0), (((SetCylinderSizeCommand)commands[0]).Radius, ((SetCylinderSizeCommand)commands[0]).Height));
        Assert.Equal(0.5, ((PlaceBodyCommand)commands[1]).Dz, 12);

        var held = FaceDrag.Commands(top, 3, BodyPlacement.Identity, keep: false, Guid.NewGuid());
        Assert.Equal(["SetCylinderSize"], held.Select(command => command.Name));

        var extrude = new FaceDrag.Target(Guid.NewGuid(), Guid.NewGuid(), FaceDrag.Extrude, "distance", 6, new Dictionary<string, double> { ["distance"] = 6 }, (0, 0, 5), (0, 0, 1));
        var grown = Assert.Single(FaceDrag.Commands(extrude, 8, BodyPlacement.Identity, keep: true, Guid.NewGuid()));
        Assert.Equal(8, ((SetExtrudeDistanceCommand)grown).Distance);

        // A box changes the size of the field only.
        var side = new FaceDrag.Target(Guid.NewGuid(), Guid.NewGuid(), FaceDrag.Box, "sizeY", 3, new Dictionary<string, double> { ["sizeX"] = 2, ["sizeY"] = 3, ["sizeZ"] = 4 }, (0, 1.5, 0), (0, 1, 0));
        var size = (SetBoxSizeCommand)FaceDrag.Commands(side, 5, BodyPlacement.Identity, keep: false, Guid.NewGuid())[0];
        Assert.Equal((2.0, 5.0, 4.0), (size.SizeX, size.SizeY, size.SizeZ));
        Assert.Null(FaceDrag.Next(side, -3));
        Assert.Equal(1, FaceDrag.Next(side, -2));

        // The base of a turned body: the shift goes along the normal of the face in the Document.
        var turned = top with { Normal = (1, 0, 0) };
        var place = (PlaceBodyCommand)FaceDrag.Commands(turned, 4, new BodyPlacement(0.5, 0.5, 0.5, 0.5, 1, 2, 3), keep: true, Guid.NewGuid())[1];
        Assert.Equal((0.5, 0.5, 0.5, 0.5, 2.0, 2.0, 3.0), (place.Qw, place.Qx, place.Qy, place.Qz, place.Dx, place.Dy, place.Dz));
    }

    // Item 2: the arrow starts at the point of the face and points along its normal on the screen; a press on its knob or on its line
    // takes it, a press beside it does not, and a normal toward the eye gives no arrow.
    [Fact]
    public void The_Arrow_Points_Along_The_Normal_And_Takes_A_Press_On_It()
    {
        var target = new FaceDrag.Target(Guid.NewGuid(), Guid.NewGuid(), FaceDrag.Box, "sizeX", 2, new Dictionary<string, double>(), (1, 0, 0), (1, 0, 0));
        var arrow = FaceDrag.Arrow(target, Front(), Width, Height)!.Value;
        Assert.Equal(400 + (1 / PerPoint), arrow.Foot.X, 2);
        Assert.Equal(FaceDrag.ArrowPoints, arrow.Tip.X - arrow.Foot.X, 3);
        Assert.Equal(arrow.Foot.Y, arrow.Tip.Y, 3);
        Assert.True(FaceDrag.Hit(arrow, arrow.Tip.X + 10, arrow.Tip.Y));
        Assert.True(FaceDrag.Hit(arrow, (arrow.Foot.X + arrow.Tip.X) / 2, arrow.Tip.Y + 6));
        Assert.False(FaceDrag.Hit(arrow, (arrow.Foot.X + arrow.Tip.X) / 2, arrow.Tip.Y + 12));
        Assert.Null(FaceDrag.Arrow(target with { Normal = (0, 0, 1) }, Front(), Width, Height));
        Assert.Equal(1.0, FaceDrag.Shift(arrow, (0, 0), (1 / PerPoint, 50)), 5);
    }
}
