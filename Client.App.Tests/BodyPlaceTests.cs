using System.Numerics;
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
using Client.Core.Picking;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0202 (phase R27, TASK-0503): the turn and the snap of a body that no joint holds. "Turn" opens a pad of an angle about the
// axis of the Document nearest to the view, and its apply sends one PlaceBody that turns the body about the centre of its box;
// "Snap" shows when a face of the body is selected, and the next tap on a face of another body sends one PlaceByConnectors. An
// agent or an undo that changes the armed body sends nothing. ADR-0202 names this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class BodyPlaceTests
{
    private const double Close = 1e-9;

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string key)
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static async Task<Guid> Box(DocumentSession session, double sx, double sy, double sz, double x = 0, double y = 0, double z = 0)
    {
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = sx, SizeY = sy, SizeZ = sz }), "bodyId");
        if (x != 0 || y != 0 || z != 0)
            await Applied(session, new PlaceBodyCommand { BodyId = box, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = x, Dy = y, Dz = z });
        return box;
    }

    private static async Task<Aabb> BoxOf(DocumentSession session, Guid body)
        => ((Aabb)(await session.Query<object>(new GetBoundingBoxQuery { BodyId = body })).Result!);

    private static Task<BodyPlacement> PlacementOf(DocumentSession session, Guid body)
        => session.Read((document, _) => Placements.Of(document.Bodies.Single(record => record.Handle.Id == body)));

    private static void Near(Aabb expected, Aabb actual, double close = 1e-6)
        => Assert.True(
            Math.Abs(expected.MinX - actual.MinX) < close && Math.Abs(expected.MinY - actual.MinY) < close && Math.Abs(expected.MinZ - actual.MinZ) < close
            && Math.Abs(expected.MaxX - actual.MaxX) < close && Math.Abs(expected.MaxY - actual.MaxY) < close && Math.Abs(expected.MaxZ - actual.MaxZ) < close,
            $"Expected {expected}, got {actual}.");

    private static IReadOnlyList<string> LogOf(DocumentSession session)
        => session.Read((document, _) => document.Log.Select(entry => entry.Command.Name).ToList()).GetAwaiter().GetResult();

    // Item 4: a snap of the child by its face "-z" to the face "+z" of the parent sends one PlaceByConnectors, which puts the child
    // on the parent, face to face; a part of the parent that GetFaceAt does not name sends nothing.
    [Fact]
    public async Task A_Snap_Puts_The_Child_On_The_Face_Of_The_Parent()
    {
        using var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var parent = await Box(host.Session, 40, 30, 10);
        var child = await Box(host.Session, 20, 10, 6, 60, 0, 0);
        var actions = new BodyActions(host.Session);
        var under = new PickHit(child, 1) { Point = (60, 0, -3), Normal = (0, 0, -1) };
        PickHit? Pick(double x, double y) => under;
        Assert.True(actions.Apply(new SelectIntent(1, 1), Pick, []));
        Assert.True(actions.Apply(new SelectIntent(1, 1), Pick, []));
        var face = actions.Face ?? throw new InvalidOperationException("No face of the child.");
        Assert.Equal("-z", face.Element);
        var before = LogOf(host.Session).Count;

        Assert.Null(actions.Snap(child, face, new PickHit(parent, 1) { Point = (0, 0, 5), Normal = (0, 0, 1) }));
        Assert.Equal(["PlaceByConnectors"], LogOf(host.Session).Skip(before));
        var box = await BoxOf(host.Session, child);
        Assert.True(Math.Abs(box.MinZ - 5) < 1e-6 && Math.Abs(box.MaxZ - 11) < 1e-6, $"The child at {box} is not on the face +z.");
        Assert.True(Math.Abs(box.MinX + box.MaxX) < 1e-6 && Math.Abs(box.MinY + box.MaxY) < 1e-6, $"The child at {box} is not on the centre of the face.");
        // The face "-z" of the child, and not another face, is on the parent: the turn of the snap keeps the axis z of the child up.
        var turn = await PlacementOf(host.Session, child);
        Assert.True(1 - (2 * ((turn.Qx * turn.Qx) + (turn.Qy * turn.Qy))) > 1 - Close, $"The snap turned the child over: {turn}.");
        Assert.Equal(child, actions.Selection);

        Assert.Equal(SnapArm.UnnamedFaceMessage, actions.Snap(child, face, new PickHit(parent, 1) { Point = (0, 0, 0), Normal = (0, 0, 1) }));
        Assert.Equal(before + 1, LogOf(host.Session).Count);
    }

    private static readonly LiveBody Base = new(Guid.Parse("86000000-0000-0000-0000-000000000001"), "Box", "Base", true);
    private static readonly LiveBody Arm = new(Guid.Parse("86000000-0000-0000-0000-000000000002"), "Box", "Arm", true);
    private static readonly LiveBody Mesh = new(Guid.Parse("86000000-0000-0000-0000-000000000003"), ImportStlCommandHandler.MeshKind, "Scan", true);
    private static readonly IReadOnlyList<LiveBody> Bodies = [Base, Arm, Mesh];
    private static readonly FaceLine Face = new("Face -z of Arm", true, []);
}
