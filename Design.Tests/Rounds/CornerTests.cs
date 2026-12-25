using System.Text.Json.Nodes;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Export;
using Design.Core.Features;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Core.ShapeSteps;
using Design.Kernel;
using Design.Geometry.Manifold;
using Design.Tests.Export;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;
using static Design.Tests.Rounds.EdgeCases;
using Point = (double X, double Y, double Z);

namespace Design.Tests.Rounds;

// TASK-0668 (row B3.3, ADR-0304 item 10): the rounds of one step that meet at a corner of the body: two on a mitre, and three on an eighth of a
// ball. The numbers come from Design.Tests/Rounds/Cases/corners.json.
public sealed class CornerTests
{
    private const string AllEdges = "+x/+z -x/+z +y/+z -y/+z +x/+y +x/-y -x/+y -x/-y +x/-z -x/-z +y/-z -y/-z";

    private static Task<Guid> Rounded(PlantedObjects objects, Guid body, string edges, double radius)
        => objects.Made(new RoundEdgesCommand { BodyId = body, Edges = edges, Radius = radius });

    // "+x/+z +y/+z" as the command takes it.
    private static string Text(Guid box, string edges) => string.Join('|', edges.Split(' ').Select(edge => string.Join(',', edge.Split('/').Select(face => Face(box, face)))));

    private static Task<KernelSolid> Solid(DocumentSession session, Guid body)
        => session.Read((document, _) => KernelProjection.Of(SectionView.Live(document), body).Solid!);

    private static async Task Meets(DocumentSession session, Guid body, JsonNode expected)
    {
        var facets = await Volume(session, body);
        if (expected["volumeFacets"] is { } exact)
            Assert.Equal((double)exact, facets, Tolerance);
        else
            Assert.InRange(facets, (double)expected["volumeInterval"]![0]!, (double)expected["volumeInterval"]![1]!);
        var mass = (await session.Query<MassProperties>(new GetMassPropertiesQuery { BodyId = body })).Result!;
        Assert.False(mass.Facets);
        Assert.Equal((double)expected["volumeTrue"]!, mass.Volume, Tolerance);
    }

    // RND-21 to 24, 26 and 27: the volumes and the faces.
    [NativeManifoldTheory]
    [InlineData("RND-21", 100, 60, 30)]
    [InlineData("RND-22", 100, 60, 30)]
    [InlineData("RND-23", 100, 60, 30)]
    [InlineData("RND-24", 100, 60, 30)]
    [InlineData("RND-26", 100, 60, 30)]
    [InlineData("RND-27", 40, 30, 20)]
    public async Task The_Corners_Have_The_Numbers_Of_The_Case(string id, double x, double y, double z)
    {
        using var objects = new PlantedObjects();
        var (step, expected) = (Case(id)["steps"]![0]!, Case(id)["expected"]!);
        var box = await objects.Made(new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z });

        var body = await Rounded(objects, box, Edges(box, step["edges"]!), (double)step["radius"]!);

        await Meets(objects.Session, body, expected);
        var faces = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = body })).Faces;
        // RND-27 gives no faces. It is the whole box of RND-24 with other sizes.
        expected = expected["faces"] is null ? Case("RND-24")["expected"]! : expected;
        var (flat, cylinders, balls) = ((int)expected["faces"]!["flat"]!, (int)expected["faces"]!["cylinder"]!, (int?)expected["faces"]!["ball"] ?? 0);
        Assert.Equal((flat, cylinders + balls), (faces.Count(face => face.Normal is not null), faces.Count(face => face.Normal is null && face.Reference.Element == "round")));
    }

    // The file has one true surface for each curved face, and one curve for the two faces of each of its edges.
    [NativeManifoldTheory]
    [InlineData("+y/+z +x/+z", 2, 0, 1)]
    [InlineData("+x/+z -x/+z +y/+z -y/+z", 4, 0, 4)]
    [InlineData("+x/+z -x/+z +y/+z -y/+z +x/+y +x/-y -x/+y -x/-y", 8, 4, 0)]
    [InlineData("+x/-z +y/-z +x/+y -x/-z -y/-z -x/-y", 6, 2, 2)]
    public async Task The_File_Has_The_True_Surfaces(string edges, int cylinders, int balls, int mitres)
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        await Rounded(objects, box, Text(box, edges), 3);

        var file = await Written(objects.Session);

        Assert.Equal((6, cylinders, balls, mitres), (file.Count("PLANE"), file.Count("CYLINDRICAL_SURFACE"), file.Count("SPHERICAL_SURFACE"), file.Count("ELLIPSE")));
        Closed(file, 3);
    }

    // RND-28: the twelve rounds and the eight balls follow a new size.
    [NativeManifoldFact]
    public async Task The_Balls_Follow_A_New_Size()
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        var body = await Rounded(objects, box, Text(box, AllEdges), 3);

        await Applied(objects.Session, new SetBoxSizeCommand { BoxId = box, SizeX = 140, SizeY = 60, SizeZ = 30 });

        await Meets(objects.Session, body, Case("RND-28")["expected"]!);
    }

    // A file that holds a ball opens with the ball: the step makes the cut again.
    [NativeManifoldFact]
    public async Task A_Ball_Comes_Back_From_A_File()
    {
        var path = Path.Combine(Path.GetTempPath(), "3de-tests-" + Guid.NewGuid().ToString("N") + DocumentFile.Extension);
        try
        {
            using var backend = new ManifoldGeometryBackend();
            var session = new DocumentSession(DesignHosting.CreateDefault(backend));
            DocumentFile.Create(session, path);
            var (box, body) = (Guid.NewGuid(), Guid.NewGuid());
            await Applied(session, new CreateBoxCommand { CommandId = box, SizeX = 100, SizeY = 60, SizeZ = 30 });
            await Applied(session, new RoundEdgesCommand { CommandId = body, BodyId = box, Edges = Text(box, "+x/+y +y/+z +x/+z"), Radius = 3 });
            session.Close();

            using var second = new ManifoldGeometryBackend();
            var opened = new DocumentSession(DesignHosting.CreateDefault(second));
            Assert.Empty(await DocumentFile.Open(opened, path));
            await Meets(opened, body, Case("RND-22")["expected"]!);
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }

    // The ball that the kernel puts in place is the ball of the boolean, digit for digit, and the order of the edges changes no name.
    [NativeManifoldFact]
    public async Task The_Ball_In_Place_Is_The_Ball_Of_The_Boolean()
    {
        using var objects = new PlantedObjects();
        var box = await objects.Made(new CreateBoxCommand { SizeX = 10, SizeY = 9, SizeZ = 8 });
        var solid = await Solid(objects.Session, box);
        var (section, feature) = (new RoundSection(2.1), Guid.NewGuid());
        IReadOnlyList<SquareEdge> Found(string edges) => EdgeCut.Edges(Text(box, edges), section, solid, null).Edges!;
        var edges = Found("+x/+y +y/+z +x/+z");
        var three = edges.Aggregate(solid, (all, edge) => PlanarBoolean.Subtract(all, edge.Tool(feature, section))!);
        var corner = Assert.Single(BallCorner.Of(edges));

        var (placed, cut) = (corner.Closed(three, feature, section)!, EdgeCut.Ball(three, feature, corner, section)!);

        Assert.Equal(cut.Volume(), placed.Volume());
        var (a, b) = (Brep.Of(placed), Brep.Of(cut));
        Assert.True(a.Valid && b.Valid);
        Assert.Equal(b.Vertices.ToHashSet(), a.Vertices.ToHashSet());
        Assert.Equal((b.Faces.Count, b.Edges.Count), (a.Faces.Count, a.Edges.Count));
        Assert.Equal(corner.Item, Assert.Single(BallCorner.Of(Found("+x/+z +x/+y +y/+z"))).Item);
        Assert.NotEqual(corner.Item, Assert.Single(BallCorner.Of(Found("-x/+z -x/+y +y/+z"))).Item);
    }

    // The faces of a turned sketch are not exact numbers, so a boolean closes the ball. The volume is the true one, and no sliver makes a new face.
    [NativeManifoldFact]
    public async Task A_Turned_Body_Takes_A_Ball()
    {
        using var objects = new PlantedObjects();
        var (c, s) = (0.8660254037844386, 0.5);
        var (body, sides) = await Extruded(objects, [(0, 0), (40 * c, 40 * s), ((40 * c) - (20 * s), (40 * s) + (20 * c)), (-20 * s, 20 * c)], 7.3, -1);
        string Side(int k) => Face(body, "side", sides[k]);
        var rounded = await Rounded(objects, body, $"{Side(0)},{Side(1)}|{Side(0)},{Face(body, "end")}|{Side(1)},{Face(body, "end")}", 1.5);

        await Volume(objects.Session, rounded);
        var mass = await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = rounded });
        Assert.False(mass.Facets);
        Assert.Equal(5840 - ((1 - (Math.PI / 4)) * 2.25 * (40 + 20 + 7.3 - 4.5)) - ((1 - (Math.PI / 6)) * 3.375), mass.Volume, 1e-6);
        var faces = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = rounded })).Faces;
        Assert.Equal((6, 4), (faces.Count(face => face.Normal is not null), faces.Count(face => face.Normal is null)));
        Closed(await Written(objects.Session), 1.5);
    }

    // The planes of a turned sketch have a rounding, so the cuts at a corner leave vertices that are one point of a double. The file joins them.
    [NativeManifoldTheory]
    [InlineData(30, 2, false, 2, 1, 0)]
    [InlineData(60, 3, false, 3, 0, 1)]
    [InlineData(120, 2, true, 0, 0, 0)]
    public async Task A_Corner_At_A_General_Angle_Goes_To_The_File(double degrees, int edges, bool chamfer, int cylinders, int ellipses, int balls)
    {
        using var objects = new PlantedObjects();
        var (c, s) = (Math.Cos(degrees * Math.PI / 180), Math.Sin(degrees * Math.PI / 180));
        var (body, sides) = await Extruded(objects, [(0, 0), (12 * c, 12 * s), ((12 * c) - (9 * s), (12 * s) + (9 * c)), (-9 * s, 9 * c)], 7, -1);
        string[] all = [$"{Face(body, "side", sides[0])},{Face(body, "end")}", $"{Face(body, "side", sides[1])},{Face(body, "end")}", $"{Face(body, "side", sides[0])},{Face(body, "side", sides[1])}"];
        var chosen = string.Join('|', all.Take(edges));
        await (chamfer ? objects.Made(new ChamferEdgesCommand { BodyId = body, Edges = chosen, Size = 2 }) : Rounded(objects, body, chosen, 2));

        var file = await Written(objects.Session);
        Closed(file, 2);
        var points = file.Of("VERTEX_POINT").Select(file.Vertex).ToList();
        Assert.All(points.SelectMany((p, i) => points.Skip(i + 1).Select(q => Length(Less(p, q)))), length => Assert.True(length > 1e-9));
        Assert.Equal((cylinders, ellipses, balls), (file.Count("CYLINDRICAL_SURFACE"), file.Count("ELLIPSE"), file.Count("SPHERICAL_SURFACE")));
    }

    // The file has one curve for the two faces of a side. A slot cuts one of two mitred rounds in two parts, which stay planes, so the other round
    // stays planes too: with an ellipse on one side only, the shell is open.
    [NativeManifoldFact]
    public async Task A_Round_Beside_A_Cut_Round_Stays_Planes_In_The_File()
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        var body = await Rounded(objects, box, Text(box, "+x/+z +y/+z"), 3);
        await objects.Cut(body, await objects.Block(40, 60, -5, 5, 5, 20));

        var file = await Written(objects.Session);

        Closed(file, 3);
        Assert.Equal((0, 0), (file.Count("ELLIPSE"), file.Count("CYLINDRICAL_SURFACE")));
    }

    // The ball takes more than the three cylinders together: a hollow between them has room for each round alone, and none for the ball. The point of
    // this hollow nearest to the corner is 4.6 from each face; the ball of 12 comes to 12 (1 - 1 / √3) = 5.07, the three cylinders to 3.51.
    [NativeManifoldTheory]
    [InlineData(4.6, "+x/+y +y/+z +x/+z", DiagnosticCodes.EdgeNoRoom)]
    [InlineData(4.6, "+x/+y +y/+z", null)]
    [InlineData(5.4, "+x/+y +y/+z +x/+z", null)]
    public async Task A_Hollow_Under_The_Ball_Is_Refused(double depth, string edges, string? code)
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        var hollow = await objects.Cut(box, await objects.Block(49 - depth, 50 - depth, 29 - depth, 30 - depth, 14 - depth, 15 - depth));

        var result = await objects.Session.Apply(new RoundEdgesCommand { BodyId = hollow, Edges = Text(box, edges), Radius = 12 });

        Assert.Equal((code is null ? CommandStatus.Applied : CommandStatus.Rejected, code), (result.Status, result.Error?.Code));
        if (code is not null)
            Assert.Contains("the ball of 12 mm at the corner", result.Error!.Message, StringComparison.Ordinal);
    }

    // The ball needs a capability that a cut without a corner does not need.
    [NativeManifoldFact]
    public async Task A_Backend_With_No_Mesh_Solid_Refuses_The_Ball_Only()
    {
        using var inner = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(new NoMeshBackend(inner)));
        var box = Guid.NewGuid();
        await Applied(session, new CreateBoxCommand { CommandId = box, SizeX = 100, SizeY = 60, SizeZ = 30 });

        var ball = await session.Apply(new RoundEdgesCommand { BodyId = box, Edges = Text(box, "+x/+y +y/+z +x/+z"), Radius = 3 });

        Assert.Equal((CommandStatus.Rejected, DiagnosticCodes.GeomCapMissing), (ball.Status, ball.Error?.Code));
        Assert.Contains("ISolidMeshOps", ball.Error!.Message, StringComparison.Ordinal);
        await Applied(session, new RoundEdgesCommand { BodyId = box, Edges = Text(box, "+x/+y +y/+z"), Radius = 3 });
    }

    private sealed class NoMeshBackend(ManifoldGeometryBackend inner) : IGeometryBackend
    {
        public BackendCapabilities Capabilities => inner.Capabilities;

        public BackendIdentity Identity => inner.Identity;

        public T? TryGet<T>() where T : class => typeof(T) == typeof(ISolidMeshOps) ? null : inner.TryGet<T>();

        public void Release(BodyHandle handle) => inner.Release(handle);
    }

    // A judge with random boxes, edges and radii. It has its own law of the shape: a point stays when it is inside the circle at each rounded edge,
    // and inside the ball at a corner of three. It adds columns of the matter, so it uses no formula of the engine.
    [NativeManifoldFact]
    public async Task The_True_Volume_And_Centre_Agree_With_A_Sum_Of_Columns()
    {
        var random = new Random(33);
        using var objects = new PlantedObjects();
        var names = AllEdges.Split(' ');
        for (var n = 0; n < 4; n++)
        {
            double[] size = [random.Next(8, 20), random.Next(8, 20), random.Next(8, 20)];
            var radius = random.Next(4, 28) / 8.0;
            var chosen = names.Where(_ => random.Next(12) < 3 + (2 * n)).DefaultIfEmpty(names[n]).ToArray();
            var box = await objects.Made(new CreateBoxCommand { SizeX = size[0], SizeY = size[1], SizeZ = size[2] });
            var mass = await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = await Rounded(objects, box, Text(box, string.Join(' ', chosen)), radius) });

            var (volume, centre) = Columns(size, radius, chosen);
            Assert.False(mass.Facets);
            Assert.Equal(volume, mass.Volume, 2e-3);
            Assert.Equal(centre.X, mass.Centre.X, 1e-4);
            Assert.Equal(centre.Y, mass.Centre.Y, 1e-4);
            Assert.Equal(centre.Z, mass.Centre.Z, 1e-4);
        }
    }

    // The matter of a box with rounded edges, in columns along z. Each column has one cut at each end, which the rounds at that end give. In and out
    // are the distances from the start of the round: 0 there, and the radius at the face. A round of an upright edge ends the row of columns.
    private static (double Volume, Point Centre) Columns(double[] size, double radius, string[] edges)
    {
        var set = edges.SelectMany(edge => new[] { edge, string.Join('/', edge.Split('/').Reverse()) }).ToHashSet();
        var (volume, mx, my, mz) = (0.0, 0.0, 0.0, 0.0);
        foreach (var (sideX, sideY) in new[] { ("+x", "+y"), ("+x", "-y"), ("-x", "+y"), ("-x", "-y") })
        {
            var upright = set.Contains($"{sideX}/{sideY}");
            foreach (var (inX, wide) in Cells(size[0], radius))
            {
                foreach (var (inY, deep) in Cells(size[1], upright ? Math.Sqrt((radius * radius) - (Math.Max(0, inX) * Math.Max(0, inX))) : radius))
                {
                    double Cut(string end)
                    {
                        double Depth(double x, double y) => radius - Math.Sqrt((radius * radius) - (Math.Max(0, x) * Math.Max(0, x)) - (Math.Max(0, y) * Math.Max(0, y)));
                        var (alongY, alongX) = (set.Contains($"{sideX}/{end}"), set.Contains($"{sideY}/{end}"));
                        return upright && alongX && alongY ? Depth(inX, inY) : Math.Max(alongY ? Depth(inX, 0) : 0, alongX ? Depth(0, inY) : 0);
                    }

                    var (low, high) = ((-size[2] / 2) + Cut("-z"), (size[2] / 2) - Cut("+z"));
                    var part = (high - low) * wide * deep;
                    var (x, y) = ((size[0] / 2) - radius + inX, (size[1] / 2) - radius + inY);
                    (volume, mx, my, mz) = (volume + part, mx + (part * (sideX[0] == '+' ? x : -x)), my + (part * (sideY[0] == '+' ? y : -y)), mz + (part * (high + low) / 2));
                }
            }
        }

        return (volume, (mx / volume, my / volume, mz / volume));

        // Cells from the start of the round to the limit, smaller near the limit, where the circle is steep, and one cell from the middle of the box.
        IEnumerable<(double At, double Size)> Cells(double length, double limit)
        {
            const int count = 320;
            double Border(int k) => limit * (1 - ((double)k * k / (count * count)));
            for (var k = 0; k < count; k++)
                yield return ((Border(k) + Border(k + 1)) / 2, Border(k) - Border(k + 1));
            var rest = (length / 2) - radius;
            yield return (-rest / 2, rest);
        }
    }

    // A judge of the room of the ball: a small random hollow near the corner. The distance from the centre of the ball to the nearest corner of the
    // hollow, counted for the faces that are nearer than the radius, says if the three rounds and the ball touch it.
    [Fact]
    public void Random_Hollows_Agree_With_The_Distance_From_The_Ball()
    {
        var random = new Random(8);
        var box = KernelSolid.Box(Guid.NewGuid(), Rational.FromDouble(40), Rational.FromDouble(40), Rational.FromDouble(40));
        var tags = box.Polygons.Select(piece => piece.Tag).Distinct().Where(tag => tag.Element[0] == '+').ToList();
        var names = new[] { (0, 1), (0, 2), (1, 2) }.Select(pair => new EdgeName(tags[pair.Item1], tags[pair.Item2])).ToList();
        var (accepted, refused) = (0, 0);
        for (var n = 0; n < 40; n++)
        {
            var radius = random.Next(24, 48) / 4.0;
            var low = Enumerable.Range(0, 3).Select(_ => random.Next(8, (int)(radius * 5)) / 8.0).ToArray();
            var hollow = KernelSolid.Box(Guid.NewGuid(), Rational.One, Rational.One, Rational.One).Translate(Vector3R.FromDoubles(19.5 - low[0], 19.5 - low[1], 19.5 - low[2]));
            var body = PlanarBoolean.Subtract(box, hollow)!;
            var section = new RoundSection(radius);
            var fault = SquareEdge.Fault(body, [.. names.Select(name => SquareEdge.Find(body, name).Edge!)], section, _ => null);

            var far = Math.Sqrt(low.Sum(depth => Math.Pow(Math.Max(0, radius - depth), 2)));
            Assert.True(fault is null ? far <= radius : far > radius * (1 - (2.0 / 64)), $"{radius}: {string.Join(' ', low)}, {far}: {fault}");
            Assert.True(fault is null or { Code: DiagnosticCodes.EdgeNoRoom });
            (accepted, refused) = fault is null ? (accepted + 1, refused) : (accepted, refused + (fault.Value.Message.Contains("ball", StringComparison.Ordinal) ? 1 : 0));
        }

        Assert.True(accepted >= 5 && refused >= 3, $"{accepted} accepted, {refused} refused for the ball.");
    }

    private static async Task<StepReader> Written(DocumentSession session)
    {
        var (content, error) = await session.ReadGeometry((document, _) => StepExport.Write(document));
        Assert.Null(error);
        return StepReader.Parse(content!);
    }

    // Each edge of the file has two faces, one in each direction. The loop of each face is closed, and it turns counter-clockwise around the outside
    // of the face. Each vertex of a curved face, and points of each curve between two curved faces, are on the true surface.
    private static void Closed(StepReader file, double radius)
    {
        var uses = file.Of("ORIENTED_EDGE").Select(use => file.Instances[use].Attributes).GroupBy(use => StepReader.Id(use[3])).ToList();
        Assert.Equal(file.Of("EDGE_CURVE"), uses.Select(edge => edge.Key).Order());
        Assert.All(uses, edge => Assert.Equal([".F.", ".T."], edge.Select(use => (string)use[4]).Order(StringComparer.Ordinal)));
        Assert.Equal(2, file.Count("VERTEX_POINT") - file.Count("EDGE_CURVE") + file.Count("ADVANCED_FACE"));
        foreach (var face in file.Of("ADVANCED_FACE"))
        {
            var ends = Assert.Single(file.Loops(face)).Uses.Select(file.Ends).ToList();
            Assert.All(ends.Zip(ends.Skip(1).Append(ends[0])), pair => Assert.Equal(pair.First.End, pair.Second.Start));
            var points = ends.Select(end => file.Vertex(end.Start)).ToList();
            var surface = file.Instances[StepReader.Id(file.Instances[face].Attributes[2])];
            var (origin, axis, _) = Frame(file, surface);
            var middle = Times(points.Aggregate(Sum), 1.0 / points.Count);
            var turn = points.Zip(points.Skip(1).Append(points[0])).Select(pair => Cross(Less(pair.First, middle), Less(pair.Second, middle))).Aggregate(Sum);
            if (surface.Name != "PLANE")
            {
                Assert.Equal(radius, StepReader.Real(surface.Attributes[2]));
                Assert.All(points, p => Assert.Equal(radius, From(surface.Name, origin, axis, p), 1e-9));
            }

            var outward = surface.Name == "PLANE" ? axis : surface.Name == "SPHERICAL_SURFACE" ? Less(middle, origin) : Radial(origin, axis, middle);
            Assert.True(Dot(turn, outward) * ((string)file.Instances[face].Attributes[3] == ".T." ? 1 : -1) > 0, $"The face {face} turns the wrong way.");
            foreach (var use in file.Loops(face)[0].Uses)
            {
                var curve = file.Instances[StepReader.Id(file.Instances[StepReader.Id(file.Instances[use].Attributes[3])].Attributes[3])];
                if (curve.Name is not ("CIRCLE" or "ELLIPSE"))
                    continue;
                var (centre, normal, x) = Frame(file, curve);
                var (y, a, b) = (Cross(normal, x), StepReader.Real(curve.Attributes[2]), StepReader.Real(curve.Attributes[^1]));
                foreach (var (c, s) in new[] { (1.0, 0.0), (0.6, 0.8), (-0.8, 0.6), (0.0, -1.0) })
                {
                    var p = Sum(centre, Sum(Times(x, a * c), Times(y, b * s)));
                    if (surface.Name == "PLANE")
                        Assert.Equal(0, Dot(Less(p, origin), axis), 1e-9);
                    else
                        Assert.Equal(radius, From(surface.Name, origin, axis, p), 1e-9);
                }

                Assert.All(new[] { file.Ends(use).Start, file.Ends(use).End }.Select(file.Vertex).Select(p => Less(p, centre)), p
                    => Assert.Equal(1, Math.Pow(Dot(p, x) / a, 2) + Math.Pow(Dot(p, y) / b, 2) + Math.Pow(Dot(p, normal), 2), 1e-9));
            }
        }
    }

    private static (Point Origin, Point Axis, Point X) Frame(StepReader file, StepReader.Instance placed)
    {
        var place = file.Instances[StepReader.Id(placed.Attributes[1])];
        return (file.Point(StepReader.Id(place.Attributes[1])), file.Point(StepReader.Id(place.Attributes[2])), file.Point(StepReader.Id(place.Attributes[3])));
    }

    private static double From(string surface, Point origin, Point axis, Point p) => surface == "SPHERICAL_SURFACE" ? Length(Less(p, origin)) : Length(Radial(origin, axis, p));

    private static Point Radial(Point origin, Point axis, Point p) => Less(Less(p, origin), Times(axis, Dot(Less(p, origin), axis)));

    private static Point Sum(Point a, Point b) => (a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    private static Point Less(Point a, Point b) => (a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    private static Point Times(Point a, double by) => (a.X * by, a.Y * by, a.Z * by);

    private static Point Cross(Point a, Point b) => ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));

    private static double Dot(Point a, Point b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

    private static double Length(Point a) => Math.Sqrt(Dot(a, a));
}
