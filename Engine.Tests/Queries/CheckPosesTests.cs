using System.Buffers.Binary;
using System.Globalization;
using Engine.Contracts;
using Engine.Contracts.Joints;
using Engine.Core;
using Engine.Core.Assets;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;

namespace Engine.Tests.Queries;

// ADR-0215 (phase K28 step 2, TASK-0524): the pair check of a sequence of poses. ADR-0215 names this file in enforced-by. The
// scene is the scene of CheckTravelTests with a second joint: a root box of 40 x 30 x 10 with its centre at the origin; on its
// face "+x" a pivot (the hip) to an arm of 20 x 10 x 6 on its face "-z", which turns about the axis x through (20, 0, 0); on the
// face "+z" of the arm a pivot (the knee) to a finger of 4 x 4 x 12 on its face "-z"; a plate of 40 x 40 x 4 with its centre at
// (30, 0, 10), so its lower face is at z = 8; and a far box of 2 mm at (500, 0, 0). At the zero of the hip the highest corner of
// the arm is at z = 5, 3 mm under the plate; a turn of the hip of 90 degrees puts it at z = 10, inside the plate.
public sealed class CheckPosesTests
{
    private static DocumentSession NewSession() => new(EngineHosting.CreateDefault(new InProcessMeshBackend()));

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

    private static AddJointCommand Joint(string kind, Guid parent, string parentFace, Guid child, string childFace) => new()
    {
        Kind = kind, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = parentFace,
        ChildBodyId = child, ChildFeatureId = child, ChildElement = childFace,
    };

    private sealed record Scene(DocumentSession Session, Guid Root, Guid Arm, Guid Finger, Guid Plate, Guid Far, Guid Hip, Guid Knee);

    private static async Task<Scene> Build()
    {
        var session = NewSession();
        var root = await Box(session, 40, 30, 10);
        var arm = await Box(session, 20, 10, 6);
        var hip = Output(await Applied(session, Joint(JointRecord.Pivot, root, "+x", arm, "-z") with
        {
            Cos = 1, Sin = 0, LowerCos = 1, LowerSin = 0, UpperCos = 0, UpperSin = 1,
        }), "jointId");
        var finger = await Box(session, 4, 4, 12);
        var knee = Output(await Applied(session, Joint(JointRecord.Pivot, arm, "+z", finger, "-z") with { Cos = 1, Sin = 0 }), "jointId");
        var plate = await Box(session, 40, 40, 4, 30, 0, 10);
        var far = await Box(session, 2, 2, 2, 500, 0, 0);
        return new Scene(session, root, arm, finger, plate, far, hip, knee);
    }

    private static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    private static string Turn(Guid joint, double degrees)
    {
        var radians = degrees * Math.PI / 180;
        return $"{joint}:{Number(Math.Cos(radians))}:{Number(Math.Sin(radians))}";
    }

    private static async Task<PosesInfo> Poses(DocumentSession session, string poses, double? margin = null, string? intendedPairs = null, long? workLimit = null)
    {
        var query = new CheckPosesQuery { Poses = poses, Margin = margin, IntendedPairs = intendedPairs };
        var result = await session.Query<PosesInfo>(workLimit is { } limit ? query with { WorkLimit = limit } : query);
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return result.Result!;
    }

    private static async Task<string> Refused(DocumentSession session, string poses, double? margin = null)
    {
        var result = await session.Query<PosesInfo>(new CheckPosesQuery { Poses = poses, Margin = margin });
        Assert.NotNull(result.Error);
        return result.Error!.Code;
    }

    private static (Guid, Guid) Key(PairCheck pair) => pair.BodyIdA.CompareTo(pair.BodyIdB) < 0 ? (pair.BodyIdA, pair.BodyIdB) : (pair.BodyIdB, pair.BodyIdA);

    // Items 1, 2 and 5: a turn of the hip of 90 degrees puts the arm into the plate, and the pose gives that fault; the zero gives
    // none, and the pair of the arm and the plate is near with its gap of 3 mm. The query changes nothing in the Document.
    [Fact]
    public async Task A_Pose_That_Turns_The_Arm_Into_The_Plate_Gives_The_Fault_And_Changes_Nothing()
    {
        var scene = await Build();
        var version = await scene.Session.Read((document, _) => document.Version);
        var placements = await scene.Session.Read((document, _) => document.Bodies.Select(Placements.Of).ToList());

        var answer = await Poses(scene.Session, $"|{Turn(scene.Hip, 90)}", margin: 5);

        Assert.Equal(5, answer.Margin);
        Assert.Equal(2, answer.Poses.Count);
        var (rest, turned) = (answer.Poses[0], answer.Poses[1]);
        Assert.Equal(("checked", "checked"), (rest.State, turned.State));
        Assert.Empty(rest.Faults);
        var near = Assert.Single(rest.Near, pair => Key(pair) == Key(new PairCheck(scene.Arm, scene.Plate, PairClass.Apart, 0, null, 0, null, null, false, false, false, CheckBasis.Guaranteed)));
        Assert.Equal(3, near.Gap, 9);
        var fault = Assert.Single(turned.Faults);
        Assert.Equal(PairClass.Overlapping, fault.Class);
        Assert.Equal(new[] { scene.Arm, scene.Plate }.Order(), new[] { fault.BodyIdA, fault.BodyIdB }.Order());
        Assert.Equal(version, await scene.Session.Read((document, _) => document.Version));
        Assert.Equal(placements, await scene.Session.Read((document, _) => document.Bodies.Select(Placements.Of).ToList()));
    }

    // Items 2 and 5: each pose gives the answer of the commands. For each pose of a cycle of the hip and the knee, the faults, the
    // near pairs and the closest pair are those of CheckInterference after SetJointValue of the same values, for each pair that no
    // joint joins. The margin of 1000 mm checks each pair.
    [Fact]
    public async Task Each_Pose_Gives_The_Answer_Of_The_Commands()
    {
        var scene = await Build();
        var cycle = Enumerable.Range(0, 6).Select(step => (Hip: step * 18.0, Knee: (step * 50.0) - 120)).ToList();
        var answer = await Poses(scene.Session, string.Join("|", cycle.Select(pose => $"{Turn(scene.Hip, pose.Hip)},{Turn(scene.Knee, pose.Knee)}")), margin: 1000);
        Assert.Equal(cycle.Count, answer.Poses.Count);

        var joined = new[] { (scene.Root, scene.Arm), (scene.Arm, scene.Finger) }.Select(pair => pair.Item1.CompareTo(pair.Item2) < 0 ? pair : (pair.Item2, pair.Item1)).ToHashSet();
        for (var index = 0; index < cycle.Count; index++)
        {
            foreach (var (joint, degrees) in new[] { (scene.Hip, cycle[index].Hip), (scene.Knee, cycle[index].Knee) })
            {
                var radians = degrees * Math.PI / 180;
                await Applied(scene.Session, new SetJointValueCommand { JointId = joint, Cos = Math.Cos(radians), Sin = Math.Sin(radians) });
            }

            var check = await scene.Session.Query<InterferenceInfo>(new CheckInterferenceQuery());
            Assert.True(check.Error is null, check.Error?.Message);
            var pairs = check.Result!.Pairs.Where(pair => !joined.Contains(Key(pair))).ToList();
            var pose = answer.Poses[index];
            Assert.Equal(0, pose.Clear);
            Assert.Equal(2, pose.Intended);
            Assert.Equal(pairs.Count, pose.Checked);
            Assert.Equal(pairs.Where(pair => pair.Class == PairClass.Overlapping).Select(Key).Order(), pose.Faults.Select(Key).Order());
            Assert.Equal(pairs.Where(pair => pair.Class != PairClass.Overlapping).Select(pair => (Key(pair), pair.Class, pair.Gap)).OrderBy(item => item.Item1),
                pose.Near.Select(pair => (Key(pair), pair.Class, pair.Gap)).OrderBy(item => item.Item1));
            var closest = pairs.Where(pair => pair.Class != PairClass.Overlapping).MinBy(pair => pair.Gap)!;
            Assert.Equal((Key(closest), closest.Gap), (Key(pose.Closest!), pose.Closest!.Gap));
        }

        Assert.Contains(answer.Poses, pose => pose.Faults.Count > 0);
        Assert.Contains(answer.Poses, pose => pose.Faults.Count == 0);
    }

    // Item 2: a mesh body of an STL file follows its joint as a native body does. A cube of 10 mm from an STL file turns on a pivot
    // on the face +x of the root, about the axis x through (20, 0, 0), under a plate whose lower face is at z = 6: at the zero its
    // top is 1 mm under the plate, and at 30 and 45 degrees an edge is at z = 6.83 and 7.07, inside it. Each pose gives the answer of
    // the commands.
    [NativeManifoldFact]
    public async Task A_Mesh_Body_On_A_Joint_Gives_The_Answer_Of_The_Commands()
    {
        var assets = new AssetBytes();
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(EngineHosting.CreateDefault(backend, assets: assets));
        var root = await Box(session, 40, 30, 10);
        var cube = Output(await Applied(session, new ImportStlCommand { Asset = assets.Add(Stl(Cube())), BodyName = "cube.stl" }), "bodyId");
        var pivot = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Pivot, ParentBodyId = root, ParentFeatureId = root, ParentElement = "+x",
            ChildBodyId = cube, ChildMesh = "frame",
            ChildX1 = 5, ChildY1 = 5, ChildZ1 = 0, ChildX2 = 0, ChildY2 = 0, ChildZ2 = -1, ChildX3 = 6, ChildY3 = 5, ChildZ3 = 0,
            Cos = 1, Sin = 0,
        }), "jointId");
        var plate = await Box(session, 40, 40, 4, 25, 0, 8);
        var turns = new[] { 0.0, 30, 45, 90 };
        var answer = await Poses(session, string.Join("|", turns.Select(turn => Turn(pivot, turn))), margin: 1000);

        var joined = Key(new PairCheck(root, cube, PairClass.Apart, 0, null, 0, null, null, false, false, false, CheckBasis.Guaranteed));
        for (var index = 0; index < turns.Length; index++)
        {
            var radians = turns[index] * Math.PI / 180;
            await Applied(session, new SetJointValueCommand { JointId = pivot, Cos = Math.Cos(radians), Sin = Math.Sin(radians) });
            var check = await session.Query<InterferenceInfo>(new CheckInterferenceQuery());
            Assert.True(check.Error is null, check.Error?.Message);
            var pairs = check.Result!.Pairs.Where(pair => Key(pair) != joined).ToList();
            var pose = answer.Poses[index];
            Assert.Equal(pairs.Where(pair => pair.Fault).Select(Key).Order(), pose.Faults.Select(Key).Order());
            Assert.Equal(pairs.Where(pair => !pair.Fault).Select(pair => (Key(pair), pair.Class, pair.Gap)).OrderBy(item => item.Item1),
                pose.Near.Select(pair => (Key(pair), pair.Class, pair.Gap)).OrderBy(item => item.Item1));
        }

        Assert.Equal([false, true, true, false], answer.Poses.Select(pose => pose.Faults.Any(fault => Key(fault) == Key(new PairCheck(cube, plate, PairClass.Apart, 0, null, 0, null, null, false, false, false, CheckBasis.Guaranteed)))));
        Assert.True(answer.Poses[0].Faults.Count == 0 && answer.Poses[0].Near.Any(pair => pair.MeshOnly && Math.Abs(pair.Gap - 1) < 1e-9), $"{answer.Poses[0]}");
    }

    private static float[][] Cube() =>
    [
        [0, 0, 0, 0, 10, 0, 10, 10, 0], [0, 0, 0, 10, 10, 0, 10, 0, 0],
        [0, 0, 10, 10, 0, 10, 10, 10, 10], [0, 0, 10, 10, 10, 10, 0, 10, 10],
        [0, 0, 0, 10, 0, 0, 10, 0, 10], [0, 0, 0, 10, 0, 10, 0, 0, 10],
        [0, 10, 0, 0, 10, 10, 10, 10, 10], [0, 10, 0, 10, 10, 10, 10, 10, 0],
        [0, 0, 0, 0, 0, 10, 0, 10, 10], [0, 0, 0, 0, 10, 10, 0, 10, 0],
        [10, 0, 0, 10, 10, 0, 10, 10, 10], [10, 0, 0, 10, 10, 10, 10, 0, 10],
    ];

    // A binary STL file of the triangles, with a normal of zero for each.
    private static byte[] Stl(float[][] triangles)
    {
        var bytes = new byte[84 + (50 * triangles.Length)];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(80), (uint)triangles.Length);
        for (var t = 0; t < triangles.Length; t++)
        {
            for (var i = 0; i < 9; i++)
                BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(84 + (50 * t) + 12 + (i * 4)), triangles[t][i]);
        }

        return bytes;
    }

    // Item 2: each value takes the placement of the parent of its joint in the pose, so the order of the values in a pose does not
    // change the answer.
    [Fact]
    public async Task The_Order_Of_The_Values_Does_Not_Change_The_Answer()
    {
        var scene = await Build();
        var (hip, knee) = (Turn(scene.Hip, 40), Turn(scene.Knee, -70));
        var answer = await Poses(scene.Session, $"{hip},{knee}|{knee},{hip}", margin: 1000);
        var (first, second) = (answer.Poses[0], answer.Poses[1]);
        Assert.Equal(first.Faults.Select(Key), second.Faults.Select(Key));
        Assert.Equal(first.Near.Select(pair => (Key(pair), pair.Gap)), second.Near.Select(pair => (Key(pair), pair.Gap)));
    }

    // Item 3: a pair whose boxes are apart by more than the margin on one axis is clear, with no test. With the margin of 1 mm by
    // default each pair that no joint joins is clear (the nearest is 3 mm apart), and with a margin of 1000 mm each one is checked. An intended pair, from a joint or from intendedPairs, is
    // not checked.
    [Fact]
    public async Task The_Margin_Clears_A_Far_Pair_And_An_Intended_Pair_Is_Not_Checked()
    {
        var scene = await Build();
        var near = (await Poses(scene.Session, "")).Poses[0];
        Assert.Equal(CheckPosesQueryHandler.DefaultMargin, (await Poses(scene.Session, "")).Margin);
        Assert.Equal((2, 8, 0), (near.Intended, near.Clear, near.Checked));
        var all = (await Poses(scene.Session, "", margin: 1000)).Poses[0];
        Assert.Equal((2, 0, 8), (all.Intended, all.Clear, all.Checked));
        var intended = (await Poses(scene.Session, "", margin: 1000, intendedPairs: $"{scene.Arm}:{scene.Plate}")).Poses[0];
        Assert.Equal((3, 7), (intended.Intended, intended.Checked));
        Assert.DoesNotContain(intended.Near, pair => Key(pair) == (new[] { scene.Arm, scene.Plate }.Min(), new[] { scene.Arm, scene.Plate }.Max()));
    }

    // Item 4: each pair has the limit of one check. A pair above it has no answer and is in Limited, the pose has the state
    // "limit", and the pose goes on with the next pair; each pose has its own limit.
    [Fact]
    public async Task A_Pair_Above_The_Limit_Of_Work_Has_No_Answer_And_The_Pose_Goes_On()
    {
        var scene = await Build();
        var full = await Poses(scene.Session, $"|{Turn(scene.Hip, 90)}", margin: 1000);
        var answer = await Poses(scene.Session, $"|{Turn(scene.Hip, 90)}", margin: 1000, workLimit: 1);
        Assert.All(full.Poses, pose => Assert.Equal(("checked", 0), (pose.State, pose.Limited.Count)));
        for (var index = 0; index < 2; index++)
        {
            var (pose, all) = (answer.Poses[index], full.Poses[index]);
            Assert.Equal("limit", pose.State);
            Assert.NotEmpty(pose.Limited);
            Assert.Equal(all.Checked - pose.Checked, pose.Limited.Count);
            Assert.Equal(all.Clear, pose.Clear);
        }
    }

    // Items 1, 3 and 4: the refusals. Each one names its rule, and a value is checked as SetJointValue checks it.
    [Fact]
    public async Task A_Text_Of_Poses_That_Is_Not_Valid_Is_Refused()
    {
        var scene = await Build();
        var hip = Turn(scene.Hip, 30);
        Assert.Equal(DiagnosticCodes.CheckPoseInvalid, await Refused(scene.Session, string.Join("|", Enumerable.Repeat(hip, CheckPosesQueryHandler.PoseLimit + 1))));
        Assert.Equal(DiagnosticCodes.CheckPoseInvalid, await Refused(scene.Session, "hip:1:0"));
        Assert.Equal(DiagnosticCodes.CheckPoseInvalid, await Refused(scene.Session, $"{scene.Hip}:1:x"));
        Assert.Equal(DiagnosticCodes.CheckPoseInvalid, await Refused(scene.Session, $"{scene.Hip}:1:0:0"));
        Assert.Equal(DiagnosticCodes.CheckPoseInvalid, await Refused(scene.Session, $"{scene.Hip}"));
        Assert.Equal(DiagnosticCodes.CheckPoseInvalid, await Refused(scene.Session, $"{hip},{hip}"));
        Assert.Equal(DiagnosticCodes.CheckPoseInvalid, await Refused(scene.Session, "", margin: -1));
        Assert.Equal(DiagnosticCodes.CheckPoseInvalid, await Refused(scene.Session, "", margin: double.NaN));
        Assert.Equal(DiagnosticCodes.JointNotFound, await Refused(scene.Session, $"{Guid.NewGuid()}:1:0"));
        Assert.Equal(DiagnosticCodes.JointLimit, await Refused(scene.Session, Turn(scene.Hip, -30)));
        Assert.Equal(DiagnosticCodes.JointInvalid, await Refused(scene.Session, $"{scene.Hip}:5"));
        Assert.Null((await scene.Session.Query<PosesInfo>(new CheckPosesQuery { Poses = string.Join("|", Enumerable.Repeat(hip, CheckPosesQueryHandler.PoseLimit)) })).Error);
    }
}
