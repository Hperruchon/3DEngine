using System.Buffers.Binary;
using System.Text;
using Design.Contracts;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Kernel;
using Design.Tests.Geometry;

namespace Design.Tests.Queries;

// Row K30a (TASK-0565): the query CheckWallsAndGaps (ADR-0250). ADR-0250 names this file in enforced-by. Each box is placed by a
// Translate of its centre, so each expected wall and gap comes from the faces by hand, not from the code under test.
public sealed class CheckWallsAndGapsTests
{
    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result)
        => result.Outputs.TryGet<Guid>("bodyId", out var id) ? id : throw new InvalidOperationException("No output bodyId.");

    // A box of the sizes with its centre at the point.
    private static async Task<Guid> Box(DocumentSession session, double sx, double sy, double sz, double cx = 0, double cy = 0, double cz = 0)
    {
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = sx, SizeY = sy, SizeZ = sz }));
        return cx == 0 && cy == 0 && cz == 0 ? box : Output(await Applied(session, new TranslateCommand { BodyId = box, Dx = cx, Dy = cy, Dz = cz }));
    }

    private static async Task<Guid> Union(DocumentSession session, Guid first, Guid second)
        => Output(await Applied(session, new UnionCommand { FirstBodyId = first, SecondBodyId = second }));

    private static async Task<Guid> Cut(DocumentSession session, Guid body, Guid tool)
        => Output(await Applied(session, new SubtractCommand { MinuendBodyId = body, SubtrahendBodyId = tool }));

    private static async Task<WallsAndGapsInfo> Measures(DocumentSession session, string? bodyIds = null)
    {
        var result = await session.Query<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { BodyIds = bodyIds });
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return result.Result!;
    }

    // Item 3: a plate of 40 × 40 × 10, [-5, 5] on z, with a pocket of 20 × 20 × 8, [-3, 5] on z, from the top. The floor under the
    // pocket is 2 thick, from z = -3 down to z = -5, and each side of the pocket leaves a wall of 10.
    [NativeManifoldFact]
    public async Task The_Thinnest_Wall_Of_A_Plate_With_A_Pocket_Is_Its_Floor()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var plate = await Cut(session, await Box(session, 40, 40, 10), await Box(session, 20, 20, 8, 0, 0, 1));

        var measures = await Measures(session);

        Assert.Equal([plate], measures.BodyIds);
        var wall = Assert.Single(measures.Walls);
        Assert.Equal((plate, (double?)2.0, true, false), (wall.BodyId, wall.Thickness, wall.Complete, wall.MeshOnly));
        Assert.Equal((-5.0, -3.0), (Math.Min(wall.PointA!.Z, wall.PointB!.Z), Math.Max(wall.PointA.Z, wall.PointB.Z)));
        Assert.True(Math.Abs(wall.PointA.X) <= 10 && Math.Abs(wall.PointA.Y) <= 10, "The wall is under the pocket.");
        Assert.Null(measures.Gap);
        Assert.Equal((0, CheckBasis.Guaranteed), (measures.Contacts, measures.Basis));
    }

    // Items 3 and 4, conditions 1 and 2: a comb of two teeth of 10 × 10 × 10 on a base of 22 × 10 × 10, with a slot of 2 between
    // the teeth. The two faces of the slot are opposite and 2 apart, but each looks into the air, so the slot is no wall. Each
    // wall of the comb is 10.
    [NativeManifoldFact]
    public async Task The_Air_Between_Two_Teeth_Is_No_Wall()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var baseBody = await Box(session, 22, 10, 10);
        var left = await Box(session, 10, 10, 10, -6, 0, 10);
        var right = await Box(session, 10, 10, 10, 6, 0, 10);
        var comb = await Union(session, await Union(session, baseBody, left), right);

        var wall = Assert.Single((await Measures(session)).Walls);

        Assert.Equal((comb, (double?)10.0, true), (wall.BodyId, wall.Thickness, wall.Complete));
    }

    // Item 5: three boxes of 10 on the x axis. A and B are apart by 3, and C touches B. The gap is the pair A and B, and the
    // contact of B and C counts once. With bodyIds of A and C only, the gap is 13 and there is no contact.
    [NativeManifoldFact]
    public async Task The_Smallest_Gap_Names_Its_Two_Bodies_And_A_Contact_Counts_Apart()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var a = await Box(session, 10, 10, 10);
        var b = await Box(session, 10, 10, 10, 13, 0, 0);
        var c = await Box(session, 10, 10, 10, 23, 0, 0);

        var all = await Measures(session);

        Assert.Equal([a, b, c], all.BodyIds);
        Assert.Equal(3, all.Walls.Count);
        Assert.All(all.Walls, wall => Assert.Equal(10.0, wall.Thickness));
        Assert.Equal((a, b, 3.0, 5.0, 8.0), (all.Gap!.BodyIdA, all.Gap.BodyIdB, all.Gap.Gap, all.Gap.PointA.X, all.Gap.PointB.X));
        Assert.Equal(1, all.Contacts);

        var two = await Measures(session, $"{a},{c}");

        Assert.Equal([a, c], two.BodyIds);
        Assert.Equal((a, c, 13.0, 0), (two.Gap!.BodyIdA, two.Gap.BodyIdB, two.Gap.Gap, two.Contacts));

        // The first pair that is Apart, C and A at 13, is not the smallest gap.
        var later = await Measures(session, $"{c},{a},{b}");
        Assert.Equal((a, b, 3.0, 1), (later.Gap!.BodyIdA, later.Gap.BodyIdB, later.Gap.Gap, later.Contacts));
    }

    // Item 6: a box of 20 × 20 × 10 with a hole of radius 5 along z. The wall from the hole to a side is 10 - 5 = 5 on the true
    // circle. The vertices of the facets of the hole lie on the circle, up to the rounding of a double, and the facets inside it, so the
    // wall on the facets is 5 at a vertex and at most 5 plus the depth of one facet. The answer has the mark of the facets.
    [NativeManifoldFact]
    public async Task A_Wall_At_A_Hole_Is_Exact_For_Its_Facets_And_Has_Their_Mark()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var block = await Cut(session, await Box(session, 20, 20, 10), Output(await Applied(session, new CreateCylinderCommand { Radius = 5, Height = 20 })));

        var wall = Assert.Single((await Measures(session)).Walls);

        Assert.Equal((block, true, true), (wall.BodyId, wall.Complete, wall.MeshOnly));
        Assert.InRange(wall.Thickness!.Value, 5.0 - 1e-9, 5.5);
    }

    // Item 2 and ADR-0157 item 6: a mesh body of an STL file, the cube from 0 to 10, has a wall of 10 with the mark of a mesh.
    [NativeManifoldFact]
    public async Task A_Mesh_Body_Has_Its_Wall_With_The_Mark_Of_A_Mesh()
    {
        using var backend = new ManifoldGeometryBackend();
        var assets = new AssetBytes();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend, assets: assets));
        var mesh = Output(await Applied(session, new ImportStlCommand { Asset = assets.Add(Stl(Cube)) }));

        var wall = Assert.Single((await Measures(session)).Walls);

        Assert.Equal((mesh, (double?)10.0, true, true), (wall.BodyId, wall.Thickness, wall.Complete, wall.MeshOnly));
    }

    // Item 3: two pieces that meet give no wall. A mesh prism of length 10 along z whose end is the triangle (0, 0), (10, 0),
    // (0, 2) has an edge of about 11° at x = 10. The bottom and the sloped face are opposite and meet at that edge, and so do the
    // left face and the sloped face at y = 2; each triangle of those faces holds a point of the edge. So the only wall is
    // between the two ends, 10. ADR-0305 item 2: the material goes down to nothing at the sharp edge, so the answer is not complete.
    [NativeManifoldFact]
    public async Task Two_Pieces_That_Meet_At_A_Sharp_Edge_Give_No_Wall()
    {
        using var backend = new ManifoldGeometryBackend();
        var assets = new AssetBytes();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend, assets: assets));
        float[][] prism =
        [
            [0, 0, 0, 0, 2, 0, 10, 0, 0], [0, 0, 10, 10, 0, 10, 0, 2, 10],
            [0, 0, 0, 10, 0, 0, 10, 0, 10], [0, 0, 0, 10, 0, 10, 0, 0, 10],
            [0, 0, 0, 0, 0, 10, 0, 2, 0], [0, 0, 10, 0, 2, 10, 0, 2, 0],
            [10, 0, 0, 0, 2, 0, 10, 0, 10], [0, 2, 0, 0, 2, 10, 10, 0, 10],
        ];
        var mesh = Output(await Applied(session, new ImportStlCommand { Asset = assets.Add(Stl(prism)) }));

        var wall = Assert.Single((await Measures(session)).Walls);

        Assert.Equal((mesh, (double?)10.0, false), (wall.BodyId, wall.Thickness, wall.Complete));
    }

    // Item 2: a list with a body twice or a text that is no identifier is refused with E-CHECK-PAIR-INVALID, and a body that is
    // not live with E-GEOM-BODY-NOT-FOUND. One body alone is a valid list.
    [NativeManifoldFact]
    public async Task A_List_That_Is_Not_Valid_Is_Refused()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var a = await Box(session, 10, 10, 10);

        async Task<string?> Code(string bodyIds) => (await session.Query<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { BodyIds = bodyIds })).Error?.Code;

        Assert.Equal(DiagnosticCodes.CheckPairInvalid, await Code($"{a},{a}"));
        Assert.Equal(DiagnosticCodes.CheckPairInvalid, await Code("not-an-id"));
        Assert.Equal(DiagnosticCodes.GeomBodyNotFound, await Code(Guid.NewGuid().ToString()));
        Assert.Null(await Code(a.ToString()));
    }

    // Item 4: a pair that stays undecided at the depth limit makes the answer incomplete. The square P, z = 0, x and y in [0, 10],
    // looks down. The triangle Q, y in [20, 30], rises from z = -1 at x = 5 to z = 3 at x = 13 and looks up and to -x. Q crosses
    // the plane of P and P crosses the plane of Q, so the first rule of a split does not decide the pair. Their nearest points,
    // (5, 10, 0) and (5, 20, -1), go down from P, so they are no wall; a wall exists only between parts, for example from
    // (10, 10, 0) to (13, 25, 3). At the depth 0 the pair stays undecided: no wall and the mark of an incomplete answer. At the
    // depth limit of the query a split finds a wall.
    [Fact]
    public void A_Pair_Undecided_At_The_Depth_Limit_Makes_The_Answer_Incomplete()
    {
        static Vector3R P(long x, long y, long z) => new(x, y, z);
        var tree = new NearestPoints.Tree(
        [
            new NearestPoints.Piece([P(0, 0, 0), P(0, 10, 0), P(10, 10, 0), P(10, 0, 0)]),
            new NearestPoints.Piece([P(5, 20, -1), P(13, 25, 3), P(5, 30, -1)]),
        ]);
        Assert.True(tree.Pieces[0].Normal.Z.Sign < 0 && tree.Pieces[1].Normal.Z.Sign > 0 && tree.Pieces[1].Normal.X.Sign < 0);

        var shallow = CheckWallsAndGapsQueryHandler.Thinnest(tree, new NearestPoints.WorkCount(long.MaxValue), CancellationToken.None, depth: 0)!;
        var deep = CheckWallsAndGapsQueryHandler.Thinnest(tree, new NearestPoints.WorkCount(long.MaxValue), CancellationToken.None)!;

        Assert.Equal((null, false), (shallow.Pair, shallow.Complete));
        Assert.NotNull(deep.Pair);
    }

    // Item 4, the rule "apart": two squares 2 apart that face each other across the air have no segment that leaves one into
    // the material, so the pair never goes into the queue, and the answer is complete with no wall also at the depth 0. The same
    // squares that face away from each other hold material between them and give the wall of 2.
    [Fact]
    public void A_Pair_With_Air_Between_Its_Pieces_Is_Apart_And_Leaves_The_Answer_Complete()
    {
        static Vector3R P(long x, long y, long z) => new(x, y, z);
        var up = new NearestPoints.Piece([P(0, 0, 0), P(10, 0, 0), P(10, 10, 0), P(0, 10, 0)]);
        var down = new NearestPoints.Piece([P(0, 0, 2), P(0, 10, 2), P(10, 10, 2), P(10, 0, 2)]);
        Assert.True(up.Normal.Z.Sign > 0 && down.Normal.Z.Sign < 0);
        var floor = new NearestPoints.Piece([P(0, 0, 0), P(0, 10, 0), P(10, 10, 0), P(10, 0, 0)]);
        var roof = new NearestPoints.Piece([P(0, 0, 2), P(10, 0, 2), P(10, 10, 2), P(0, 10, 2)]);

        Assert.True(CheckWallsAndGapsQueryHandler.Apart(up, down, up.Normal, down.Normal));
        Assert.False(CheckWallsAndGapsQueryHandler.Apart(floor, roof, floor.Normal, roof.Normal));
        var air = CheckWallsAndGapsQueryHandler.Thinnest(
            new NearestPoints.Tree([up, down]), new NearestPoints.WorkCount(long.MaxValue), CancellationToken.None, depth: 0)!;
        var material = CheckWallsAndGapsQueryHandler.Thinnest(
            new NearestPoints.Tree([floor, roof]), new NearestPoints.WorkCount(long.MaxValue), CancellationToken.None, depth: 0)!;

        Assert.Equal((null, true), (air.Pair, air.Complete));
        Assert.Equal(new Rational(4, 1), material.Pair!.Value.Squared);
    }

    // Item 4: the split of a piece keeps the normal of the piece and the sum of the areas, as twice the length of the sum of the
    // cross products of the sides.
    [Fact]
    public void A_Split_Keeps_The_Normal_And_The_Area_Of_A_Piece()
    {
        static Vector3R P(long x, long y, long z) => new(x, y, z);
        foreach (var piece in new[]
        {
            new NearestPoints.Piece([P(0, 0, 0), P(4, 0, 0), P(0, 4, 0)]),
            new NearestPoints.Piece([P(0, 0, 0), P(6, 0, 0), P(6, 2, 0), P(0, 2, 0)]),
        })
        {
            var parts = CheckWallsAndGapsQueryHandler.Split(piece);
            Assert.True(parts.Count >= 3);
            var sum = parts.Aggregate(new Vector3R(Rational.Zero, Rational.Zero, Rational.Zero), (total, part) => total + part.Normal);
            Assert.Equal(piece.Normal, sum);
            Assert.All(parts, part => Assert.True(part.Normal.Dot(piece.Normal).Sign > 0));
        }
    }

    // The 12 triangles of the cube from 0 to 10, each counter-clockwise when seen from outside (as in CheckInterferenceQueryTests).
    private static readonly float[][] Cube =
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
        Encoding.ASCII.GetBytes("a test file").CopyTo(bytes, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(80), (uint)triangles.Length);
        for (var t = 0; t < triangles.Length; t++)
        {
            for (var i = 0; i < 9; i++)
                BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(84 + (50 * t) + 12 + (i * 4)), triangles[t][i]);
        }

        return bytes;
    }
}
