using System.Numerics;
using System.Text.Json;
using Design.Contracts;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.Core.Models;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0232 (phase R38a, TASK-0544): the constraints in the view. The record says "as placed"; the structure view is a tree of the
// joints with the words of each constraint; the marks of the kinds, the outline of each parent face and the arrows of the free
// motions of a selected body; and the switch "Constraints". ADR-0232 names this file in its enforced-by field.
//
// The scene: a side of 40 x 30 x 10 at the origin; a board of 20 x 10 x 6 on the face "+x" of the side by a planar joint; and a
// block of 4 x 4 x 4 fixed as placed to the face "+z" of the board.
[Collection(DearImGui.Collection)]
public sealed class ConstraintViewTests
{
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

    private sealed record Scene(LocalSessionHost Host, Guid Side, Guid Board, Guid Block, Guid Planar, Guid Fixed) : IDisposable
    {
        public void Dispose() => Host.Dispose();
    }

    private static async Task<Scene> Built()
    {
        var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var session = host.Session;
        var side = await Box(session, 40, 30, 10);
        var board = await Box(session, 20, 10, 6, 60, 0, 0);
        var block = await Box(session, 4, 4, 4, 60, 0, 30);
        await Applied(session, new PlaceBodyCommand { BodyId = board, Qw = Math.Sqrt(0.5), Qx = 0, Qy = Math.Sqrt(0.5), Qz = 0, Dx = 60, Dy = 2, Dz = 1 });
        var planar = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Planar, ParentBodyId = side, ParentFeatureId = side, ParentElement = "+x",
            ChildBodyId = board, ChildFeatureId = board, ChildElement = "-z",
        }), "jointId");
        var held = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Fixed, ParentBodyId = board, ParentFeatureId = board, ParentElement = "+z", ChildBodyId = block, AsPlaced = true,
        }), "jointId");
        return new Scene(host, side, board, block, planar, held);
    }

    private static Task<IReadOnlyList<JointRecord>> Joints(DocumentSession session)
        => session.Read<IReadOnlyList<JointRecord>>((document, _) => [.. document.Joints]);

    private static IReadOnlyList<LiveBody> Live(Scene scene, bool blockVisible = true) =>
    [
        new(scene.Side, "Box", "Side", true),
        new(scene.Board, "Box", "Board", true),
        new(scene.Block, "Box", "Block", blockVisible),
    ];

    // Items 2 and 3: each body comes under the body that holds it, with the kind, "as placed" and its free motions; a body that no
    // joint holds has no words, and a joint whose parent is not live holds nothing.
    [Fact]
    public async Task The_Tree_Puts_Each_Body_Under_Its_Holder_With_Its_Words()
    {
        using var scene = await Built();
        var joints = await Joints(scene.Host.Session);
        // The block was created before the board was held, so the order of the bodies puts it second.
        var rows = ConstraintTree.Of(joints, [Live(scene)[0], Live(scene)[2], Live(scene)[1]]);
        Assert.Equal([(scene.Side, 0), (scene.Board, 1), (scene.Block, 2)], rows.Select(row => (row.Body, row.Depth)));
        Assert.Null(rows[0].Tag);
        Assert.Equal("planar · 2 moves, 1 turn", rows[1].Tag);
        Assert.Equal("fixed, as placed · 2 moves, 1 turn", rows[2].Tag);

        var noSide = ConstraintTree.Of(joints, Live(scene).Skip(1).ToList());
        Assert.Equal([(scene.Board, 0, (string?)null), (scene.Block, 1, "fixed, as placed · no free motion")], noSide.Select(row => (row.Body, row.Depth, row.Tag)));
        Assert.Equal("1 move", ConstraintTree.Motions(1, 0));
        Assert.Equal("2 turns", ConstraintTree.Motions(0, 2));
    }
}
