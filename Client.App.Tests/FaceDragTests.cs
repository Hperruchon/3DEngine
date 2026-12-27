using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.Core.Models;
using Client.App;

namespace Client.App.Tests;

// ADR-0266 (phase R29, TASK-0582): the drag of a face as a change of the value that owns it, with no GPU. The camera looks along -z
// at the origin, so a drag to the right is a shift along +x. The native backend runs the commands.
public class FaceDragTests
{
    private const double Width = 800;
    private const double Height = 600;

    private static Camera Front() => new() { Target = (0, 0, 0), Distance = 10, YawDegrees = 0, PitchDegrees = 0 };

    private static double PerPoint => 2 * 10 * Math.Tan(Math.PI / 6) / Height;

    private static async Task<Guid> Applied(DesignHost host, Command command, string key = "bodyId")
    {
        var result = await host.Session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(key, out var id) ? id : Guid.Empty;
    }

    private static async Task<FaceEntry> Face(DesignHost host, Guid body, string element)
        => (await host.Session.Query<FacesInfo>(new GetFacesQuery { BodyId = body })).Result!.Faces.Single(face => face.Reference.Element == element);

    private static async Task<Aabb> Box(DesignHost host, Guid body) => ((Aabb)(await host.Session.Query<object>(new GetBoundingBoxQuery { BodyId = body })).Result!);

    private static async Task<FaceDrag.Target> Target(DesignHost host, BodyActions actions, Guid body, string element)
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

    // Items 2 and 3: a drag of the face +x of a box by 30 points makes it longer by the shift, and the face -x stays, with one step
    // of Undo. A drag that gives no size above zero sends nothing and says why, and a cancel sends nothing.
    [Fact]
    public async Task A_Drag_Of_A_Box_Face_Moves_That_Face_And_Keeps_The_Opposite_Face()
    {
        using var host = new DesignHost(new ManifoldGeometryBackend());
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
}
