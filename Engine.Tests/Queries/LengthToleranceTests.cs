using Engine.Contracts;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Exact;
using Engine.Core.Hosting;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;

namespace Engine.Tests.Queries;

// Row K33 (ADR-0225, TASK-0537): one tolerance for the checks of an assembly. ADR-0225 names this file in enforced-by. Each
// expected value comes from a computation by hand. The joined contacts at turned poses are in PoseSequenceTests.
public sealed class LengthToleranceTests
{
    private static async Task<Guid> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>("bodyId", out var id) ? id : throw new InvalidOperationException("No output bodyId.");
    }

    // A box of 10, from -5 to 5 on each axis, moved by dx along x.
    private static async Task<Guid> Box(DocumentSession session, double dx)
    {
        var box = await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 });
        return dx == 0 ? box : await Applied(session, new TranslateCommand { BodyId = box, Dx = dx, Dy = 0, Dz = 0 });
    }

    private static async Task<PairCheck> Pair(DocumentSession session, Guid a, Guid b)
    {
        var result = await session.Query<InterferenceInfo>(new CheckInterferenceQuery { BodyIds = $"{a},{b}" });
        Assert.True(result.Error is null, $"CheckInterference: {result.Error?.Code} {result.Error?.Message}");
        return Assert.Single(result.Result!.Pairs);
    }

    // Item 1: the global length value and the limit of a direction.
    [Fact]
    public void The_Global_Length_Value_Is_One_Hundredth_Of_A_Millimetre()
    {
        Assert.Equal(0.01, LengthTolerance.Length);
        Assert.Equal(1e-6, LengthTolerance.Sine);
    }

    // Item 2: a box of 10 at the origin and a box of 10 moved by 10 + d along x. The gap is d: 0.005 is a contact and keeps its
    // value, 0.02 is apart.
    [NativeManifoldFact]
    public async Task A_Gap_Of_At_Most_The_Tolerance_Is_A_Contact()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(EngineHosting.CreateDefault(backend));
        var a = await Box(session, 0);

        var near = await Pair(session, a, await Box(session, 10 + 0.005));
        Assert.Equal((PairClass.Touching, false), (near.Class, near.Fault));
        Assert.Equal(0.005, near.Gap, 1e-9);

        var apart = await Pair(session, a, await Box(session, 10 + 0.02));
        Assert.Equal(PairClass.Apart, apart.Class);
        Assert.Equal(0.02, apart.Gap, 1e-9);
    }

    // Item 3: a box of 10 moved by 10 - t along x shares a layer of 10 x 10 x t. Its mean thickness, 2V / S, is
    // 2 (100 t) / (200 + 40 t), about t. A layer of 0.005 is a contact with a gap of 0 and no volume. A layer of 0.02 is an
    // overlap of 2 mm³ and a fault.
    [NativeManifoldFact]
    public async Task An_Overlap_Of_At_Most_The_Tolerance_Is_A_Contact_And_A_Thicker_Overlap_Stays_An_Overlap()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(EngineHosting.CreateDefault(backend));
        var a = await Box(session, 0);

        var layer = await Pair(session, a, await Box(session, 10 - 0.005));
        Assert.Equal((PairClass.Touching, 0.0, (Contracts.Geometry.Aabb?)null, 0.0, false), (layer.Class, layer.Volume, layer.Box, layer.Gap, layer.Fault));

        var overlap = await Pair(session, a, await Box(session, 10 - 0.02));
        Assert.Equal((PairClass.Overlapping, true), (overlap.Class, overlap.Fault));
        Assert.Equal(2, overlap.Volume, 1e-9);
    }

    // Item 3 for a mesh body (the owner, 2026-12-08: the rule of the crossings of K27 stays): a mesh cube from 0 to 10 and a box
    // of 10 from 10 - t to 20 - t along x, and from -5 to 5 along y and z. An edge of the box along y at x = 10 - t crosses the
    // face y = 0 of the mesh strictly inside it, so the triangles cross, and the pair is an overlap from crossings, at t = 0.005
    // below the tolerance too. A gap of 0.005 is a contact.
    [NativeManifoldFact]
    public async Task A_Mesh_Pair_Whose_Triangles_Cross_Stays_An_Overlap_And_A_Small_Gap_Is_A_Contact()
    {
        using var backend = new ManifoldGeometryBackend();
        var assets = new Engine.Core.Assets.AssetBytes();
        var session = new DocumentSession(EngineHosting.CreateDefault(backend, assets: assets));
        var mesh = await Applied(session, new ImportStlCommand { Asset = assets.Add(Cube()) });

        var layer = await Pair(session, mesh, await Box(session, 15 - 0.005));
        Assert.Equal((PairClass.Overlapping, CheckBasis.Crossings, true), (layer.Class, layer.Basis, layer.Fault));

        var near = await Pair(session, mesh, await Box(session, 15 + 0.005));
        Assert.Equal((PairClass.Touching, CheckBasis.Guaranteed, false), (near.Class, near.Basis, near.Fault));
        Assert.Equal(0.005, near.Gap, 1e-9);
    }

    // A binary STL file of the cube from 0 to 10: 12 triangles, each counter-clockwise when seen from outside, with a normal of
    // zero.
    private static byte[] Cube()
    {
        float[][] triangles =
        [
            [0, 0, 0, 0, 10, 0, 10, 10, 0], [0, 0, 0, 10, 10, 0, 10, 0, 0],
            [0, 0, 10, 10, 0, 10, 10, 10, 10], [0, 0, 10, 10, 10, 10, 0, 10, 10],
            [0, 0, 0, 10, 0, 0, 10, 0, 10], [0, 0, 0, 10, 0, 10, 0, 0, 10],
            [0, 10, 0, 0, 10, 10, 10, 10, 10], [0, 10, 0, 10, 10, 10, 10, 10, 0],
            [0, 0, 0, 0, 0, 10, 0, 10, 10], [0, 0, 0, 0, 10, 10, 0, 10, 0],
            [10, 0, 0, 10, 10, 0, 10, 10, 10], [10, 0, 0, 10, 10, 10, 10, 0, 10],
        ];
        var bytes = new byte[84 + (50 * triangles.Length)];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(80), (uint)triangles.Length);
        for (var t = 0; t < triangles.Length; t++)
        {
            for (var i = 0; i < 9; i++)
                System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(84 + (50 * t) + 12 + (i * 4)), triangles[t][i]);
        }

        return bytes;
    }

    // Item 4: the limit of the sine is 1e-6. A turn of 1e-7 is parallel, a turn of 1e-5 is not; the sense comes from the dot
    // product, and a direction of length zero is parallel to none.
    [Fact]
    public void Two_Directions_Are_Parallel_When_The_Sine_Of_Their_Angle_Is_At_Most_The_Limit()
    {
        Assert.Equal(LengthTolerance.Direction.Same, LengthTolerance.Parallel((1, 0, 0), (1, 1e-7, 0)));
        Assert.Equal(LengthTolerance.Direction.Same, LengthTolerance.Parallel((3, 0, 0), (0.5, 0, 0)));
        Assert.Equal(LengthTolerance.Direction.Opposite, LengthTolerance.Parallel((0, 0, 1), (0, 1e-7, -2)));
        Assert.Equal(LengthTolerance.Direction.NotParallel, LengthTolerance.Parallel((1, 0, 0), (1, 1e-5, 0)));
        Assert.Equal(LengthTolerance.Direction.NotParallel, LengthTolerance.Parallel((1, 0, 0), (0, 1, 0)));
        Assert.Equal(LengthTolerance.Direction.NotParallel, LengthTolerance.Parallel((0, 0, 0), (1, 0, 0)));
    }

    // Item 5: z = 5 as (0, 0, 1) · x = 5 and as (0, 0, -2) · x = -10 is one plane, so the two are redundant. A plane 0.005 away
    // is the same plane; a plane 0.02 away conflicts; a plane that is not parallel is neither.
    [Fact]
    public void Two_Parallel_Planes_Are_Redundant_At_One_Place_And_Conflict_At_Two()
    {
        Assert.Equal(LengthTolerance.Planes.Redundant, LengthTolerance.Relation((0, 0, 1), 5, (0, 0, -2), -10));
        Assert.Equal(LengthTolerance.Planes.Redundant, LengthTolerance.Relation((0, 0, 1), 5, (0, 0, 1), 5 + 0.005));
        Assert.Equal(LengthTolerance.Planes.Conflict, LengthTolerance.Relation((0, 0, 1), 5, (0, 0, 1), 5 + 0.02));
        Assert.Equal(LengthTolerance.Planes.Conflict, LengthTolerance.Relation((0, 0, 1), 5, (0, 0, -1), 5));
        Assert.Equal(LengthTolerance.Planes.NotParallel, LengthTolerance.Relation((0, 0, 1), 5, (1, 0, 0), 5));
        Assert.True(LengthTolerance.SameLength(10, 10 + 0.005));
        Assert.False(LengthTolerance.SameLength(10, 10 + 0.02));
    }

    // Item 6: an intended contact holds when its pair touches, and not when it is apart or overlaps.
    [Fact]
    public void An_Intended_Contact_Holds_When_Its_Pair_Touches()
    {
        Assert.True(LengthTolerance.Holds(PairClass.Touching));
        Assert.False(LengthTolerance.Holds(PairClass.Apart));
        Assert.False(LengthTolerance.Holds(PairClass.Overlapping));
    }
}
