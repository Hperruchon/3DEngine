using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using Design.Contracts;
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

    private static Task<(ShapeMoments? Moments, ErrorDetail? Error)> Imported(float[] floats)
    {
        var assets = new AssetBytes();
        return InProject(assets, new ImportStlCommand { Asset = assets.Add(Stl(floats)) });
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

        var open = await Imported(Bracket()[9..]);
        Assert.Null(open.Moments);
        Assert.Equal(DiagnosticCodes.MeshUnsupported, open.Error?.Code);
        Assert.Contains("is not calculated. The triangles of the mesh body", open.Error!.Message, StringComparison.Ordinal);
        Assert.Contains("do not close a solid", open.Error.Message, StringComparison.Ordinal);
    }

    // The volume that two shells share would count two times. Two shells apart are one body, and a shape with too many triangles stops before its sums.
    [NativeManifoldFact]
    public async Task Shells_That_Share_A_Volume_And_Too_Many_Triangles_Give_Their_Reason()
    {
        var crossing = await Imported([.. Cube(0, 10), .. Cube(5, 15)]);
        Assert.Null(crossing.Moments);
        Assert.Equal(DiagnosticCodes.MeshUnsupported, crossing.Error?.Code);
        Assert.Contains("share a volume", crossing.Error!.Message, StringComparison.Ordinal);

        var apart = (await Imported([.. Cube(0, 10), .. Cube(20, 30)])).Moments!;
        Assert.Equal((2000, new Vector3D(15, 15, 15)), (apart.Volume, apart.Centre));
        // Two cubes: 2 (1000 x 200 / 12 + 1000 x 200) about an axis, and -2 x 1000 x 10 x 10 at the side.
        Assert.Equal(new(1300000.0 / 3, 1300000.0 / 3, 1300000.0 / 3, -200000, -200000, -200000), apart.Inertia);

        var large = await Imported([.. Enumerable.Repeat(Cube(0, 10), 3334).SelectMany(cube => cube)]);
        Assert.Null(large.Moments);
        Assert.Equal(DiagnosticCodes.CheckWorkLimit, large.Error?.Code);
        Assert.Contains("40008 pieces", large.Error!.Message, StringComparison.Ordinal);
    }

    [NativeManifoldFact]
    public async Task A_Body_Of_The_Project_Has_Its_Inertia_At_Its_Place()
    {
        var create = new CreateBoxCommand { SizeX = 10, SizeY = 20, SizeZ = 40 };
        var (moments, _) = await InProject(null, create, new TranslateCommand { BodyId = create.CommandId, Dx = 1, Dy = -2, Dz = 0.5 });
        Assert.Equal(new(8000, new(1, -2, 0.5), new(4000000.0 / 3, 3400000.0 / 3, 1000000.0 / 3, 0, 0, 0)), moments);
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
