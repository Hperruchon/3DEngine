using System.Text.Json;
using Engine.Api.Http.Json;
using Engine.Contracts;
using Engine.Contracts.Joints;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Preview;

namespace Engine.Tests.Http;

// Row K28, step 1 (ADR-0207 item 6, TASK-0519): an agent reads the checks of a pose from the preview of a proposal of
// SetJointValue commands, as docs/guides/agent-loop.md says. A body that only moves keeps its solid and gets a new place, so
// its pairs are checked again (ADR-0191 item 5).
public sealed class PoseSequenceTests
{
    private static async Task<Guid> Applied(DocumentSession session, Command command, string output = "bodyId")
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(output, out var id) ? id : throw new InvalidOperationException($"No output {output}.");
    }

    private static Task<Guid> Box(DocumentSession session, double side)
        => Applied(session, new CreateBoxCommand { SizeX = side, SizeY = side, SizeZ = 10 });

    private static AddJointCommand Pivot(Guid parent, Guid child) => new()
    {
        Kind = JointRecord.Pivot, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = "+x",
        ChildBodyId = child, ChildFeatureId = child, ChildElement = "-z", Cos = 1, Sin = 0,
    };

    // A pivot along X holds an arm on the side of a base, and a second pivot holds a pin of 10 mm on the side of the arm, from
    // 5 to 15 mm along Y. An obstacle starts at 9 mm in Z. The pose turns the arm by the cosine 0.8 and the sine 0.6, so the
    // centre of the end of the pin goes to (12, 9) in Y and Z, and a part of that end goes into the obstacle. The pin and the
    // arm still touch on a face that the two turns tilt (ADR-0225 items 2 and 3), so that pair is not in the checks.
    [Fact]
    public async Task A_Pose_Through_The_Preview_Gives_The_Overlap_Of_A_Body_That_Only_Moves()
    {
        var session = new DocumentSession(EngineHosting.CreateDefault(new InProcessMeshBackend()));
        var (root, arm, pin, obstacle) = (await Box(session, 20), await Box(session, 10), await Box(session, 4), await Box(session, 10));
        await Applied(session, new PlaceBodyCommand { BodyId = obstacle, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 15, Dy = 12, Dz = 14 });
        var hip = await Applied(session, Pivot(root, arm), "jointId");
        var knee = await Applied(session, Pivot(arm, pin), "jointId");

        var preview = await DocumentFork.Run(
            await session.Read((document, _) => ForkSource.Of(document)),
            [new SetJointValueCommand { JointId = hip, Cos = 0.8, Sin = 0.6 }, new SetJointValueCommand { JointId = knee, Cos = 0.6, Sin = 0.8 }],
            () => new InProcessMeshBackend());

        Assert.Null(preview.FailedIndex);
        // The agent reads the JSON of the preview.
        var pair = Assert.Single(JsonSerializer.SerializeToElement(preview.Checks, ApiJson.Options).EnumerateArray());
        Assert.Equal(new[] { pin, obstacle }.Order(), [pair.GetProperty("bodyIdA").GetGuid(), pair.GetProperty("bodyIdB").GetGuid()]);
        Assert.Equal("apart", pair.GetProperty("before").GetProperty("state").GetString());
        Assert.Equal("overlapping", pair.GetProperty("after").GetProperty("state").GetString());
        Assert.True(pair.GetProperty("after").GetProperty("check").GetProperty("fault").GetBoolean());
    }

    // ADR-0191 item 5: the preview reads the offset and the turn of a placement. The bar is from -2 to 2 mm along Y, and the
    // obstacle from 6 to 10 mm. An offset of 5 mm with no turn, or a quarter turn with no offset, brings the bar into the obstacle.
    [Theory]
    [InlineData(0, 5)]
    [InlineData(1, 0)]
    public async Task A_Body_That_Only_Slides_Or_Only_Turns_Is_Checked_Again(double qz, double dy)
    {
        var session = new DocumentSession(EngineHosting.CreateDefault(new InProcessMeshBackend()));
        var (bar, obstacle) = (await Applied(session, new CreateBoxCommand { SizeX = 20, SizeY = 4, SizeZ = 10 }), await Box(session, 4));
        await Applied(session, new PlaceBodyCommand { BodyId = obstacle, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 8, Dz = 0 });

        var preview = await DocumentFork.Run(
            await session.Read((document, _) => ForkSource.Of(document)),
            [new PlaceBodyCommand { BodyId = bar, Qw = 1, Qx = 0, Qy = 0, Qz = qz, Dx = 0, Dy = dy, Dz = 0 }],
            () => new InProcessMeshBackend());

        Assert.Equal(PairStates.Overlapping, Assert.Single(preview.Checks).After?.State);
    }
}
