using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Export;
using Design.Core.Features;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Core.ShapeSteps;
using Design.Geometry.Manifold;
using Design.Kernel;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Rounds;

// ADR-0301 (row B3.1, TASK-0662): the flat chamfer. The expected answers are Design.Tests/Rounds/Cases/. Each volume is read from the owned
// kernel and from the triangles of the backend.
public sealed class ChamferTests
{
    private static JsonNode Case(string id)
        => new[] { "chamfer.json", "corners.json", "refusals.json" }.SelectMany(file => JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Rounds", "Cases", file))!["cases"]!.AsArray()).Single(item => (string)item!["id"]! == id)!;

    private static readonly double Tolerance = (double)JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Rounds", "Cases", "conventions.json"))!["tolerance"]!["volume"]!;

    private static string Face(Guid feature, string element, Guid? item = null) => $"face:{feature}:{element}{(item is { } id ? ":" + id : "")}";

    // The list of the case, "+y/+z", as the command takes it.
    private static string Edges(Guid box, JsonNode edges)
        => string.Join('|', edges.AsArray().Select(edge => string.Join(',', ((string)edge!).Split('/').Select(face => Face(box, face)))));

    private static async Task<double> Volume(DocumentSession session, Guid body)
    {
        var exact = await session.Read((document, _) => KernelProjection.Of(SectionView.Live(document), body).Solid!.Volume());
        var mesh = await session.Query<Tessellation>(new GetTessellationQuery { BodyId = body });
        Assert.Equal(exact.ToDouble(), ManifoldTessellationTests.SignedVolume(mesh.Result!), 6);
        return exact.ToDouble();
    }

    private static Task<Guid> Box(PlantedObjects objects) => objects.Made(new CreateBoxCommand { SizeX = 100, SizeY = 60, SizeZ = 30 });

    // RND-1, 2 and 4, and the corners with two and three edges of RND-25 and RND-53. The planted errors give another volume.
    [NativeManifoldTheory]
    [InlineData("RND-1")]
    [InlineData("RND-2")]
    [InlineData("RND-4")]
    [InlineData("RND-25")]
    [InlineData("RND-53")]
    public async Task The_Chamfer_Removes_The_Volume_Of_The_Case(string id)
    {
        using var objects = new PlantedObjects();
        var (step, expected) = (Case(id)["steps"]![0]!, Case(id)["expected"]!);
        var box = await Box(objects);

        var body = await objects.Made(new ChamferEdgesCommand { BodyId = box, Edges = Edges(box, step["edges"]!), Size = (double)step["size"]! });

        Assert.Equal((double)expected["volume"]!, await Volume(objects.Session, body), Tolerance);
        var mass = await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = body });
        Assert.Equal((double)expected["volume"]!, mass.Volume, Tolerance);
        if (expected["centre"] is JsonArray centre)
        {
            Assert.Equal((double)centre[0]!, mass.Centre.X, 1e-6);
            Assert.Equal((double)centre[1]!, mass.Centre.Y, 1e-6);
            Assert.Equal((double)centre[2]!, mass.Centre.Z, 1e-6);
        }

        // Each cut has its own face, with a normal at the middle between the two faces.
        var faces = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = body })).Faces;
        if (expected["faces"] is { } count)
            Assert.Equal((int)count["flat"]!, faces.Count);
        Assert.Equal(step["edges"]!.AsArray().Count, faces.Count(face => face.Reference.FeatureId == body && face.Reference.Element == FlatCut.Element && face.Reference.ItemId is not null && face.Normal is not null));
    }

    // RND-3: the cut follows a new size of the box, undo, redo, and a save with an open.
    [NativeManifoldFact]
    public async Task The_Chamfer_Follows_A_New_Size_An_Undo_And_An_Open()
    {
        var expected = Case("RND-3")["expected"]!["afterEachStep"]!.AsArray().Select(step => (double)step!["volume"]!).ToList();
        var path = Path.Combine(Path.GetTempPath(), "3de-tests-" + Guid.NewGuid().ToString("N") + DocumentFile.Extension);
        try
        {
            using var backend = new ManifoldGeometryBackend();
            var session = new DocumentSession(DesignHosting.CreateDefault(backend));
            DocumentFile.Create(session, path);
            var (box, body) = (Guid.NewGuid(), Guid.NewGuid());
            await Applied(session, new CreateBoxCommand { CommandId = box, SizeX = 100, SizeY = 60, SizeZ = 30 });
            await Applied(session, new ChamferEdgesCommand { CommandId = body, BodyId = box, Edges = $"{Face(box, "+z")},{Face(box, "+y")}", Size = 1 });
            var volumes = new List<double> { await Volume(session, body) };
            foreach (var command in new Command[] { new SetBoxSizeCommand { BoxId = box, SizeX = 140, SizeY = 60, SizeZ = 30 }, new UndoCommand(), new RedoCommand() })
            {
                await Applied(session, command);
                volumes.Add(await Volume(session, body));
            }

            var bodies = await session.Read((document, _) => document.Bodies.ToList());
            session.Close();
            using var second = new ManifoldGeometryBackend();
            var opened = new DocumentSession(DesignHosting.CreateDefault(second));
            Assert.Empty(await DocumentFile.Open(opened, path));
            Assert.Equal(bodies, await opened.Read((document, _) => document.Bodies.ToList()));
            volumes.Add(await Volume(opened, body));
            opened.Close();

            Assert.Equal(expected.Count, volumes.Count);
            Assert.All(expected.Zip(volumes), pair => Assert.Equal(pair.First, pair.Second, Tolerance));
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static async Task Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
    }

    // The refusals of a chamfer on the box: too large, exactly the face, and a size that is no length.
    [NativeManifoldTheory]
    [InlineData("RND-49")]
    [InlineData("RND-61")]
    [InlineData("RND-56")]
    public async Task The_Box_Refuses_A_Size_Out_Of_The_Law(string id)
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        var sizes = (Case(id)["also"] ?? Case(id)["runs"])!.AsArray().Where(run => run!["size"] is not null).Select(run => (double)run!["size"]!).ToList();
        Assert.NotEmpty(sizes);
        foreach (var size in sizes)
            await Refused(objects, box, $"{Face(box, "+y")},{Face(box, "+z")}", size, (string)Case(id)["expected"]!["code"]!);

        await Refused(objects, box, $"{Face(box, "+y")},{Face(box, "+z")}", 0.0009, DiagnosticCodes.GeomInvalidParam);

        // The larger cut has room when the face stays wider than it by a little. Two cuts share the face between them.
        await Refused(objects, box, $"{Face(box, "+y")},{Face(box, "+z")}|{Face(box, "+y")},{Face(box, "-z")}", 15, DiagnosticCodes.EdgeNoRoom);
        Assert.Equal(180000 - (2 * 14.999 * 14.999 / 2 * 100), await Volume(objects.Session, await objects.Made(new ChamferEdgesCommand
        {
            BodyId = box, Edges = $"{Face(box, "+y")},{Face(box, "+z")}|{Face(box, "+y")},{Face(box, "-z")}", Size = 14.999,
        })), 6);
    }

    private static async Task Refused(PlantedObjects objects, Guid body, string edges, double size, string code)
    {
        var before = await objects.Session.Read((document, _) => (document.Version, document.Bodies.Single(record => record.Handle.Id == body)));
        var result = await objects.Session.Apply(new ChamferEdgesCommand { BodyId = body, Edges = edges, Size = size });
        Assert.Equal((CommandStatus.Rejected, code), (result.Status, result.Error?.Code));
        Assert.Equal(before, await objects.Session.Read((document, _) => (document.Version, document.Bodies.Single(record => record.Handle.Id == body))));
    }

    // The bodies of a sketch in the cases, each with the two faces of the edge of its case: a triangle, a contour with an inside corner, and a
    // contour with an arc. Side k goes from the point k to the next one.
    private static readonly (double X, double Y)[] Triangle = [(0, 0), (40, 0), (0, 30)];
    private static readonly (double X, double Y)[] Bracket = [(0, 0), (40, 0), (40, 20), (20, 20), (20, 40), (0, 40)];
    private static readonly (double X, double Y)[] WithArc = [(0, 0), (40, 0), (40, 25), (35, 30), (0, 30)];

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
        var run = item["steps"]!.AsArray().Concat(item["also"]!.AsArray()).Single(step => (string)step!["command"]! == "ChamferEdges")!;
        var (corners, height, arc) = id is "RND-42" or "RND-43" ? (Triangle, 20.0, -1) : id == "RND-63" ? (WithArc, 10.0, 2) : (Bracket, 10.0, -1);
        var (body, sides) = await Extruded(objects, corners, height, arc);
        await Refused(objects, body, $"{Face(body, "side", sides[side])},{(other is { } k ? Face(body, "side", sides[k]) : Face(body, "end"))}", (double)run["size"]!, (string)item["expected"]!["code"]!);
        var volume = await Volume(objects.Session, body);
        Assert.Equal((double)(item["expected"]!["volume"] ?? item["expected"]!["volumeFacets"])!, volume, Tolerance);
    }

    // As RND-63, one facet: an arc of 2.3 degrees has one flat facet, square to its neighbours, and it stays a curved face.
    [NativeManifoldFact]
    public async Task An_Arc_With_One_Facet_Is_A_Curved_Face()
    {
        using var objects = new PlantedObjects();
        var (body, sides) = await Extruded(objects, [(0, 0), (40, 0), (40, 4), (0, 4)], 10, 1, centreX: -60, centreY: 2);
        await Refused(objects, body, $"{Face(body, "side", sides[1])},{Face(body, "end")}", 1, DiagnosticCodes.EdgeInvalid);
        await Refused(objects, body, $"{Face(body, "side", sides[0])},{Face(body, "end")}", 1, DiagnosticCodes.EdgeInvalid);
    }

    // The square corners of the same bodies take a chamfer: 3 x 3 / 2 on the height of the body.
    [NativeManifoldFact]
    public async Task A_Square_Edge_Of_The_Same_Bodies_Is_Accepted()
    {
        using var objects = new PlantedObjects();
        var (triangle, sides) = await Extruded(objects, Triangle, 20, -1);
        var cut = await objects.Made(new ChamferEdgesCommand { BodyId = triangle, Edges = $"{Face(triangle, "side", sides[2])},{Face(triangle, "side", sides[0])}", Size = 3 });
        Assert.Equal(12000 - (4.5 * 20), await Volume(objects.Session, cut), 6);

        var (bracket, walls) = await Extruded(objects, Bracket, 10, -1);
        cut = await objects.Made(new ChamferEdgesCommand { BodyId = bracket, Edges = $"{Face(bracket, "side", walls[1])},{Face(bracket, "side", walls[2])}", Size = 3 });
        Assert.Equal(12000 - (4.5 * 10), await Volume(objects.Session, cut), 6);

        // A rectangle turned by 35 degrees: the rounding of its corners makes the faces at the ends of an edge not exactly square to it.
        var (c, s) = (0.8191520442889918, 0.573576436351046);
        (double X, double Y) Turned(double x, double y) => ((x * c) - (y * s), (x * s) + (y * c));
        var (turned, faces) = await Extruded(objects, [Turned(0, 0), Turned(43.7, 0), Turned(43.7, 21.3), Turned(0, 21.3)], 10, -1);
        cut = await objects.Made(new ChamferEdgesCommand { BodyId = turned, Edges = $"{Face(turned, "side", faces[0])},{Face(turned, "end")}", Size = 3 });
        Assert.Equal((43.7 * 21.3 * 10) - (4.5 * 43.7), await Volume(objects.Session, cut), 6);
    }

    private static async Task<(Guid Body, Guid[] Sides)> Extruded(PlantedObjects objects, (double X, double Y)[] corners, double height, int arc, double centreX = 35, double centreY = 25)
    {
        var sketch = await objects.Made(new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        Task<Guid> Point(double x, double y) => objects.Made(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId");
        var points = new Guid[corners.Length];
        for (var i = 0; i < points.Length; i++)
            points[i] = await Point(corners[i].X, corners[i].Y);
        var sides = new Guid[corners.Length];
        for (var i = 0; i < points.Length; i++)
        {
            var (from, to) = (points[i], points[(i + 1) % points.Length]);
            sides[i] = i == arc
                ? await objects.Made(new AddSketchArcCommand { SketchId = sketch, CenterPointId = await Point(centreX, centreY), StartPointId = from, EndPointId = to }, "arcId")
                : await objects.Made(new AddSketchLineCommand { SketchId = sketch, StartPointId = from, EndPointId = to }, "lineId");
        }

        return (await objects.Made(new ExtrudeCommand { SketchId = sketch, Distance = height }), sides);
    }

    // RND-47 and RND-48: the rim of a cylinder, and a body of an STL file.
    [NativeManifoldFact]
    public async Task A_Curved_Face_And_An_Stl_Body_Are_Refused()
    {
        using var objects = new PlantedObjects();
        var cylinder = await objects.Made(new CreateCylinderCommand { Radius = 10, Height = 20 });
        await Refused(objects, cylinder, $"{Face(cylinder, "+z")},{Face(cylinder, "side")}", 1, (string)Case("RND-47")["expected"]!["code"]!);

        var mesh = await objects.Mesh([.. PlantedObjects.BoxTriangles.Select(triangle => triangle.SelectMany(c => (float[])[(c & 1) * 100, ((c >> 1) & 1) * 60, (c >> 2) * 30]).ToArray())]);
        await Refused(objects, mesh, $"{Face(mesh, "+y")},{Face(mesh, "+z")}", 1, (string)Case("RND-48")["expected"]!["code"]!);
    }

    // ADR-0301 items 2, 4 and 5: a wrong text, a face that the body does not have, two faces that do not meet, two parts of one edge, a
    // chamfer beside a chamfer, and an edge that is gone.
    [NativeManifoldFact]
    public async Task A_Wrong_Name_And_A_Corner_With_An_Earlier_Cut_Are_Refused()
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        string Edge(string a, string b) => $"{Face(box, a)},{Face(box, b)}";
        foreach (var text in new[] { "", Face(box, "+y"), Edge("+y", "+y"), $"{Edge("+y", "+z")}|{Edge("+z", "+y")}", $"body:{box},{Face(box, "+z")}", $"{Face(box, "+y")}:x,{Face(box, "+z")}" })
            await Refused(objects, box, text, 1, DiagnosticCodes.GeomInvalidParam);
        await Refused(objects, box, Edge("+y", "side"), 1, DiagnosticCodes.EdgeInvalid);
        await Refused(objects, box, Edge("+y", "-y"), 1, DiagnosticCodes.EdgeInvalid);

        // A slot across the edge leaves two parts.
        var slotted = await objects.Cut(box, await objects.Block(-5, 5, 20, 40, 10, 20));
        await Refused(objects, slotted, Edge("+y", "+z"), 1, DiagnosticCodes.EdgeInvalid);

        var cut = await objects.Made(new ChamferEdgesCommand { BodyId = slotted, Edges = Edge("+x", "+y"), Size = 3 });
        await Refused(objects, cut, Edge("+x", "+z"), 3, DiagnosticCodes.EdgeCorner);
        await Refused(objects, cut, Edge("+x", "+y"), 1, DiagnosticCodes.EdgeInvalid);
    }

    // ADR-0301 item 5: a hole that comes nearer to the edge than the cut, and a second part of the body just above the face.
    [NativeManifoldFact]
    public async Task A_Hole_Or_A_Part_In_The_Way_Is_Refused()
    {
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        var holed = await objects.Made(new HoleCommand { BodyId = box, FeatureId = box, Element = "+z", X = 0, Y = 25, Z = 15, Diameter = 6 });
        var edge = $"{Face(box, "+y")},{Face(box, "+z")}";
        await Refused(objects, holed, edge, 2.1, DiagnosticCodes.EdgeNoRoom);
        await objects.Made(new ChamferEdgesCommand { BodyId = holed, Edges = edge, Size = 1.9 });

        // A small part 0.01 above the face, then a closed hollow of the same volume under it, which hides the part in the sum. A part far above, on
        // the plane of the face +y, is not in the way.
        string Edge(Guid body) => $"{Face(body, "+y")},{Face(body, "+z")}";
        var near = await Box(objects);
        var both = await objects.Joined(near, await objects.Block(-5, 5, 29.25, 29.75, 15.01, 15.02));
        await Refused(objects, both, Edge(near), 2, DiagnosticCodes.EdgeNoRoom);
        both = await objects.Cut(both, await objects.Block(-5, 5, 29.25, 29.75, 14, 14.01));
        await Refused(objects, both, Edge(near), 2, DiagnosticCodes.EdgeNoRoom);
        var far = await Box(objects);
        var tower = await objects.Joined(far, await objects.Block(-5, 5, 20, 30, 20, 30));
        Assert.Equal(180000 + 1000 - 200, await Volume(objects.Session, await objects.Made(new ChamferEdgesCommand { BodyId = tower, Edges = Edge(far), Size = 2 })), 6);
    }

    // ADR-0301 item 5: a hollow whose corner or face touches the cut leaves a wall of no thickness, and no volume shows it. The good cut of the
    // same body goes to a STEP file.
    [NativeManifoldFact]
    public async Task A_Hollow_That_Touches_The_Cut_Is_Refused()
    {
        using var objects = new PlantedObjects();
        string Edge(Guid body, string a, string b) => $"{Face(body, a)},{Face(body, b)}";
        var box = await Box(objects);
        var inner = await objects.Made(new CreateBoxCommand { SizeX = 90, SizeY = 50, SizeZ = 20 });
        var hollow = await objects.Cut(box, inner);
        var cut = await objects.Made(new ChamferEdgesCommand { BodyId = hollow, Edges = Edge(box, "+y", "+z"), Size = 4 });
        Assert.Equal(90000 - 800, await Volume(objects.Session, cut), 6);
        Assert.Null((await objects.Session.Read((document, _) => StepExport.Write(document))).Error);

        // A new size of the hollow, with walls of 2: its corner is on the plane of the cut.
        await objects.Session.Apply(new SetBoxSizeCommand { BoxId = inner, SizeX = 96, SizeY = 56, SizeZ = 26 });
        Assert.Equal(DiagnosticCodes.FeatureSizeRebuildFailed, await objects.Session.Read((document, _) => document.Bodies.Single().Fault?.Code));

        var second = await Box(objects);
        var thin = await objects.Cut(second, await objects.Block(-48, 48, -28, 28, -13, 13));
        foreach (var size in new[] { 3.999, 4, 4.001 })
            await Refused(objects, thin, Edge(second, "+y", "+z"), size, DiagnosticCodes.EdgeNoRoom);
        await objects.Made(new ChamferEdgesCommand { BodyId = thin, Edges = Edge(second, "+y", "+z"), Size = 3.9 });

        // One face of a closed hollow is on the plane of the cut.
        var cube = await objects.Made(new CreateBoxCommand { SizeX = 40, SizeY = 40, SizeZ = 40 });
        var wedge = await objects.Moved(await objects.Profile(20, (10, 10), (18, 12), (12, 18)), 0, 0, -10);
        await Refused(objects, await objects.Cut(cube, wedge), Edge(cube, "+x", "+y"), 10, DiagnosticCodes.EdgeNoRoom);

        // A hollow of 0.04 mm inside a cut of 25 mm on 1000 mm.
        var bar = await objects.Made(new CreateBoxCommand { SizeX = 1000, SizeY = 60, SizeZ = 60 });
        await Refused(objects, await objects.Cut(bar, await objects.Block(0, 0.04, 25, 25.04, 25, 25.04)), Edge(bar, "+y", "+z"), 25, DiagnosticCodes.EdgeNoRoom);
    }

    // ADR-0301 item 5: the tool goes a little outside the two faces, so a wall on the face just after the cut would lose its foot. The wall stands
    // on a box, or in one sketch turned by 35 degrees.
    [NativeManifoldFact]
    public async Task A_Wall_Just_After_The_Cut_Is_Refused()
    {
        using var objects = new PlantedObjects();
        foreach (var gap in new[] { 0.001, 0.1, 0.15 })
        {
            var box = await Box(objects);
            var walled = await objects.Joined(box, await objects.Block(-50, 50, 0, 20 - gap, 15, 35));
            await Refused(objects, walled, $"{Face(box, "+y")},{Face(box, "+z")}", 10, DiagnosticCodes.EdgeNoRoom);
        }

        var free = await Box(objects);
        var good = await objects.Joined(free, await objects.Block(-50, 50, 0, 19.8, 15, 35));
        good = await objects.Made(new ChamferEdgesCommand { BodyId = good, Edges = $"{Face(free, "+y")},{Face(free, "+z")}", Size = 10 });
        Assert.Equal(180000 + (100 * 19.8 * 20) - 5000, await Volume(objects.Session, good), 6);

        var (c, s) = (0.8191520442889918, 0.573576436351046);
        (double X, double Y) Turned(double x, double y) => ((x * c) - (y * s), (x * s) + (y * c));
        foreach (var (foot, accepted) in new[] { (10.05, false), (10.2, true) })
        {
            var (body, sides) = await Extruded(objects, [Turned(0, 0), Turned(40, 0), Turned(40, 40), Turned(foot, 40), Turned(foot, 20), Turned(0, 20)], 30, -1);
            var edge = $"{Face(body, "side", sides[4])},{Face(body, "side", sides[5])}";
            if (accepted)
                Assert.Equal((800 + ((40 - foot) * 20) - 50) * 30, await Volume(objects.Session, await objects.Made(new ChamferEdgesCommand { BodyId = body, Edges = edge, Size = 10 })), 6);
            else
                await Refused(objects, body, edge, 10, DiagnosticCodes.EdgeNoRoom);
        }
    }

    // ADR-0301 item 4: two blocks side by side have two names on each plane, and one name gives a part of the edge only.
    [NativeManifoldFact]
    public async Task An_Edge_That_Goes_On_Under_Another_Name_Is_Refused_With_That_Reason()
    {
        using var objects = new PlantedObjects();
        var first = await objects.Made(new CreateBoxCommand { SizeX = 50, SizeY = 20, SizeZ = 20 });
        var second = await objects.Made(new CreateBoxCommand { SizeX = 50, SizeY = 20, SizeZ = 20 });
        var both = await objects.Joined(first, await objects.Moved(second, 50, 0, 0));
        foreach (var box in new[] { first, second })
        {
            var edge = $"{Face(box, "+y")},{Face(box, "+z")}";
            await Refused(objects, both, edge, 2, DiagnosticCodes.EdgeInvalid);
            var result = await objects.Session.Apply(new ChamferEdgesCommand { BodyId = both, Edges = edge, Size = 2 });
            Assert.Contains("other names", result.Error!.Message, StringComparison.Ordinal);
        }

        // The way of docs/limits.md: each block takes its cut before the union.
        Guid[] cuts = [await objects.Made(new CreateBoxCommand { SizeX = 50, SizeY = 20, SizeZ = 20 }), await objects.Made(new CreateBoxCommand { SizeX = 50, SizeY = 20, SizeZ = 20 })];
        for (var i = 0; i < 2; i++)
            cuts[i] = await objects.Made(new ChamferEdgesCommand { BodyId = cuts[i], Edges = $"{Face(cuts[i], "+y")},{Face(cuts[i], "+z")}", Size = 2 });
        Assert.Equal(40000 - 200, await Volume(objects.Session, await objects.Joined(cuts[0], await objects.Moved(cuts[1], 50, 0, 0))), 6);
    }

    // ADR-0301 item 4: a torus gives no curve, and one flat facet of it is still a curved face.
    [NativeManifoldFact]
    public async Task The_Face_Of_A_Torus_Is_Curved()
    {
        using var objects = new PlantedObjects();
        var torus = await objects.Made(new CreateTorusCommand { Radius = 30, TubeRadius = 10 });
        Assert.True(await objects.Session.Read((document, _) => FlatCut.Curved(KernelWalk.Of(SectionView.Live(document)), torus)(new FaceTag(torus, "surface"))));
    }

    // The faces of a turned sketch are not exact numbers. The cut has its volume, on a placed body too, and the body keeps its name.
    [NativeManifoldFact]
    public async Task A_Turned_And_Placed_Body_Takes_The_Cut()
    {
        using var objects = new PlantedObjects();
        var (c, s) = (0.8660254037844386, 0.5);
        (double X, double Y)[] corners = [(0, 0), (40 * c, 40 * s), ((40 * c) - (20 * s), (40 * s) + (20 * c)), (-20 * s, 20 * c)];
        var (body, sides) = await Extruded(objects, corners, 7.3, -1);
        await objects.Session.Apply(new RenameBodyCommand { BodyId = body, NewName = "Bar" });
        await objects.Session.Apply(new PlaceBodyCommand { BodyId = body, Qw = 0.75, Qx = 0.25, Qy = 0.5, Qz = -0.375, Dx = 3, Dy = 4, Dz = 5 });

        var cut = await objects.Made(new ChamferEdgesCommand { BodyId = body, Edges = $"{Face(body, "side", sides[0])},{Face(body, "end")}|{Face(body, "side", sides[0])},{Face(body, "side", sides[1])}", Size = 1.5 });

        Assert.Equal((800 * 7.3) - (1.125 * 47.3) + (1.5 * 1.5 * 1.5 / 3), await Volume(objects.Session, cut), 6);
        // The exact corners are the same on each system (order.md, group H: a hash inside a unit test until the next change of the probe).
        var corner = await objects.Session.Read((document, _) => KernelProjection.Of(SectionView.Live(document), cut).Solid!.Polygons.SelectMany(piece => piece.Vertices)
            .Select(vertex => vertex.ToDoubles()).Select(p => FormattableString.Invariant($"{p.X:R} {p.Y:R} {p.Z:R}")).Distinct().Order(StringComparer.Ordinal).ToList());
        Assert.Equal("541C81CB08CF1A80", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', corner))))[..16]);
        Assert.Equal("Bar", await objects.Session.Read((document, _) => document.Bodies.Single().Name));
    }

    // ADR-0301 item 8: a new size with no room for the cut keeps the last solid and says the reason. The next size repairs the body.
    [NativeManifoldFact]
    public async Task A_New_Size_With_No_Room_Keeps_The_Last_Solid()
    {
        // The message enters the Document, so it has the same digits on each computer.
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
        using var objects = new PlantedObjects();
        var box = await Box(objects);
        var body = await objects.Made(new ChamferEdgesCommand { BodyId = box, Edges = $"{Face(box, "+y")},{Face(box, "+z")}", Size = 19.5 });

        var result = await objects.Session.Apply(new SetBoxSizeCommand { BoxId = box, SizeX = 100, SizeY = 60, SizeZ = 19.5 });

        Assert.Equal(CommandStatus.Applied, result.Status);
        var fault = await objects.Session.Read((document, _) => document.Bodies.Single().Fault);
        Assert.Equal(DiagnosticCodes.FeatureSizeRebuildFailed, fault?.Code);
        Assert.Contains("does not have more than 19.5 mm", fault!.Message, StringComparison.Ordinal);
        var mesh = await objects.Asked<Tessellation>(new GetTessellationQuery { BodyId = body });
        Assert.Equal(180000 - 19012.5, ManifoldTessellationTests.SignedVolume(mesh), 6);

        await objects.Session.Apply(new SetBoxSizeCommand { BoxId = box, SizeX = 100, SizeY = 60, SizeZ = 25 });
        Assert.Null(await objects.Session.Read((document, _) => document.Bodies.Single().Fault));
        Assert.Equal(150000 - 19012.5, await Volume(objects.Session, body), 6);
    }

    // ADR-0301 item 7: two names can share one plane. The cut then removes the whole face of one name, and a datum on it gets a fault.
    [NativeManifoldFact]
    public async Task A_Datum_On_A_Face_That_The_Chamfer_Removes_Gets_A_Fault()
    {
        using var objects = new PlantedObjects();
        var low = await objects.Block(0, 10, 0, 10, 0, 8);
        var high = await objects.Made(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 2 });
        var narrow = await objects.Made(new CreateDatumCommand { FeatureId = high, Element = "+y" }, "datumId");
        var top = await objects.Made(new CreateDatumCommand { FeatureId = high, Element = "+z" }, "datumId");
        var both = await objects.Joined(low, await objects.Moved(high, 5, 5, 9));

        var cut = await objects.Made(new ChamferEdgesCommand { BodyId = both, Edges = $"{Face(high, "+y")},{Face(high, "+z")}", Size = 3 });

        Assert.Equal(1000 - 45, await Volume(objects.Session, cut), 6);
        var datums = await objects.Session.Read((document, _) => document.Datums.ToDictionary(datum => datum.Id));
        Assert.NotNull(datums[narrow].Fault);
        Assert.Null(datums[top].Fault);
    }
}
