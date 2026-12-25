using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Import;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Kernel;
using Design.Mechanics;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Values;

namespace Design.Tests.Mechanics;

// The inertia of a shape (row S2.2): the cases MOT-15 and MOT-15b, a tetrahedron, the shapes that have none, and the turn, the move and the sum of
// the module.
public class InertiaTests
{
    private static KernelSolid Box(int x, int y, int z) => KernelSolid.Box(Guid.NewGuid(), x, y, z);

    // The corners (0, 0, 0), (8, 0, 0), (0, 12, 0) and (0, 0, 20). No two axes are alike, so an exchange of two axes shows.
    private static KernelSolid Tetrahedron() => KernelSolid.Mesh(Guid.NewGuid(), "mesh",
        [new(0, 0, 0), new(8, 0, 0), new(0, 12, 0), new(0, 0, 20)], [0, 2, 1, 0, 1, 3, 0, 3, 2, 1, 2, 3]);

    private static float[] Bracket() => StlReader.Read(File.ReadAllBytes(RepositoryFiles.Path("testdata", "stl", "bracket.stl"))).Triangles!;

    private static float[] Cube(float low, float high)
    {
        float[][] corners = [[low, low, low], [high, low, low], [high, high, low], [low, high, low], [low, low, high], [high, low, high], [high, high, high], [low, high, high]];
        int[] triangles = [0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7, 0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7];
        return [.. triangles.SelectMany(corner => corners[corner])];
    }

    private static float[] TurnedOver(float[] floats) => [.. floats.Chunk(9).SelectMany(t => (float[])[.. t[..3], .. t[6..], .. t[3..6]])];

    // The prism of height 10 on a loop of points with whole coordinates, counterclockwise, with a fan of triangles from its first point.
    private static float[] Prism(params (float X, float Y)[] loop)
    {
        var floats = new List<float>();
        for (var i = 0; i < loop.Length; i++)
        {
            var (a, b) = (loop[i], loop[(i + 1) % loop.Length]);
            floats.AddRange([a.X, a.Y, 0, b.X, b.Y, 0, b.X, b.Y, 10, a.X, a.Y, 0, b.X, b.Y, 10, a.X, a.Y, 10]);
            if (i > 0 && i < loop.Length - 1)
                floats.AddRange([loop[0].X, loop[0].Y, 10, a.X, a.Y, 10, b.X, b.Y, 10, loop[0].X, loop[0].Y, 0, b.X, b.Y, 0, a.X, a.Y, 0]);
        }
        return [.. floats];
    }

    private static byte[] Stl(float[] floats)
    {
        var bytes = new byte[84 + 50 * (floats.Length / 9)];
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(80), floats.Length / 9);
        for (var i = 0; i < floats.Length; i++)
            BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(84 + 50 * (i / 9) + 12 + 4 * (i % 9)), floats[i]);
        return bytes;
    }

    // The moments of the body that the commands make, the last one of the project.
    private static async Task<(ShapeMoments? Moments, ErrorDetail? Error)> InProject(AssetBytes? assets, params Command[] commands)
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend, assets: assets));
        foreach (var command in commands)
            Assert.Null((await session.Apply(command)).Error);
        return await session.Read((document, _) => ShapeMoments.Of(SectionView.Live(document), backend, document.Bodies.Single()));
    }

    private static Task<(ShapeMoments? Moments, ErrorDetail? Error)> Imported(float[] floats, Func<Guid, Command>? next = null)
    {
        var assets = new AssetBytes();
        var import = new ImportStlCommand { Asset = assets.Add(Stl(floats)) };
        return InProject(assets, [import, .. next is null ? Array.Empty<Command>() : [next(import.CommandId)]]);
    }

    private static async Task Refused(float[] floats, string reason, string code = DiagnosticCodes.MeshUnsupported)
    {
        var (moments, error) = await Imported(floats);
        Assert.Null(moments);
        Assert.Equal(code, error?.Code);
        Assert.Contains("is not calculated. ", error!.Message, StringComparison.Ordinal);
        Assert.True(error.Message.Contains(reason, StringComparison.Ordinal), $"{error.Message} in place of: {reason}");
    }

    // Each answer of the case with a number is in results, and no planted number is.
    private static void Judge(string name, Dictionary<string, double> results)
    {
        var file = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", name)).RootElement;
        double Tolerance(string answer) => file.GetProperty("answers").EnumerateArray()
            .Single(item => item.GetProperty("name").GetString() == answer).GetProperty("tolerance").GetDouble();
        var answers = file.GetProperty("answers").EnumerateArray().Where(answer => answer.TryGetProperty("value", out _)).ToList();
        Assert.Equal(answers.Select(answer => answer.GetProperty("name").GetString()!).Order(), results.Keys.Order());
        Assert.All(answers, answer =>
        {
            var key = answer.GetProperty("name").GetString()!;
            Assert.Equal(answer.GetProperty("value").GetDouble(), results[key], Tolerance(key));
        });
        Assert.All(file.GetProperty("plantedErrors").EnumerateArray().Where(error => error.TryGetProperty("value", out _)), error =>
        {
            var key = error.GetProperty("name").GetString()!;
            Assert.NotEqual(error.GetProperty("value").GetDouble(), results[key], Tolerance(key));
        });
    }

    private static void Same(BodyMass expected, BodyMass actual, double tolerance = 1e-14)
    {
        double[] Numbers(BodyMass body) => [body.Mass, body.Centre.X, body.Centre.Y, body.Centre.Z, body.Inertia.XX, body.Inertia.YY, body.Inertia.ZZ, body.Inertia.XY, body.Inertia.XZ, body.Inertia.YZ];
        Assert.All(Numbers(expected).Zip(Numbers(actual)), pair => Assert.Equal(pair.First, pair.Second, tolerance));
    }

    [Fact]
    public void The_Box_Of_Case_MOT_15_Has_Its_Inertia_Before_And_After_A_Turn()
    {
        var box = ShapeMoments.Of(Box(100, 60, 40)).WithMass(0.2976);
        var turned = box.MovedBy(UnitQuaternion.About(new(0, 0, 1), 45 * SineCosine.Degree), new(1, 2, 3));
        Judge("MOT-15.json", new()
        {
            ["about the 100 mm axis"] = box.Inertia.XX * 1e6,
            ["about the 60 mm axis"] = box.Inertia.YY * 1e6,
            ["about the 40 mm axis"] = box.Inertia.ZZ * 1e6,
            ["turned 45 degrees: xx"] = turned.Inertia.XX * 1e6,
            ["turned 45 degrees: yy"] = turned.Inertia.YY * 1e6,
            ["turned 45 degrees: zz"] = turned.Inertia.ZZ * 1e6,
            ["turned 45 degrees: side term xy"] = turned.Inertia.XY * 1e6,
        });
        Assert.Equal((0, 0), (box.Inertia.XY, box.Inertia.XZ));
        Assert.Equal(0, turned.Inertia.XZ, 1e-16);
        Assert.Equal(0, turned.Inertia.YZ, 1e-16);
    }

    // The first triangle lies in a plane through the origin, so the open mesh has the same sums. Only its edges show the hole.
    [NativeManifoldFact]
    public async Task The_Bracket_Of_Case_MOT_15b_Has_Its_Inertia_And_The_Open_One_Gives_Its_Reason()
    {
        var (moments, error) = await Imported(Bracket());
        Assert.Null(error);
        Judge("MOT-15b.json", new()
        {
            ["volume"] = moments!.Volume,
            ["centre x"] = moments.Centre.X,
            ["centre y"] = moments.Centre.Y,
            ["centre z"] = moments.Centre.Z,
            ["xx about the centre"] = moments.Inertia.XX,
            ["yy about the centre"] = moments.Inertia.YY,
            ["zz about the centre"] = moments.Inertia.ZZ,
            ["xy about the centre"] = moments.Inertia.XY,
            ["xz about the centre"] = moments.Inertia.XZ,
            ["yz about the centre"] = moments.Inertia.YZ,
        });

        await Refused(Bracket()[9..], "The edge from (0, 0, 0) to (0, 4, 4) is in one triangle only: the mesh has a hole");
    }

    // Each of these files closes, and its sums give a number. The number is false: a volume counts two times, or it is taken away from nothing.
    [NativeManifoldFact]
    public async Task A_Closed_Mesh_That_Is_Not_One_Solid_Gives_Its_Reason()
    {
        var shells = "share a volume, or a shell is turned inside out";
        await Refused([.. Cube(0, 10), .. Cube(5, 15)], shells);
        await Refused([.. Cube(0, 10), .. TurnedOver(Cube(20, 25))], shells);
        await Refused([.. Cube(0, 10), .. TurnedOver(Cube(8, 13))], shells);
        await Refused([.. Cube(0, 20), .. TurnedOver(Cube(2, 8)), .. TurnedOver(Cube(4, 10))], shells);
        var folds = "crosses itself or folds on itself";
        // Six triangles, each edge in two of them. The sums give a volume of 1/3 and an inertia below 0.
        await Refused([4, 2, 3, 0, 2, 0, 1, 2, 0, 0, 2, 0, 0, 0, 2, 1, 2, 0, 0, 0, 2, 4, 2, 3, 1, 2, 0, 0, 2, 0, 4, 2, 3, 4, 0, 4, 0, 0, 2, 0, 2, 0, 4, 0, 4, 4, 2, 3, 0, 0, 2, 4, 0, 4], folds);
        await Refused(Prism((0, 0), (20, 0), (20, 10), (5, -5), (0, 10)), folds);
        await Refused([.. Cube(-30, 50), .. TurnedOver(Prism((0, 0), (20, 0), (20, 10), (5, -5), (0, 10)))], folds);
        // Two walls cross at a corner of each one, so four walls have this edge.
        await Refused(Prism((25, 10), (20, 0), (10, 10), (0, 20), (0, 0), (10, 10), (20, 20)), "in more than two triangles");
        // The top and the bottom of an L fold in their planes when the fan starts at this corner.
        await Refused(Prism((20, 0), (20, 10), (10, 10), (10, 30), (0, 30), (0, 0)), folds);
        await Refused([.. Cube(0, 10), .. TurnedOver(Cube(20, 30))], "their volumes cancel");
        await Refused(Cube(0, 10)[..^9], "in one triangle only");
        await Refused([.. Cube(0, 10), 0, 0, 0, 0, 0, 0, 10, 10, 0], "The triangle 12 has no area");
        await Refused([.. Cube(0, 10)[9..], .. TurnedOver(Cube(0, 10)[..9])], "in more than two triangles, or a triangle beside it is turned over");
        await Refused([.. Enumerable.Repeat(Cube(0, 10), 3334).SelectMany(cube => cube)], "40008 pieces", DiagnosticCodes.CheckWorkLimit);
    }

    // The first triangle has the corners (0, 0, 0), (4, 0, 0) and (0, 4, 0). The two take each order of their corners, each place in the shell and each axis.
    [Theory]
    [InlineData(true, 1, 1, -1, 1, 1, 1, 2, 2, 1)] // It goes through the inside.
    [InlineData(true, 1, 1, 0, 2, 1, 0, 1, 1, 3)] // An edge lies inside.
    [InlineData(true, 0, 0, 0, 1, 1, -1, 2, 2, 1)] // It goes through the inside from a common corner.
    [InlineData(true, 1, 0, 0, 2, 0, 0, 1, 0, 3)] // An edge lies on a part of an edge.
    [InlineData(true, 0, 0, 0, 4, 0, 0, 1, 1, 0)] // They fold on their common edge.
    [InlineData(true, 1, 1, 0, 2, 1, 0, 1, 2, 0)]
    [InlineData(true, 0, 0, 0, 4, 0, 0, 0, 4, 0)]
    [InlineData(false, 0, 0, 0, 4, 0, 0, 0, 0, 4)] // The common edge of two planes, then of one plane.
    [InlineData(false, 0, 0, 0, 4, 0, 0, 0, -4, 0)]
    [InlineData(false, 1, 1, 0, 1, 1, 3, 2, 1, 3)] // A corner touches the inside.
    [InlineData(false, 0, 0, 0, -4, 0, 0, 0, -4, 0)] // One common corner.
    [InlineData(false, 4, 4, 0, 4, 1, 0, 1, 4, 0)] // Beside the long edge, in the plane, then through the plane.
    [InlineData(false, 3, 3, -1, 3, 3, 1, 4, 4, 1)]
    public void Two_Triangles_Of_A_Shell_Meet_At_Points_And_Along_Their_Common_Edge_Only(bool refused, params int[] second)
    {
        int[][] orders = [[0, 1, 2], [1, 2, 0], [2, 0, 1], [0, 2, 1], [2, 1, 0], [1, 0, 2]];
        int[] first = [0, 0, 0, 4, 0, 0, 0, 4, 0];
        for (var axis = 0; axis < 3; axis++)
        {
            Vector3R[] Triangle(int[] numbers, int[] order) => [.. order.Select(i => new Vector3R(numbers[3 * i + axis], numbers[3 * i + (axis + 1) % 3], numbers[3 * i + (axis + 2) % 3]))];
            foreach (var (p, q) in orders.SelectMany(p => orders.Select(q => (Triangle(first, p), Triangle(second, q)))))
            {
                Assert.Equal(refused, MeshSolidCheck.Contacts(MeshSolidCheck.Trees([[p, q]]), new(100), default) is not null);
                Assert.Equal(refused, MeshSolidCheck.Contacts(MeshSolidCheck.Trees([[q, p]]), new(100), default) is not null);
            }
        }
    }

    // Twelve triangles apart, in three leaves or more of the tree, and one more that crosses one of them.
    [Fact]
    public void The_Search_Finds_One_Crossing_Among_The_Triangles_And_Stops_At_Its_Limit()
    {
        static IReadOnlyList<Vector3R> Triangle(int place, int height) => [new(10 * place, 0, 0), new(10 * place + 4, 0, height), new(10 * place, 4, height)];
        static ErrorDetail? Contacts(long limit, CancellationToken ct, params IReadOnlyList<Vector3R>[][] shells) => MeshSolidCheck.Contacts(MeshSolidCheck.Trees(shells), new(limit), ct);
        var apart = Enumerable.Range(0, 12).Select(place => Triangle(place, 0)).ToArray();
        Assert.Null(Contacts(1000, default, apart, apart));
        for (var place = 0; place < 12; place++)
        {
            IReadOnlyList<Vector3R> crossing = [new(10 * place + 1, 1, -1), new(10 * place + 1, 1, 1), new(10 * place + 2, 2, 1)];
            for (var at = 0; at <= 12; at++)
                Assert.Equal(DiagnosticCodes.MeshUnsupported, Contacts(1000, default, apart, [.. apart[..at], crossing, .. apart[at..]])?.Code);
        }

        var tests = new NearestPoints.WorkCount(1000);
        Assert.Null(MeshSolidCheck.Contacts(MeshSolidCheck.Trees([apart]), tests, default));
        // Ten pairs of boxes, and 3 x 3 pairs of triangles in each of the 4 leaves.
        Assert.Equal(46, tests.Used);
        Assert.Equal(DiagnosticCodes.CheckWorkLimit, Contacts(5, default, apart)?.Code);
        Assert.Throws<OperationCanceledException>(() => Contacts(1000, new CancellationToken(true), apart));
    }

    // Two cubes that overlap need the exact intersection, and a cube in another one needs one point. Each has its limit.
    [Fact]
    public void The_Comparison_Of_The_Shells_Stops_At_Its_Limits()
    {
        static ErrorDetail? Volumes(float[] floats, long tests, long cuts, CancellationToken ct = default)
        {
            var mesh = new Tessellation([.. floats.Select(number => (double)number)], [.. Enumerable.Range(0, floats.Length / 3).Select(i => (uint)i)]);
            var record = new BodyRecord(new BodyHandle(Guid.NewGuid()), "Mesh", null);
            var (body, _) = CheckInterferenceQueryHandler.Resolve(new(record.Handle.Id, record, null, mesh, floats.Length / 9));
            var shells = body!.Shells.Concat(body.Voids).Select(shell => shell.Solid.Polygons.Select(polygon => polygon.Vertices).ToArray()).ToArray();
            return MeshSolidCheck.Volumes(body, MeshSolidCheck.Trees(shells), new(tests), new(cuts), ct);
        }

        float[] overlap = [.. Cube(0, 10), .. Cube(5, 15)], hollow = [.. Cube(0, 10), .. TurnedOver(Cube(3, 7))];
        Assert.Equal(DiagnosticCodes.MeshUnsupported, Volumes(overlap, 1000, 1000)?.Code);
        Assert.Equal(DiagnosticCodes.CheckWorkLimit, Volumes(overlap, 1000, 0)?.Code);
        Assert.Null(Volumes(hollow, 1000, 0));
        Assert.Equal(DiagnosticCodes.CheckWorkLimit, Volumes(hollow, 10, 1000)?.Code);
        Assert.Throws<OperationCanceledException>(() => Volumes(overlap, 1000, 1000, new CancellationToken(true)));
    }

    // Two cubes apart: 2 (1000 x 200 / 12 + 1000 x 200) about an axis, and -2 x 1000 x 10 x 10 at the side. A cube of 30 with a hollow of 20 and a cube
    // of 10 in it: (30^5 - 20^5 + 10^5) / 6 about an axis. An L has its inertia from its two boxes.
    [NativeManifoldFact]
    public async Task A_Mesh_Of_Some_Shells_Or_With_A_Corner_That_Goes_In_Has_Its_Inertia()
    {
        var apart = (await Imported([.. Cube(0, 10), .. Cube(20, 30)])).Moments;
        Assert.Equal(new(2000, new(15, 15, 15), new(1300000.0 / 3, 1300000.0 / 3, 1300000.0 / 3, -200000, -200000, -200000)), apart);
        var hollow = (await Imported([.. Cube(-15, 15), .. TurnedOver(Cube(-10, 10)), .. Cube(-5, 5)])).Moments;
        Assert.Equal(new(20000, default, new(21200000.0 / 6, 21200000.0 / 6, 21200000.0 / 6, 0, 0, 0)), hollow);
        // A file can write 0 as -0.
        var cube = Cube(0, 10);
        Assert.Equal((await Imported(cube)).Moments, (await Imported([.. cube[..9].Select(number => number == 0 ? -0f : number), .. cube[9..]])).Moments);
        // Each triangle of the hollow cube turned over: the file has its inside outside, and the sums have the other sign.
        Assert.Equal(hollow, (await Imported(TurnedOver([.. Cube(-15, 15), .. TurnedOver(Cube(-10, 10)), .. Cube(-5, 5)]))).Moments);

        var bend = (await Imported(Prism((0, 0), (20, 0), (20, 10), (10, 10), (10, 30), (0, 30)))).Moments!.WithMass(4);
        var parts = ShapeMoments.Of(Box(20, 10, 10).Translate(new(10, 5, 5))).WithMass(2) + ShapeMoments.Of(Box(10, 20, 10).Translate(new(5, 20, 5))).WithMass(2);
        Same(parts, bend);
    }

    // A placement turns and moves the body, and the numbers stay those of the shape, with the same bits.
    [NativeManifoldFact]
    public async Task A_Placed_Body_Has_The_Numbers_Of_Its_Shape()
    {
        Command Placed(Guid body) => new PlaceBodyCommand { BodyId = body, Dx = 7, Dy = -3, Dz = 0.1, Qw = 0.8, Qx = 0.1, Qy = 0.5, Qz = 0.3 };
        var bend = Prism((0, 0), (20, 0), (20, 10), (10, 10), (10, 30), (0, 30));
        Assert.Equal((await Imported(bend)).Moments, (await Imported(bend, Placed)).Moments);
        var create = new CreateBoxCommand { SizeX = 10, SizeY = 20, SizeZ = 40 };
        var box = new ShapeMoments(8000, default, new(4000000.0 / 3, 3400000.0 / 3, 1000000.0 / 3, 0, 0, 0));
        Assert.Equal((box, null), await InProject(null, create, Placed(create.CommandId)));
    }

    // The facets of a cylinder make a prism of 64 sides: n r^2 h sin(2 pi / n) / 2, and m r^2 (1 - 2 sin^2(pi / n) / 3) / 2 about its axis.
    [NativeManifoldFact]
    public async Task A_Round_Body_Counts_As_Its_Facets()
    {
        var moments = (await InProject(null, new CreateCylinderCommand { Radius = 5, Height = 20 })).Moments!;
        var volume = 32 * 25 * 20 * Math.Sin(Math.PI / 32);
        Assert.Equal(volume, moments.Volume, 1e-9);
        Assert.Equal(volume * 25 * (1 - 2 * Math.Pow(Math.Sin(Math.PI / 64), 2) / 3) / 2, moments.Inertia.ZZ, 1e-8);
    }

    // For the legs a, b and c: V = abc / 6, the centre at a quarter of each leg, 3 V (b^2 + c^2) / 80 about an axis, and V a b / 80 at the side.
    // The numbers are whole, and the same shape a thousand kilometres away gives the same ones.
    [Fact]
    public void A_Tetrahedron_Has_Its_Exact_Numbers_Near_The_Origin_And_Far_From_It()
    {
        var inertia = new SymmetricMatrix(6528, 5568, 2496, 384, 640, 960);
        Assert.Equal(new(320, new(2, 3, 5), inertia), ShapeMoments.Of(Tetrahedron()));
        Assert.Equal(new(320, new(1e9 + 2, 3 - 1e9, 5.1), inertia), ShapeMoments.Of(Tetrahedron().Translate(Vector3R.FromDoubles(1e9, -1e9, 0.1))));
    }

    // The kernel turns and moves the shape with exact numbers, and the module turns and moves its mass. The turn is a 3-4-5 triangle about z.
    [Fact]
    public void A_Mass_That_Moves_Is_The_Mass_Of_The_Shape_That_Moved()
    {
        Rational cosine = new(3, 5), sine = new(4, 5);
        var moved = Tetrahedron().Rotate(new(cosine, sine, 0), new(-sine, cosine, 0), new(0, 0, 1)).Rotate(new(1, 0, 0), new(0, cosine, sine), new(0, -sine, cosine)).Translate(new(100, -200, 300));
        var (whole, half) = (Math.Sqrt(0.8), Math.Sqrt(0.2));
        var turn = new UnitQuaternion(whole, half, 0, 0) * new UnitQuaternion(whole, 0, 0, half);
        Same(ShapeMoments.Of(moved).WithMass(2), ShapeMoments.Of(Tetrahedron()).WithMass(2).MovedBy(turn, new(0.1, -0.2, 0.3)));
    }

    // m (b^2 + c^2) / 3 about an edge of a box, and -m a b / 4 at the side.
    [Fact]
    public void A_Box_About_Its_Corner_Has_Its_Known_Inertia()
    {
        var box = new BodyMass(6, new(1, 2, 3), new(6 * (16 + 36) / 12.0, 6 * (4 + 36) / 12.0, 6 * (4 + 16) / 12.0, 0, 0, 0));
        Assert.Equal(new(104, 80, 40, -12, -18, -36), box.InertiaAbout(new(0, 0, 0)));
        Assert.Equal(box.Inertia, box.InertiaAbout(box.Centre));
    }

    [Fact]
    public void Two_Parts_Of_A_Box_Have_Together_The_Mass_Of_The_Box()
    {
        var left = ShapeMoments.Of(Box(30, 60, 40).Translate(new(-35, 0, 0))).WithMass(0.3);
        var right = ShapeMoments.Of(Box(70, 60, 40).Translate(new(15, 0, 0))).WithMass(0.7);
        var whole = ShapeMoments.Of(Box(100, 60, 40)).WithMass(1);
        Same(whole, left + right);
        Same(whole, right + left);
        var (turn, move) = (UnitQuaternion.About(new(1, 2, 3), 1), new Vector3D(0.4, 0.5, -0.6));
        Same(whole.MovedBy(turn, move), left.MovedBy(turn, move) + right.MovedBy(turn, move));
    }

    // The low side of a mass can be 0 (a filling that is not known).
    [Fact]
    public void A_Mass_Of_0_Adds_Nothing_And_A_Mass_That_Is_No_Mass_Is_Refused()
    {
        var shape = ShapeMoments.Of(Tetrahedron());
        var (none, some) = (shape.WithMass(0), ShapeMoments.Of(Box(1, 2, 3)).WithMass(5));
        Assert.Equal(new(0, new(0.002, 0.003, 0.005), default), none);
        Same(some, none + some);
        Same(some, some + none);
        Assert.Equal(none, none + none);
        foreach (var wrong in new[] { -1e-9, double.NaN, double.PositiveInfinity })
            Assert.Throws<ArgumentOutOfRangeException>(() => shape.WithMass(wrong));
    }

    [Fact]
    public void A_Cancel_Stops_The_Sums() =>
        Assert.Throws<OperationCanceledException>(() => ShapeMoments.Of(Tetrahedron(), new CancellationToken(true)));

    // The same bits on each system: the pipeline runs this test on three of them, and its macOS is arm64 (ADR-0801 item 1).
    [Fact]
    public void The_Inertias_Have_The_Same_Bits_On_Each_System()
    {
        var floats = Bracket();
        var corners = Enumerable.Range(0, floats.Length / 3).Select(i => Vector3R.FromDoubles(floats[3 * i], floats[3 * i + 1], floats[3 * i + 2])).ToList();
        var bracket = ShapeMoments.Of(KernelSolid.Mesh(Guid.NewGuid(), "mesh", corners, [.. Enumerable.Range(0, corners.Count)]));
        var parts = new[] { bracket, ShapeMoments.Of(Tetrahedron()), ShapeMoments.Of(Box(1, 2, 3)) };
        var results = new List<double> { bracket.Volume };
        BodyMass whole = default;
        for (var i = 1; i <= 60; i++)
        {
            whole += parts[i % 3].WithMass(0.013 * i).MovedBy(UnitQuaternion.About(new(i, 3.3, 0.1 * i - 2), 0.37 * i), new(0.1 * i, 1.7, -2.3 / i));
            var (centre, inertia) = (whole.Centre, whole.Inertia);
            results.AddRange([whole.Mass, centre.X, centre.Y, centre.Z, inertia.XX, inertia.YY, inertia.ZZ, inertia.XY, inertia.XZ, inertia.YZ]);
        }
        var hash = Convert.ToHexString(SHA256.HashData(results.SelectMany(BitConverter.GetBytes).ToArray()));
        Assert.True(hash == "49D2A0FA4BB296680D56ABED851FA15E4EB870D2C118EEB42E687A352C157384", $"The results changed: {hash}");
    }
}
