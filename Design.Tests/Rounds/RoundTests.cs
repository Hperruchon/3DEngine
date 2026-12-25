using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Fits;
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
using Design.Geometry.Manifold;
using Design.Kernel;
using Design.Tests.Export;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;
using static Design.Tests.Rounds.EdgeCases;

namespace Design.Tests.Rounds;

// ADR-0304 (row B3.2, TASK-0666): the round of an edge. The expected answers are Design.Tests/Rounds/Cases/. The volume with facets is read from
// the owned kernel and from the triangles of the backend, and the true volume from GetMassProperties.
public sealed class RoundTests
{
    private static Task<Guid> Rounded(PlantedObjects objects, Guid body, string edges, double radius)
        => objects.Made(new RoundEdgesCommand { BodyId = body, Edges = edges, Radius = radius });

    // The two volumes and the two centres of a body, against the numbers of a case.
    private static async Task Meets(DocumentSession session, Guid body, JsonNode expected)
    {
        Assert.Equal((double)expected["volumeFacets"]!, await Volume(session, body), Tolerance);
        var mass = (await session.Query<MassProperties>(new GetMassPropertiesQuery { BodyId = body })).Result!;
        Assert.False(mass.Facets);
        Assert.Equal((double)expected["volumeTrue"]!, mass.Volume, Tolerance);
        var facets = GetMassPropertiesQueryHandler.Of(await Solid(session, body));
        foreach (var (name, centre) in new[] { ("centreTrue", mass.Centre), ("centreFacets", facets.Centre) })
        {
            if (expected[name] is not JsonArray numbers)
                continue;
            Assert.Equal((double)numbers[0]!, centre.X, 1e-6);
            Assert.Equal((double)numbers[1]!, centre.Y, 1e-6);
            Assert.Equal((double)numbers[2]!, centre.Z, 1e-6);
        }
    }

    private static Task<KernelSolid> Solid(DocumentSession session, Guid body)
        => session.Read((document, _) => KernelProjection.Of(SectionView.Live(document), body).Solid!);

    // RND-11, 12, 14 and 16: the volumes, the centres and the faces.
    [NativeManifoldTheory]
    [InlineData("RND-11")]
    [InlineData("RND-12")]
    [InlineData("RND-14")]
    [InlineData("RND-16")]
    public async Task The_Round_Removes_The_Volume_Of_The_Case(string id)
    {
        using var objects = new PlantedObjects();
        var (step, expected) = (Case(id)["steps"]![0]!, Case(id)["expected"]!);
        var box = await Box(objects);

        var body = await Rounded(objects, box, Edges(box, step["edges"]!), (double)step["radius"]!);

        await Meets(objects.Session, body, expected);
        var faces = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = body })).Faces;
        var round = faces.Where(face => face.Reference.FeatureId == body && face.Reference.Element == "round" && face.Reference.ItemId is not null && face.Normal is null).ToList();
        Assert.Equal(step["edges"]!.AsArray().Count, round.Count);
        if (expected["faces"] is { } count)
            Assert.Equal(((int)count["flat"]!, (int)count["cylinder"]!), (faces.Count(face => face.Normal is not null), round.Count));
        if (expected["edgeToSurface"] is { } gap)
        {
            var points = (await Solid(objects.Session, body)).Polygons.Where(piece => piece.Tag.Element == "round").SelectMany(piece => piece.Vertices).Select(p => p.ToDoubles());
            Assert.Equal((double)gap, points.Min(p => Math.Sqrt(((50 - p.X) * (50 - p.X)) + ((30 - p.Y) * (30 - p.Y)))), 1e-6);
        }
    }

    // RND-13: the round follows a new size of the box, undo, redo, and a save with an open.
    [NativeManifoldFact]
    public async Task The_Round_Follows_A_New_Size_An_Undo_And_An_Open()
    {
        var expected = Case("RND-13")["expected"]!["afterEachStep"]!.AsArray();
        var path = Path.Combine(Path.GetTempPath(), "3de-tests-" + Guid.NewGuid().ToString("N") + DocumentFile.Extension);
        try
        {
            using var backend = new ManifoldGeometryBackend();
            var session = new DocumentSession(DesignHosting.CreateDefault(backend));
            DocumentFile.Create(session, path);
            var (box, body) = (Guid.NewGuid(), Guid.NewGuid());
            await Applied(session, new CreateBoxCommand { CommandId = box, SizeX = 100, SizeY = 60, SizeZ = 30 });
            await Applied(session, new RoundEdgesCommand { CommandId = body, BodyId = box, Edges = $"{Face(box, "+x")},{Face(box, "+y")}", Radius = 3 });
            await Meets(session, body, expected[0]!);
            var step = 1;
            foreach (var command in new Command[] { new SetBoxSizeCommand { BoxId = box, SizeX = 100, SizeY = 60, SizeZ = 45 }, new UndoCommand(), new RedoCommand() })
            {
                await Applied(session, command);
                await Meets(session, body, expected[step++]!);
            }

            var bodies = await session.Read((document, _) => document.Bodies.ToList());
            session.Close();
            using var second = new ManifoldGeometryBackend();
            var opened = new DocumentSession(DesignHosting.CreateDefault(second));
            Assert.Empty(await DocumentFile.Open(opened, path));
            Assert.Equal(bodies, await opened.Read((document, _) => document.Bodies.ToList()));
            await Meets(opened, body, expected[step]!);
            opened.Close();
            Assert.Equal(expected.Count, step + 1);
        }
        finally
        {
            File.Delete(path);
        }
    }

    // RND-15 and RND-64: the file holds one true cylinder with its radius and its axis, on the box and on a turned and moved body, with the round
    // first or last.
    [NativeManifoldTheory]
    [InlineData("RND-15", false)]
    [InlineData("RND-64", false)]
    [InlineData("RND-64", true)]
    public async Task The_Step_File_Holds_One_True_Cylinder(string id, bool first)
    {
        using var objects = new PlantedObjects();
        var (steps, expected) = (Case(id)["steps"]!.AsArray(), Case(id)["expected"]!);
        var box = await Box(objects);
        var body = box;
        foreach (var step in first ? steps.TakeLast(1).Concat(steps.SkipLast(1)) : steps)
        {
            body = await objects.Made((string)step!["command"]! switch
            {
                "Rotate" => new RotateCommand { BodyId = body, Qw = (double)step["qw"]!, Qx = (double)step["qx"]!, Qy = (double)step["qy"]!, Qz = (double)step["qz"]! },
                "Translate" => new TranslateCommand { BodyId = body, Dx = (double)step["by"]![0]!, Dy = (double)step["by"]![1]!, Dz = (double)step["by"]![2]! },
                _ => (Command)new RoundEdgesCommand { BodyId = body, Edges = Edges(box, step["edges"]!), Radius = (double)step["radius"]! },
            });
        }

        if (expected["volumeFacets"] is not null)
            await Meets(objects.Session, body, expected);
        var (content, error) = await objects.Session.ReadGeometry((document, _) => StepExport.Write(document));
        Assert.Null(error);
        var file = StepReader.Parse(content!);
        var numbers = expected["step"]!;
        var surface = file.Instances[Assert.Single(file.Of("CYLINDRICAL_SURFACE"))];
        Assert.Equal((double)numbers["radius"]!, StepReader.Real(surface.Attributes[2]));
        Assert.Equal((2, 6), (file.Count("CIRCLE"), file.Count("PLANE")));
        var place = file.Instances[StepReader.Id(surface.Attributes[1])];
        var (origin, axis) = (file.Point(StepReader.Id(place.Attributes[1])), file.Point(StepReader.Id(place.Attributes[2])));
        var direction = numbers["axisDirection"] is JsonArray d ? ((double)d[0]!, (double)d[1]!, (double)d[2]!) : (0, 0, 1);
        var point = numbers["axisPoint"]!.AsArray();
        var way = (X: origin.X - (double)point[0]!, Y: origin.Y - (double)point[1]!, Z: point.Count > 2 ? origin.Z - (double)point[2]! : 0);
        Assert.Equal(1, Math.Abs(Dot(axis, direction)), 1e-9);
        Assert.Equal(Dot(way, way), Dot(way, direction) * Dot(way, direction), 1e-6);
    }

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

    private static async Task Refused(PlantedObjects objects, Guid body, string edges, double radius, string code)
    {
        var before = await objects.Session.Read((document, _) => (document.Version, document.Bodies.Single(record => record.Handle.Id == body)));
        var result = await objects.Session.Apply(new RoundEdgesCommand { BodyId = body, Edges = edges, Radius = radius });
        Assert.Equal((CommandStatus.Rejected, code), (result.Status, result.Error?.Code));
        Assert.Equal(before, await objects.Session.Read((document, _) => (document.Version, document.Bodies.Single(record => record.Handle.Id == body))));
    }

    private static string Edge(Guid body, string a, string b) => $"{Face(body, a)},{Face(body, b)}";

    // RND-49, 50, 51 and 61, and the values of RND-56 that are numbers: a radius with no room, and one that is no length.
    [NativeManifoldFact]
    public async Task The_Box_Refuses_A_Radius_Out_Of_The_Law()
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        foreach (var id in new[] { "RND-49", "RND-50", "RND-51", "RND-61" })
        {
            var step = Case(id)["steps"]![0]!;
            await Refused(objects, box, Edges(box, step["edges"]!), (double)step["radius"]!, (string)Case(id)["expected"]!["code"]!);
        }

        foreach (var radius in new[] { 0, -1, double.NaN, double.PositiveInfinity, 0.0009 })
            await Refused(objects, box, Edge(box, "+y", "+z"), radius, (string)Case("RND-56")["expected"]!["code"]!);

        // Two rounds of 14.999 leave a part of the face between them.
        var body = await Rounded(objects, box, $"{Edge(box, "+y", "+z")}|{Edge(box, "+y", "-z")}", 14.999);
        Assert.Equal(180000 - (2 * FacetSection * 14.999 * 14.999 * 100), await Volume(objects.Session, body), 6);
    }

    // The section that the facets take away for a radius of 1 mm: 1 - 8 sin(pi / 32), as the cases calculate it.
    private static readonly double FacetSection = 1 - (8 * Math.Sin(Math.PI / 32));

    // The bodies of a sketch: a corner that is not square, faces that are not square, an inside edge, and an edge that ends at an inside corner or
    // at an arc.
    [NativeManifoldTheory]
    [InlineData("RND-42", 0, null)]
    [InlineData("RND-43", 0, 1)]
    [InlineData("RND-45", 2, 3)]
    [InlineData("RND-62", 2, null)]
    [InlineData("RND-63", 1, null)]
    public async Task A_Body_Of_A_Sketch_Refuses_An_Edge_Out_Of_The_Law(string id, int side, int? other)
    {
        using var objects = new PlantedObjects();
        var item = Case(id);
        var run = item["steps"]!.AsArray().Concat(item["also"]!.AsArray()).Single(step => (string)step!["command"]! == "RoundEdges")!;
        var (corners, height, arc) = id is "RND-42" or "RND-43" ? (Triangle, 20.0, -1) : id == "RND-63" ? (WithArc, 10.0, 2) : (Bracket, 10.0, -1);
        var (body, sides) = await Extruded(objects, corners, height, arc);
        await Refused(objects, body, $"{Face(body, "side", sides[side])},{(other is { } k ? Face(body, "side", sides[k]) : Face(body, "end"))}", (double)run["radius"]!, (string)item["expected"]!["code"]!);
        Assert.Equal((double)(item["expected"]!["volume"] ?? item["expected"]!["volumeFacets"])!, await Volume(objects.Session, body), Tolerance);
    }

    // RND-44 and RND-46: a square outside edge of the same bodies takes the round.
    [NativeManifoldTheory]
    [InlineData("RND-44", 2, 0)]
    [InlineData("RND-46", 1, 2)]
    public async Task A_Square_Edge_Of_The_Same_Bodies_Is_Accepted(string id, int first, int second)
    {
        using var objects = new PlantedObjects();
        var (body, sides) = await Extruded(objects, id == "RND-44" ? Triangle : Bracket, id == "RND-44" ? 20 : 10, -1);
        await Meets(objects.Session, await Rounded(objects, body, $"{Face(body, "side", sides[first])},{Face(body, "side", sides[second])}", 3), Case(id)["expected"]!);
    }

    // RND-47 and RND-48: the rim of a cylinder, and a body of an STL file.
    [NativeManifoldFact]
    public async Task A_Curved_Face_And_An_Stl_Body_Are_Refused()
    {
        using var objects = new PlantedObjects();
        var cylinder = await objects.Made(new CreateCylinderCommand { Radius = 10, Height = 20 });
        await Refused(objects, cylinder, Edge(cylinder, "+z", "side"), 1, (string)Case("RND-47")["expected"]!["code"]!);
        var mesh = await objects.MeshCube(0, 0, 0, 10);
        await Refused(objects, mesh, Edge(mesh, "+y", "+z"), 3, (string)Case("RND-48")["expected"]!["code"]!);
    }

    // RND-41, 52 and 54: a corner with an earlier round takes no second round and no chamfer, and the arc at the end of a round is no edge for a
    // cut. Two edges of one step with a common corner are the row B3.3. The other end of the box is free.
    [NativeManifoldFact]
    public async Task A_Corner_With_A_Round_Is_Refused()
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        await Refused(objects, box, $"{Edge(box, "+x", "+y")}|{Edge(box, "+y", "+z")}", 3, DiagnosticCodes.EdgeCorner);
        var body = await Rounded(objects, box, Edge(box, "+x", "+y"), 3);

        await Refused(objects, body, Edge(box, "+y", "+z"), 2, (string)Case("RND-41")["expected"]!["code"]!);
        await Refused(objects, body, $"{Face(box, "+z")},{Face(body, "round", new EdgeName(new FaceTag(box, "+x"), new FaceTag(box, "+y")).Item)}", 3, (string)Case("RND-52")["expected"]!["code"]!);
        var chamfer = await objects.Session.Apply(new ChamferEdgesCommand { BodyId = body, Edges = Edge(box, "+y", "+z"), Size = 3 });
        Assert.Equal((CommandStatus.Rejected, (string)Case("RND-54")["expected"]!["code"]!), (chamfer.Status, chamfer.Error?.Code));

        await Meets(objects.Session, body, Case("RND-41")["expected"]!);
        body = await Rounded(objects, body, Edge(box, "-x", "-y"), 2);
        var mass = await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = body });
        Assert.Equal((false, 180000 - ((1 - (Math.PI / 4)) * 13 * 30)), (mass.Facets, mass.Volume), (a, b) => a.Item1 == b.Item1 && Math.Abs(a.Item2 - b.Item2) < 1e-6);
    }

    // ADR-0304 item 4: the facets of this hole stop 0.004 before the end of the cut, and its true circle goes 0.02 past it. A hole that is turned by
    // half a chord has the middle of a facet there. A groove of 0.1 in the face +y has facets that stop 0.16 before the end of the cut, and its true
    // circle goes 0.1 past it. A little farther away, the round is good. The last two grooves end on a facet that is almost parallel to the face, where
    // the circle is less than one chord away: with a radius of 400, almost one full chord.
    [NativeManifoldTheory]
    [InlineData(27.02, 30, Math.PI / 64, false)]
    [InlineData(26.97, 30, Math.PI / 64, true)]
    [InlineData(45.1025, 49.9, 0.0375, false)]
    [InlineData(44.6, 49.9, 0.0375, true)]
    [InlineData(44.5, 49.97591, 0.0543234, true)]
    [InlineData(27.475726082456635, 429.5183198217689, 0.04909438521234052, false, 400)]
    public async Task The_True_Circle_Of_A_Hole_Counts(double x, double y, double turn, bool good, double radius = 20)
    {
        using var objects = new PlantedObjects();
        var tool = await objects.Made(new CreateCylinderCommand { Radius = radius, Height = 40 });
        tool = await objects.Moved(await objects.Made(new RotateCommand { BodyId = tool, Qw = Math.Cos(turn / 2), Qx = 0, Qy = 0, Qz = Math.Sin(turn / 2) }), x, y, 0);
        var box = await Box(objects);
        var body = await objects.Cut(box, tool);

        var result = await objects.Session.Apply(new RoundEdgesCommand { BodyId = body, Edges = Edge(box, "+x", "+y"), Radius = 3 });

        Assert.Equal(good ? null : DiagnosticCodes.EdgeNoRoom, result.Error?.Code);

        // Behind the round too: the margin of a radius of 1 ends at 1/64, and this point is 0.02 from the round.
        var (near, more) = (new Rational(1, 1) - (Rational.FromDouble(0.98) * Rational.FromDouble(Math.Sqrt(0.5))), new Rational(1, 100));
        Assert.Equal((false, true), (new RoundSection(1).Takes(near, near, Rational.Zero), new RoundSection(1).Takes(near, near, more)));
    }

    // ADR-0304 item 4: a shallow groove in another flat face than the two of the edge. The first two are in the face across the end of the edge: the
    // facets stop 0.16 before the end of the cut, and the true circle goes 0.1 past it or stays 0.4 before it. The third one is in the wall of a pocket
    // that starts 0.001 after the cut, and its true circle goes 0.02 into it.
    [NativeManifoldTheory]
    [InlineData(false, 25.1025, false)]
    [InlineData(false, 24.6, true)]
    [InlineData(true, 30, false)]
    public async Task The_True_Circle_Of_A_Groove_In_Another_Face_Counts(bool wall, double y, bool good)
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        var body = box;
        var chord = Math.PI / 32;
        var turn = wall ? 0.0005 - (chord / 2) : 0.0375;
        var tool = await objects.Made(new CreateCylinderCommand { Radius = 20, Height = 200 });
        tool = await objects.Made(new RotateCommand { BodyId = tool, Qw = Math.Cos(turn / 2), Qx = 0, Qy = 0, Qz = Math.Sin(turn / 2) });
        if (wall)
        {
            body = await objects.Cut(box, await objects.Moved(await objects.Made(new CreateBoxCommand { SizeX = 20, SizeY = 40, SizeZ = 100 }), 36.999, 25, 0));
            var deep = (20 * (1 - Math.Cos((chord / 2) - 0.0005))) + 0.00001;
            tool = await objects.Moved(tool, 26.999 + deep, y, 0);
        }
        else
        {
            tool = await objects.Moved(await objects.Made(new RotateCommand { BodyId = tool, Qw = 0.5, Qx = 0.5, Qy = 0.5, Qz = 0.5 }), 0, y, 34.9);
        }

        body = await objects.Cut(body, tool);

        var result = await objects.Session.Apply(new RoundEdgesCommand { BodyId = body, Edges = Edge(box, "+x", "+y"), Radius = 3 });

        Assert.Equal(good ? null : DiagnosticCodes.EdgeNoRoom, result.Error?.Code);
    }

    // ADR-0301 item 5: a turn leaves the last digits of a double in each face, and each edge of the box stays an edge of the law.
    [NativeManifoldFact]
    public async Task Each_Edge_Of_A_Turned_Box_Is_Accepted()
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        var sine = Math.Sin(Math.PI / 72) / Math.Sqrt(3);
        var body = await objects.Made(new RotateCommand { BodyId = box, Qw = Math.Cos(Math.PI / 72), Qx = sine, Qy = sine, Qz = sine });
        var solid = await Solid(objects.Session, body);
        string[] faces = ["+x", "-x", "+y", "-y", "+z", "-z"];
        foreach (var (a, b) in faces.SelectMany((a, i) => faces.Skip(i + 1).Where(b => b[1] != a[1]).Select(b => (a, b))))
        {
            var edge = SquareEdge.Find(solid, new EdgeName(new FaceTag(box, a), new FaceTag(box, b))).Edge!;
            Assert.Null(SquareEdge.Fault(solid, [edge], new RoundSection(3), _ => null));
        }
    }

    // ADR-0304 item 4: a hole or a part in the way.
    [NativeManifoldFact]
    public async Task A_Hole_Or_A_Part_In_The_Way_Is_Refused()
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        var holed = await objects.Made(new HoleCommand { BodyId = box, FeatureId = box, Element = "+z", X = 0, Y = 25, Z = 15, Diameter = 6 });
        await Refused(objects, holed, Edge(box, "+y", "+z"), 2.1, DiagnosticCodes.EdgeNoRoom);
        await Rounded(objects, holed, Edge(box, "+y", "+z"), 1.9);

        // A small part 0.01 above the face +z, with a hollow of the same volume under it.
        var near = await Box(objects);
        var both = await objects.Joined(near, await objects.Block(-5, 5, 29.25, 29.75, 15.01, 15.02));
        await Refused(objects, both, Edge(near, "+y", "+z"), 2, DiagnosticCodes.EdgeNoRoom);
        await Refused(objects, await objects.Cut(both, await objects.Block(-5, 5, 29.25, 29.75, 14, 14.01)), Edge(near, "+y", "+z"), 2, DiagnosticCodes.EdgeNoRoom);

    }

    // ADR-0304 item 4: a hollow that touches the round leaves a wall of no thickness, and no volume shows it.
    [NativeManifoldFact]
    public async Task A_Hollow_That_Touches_The_Round_Is_Refused()
    {
        using var objects = new PlantedObjects();

        // Walls of 2: the corner of the hollow is on the circle of the radius 2 sqrt(2) / (sqrt(2) - 1), and in the margin from 6.58.
        var outer = await Box(objects);
        var thin = await objects.Cut(outer, await objects.Block(-48, 48, -28, 28, -13, 13));
        foreach (var radius in new[] { 6.6, 2 * Math.Sqrt(2) / (Math.Sqrt(2) - 1), 7 })
            await Refused(objects, thin, Edge(outer, "+y", "+z"), radius, DiagnosticCodes.EdgeNoRoom);
        thin = await Rounded(objects, thin, Edge(outer, "+y", "+z"), 6.5);
        Assert.Equal(180000 - (96 * 56 * 26) - (FacetSection * 6.5 * 6.5 * 100), await Volume(objects.Session, thin), 6);
        Assert.Null((await objects.Session.Read((document, _) => StepExport.Write(document))).Error);

        // A hollow of 0.04 mm between the edge and the circle of 25 mm, and a hole along the edge inside the circle.
        var bar = await objects.Made(new CreateBoxCommand { SizeX = 1000, SizeY = 60, SizeZ = 60 });
        await Refused(objects, await objects.Cut(bar, await objects.Block(0, 0.04, 25, 25.04, 25, 25.04)), Edge(bar, "+y", "+z"), 25, DiagnosticCodes.EdgeNoRoom);
        foreach (var (diameter, free) in new[] { (9.9, false), (9.8, true) })
        {
            var tube = await Box(objects);
            var drilled = await objects.Made(new HoleCommand { BodyId = tube, FeatureId = tube, Element = "+x", X = 50, Y = 25, Z = 10, Diameter = diameter });
            if (free)
                await Rounded(objects, drilled, Edge(tube, "+y", "+z"), 5);
            else
                await Refused(objects, drilled, Edge(tube, "+y", "+z"), 5, DiagnosticCodes.EdgeNoRoom);
        }
    }

    // ADR-0304 item 3: the tool ends at the radius outside the body too, so a wall just after the round keeps its foot. A wall that begins at the
    // radius has no room.
    [NativeManifoldFact]
    public async Task A_Wall_Just_After_The_Round_Keeps_Its_Foot()
    {
        using var objects = new PlantedObjects();
        foreach (var gap in new[] { -1, 0, 0.001, 0.1 })
        {
            var box = await Box(objects);
            var walled = await objects.Joined(box, await objects.Block(-50, 50, 0, 20 - gap, 15, 35));
            if (gap <= 0)
                await Refused(objects, walled, Edge(box, "+y", "+z"), 10, DiagnosticCodes.EdgeNoRoom);
            else
                Assert.Equal(180000 + (100 * (20 - gap) * 20) - (FacetSection * 100 * 100), await Volume(objects.Session, await Rounded(objects, walled, Edge(box, "+y", "+z"), 10)), 6);
        }

        // The same wall in one sketch turned by 35 degrees.
        var (c, s) = (0.8191520442889918, 0.573576436351046);
        (double X, double Y) Turned(double x, double y) => ((x * c) - (y * s), (x * s) + (y * c));
        var (body, sides) = await Extruded(objects, [Turned(0, 0), Turned(40, 0), Turned(40, 40), Turned(10.05, 40), Turned(10.05, 20), Turned(0, 20)], 30, -1);
        body = await Rounded(objects, body, $"{Face(body, "side", sides[4])},{Face(body, "side", sides[5])}", 10);
        Assert.Equal((800 + (29.95 * 20) - (FacetSection * 100)) * 30, await Volume(objects.Session, body), 6);
    }

    // The faces of a turned sketch are not exact numbers. The round has its volumes, on a placed body too, and the file holds a true cylinder.
    [NativeManifoldFact]
    public async Task A_Turned_And_Placed_Body_Takes_The_Round()
    {
        using var objects = new PlantedObjects();
        var (c, s) = (0.8660254037844386, 0.5);
        (double X, double Y)[] corners = [(0, 0), (40 * c, 40 * s), ((40 * c) - (20 * s), (40 * s) + (20 * c)), (-20 * s, 20 * c)];
        var (body, sides) = await Extruded(objects, corners, 7.3, -1);
        await objects.Session.Apply(new RenameBodyCommand { BodyId = body, NewName = "Bar" });
        await objects.Session.Apply(new PlaceBodyCommand { BodyId = body, Qw = 0.75, Qx = 0.25, Qy = 0.5, Qz = -0.375, Dx = 3, Dy = 4, Dz = 5 });

        var cut = await Rounded(objects, body, $"{Face(body, "side", sides[0])},{Face(body, "end")}|{Face(body, "side", sides[1])},{Face(body, "side", sides[2])}", 1.5);
        await objects.Session.Apply(new PlaceBodyCommand { BodyId = cut, Qw = 0.9, Qx = 0.1, Qy = -0.2, Qz = 0.3, Dx = -3, Dy = 7, Dz = 1 });

        Assert.Equal((800 * 7.3) - (FacetSection * 2.25 * 47.3), await Volume(objects.Session, cut), 6);
        var mass = await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = cut });
        Assert.Equal((800 * 7.3) - ((1 - (Math.PI / 4)) * 2.25 * 47.3), mass.Volume, 1e-6);
        Assert.False(mass.Facets);

        // The true centre is near the one of the facets, and both are at the new place.
        var facets = GetMassPropertiesQueryHandler.Of(await Solid(objects.Session, cut)).Centre;
        Assert.InRange(Math.Abs(mass.Centre.X - facets.X) + Math.Abs(mass.Centre.Y - facets.Y) + Math.Abs(mass.Centre.Z - facets.Z), 1e-7, 1e-2);
        var file = StepReader.Parse((await objects.Session.ReadGeometry((document, _) => StepExport.Write(document))).Content!);
        Assert.Equal((2, 6, 4), (file.Count("CYLINDRICAL_SURFACE"), file.Count("PLANE"), file.Count("CIRCLE")));
        Assert.Equal("Bar", await objects.Session.Read((document, _) => document.Bodies.Single().Name));
        var corner = Brep.Of(await Solid(objects.Session, cut)).Vertices.Select(vertex => vertex.ToDoubles()).Select(p => FormattableString.Invariant($"{p.X:R} {p.Y:R} {p.Z:R}")).Distinct().Order(StringComparer.Ordinal);
        // The exact corners are the same on each system.
        Assert.Equal("4DFB015A4E5D177A", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', corner))))[..16]);
    }

    // ADR-0301 item 8: a new size with no room for the round keeps the last solid and says the reason. The next size repairs the body.
    [NativeManifoldFact]
    public async Task A_New_Size_With_No_Room_Keeps_The_Last_Solid()
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        var body = await Rounded(objects, box, Edge(box, "+y", "+z"), 19);

        await objects.Session.Apply(new SetBoxSizeCommand { BoxId = box, SizeX = 100, SizeY = 60, SizeZ = 19 });

        var fault = await objects.Session.Read((document, _) => document.Bodies.Single().Fault);
        Assert.Equal(DiagnosticCodes.FeatureSizeRebuildFailed, fault?.Code);
        Assert.Contains("does not have more than 19 mm", fault!.Message, StringComparison.Ordinal);
        Assert.Equal(180000 - (FacetSection * 361 * 100), ManifoldTessellationTests.SignedVolume(await objects.Asked<Tessellation>(new GetTessellationQuery { BodyId = body })), 6);
        await objects.Session.Apply(new SetBoxSizeCommand { BoxId = box, SizeX = 100, SizeY = 60, SizeZ = 25 });
        Assert.Equal(150000 - (FacetSection * 361 * 100), await Volume(objects.Session, body), 6);
    }

    // ADR-0304 item 6: the volume is true with a chamfer or a round before the round. A hole beside a round, and a cut that leaves one facet of it,
    // give the volume of the facets with its flag.
    [NativeManifoldFact]
    public async Task The_Volume_Says_When_It_Counts_Facets()
    {
        using var objects = new PlantedObjects();
        async Task<bool> Facets(Guid body) => (await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = body })).Facets;
        var box = await Box(objects);
        var flat = await objects.Made(new ChamferEdgesCommand { BodyId = box, Edges = Edge(box, "-x", "-y"), Size = 2 });
        var round = await Rounded(objects, flat, Edge(box, "+x", "+y"), 3);
        var mass = await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = round });
        Assert.False(mass.Facets);
        Assert.Equal(180000 - 60 - ((1 - (Math.PI / 4)) * 9 * 30), mass.Volume, 1e-6);
        async Task<Guid> Hole(Guid body, Guid face) => await objects.Made(new HoleCommand { BodyId = body, FeatureId = face, Element = "+z", X = 0, Y = 0, Z = 15, Diameter = 6 });
        Assert.True(await Facets(await Hole(round, box)));
        var third = await Box(objects);
        Assert.True(await Facets(await Rounded(objects, await Hole(third, third), Edge(third, "+x", "+y"), 3)));

        // The cut goes 0.01 past the face +x, so it leaves a part of one facet.
        var second = await Box(objects);
        var cut = await Rounded(objects, second, Edge(second, "+x", "+y"), 3);
        cut = await objects.Cut(cut, await objects.Block(40, 60, 27.01, 40, -20, 20));
        Assert.Single((await Solid(objects.Session, cut)).Polygons.Where(piece => piece.Tag.Element == "round").Select(piece => piece.Plane).Distinct());
        Assert.True(await Facets(cut));
        Assert.Null((await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = cut })).Faces.Single(face => face.Reference.Element == "round").Normal);
    }

    // ADR-0304 item 7: a round is not a whole turn, so no function of a hole reads a gap from it, and no screw goes along it.
    [NativeManifoldFact]
    public async Task A_Round_Is_No_Shaft_And_No_Hole()
    {
        using var objects = new PlantedObjects();
        var pin = await objects.Block(-10, 2.985, -10, 2.985, -15, 15);
        var pinned = await Rounded(objects, pin, (await Pair(objects, pin, "+x", "+y")), 2.985);
        var block = await objects.Cut(await objects.Block(-20, 20, -20, 20, -10, 10), await objects.Bar(6, 0, 0, -11, 11));
        async Task<DatumReference> Curved(Guid body) => (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = body })).Faces.Single(face => face.Normal is null).Reference;
        var (round, wall) = (await Curved(pinned), await Curved(block));
        await objects.Made(new AddFitCommand { Function = FitRecord.TurnFine, Faces = $"{Name(round)},{Name(wall)}" }, "fitId");
        var line = (await objects.Asked<FitsCheckInfo>(new CheckFitsQuery())).Lines[0];
        Assert.Equal(("not-verified", FitReason.NotWhole), (line.Verdict, line.Reason));

        var top = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = pinned })).Faces.Single(face => face.Reference.Element == "+z").Reference;
        var screw = await objects.Session.Apply(new AddScrewCommand
        {
            BodyId = pinned, HoleFeatureId = round.FeatureId, HoleElement = round.Element, HoleItemId = round.ItemId, SeatFeatureId = top.FeatureId, SeatElement = top.Element,
            Size = "M5", Length = 10, Head = ScrewRecord.SocketHead,
        });
        Assert.Equal(CommandStatus.Rejected, screw.Status);
        Assert.Contains("round of an edge", screw.Error!.Message, StringComparison.Ordinal);
    }

    private static string Name(DatumReference face) => Face(face.FeatureId, face.Element, face.ItemId);

    // The edge between two faces of a body, whose feature can be an earlier step of it.
    private static async Task<string> Pair(PlantedObjects objects, Guid body, string a, string b)
    {
        var faces = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = body })).Faces;
        return string.Join(',', new[] { a, b }.Select(element => Name(faces.Single(face => face.Reference.Element == element).Reference)));
    }

    // ADR-0304 item 7: a body with a round that makes a hollow gives it a wall that can hide a part, and a round itself hides none.
    [NativeManifoldFact]
    public async Task A_Round_Makes_A_Wall_Only_As_A_Tool()
    {
        using var objects = new PlantedObjects();
        var tool = await objects.Block(-5, 5, -5, 5, -20, 20);
        var rounded = await Rounded(objects, tool, await Pair(objects, tool, "+x", "+y"), 3);
        Task<int> Meets(Guid body) => objects.Session.Read((document, _) =>
        {
            var tag = KernelProjection.Curves(SectionView.Live(document), body).Keys.Single();
            return new HiddenParts(KernelWalk.Of(SectionView.Live(document))).Of(body, tag).Count;
        });
        var joined = await objects.Joined(rounded, await objects.Block(-5, 5, -5, 0, 20, 25));
        Assert.Equal(0, await Meets(joined));
        var hollow = await objects.Cut(await objects.Block(-20, 20, -20, 20, -10, 10), joined);
        Assert.Equal(0, await Meets(hollow));
        Assert.Equal(1, await Meets(await objects.Joined(hollow, await objects.Block(-6, -4, -6, 6, -10, 10))));
    }

    // A judge with random bodies: a box with a random part or hollow near an edge, and random radii. It builds its own prisms from the edge. An
    // accepted round has only matter to 0.3 of the margin inside it and no other part to 0.3 of the margin around it, it takes its section, and no
    // other face changes. A round refused for its room has something in 1.5 of the margin. Longer runs in the session judged 5,502 edges.
    [Fact]
    public void Random_Bodies_Agree_With_A_Second_Test_Of_The_Room()
    {
        var random = new Random(4);
        var zero = new Vector3R(Rational.Zero, Rational.Zero, Rational.Zero);
        var (x, y, z) = (Vector3R.FromDoubles(1, 0, 0), Vector3R.FromDoubles(0, 1, 0), Vector3R.FromDoubles(0, 0, 1));
        KernelSolid Block(double[] low, double[] high)
        {
            var sides = Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToArray();
            Rational R(double value) => Rational.FromDouble(value);
            return KernelSolid.Extrude(
                Guid.NewGuid(), [new(R(low[0]), R(low[1]), sides[0]), new(R(high[0]), R(low[1]), sides[1]), new(R(high[0]), R(high[1]), sides[2]), new(R(low[0]), R(high[1]), sides[3])],
                Vector3R.FromDoubles(0, 0, low[2]), x, y, z, R(high[2] - low[2]));
        }

        // The distance from the line of the edge where the parts come.
        double Near(Vector3R p) => Math.Abs(p.ToDoubles().X) + Math.Abs(p.ToDoubles().Y);
        var (accepted, noRoom) = (0, 0);
        for (var n = 0; n < 12; n++)
        {
            var body = Block([0, 0, 0], [20, 20, 20]);
            double[] low = [random.Next(-2, 20) / 8.0, random.Next(-2, 20) / 8.0, random.Next(-4, 34) / 2.0];
            var part = Block(low, [low[0] + (random.Next(1, 12) / 4.0), low[1] + (random.Next(1, 12) / 4.0), low[2] + (random.Next(1, 20) / 2.0)]);
            body = (random.Next(3) == 0 ? PlanarBoolean.Union(body, part) : PlanarBoolean.Subtract(body, part))!;

            var tags = body.Polygons.Select(piece => piece.Tag).Distinct().ToList();
            var edges = tags.SelectMany((a, i) => tags.Skip(i + 1).Select(b => SquareEdge.Find(body, new EdgeName(a, b)).Edge)).OfType<SquareEdge>().ToList();
            foreach (var edge in edges.OrderBy(edge => Near(edge.Start) + Near(edge.End)).ThenBy(_ => random.Next()).Take(1))
            {
                var radius = random.Next(4, 33) / 4.0;
                var section = new RoundSection(radius);
                var fault = SquareEdge.Fault(body, [edge], section, _ => null);
                if (fault is { Code: not DiagnosticCodes.EdgeNoRoom })
                    continue;
                Assert.Equal(fault is null, Clear(body, edge, radius, (fault is null ? 0.3 : 1.5) * radius / 64));
                if (fault is not null)
                {
                    noRoom += fault.Value.Message.StartsWith("Another part", StringComparison.Ordinal) ? 1 : 0;
                    continue;
                }

                accepted++;
                var result = PlanarBoolean.Subtract(body, edge.Tool(Guid.NewGuid(), section))!;
                Assert.Equal(FacetSection * radius * radius * edge.Length, (body.Volume() - result.Volume()).ToDouble(), 1e-9);
                var (before, after) = (Areas(body), Areas(result));
                foreach (var (face, area) in before)
                {
                    // The two faces lose the radius beside the edge, and the faces across the two ends lose the section.
                    var lost = area - after.GetValueOrDefault(face);
                    var ends = new[] { (edge.Start, -edge.Along), (edge.End, edge.Along) }.Count(end => face.Plane.Side(end.Item1) == 0 && face.Plane.Normal.Cross(end.Item2).IsZero && face.Plane.Normal.Dot(end.Item2).Sign > 0);
                    if (face.Plane == edge.First || face.Plane == edge.Second)
                        Assert.InRange(lost, -1e-9, (radius * edge.Length) + 1e-9);
                    else if (ends > 0)
                        Assert.InRange(lost, -1e-9, (FacetSection * radius * radius) + 1e-9);
                    else
                        Assert.Equal(0, lost, 1e-9);
                }
            }
        }

        Assert.True(accepted >= 4 && noRoom >= 4, $"{accepted} accepted, {noRoom} with another part in the way.");

        // The corner of the square of the radius and the margin outside the circle of the radius less the margin: full of matter on the inner side of
        // the two faces and of the two ends, and empty on the outer side.
        bool Clear(KernelSolid body, SquareEdge edge, double radius, double margin)
        {
            var (wide, inner) = (radius + margin, radius - margin);
            var side = radius - Math.Sqrt((inner * inner) - (margin * margin));
            var arc = Enumerable.Range(0, 9).Select(i => Math.PI / 2 * i / 8).Select(angle => (radius - (inner * Math.Sin(angle)), radius - (inner * Math.Cos(angle))));
            List<(double X, double Y)> corner = [(wide, side), .. arc, (side, wide)];
            KernelSolid Prism(double low, double from, double length) => KernelSolid.Extrude(
                Guid.Empty, [.. corner.Prepend((wide, low)).Prepend((low, low)).Prepend((low, wide)).Select(p => new ProfileVertex(Rational.FromDouble(Math.Round(p.Item1 * 65536) / 65536), Rational.FromDouble(Math.Round(p.Item2 * 65536) / 65536), Guid.Empty))],
                edge.Start + (edge.Along * Rational.FromDouble(from)), edge.In1, edge.In2, edge.Along, Rational.FromDouble(length));
            var (matter, all) = (Prism(0, 0, edge.Length), Prism(-margin, -margin, edge.Length + (2 * margin)));
            var full = matter.Volume();
            return PlanarBoolean.Intersect(body, matter)?.Volume() == full && PlanarBoolean.Intersect(body, all)?.Volume() == full;
        }

        Dictionary<(FaceTag Tag, PlaneR Plane), double> Areas(KernelSolid solid) => solid.Polygons.GroupBy(piece => (piece.Tag, piece.Plane)).ToDictionary(group => group.Key, group =>
        {
            var sum = zero;
            foreach (var piece in group)
            {
                for (var i = 1; i + 1 < piece.Vertices.Count; i++)
                    sum += (piece.Vertices[i] - piece.Vertices[0]).Cross(piece.Vertices[i + 1] - piece.Vertices[0]);
            }

            return Math.Sqrt(sum.Dot(sum).ToDouble()) / 2;
        });
    }
}
