using System.Buffers.Binary;
using System.Globalization;
using Design.Contracts;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Queries;

// ADR-0215 (phase K28 step 2, TASK-0524): the pair check of a sequence of poses. ADR-0215 names this file in enforced-by. The
// scene is the scene of CheckTravelTests with a second joint: a root box of 40 x 30 x 10 with its centre at the origin; on its
// face "+x" a pivot (the hip) to an arm of 20 x 10 x 6 on its face "-z", which turns about the axis x through (20, 0, 0); on the
// face "+z" of the arm a pivot (the knee) to a finger of 4 x 4 x 12 on its face "-z"; a plate of 40 x 40 x 4 with its centre at
// (30, 0, 10), so its lower face is at z = 8; and a far box of 2 mm at (500, 0, 0). At the zero of the hip the highest corner of
// the arm is at z = 5, 3 mm under the plate; a turn of the hip of 90 degrees puts it at z = 10, inside the plate.
public sealed class CheckPosesTests
{
    private static DocumentSession NewSession() => new(DesignHosting.CreateDefault(new InProcessMeshBackend()));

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

    // Items 2 and 5: a pose gives the answer of the commands. For one pose of the hip and the knee that puts the arm into the plate, the
    // faults, the near pairs and the closest pair are those of CheckInterference after SetJointValue of the same values. ADR-0239
    // item 4 (phase P11e, TASK-0552): a joint pair is checked too. The margin of 1000 mm checks each pair.
    [Fact]
    public async Task A_Pose_Of_Two_Joints_Gives_The_Answer_Of_The_Commands()
    {
        var scene = await Build();
        var pose = Assert.Single((await Poses(scene.Session, $"{scene.Hip}:0.6:0.8,{scene.Knee}:0.96:0.28", margin: 1000)).Poses);

        await Applied(scene.Session, new SetJointValueCommand { JointId = scene.Hip, Cos = 0.6, Sin = 0.8 });
        await Applied(scene.Session, new SetJointValueCommand { JointId = scene.Knee, Cos = 0.96, Sin = 0.28 });
        var pairs = (await scene.Session.Query<InterferenceInfo>(new CheckInterferenceQuery())).Result!.Pairs;

        Assert.Equal(pairs.Count, pose.Checked);
        Assert.NotEmpty(pose.Faults);
        Assert.Equal(pairs.Where(pair => pair.Fault).Select(Key).Order(), pose.Faults.Select(Key).Order());
        var near = pairs.Where(pair => !pair.Fault).Select(pair => (Key(pair), pair.Class, pair.Gap)).OrderBy(item => item.Item1).ToList();
        Assert.Equal(near, pose.Near.Select(pair => (Key(pair), pair.Class, pair.Gap)).OrderBy(item => item.Item1));
        Assert.Equal(near.Min(item => item.Gap), pose.Closest!.Gap);
    }

    // Item 2: a mesh body of an STL file follows its joint as a native body does. A cube of 10 mm from an STL file turns on a pivot
    // on the face +x of the root, about the axis x through (20, 0, 0), under a plate whose lower face is at z = 6: at the zero its
    // top is 1 mm under the plate, and at 30 and 45 degrees an edge is at z = 6.83 and 7.07, inside it. Each pose gives the answer of
    // the commands, for the joint pair too (ADR-0239 item 4).
    [NativeManifoldFact]
    public async Task A_Mesh_Body_On_A_Joint_Gives_The_Answer_Of_The_Commands()
    {
        var assets = new AssetBytes();
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend, assets: assets));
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

        for (var index = 0; index < turns.Length; index++)
        {
            var radians = turns[index] * Math.PI / 180;
            await Applied(session, new SetJointValueCommand { JointId = pivot, Cos = Math.Cos(radians), Sin = Math.Sin(radians) });
            var check = await session.Query<InterferenceInfo>(new CheckInterferenceQuery());
            Assert.True(check.Error is null, check.Error?.Message);
            var pairs = check.Result!.Pairs.ToList();
            var pose = answer.Poses[index];
            Assert.Equal(pairs.Where(pair => pair.Fault).Select(Key).Order(), pose.Faults.Select(Key).Order());
            Assert.Equal(pairs.Where(pair => !pair.Fault).Select(pair => (Key(pair), pair.Class, pair.Gap)).OrderBy(item => item.Item1),
                pose.Near.Select(pair => (Key(pair), pair.Class, pair.Gap)).OrderBy(item => item.Item1));
        }

        Assert.Equal([false, true, true, false], answer.Poses.Select(pose => pose.Faults.Any(fault => Key(fault) == Key(new PairCheck(cube, plate, PairClass.Apart, 0, null, 0, null, null, false, false, false, CheckBasis.Guaranteed)))));
        Assert.True(answer.Poses[0].Faults.Count == 0 && answer.Poses[0].Near.Any(pair => pair.MeshOnly && Math.Abs(pair.Gap - 1) < 1e-9), $"{answer.Poses[0]}");
    }

    // ADR-0239 item 3 (phase P11e, TASK-0552): the triangles of a mesh body that cross the other body of its joint are no fault, and the
    // pair is near. The connector of the cube is 1 mm inside it, so the joint puts the cube 1 mm into the root.
    [NativeManifoldFact]
    public async Task The_Crossings_Of_A_Mesh_Body_And_Its_Joint_Parent_Are_No_Fault_In_A_Pose()
    {
        var assets = new AssetBytes();
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend, assets: assets));
        var root = await Box(session, 40, 30, 30);
        var cube = Output(await Applied(session, new ImportStlCommand { Asset = assets.Add(Stl(Cube())) }), "bodyId");
        await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Fixed, ParentBodyId = root, ParentFeatureId = root, ParentElement = "+x",
            ChildBodyId = cube, ChildMesh = "frame",
            ChildX1 = 5, ChildY1 = 5, ChildZ1 = 1, ChildX2 = 0, ChildY2 = 0, ChildZ2 = -1, ChildX3 = 6, ChildY3 = 5, ChildZ3 = 1,
        });

        var pose = Assert.Single((await Poses(session, "")).Poses);

        Assert.Empty(pose.Faults);
        Assert.Equal((PairClass.Overlapping, CheckBasis.Crossings), (Assert.Single(pose.Near).Class, pose.Near[0].Basis));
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
    // default each pair that no joint joins is clear (the nearest is 3 mm apart), and with a margin of 1000 mm each one is checked.
    // A pair of intendedPairs is not checked. ADR-0239 item 4 (phase P11e, TASK-0552): the two joint pairs touch, so they are checked.
    // Item 5: with the pairs that touch out of the check, the closest pair is the root and the plate, 3 mm apart. The pair of the root
    // and the finger, 6 mm apart, comes before it in the order of the bodies.
    [Fact]
    public async Task The_Margin_Clears_A_Far_Pair_And_An_Intended_Pair_Is_Not_Checked()
    {
        var scene = await Build();
        var near = (await Poses(scene.Session, "")).Poses[0];
        Assert.Equal(CheckPosesQueryHandler.DefaultMargin, (await Poses(scene.Session, "")).Margin);
        Assert.Equal((0, 8, 2), (near.Intended, near.Clear, near.Checked));
        var all = (await Poses(scene.Session, "", margin: 1000)).Poses[0];
        Assert.Equal((0, 0, 10), (all.Intended, all.Clear, all.Checked));
        var intended = (await Poses(scene.Session, "", margin: 1000, intendedPairs: $"{scene.Arm}:{scene.Plate},{scene.Root}:{scene.Arm},{scene.Arm}:{scene.Finger}")).Poses[0];
        Assert.Equal((3, 7), (intended.Intended, intended.Checked));
        Assert.Equal((scene.Root, scene.Plate, 3.0), (intended.Closest!.BodyIdA, intended.Closest.BodyIdB, Math.Round(intended.Closest.Gap, 9)));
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

    // Finding T210 of the codebase review of 2026-12-06 (TASK-0552), ADR-0215 item 4: the shells of a mesh body that pass the limit
    // of one check make the pair of the body with itself in Limited, and the body gives no other pair. The file holds two cubes of
    // 10, the second moved by 5, so the test of its shells runs an intersection; a limit of one test stops it. Two far boxes are
    // clear. A body above the piece limit refuses the query with E-CHECK-WORK-LIMIT: a file of 40,001 triangles, one at each height.
    [NativeManifoldFact]
    public async Task A_Body_Whose_Shells_Pass_The_Limit_Is_Its_Own_Pair_And_A_Body_Above_The_Piece_Limit_Is_Refused()
    {
        var assets = new AssetBytes();
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend, assets: assets));
        var cubes = Cube().Concat(Cube().Select(t => t.Select(v => v + 5).ToArray())).ToArray();
        var mesh = Output(await Applied(session, new ImportStlCommand { Asset = assets.Add(Stl(cubes)) }), "bodyId");
        await Box(session, 2, 2, 2, 100, 0, 0);
        await Box(session, 2, 2, 2, 200, 0, 0);

        var limited = (await Poses(session, "", workLimit: 1)).Poses[0];
        Assert.Equal(("limit", new PairIds(mesh, mesh)), (limited.State, Assert.Single(limited.Limited)));
        Assert.Equal((1, 0), (limited.Clear, limited.Checked));
        Assert.Empty(limited.Faults.Concat(limited.Near));

        var large = Output(await Applied(session, new ImportStlCommand
        {
            Asset = assets.Add(Stl([.. Enumerable.Range(0, 40_001).Select(k => (float[])[0, 0, k, 10, 0, k, 0, 10, k])])),
        }), "bodyId");
        var refused = await session.Query<PosesInfo>(new CheckPosesQuery { Poses = "", BodyIds = $"{large},{mesh}" });
        Assert.Equal(DiagnosticCodes.CheckWorkLimit, refused.Error?.Code);
        Assert.Contains("40001 pieces", refused.Error!.Message, StringComparison.Ordinal);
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
