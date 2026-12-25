using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Export;
using Design.Core.Features;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Geometry.Manifold;
using Design.Kernel;
using Design.Tests.Geometry;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace Design.Tests.Export;

// ADR-0070 (phase K6a, TASK-0200): the live bodies as one STEP file of AP214, from the B-Rep of the owned kernel, from
// the engine, the route and the command line. ADR-0070 names this file in enforced-by. Each test reads the file back
// with StepReader and compares the counts of its faces, edges and vertices with Brep.Of.
public sealed class StepExportTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("3de-step-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static DocumentSession Session(IGeometryBackend backend) => new(DesignHosting.CreateDefault(backend));

    private static KernelSolid Box(Rational x, Rational y, Rational z) => KernelSolid.Box(Guid.NewGuid(), x, y, z);

    private static byte[] Written(params (Guid Body, Brep Brep)[] solids)
    {
        var (content, error) = StepExport.Write(solids);
        Assert.True(error is null, $"{error?.Code} {error?.Message}");
        return content!;
    }

    // The checks of each solid of the file against the B-Reps: the solids of each body in order, with their voids, and for
    // each body the counts of its faces, edges and vertices, and the point of each vertex.
    private static StepReader Matches(byte[] file, params (Guid Body, Brep Brep)[] solids)
    {
        var step = StepReader.Parse(file);
        var written = step.Solids();
        Assert.Equal(solids.Select(solid => $"'{solid.Body:D}'").Distinct(), written.Select(id => (string)step.Instances[id].Attributes[0]).Distinct());
        foreach (var (body, brep) in solids)
        {
            var (faces, edges, vertices, shells) = (0, 0, 0, 0);
            foreach (var solid in written.Where(id => (string)step.Instances[id].Attributes[0] == $"'{body:D}'"))
            {
                var counts = step.Solid(solid);
                (faces, edges, vertices, shells) = (faces + counts.Faces, edges + counts.Edges, vertices + counts.Vertices, shells + 1 + step.Voids(solid).Count);
            }

            Assert.Equal((brep.Faces.Count, brep.Edges.Count, brep.Vertices.Count, brep.Shells.Count), (faces, edges, vertices, shells));
        }

        Assert.Equal(solids.Sum(solid => solid.Brep.Faces.Count), step.Count("ADVANCED_FACE"));
        Assert.Equal(solids.Sum(solid => solid.Brep.Edges.Count), step.Count("EDGE_CURVE"));
        Assert.Equal(solids.Sum(solid => solid.Brep.Vertices.Count), step.Count("VERTEX_POINT"));
        Assert.Equal(solids.Sum(solid => solid.Brep.Holes), step.Count("FACE_BOUND"));
        Assert.Equal(
            solids.SelectMany(solid => solid.Brep.Vertices).Select(vertex => vertex.ToDoubles()),
            step.Of("VERTEX_POINT").Select(step.Vertex));

        // Each vertex of each face lies on the plane of the face. The normal of the plane points out of the solid as the
        // normal of the kernel does, and a face of a void points the other way, out of the void.
        var faceIds = step.Of("ADVANCED_FACE").ToList();
        var kernelFaces = solids.SelectMany(solid => solid.Brep.Faces).ToList();
        var voidFaces = written.SelectMany(step.Voids).SelectMany(shell => shell).ToHashSet();
        for (var f = 0; f < faceIds.Count; f++)
        {
            var (origin, normal) = step.Plane(faceIds[f]);
            var (nx, ny, nz) = kernelFaces[f].Plane.Normal.ToDoubles();
            var side = voidFaces.Contains(faceIds[f]) ? -1 : 1;
            Assert.True(side * ((normal.X * nx) + (normal.Y * ny) + (normal.Z * nz)) > 0, $"The plane of the face {f} faces the wrong side.");
            Assert.Equal(1, Math.Sqrt((normal.X * normal.X) + (normal.Y * normal.Y) + (normal.Z * normal.Z)), 12);
            foreach (var (_, uses) in step.Loops(faceIds[f]))
            {
                foreach (var use in uses)
                {
                    var p = step.Vertex(step.Ends(use).Start);
                    var distance = ((p.X - origin.X) * normal.X) + ((p.Y - origin.Y) * normal.Y) + ((p.Z - origin.Z) * normal.Z);
                    Assert.True(Math.Abs(distance) < 1e-9, $"A vertex of the face {f} is {distance} mm from its plane.");
                }
            }
        }

        return step;
    }

    // Items 1 and 2: a box reads back as one solid with 6 faces, 12 edges and 8 vertices, each one at its point, with the
    // header of AP214 and the units in millimetres.
    [Fact]
    public void A_Box_Reads_Back_With_The_Counts_Of_Its_Brep()
    {
        var body = Guid.NewGuid();
        var brep = Brep.Of(Box(10, 20, 30));

        var step = Matches(Written((body, brep)), (body, brep));

        Assert.Equal((6, 12, 8), (brep.Faces.Count, brep.Edges.Count, brep.Vertices.Count));
        Assert.Contains("FILE_SCHEMA(('AUTOMOTIVE_DESIGN { 1 0 10303 214 1 1 1 1 }'));", step.Header, StringComparison.Ordinal);
        Assert.Contains(step.Of("CARTESIAN_POINT"), id => step.Point(id) == (5, 10, 15));
        Assert.Equal(1, step.Count("ADVANCED_BREP_SHAPE_REPRESENTATION"));
        Assert.Equal(6, step.Count("PLANE"));
    }

    // Item 2: a cut gives a face with a hole, as a FACE_BOUND after its FACE_OUTER_BOUND; a cut across a body gives two
    // solids of one body; an extrude of a concave profile gives its faces; two bodies give their solids in their order.
    [Fact]
    public void A_Hole_A_Split_And_A_Concave_Extrude_Read_Back()
    {
        var plate = Brep.Of(PlanarBoolean.Subtract(Box(10, 10, 2), Box(4, 4, 6))!);
        var split = Brep.Of(PlanarBoolean.Subtract(Box(10, 10, 10), Box(2, 20, 20))!);
        var ell = new[] { (0, 0), (6, 0), (6, 2), (2, 2), (2, 5), (0, 5) }
            .Select(p => new ProfileVertex(p.Item1, p.Item2, Guid.NewGuid())).ToList();
        var extrude = Brep.Of(KernelSolid.Extrude(Guid.NewGuid(), ell, new Vector3R(0, 0, 0), new Vector3R(1, 0, 0), new Vector3R(0, 1, 0), new Vector3R(0, 0, 1), 3));
        var bodies = new[] { (Guid.NewGuid(), plate), (Guid.NewGuid(), split), (Guid.NewGuid(), extrude) };

        Matches(Written(bodies), bodies);

        Assert.Equal(2, plate.Holes);
        Assert.Equal(2, split.Shells.Count);
        Assert.Equal(8, extrude.Faces.Count);
    }

    // Item 2 (phase K6b, TASK-0201): a void inside a body is a BREP_WITH_VOIDS whose ORIENTED_CLOSED_SHELL turns the
    // void; two voids in one solid are two shells of it.
    [Fact]
    public void A_Void_Is_A_Brep_With_Voids()
    {
        var body = Guid.NewGuid();
        var hollow = Brep.Of(PlanarBoolean.Subtract(Box(10, 10, 10), Box(2, 2, 2))!);
        var twice = Brep.Of(PlanarBoolean.Subtract(
            PlanarBoolean.Subtract(Box(20, 10, 10), Box(2, 2, 2).Translate(new Vector3R(-5, 0, 0)))!,
            Box(2, 2, 2).Translate(new Vector3R(5, 0, 0)))!);
        var other = Guid.NewGuid();

        var step = Matches(Written((body, hollow), (other, twice)), (body, hollow), (other, twice));

        Assert.Equal((2, 3), (hollow.Shells.Count, twice.Shells.Count));
        Assert.Equal([1, 2], step.Solids().Select(solid => step.Voids(solid).Count));
        Assert.Equal(0, step.Count("MANIFOLD_SOLID_BREP"));
    }

    // Item 2: a void that holds a solid that holds a void. The inner void belongs to the inner solid, the smallest outer
    // shell that holds it, so the file has two solids with one void each.
    [Fact]
    public void A_Void_Belongs_To_The_Smallest_Solid_That_Holds_It()
    {
        // A box of 20 minus a hollow box of 12 with a cavity of 8 leaves a hollow box of 20 with a box of 8 in its cavity;
        // a box of 2 then makes a void in the box of 8.
        var body = Guid.NewGuid();
        var shell = PlanarBoolean.Subtract(Box(12, 12, 12), Box(8, 8, 8))!;
        var nested = Brep.Of(PlanarBoolean.Subtract(PlanarBoolean.Subtract(Box(20, 20, 20), shell)!, Box(2, 2, 2))!);

        var step = Matches(Written((body, nested)), (body, nested));

        double Largest(IReadOnlyList<int> faces) => faces
            .SelectMany(face => step.Loops(face).SelectMany(loop => loop.Uses))
            .Select(use => step.Vertex(step.Ends(use).Start).X)
            .Max();
        Assert.Equal(4, nested.Shells.Count);
        Assert.Equal(
            [(10.0, 6.0), (4.0, 1.0)],
            step.Solids().Select(solid => (Largest(step.Faces(solid)), Largest(Assert.Single(step.Voids(solid))))).OrderByDescending(pair => pair.Item1));
    }

    // Finding E152 of the codebase review of 2026-11-06 (b) (TASK-0224): an L of 20 by 10 by 10 has a step face at z = 0
    // for x from 0 to 10. A void of 2 at x = -6 to -4 and z = -2 to 0 has its first vertex (-4, -1, 0) on the plane of
    // that step, far from it. A ray from a point on a plane starts on that plane in each direction, so each of the eight
    // rays gave no count, and the export refused the body with "no ray of the test of a void passes clear of the edges".
    [Fact]
    public void A_Void_Level_With_A_Distant_Face_Is_A_Brep_With_Voids()
    {
        var ell = PlanarBoolean.Subtract(Box(20, 10, 10), Box(10, 10, 10).Translate(new Vector3R(5, 0, 5)))!;
        var shell = Brep.Of(ell).Shells[0];
        Assert.True(StepExport.Inside(Brep.Of(ell), shell, new Vector3R(-5, 0, 0)));

        var body = Guid.NewGuid();
        var hollow = Brep.Of(PlanarBoolean.Subtract(ell, Box(2, 2, 2).Translate(new Vector3R(-5, 0, -1)))!);

        var step = Matches(Written((body, hollow)), (body, hollow));

        Assert.Equal(2, hollow.Shells.Count);
        Assert.Single(Assert.Single(step.Solids(), solid => step.Instances[solid].Name == "BREP_WITH_VOIDS") is var solid ? step.Voids(solid) : []);
    }

    // Item 2: a ray that meets an edge goes to the next direction. The first ray from (-2, 2, -2) meets the edge of the box
    // at (5, 5, 0), so it gives no count, and the second ray crosses the face +y once. A point out of the box is outside.
    [Fact]
    public void A_Ray_That_Meets_An_Edge_Goes_To_The_Next_Direction()
    {
        var box = Brep.Of(Box(10, 10, 10));
        var shell = Assert.Single(box.Shells);
        var point = new Vector3R(-2, 2, -2);

        Assert.Equal(new Vector3R(7, 3, 2), StepExport.Rays[0]);
        Assert.Null(StepExport.Crossings(box, shell, point, StepExport.Rays[0]));
        Assert.Equal(1, StepExport.Crossings(box, shell, point, StepExport.Rays[1]));
        Assert.True(StepExport.Inside(box, shell, point));
        Assert.False(StepExport.Inside(box, shell, new Vector3R(-6, 2, -2)));
    }

    // Item 3: a B-Rep with a coordinate that a double does not hold gives E-EXPORT-BODY-FAILED with the body, and no
    // file.
    [Fact]
    public void A_Coordinate_Out_Of_The_Range_Of_A_Double_Is_Refused()
    {
        var body = Guid.NewGuid();
        var huge = new Rational(new System.Numerics.BigInteger(double.MaxValue) * 4, System.Numerics.BigInteger.One);
        var far = Brep.Of(Box(1, 1, 1).Translate(new Vector3R(huge, 0, 0)));

        var (content, error) = StepExport.Write([(body, far)]);

        Assert.Null(content);
        Assert.Equal(DiagnosticCodes.ExportBodyFailed, error?.Code);
        Assert.Contains(body.ToString(), error!.Message, StringComparison.Ordinal);
    }

    private static void Refused(Brep brep, string reason)
    {
        var body = Guid.NewGuid();
        var (content, error) = StepExport.Write([(body, brep)]);

        Assert.Null(content);
        Assert.Equal(DiagnosticCodes.ExportBodyFailed, error?.Code);
        Assert.Equal($"The STEP export does not write the body '{body}': {reason}", error!.Message);
    }

    // Finding E143 of the codebase review of 2026-11-06 (TASK-0197), item 3: the diamond of E137 touches the side +x of the
    // plate along the edge x = 5, y = 0. Only the two walls of the diamond hold that edge, and it lies inside the face +x
    // of the plate, so the solid is pinched along it. Each edge has one coedge in each direction, and the export wrote
    // the file as a MANIFOLD_SOLID_BREP.
    [Fact]
    public void A_Solid_Pinched_Along_An_Edge_Is_Refused()
    {
        var diamond = new[] { (5, 0), (3, 1), (1, 0), (3, -1) }.Select(p => new ProfileVertex(p.Item1, p.Item2, Guid.NewGuid())).ToList();
        var tool = KernelSolid.Extrude(Guid.NewGuid(), diamond, new Vector3R(0, 0, -5), new Vector3R(1, 0, 0), new Vector3R(0, 1, 0), new Vector3R(0, 0, 1), 10);
        var brep = Brep.Of(PlanarBoolean.Subtract(Box(10, 10, 2), tool)!);

        Assert.True(brep.Valid);
        Refused(brep, "an edge of its B-Rep lies inside a face that does not hold it, so the solid is pinched along that edge.");
    }

    // Finding E145 of the codebase review of 2026-11-06 (TASK-0197), item 3: two boxes cut two opposite quadrants out of a
    // plate, and the two quadrants that stay share the edge x = 0, y = 0. That edge has four faces, and the reason said
    // "not closed".
    [Fact]
    public void An_Edge_Of_Four_Faces_Is_Refused_With_Its_Reason()
    {
        var first = Box(6, 6, 4).Translate(new Vector3R(3, 3, 0));
        var second = Box(6, 6, 4).Translate(new Vector3R(-3, -3, 0));
        var brep = Brep.Of(PlanarBoolean.Subtract(PlanarBoolean.Subtract(Box(10, 10, 2), first)!, second)!);

        Assert.False(brep.Valid);
        Refused(brep, "an edge of its B-Rep has more than two faces.");
    }

    // Finding E146 of the codebase review of 2026-11-06 (TASK-0197), item 3: a tool moved by 3 and then by -2^-60 leaves a
    // sliver of 2^-60 mm at x = 5. Its exact volume is not zero, but each vertex of the sliver rounds to the double of
    // a vertex of the box, so the file held a solid of zero thickness.
    [Fact]
    public void Two_Vertices_That_Round_To_One_Point_Are_Refused()
    {
        var tiny = new Rational(System.Numerics.BigInteger.One, System.Numerics.BigInteger.Pow(2, 60));
        var tool = Box(4, 20, 20).Translate(new Vector3R(3, 0, 0)).Translate(new Vector3R(-tiny, 0, 0));
        var brep = Brep.Of(PlanarBoolean.Subtract(Box(10, 10, 10), tool)!);

        Assert.Equal(2, brep.Shells.Count);
        Refused(brep, "two vertices of its B-Rep round to one point of a double, so the file would hold an edge of no length.");
    }

    // ADR-0304 item 10: the file joins such vertices only when the solid stays the same. A cut through the box, a slot, a pocket and a hole of 2^-60 mm, and
    // a hollow of that size, would go away or become a wall of no thickness.
    [Theory]
    [InlineData(30, 1, 20)]
    [InlineData(30, 8, 20)]
    [InlineData(4, 8, 20)]
    [InlineData(0, 0, 20)]
    [InlineData(4, 0, 3)]
    [InlineData(0, 1, 0)]
    public void A_Slot_A_Hole_Or_A_Hollow_With_No_Size_Is_Refused(int depth, int middle, int height)
    {
        var tiny = new Rational(System.Numerics.BigInteger.One, System.Numerics.BigInteger.Pow(2, 60));
        var tool = Box(tiny, depth == 0 ? tiny : depth, height == 0 ? tiny : height).Translate(new Vector3R(1, 1, middle));
        var brep = Brep.Of(PlanarBoolean.Subtract(Box(10, 10, 10), tool)!);

        Refused(brep, "two vertices of its B-Rep round to one point of a double, so the file would hold an edge of no length.");
    }

    // Two steps in the top of a box: one of 2^-48 mm, which is two doubles, and one of 2^-60 mm, which is one double. The file joins both.
    [Fact]
    public void A_Step_With_No_Size_Goes_Away_In_The_File()
    {
        var brep = Brep.Of(Stepped(3, 5 - Tiny(48) - Tiny(60), Stepped(1, 5 - Tiny(48), Box(10, 10, 10))));
        var (content, error) = StepExport.Write([(Guid.Empty, "box", brep)]);

        Assert.Null(error);
        var file = StepReader.Parse(content!);
        Assert.Equal((16, 12, 18, 8), (brep.Vertices.Count, file.Count("VERTEX_POINT"), file.Count("EDGE_CURVE"), file.Count("ADVANCED_FACE")));
    }

    // A blind hole changes no count of handles. Two gaps at a corner and one needle hole change it in opposite directions.
    [Fact]
    public void A_Blind_Hole_With_No_Size_And_Two_Errors_That_Cancel_Are_Refused()
    {
        var (t, far) = (Tiny(60), 4 + Tiny(60));
        var blind = PlanarBoolean.Subtract(Box(10, 10, 10), Box(t, t, 8).Translate(new Vector3R(1, 1, 2)))!;
        var needle = PlanarBoolean.Subtract(Box(4, 4, 4), Box(t, t, 20).Translate(new Vector3R(1, 1, 0)))!;
        var three = PlanarBoolean.Union(PlanarBoolean.Union(needle, Box(4, 4, 4).Translate(new Vector3R(far, far, far)))!, Box(4, 4, 4).Translate(new Vector3R(-far, -far, -far)))!;

        Assert.Equal(3, Brep.Of(three).Shells.Count);
        Assert.All(new[] { blind, three }, solid => Refused(Brep.Of(solid), "two vertices of its B-Rep round to one point of a double, so the file would hold an edge of no length."));
    }

    // A hollow ring has the count of corners, edges and faces of nothing, so only its shell shows that it goes away.
    [Fact]
    public void A_Hollow_Ring_With_No_Size_Is_Refused()
    {
        var t = Tiny(48);
        var ring = PlanarBoolean.Subtract(Box(t * 3, t * 3, t), Box(t, t, 1))!;
        var brep = Brep.Of(PlanarBoolean.Subtract(Stepped(3, 5 - Tiny(60), Box(10, 10, 10)), ring.Translate(new Vector3R(1, 1, 4)))!);

        Assert.Equal((2, 28, 42, 18, 2), (brep.Shells.Count, brep.Vertices.Count, brep.Edges.Count, brep.Faces.Count, brep.Holes));
        Refused(brep, "two vertices of its B-Rep round to one point of a double, so the file would hold an edge of no length.");
    }

    private static Rational Tiny(int power) => new(System.Numerics.BigInteger.One, System.Numerics.BigInteger.Pow(2, power));

    // The body without its part above the height and beyond the x.
    private static KernelSolid Stepped(int x, Rational height, KernelSolid body) => PlanarBoolean.Subtract(body, Box(20, 20, 20).Translate(new Vector3R(x + 10, 0, height + 10)))!;

    // Item 1: a real has a point and the shortest form that reads back to the same double; minus zero is zero.
    [Theory]
    [InlineData(0.0, "0.")]
    [InlineData(1.0, "1.")]
    [InlineData(-2.5, "-2.5")]
    [InlineData(100.0, "100.")]
    [InlineData(0.1, "0.1")]
    [InlineData(1e-5, "1.E-05")]
    [InlineData(1e16, "10000000000000000.")]
    [InlineData(1.5e300, "1.5E+300")]
    [InlineData(0.30000000000000004, "0.30000000000000004")]
    public void A_Real_Has_A_Point_And_Reads_Back(double value, string text)
    {
        Assert.Equal(text, StepExport.Real(value));
        Assert.Equal(value, double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture));
        Assert.Equal("0.", StepExport.Real(-0.0));
    }

    // Item 1: the bytes of a fixed body are the same in each culture and on each platform. The pipeline runs this test on
    // Windows, Linux and macOS, so the hash is the proof of the platforms; a culture with a decimal comma gives the same
    // bytes. The hash changes only with a change of ADR-0070.
    [Fact]
    public void The_Bytes_Are_The_Same_In_Each_Culture_And_On_Each_Platform()
    {
        var body = new Guid("6f1c2a4e-0b7d-4e59-9a3c-1d2e3f405162");
        var feature = new Guid("0a1b2c3d-4e5f-4a6b-8c7d-9e0f1a2b3c4d");
        var solid = PlanarBoolean.Subtract(
            KernelSolid.Box(feature, Rational.FromDouble(10.1), 20, 3),
            KernelSolid.Box(Guid.Empty, Rational.FromDouble(0.7), 2, 10).Translate(Vector3R.FromDoubles(1.0 / 3, 0.25, 0)))!;
        var invariant = Written((body, Brep.Of(solid)));

        var culture = CultureInfo.CurrentCulture;
        byte[] french;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
            french = Written((body, Brep.Of(solid)));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        Assert.Equal(invariant, french);
        Assert.Equal(ExpectedHash, Convert.ToHexString(SHA256.HashData(invariant)));
    }

    // The SHA-256 of the file of The_Bytes_Are_The_Same_In_Each_Culture_And_On_Each_Platform.
    private const string ExpectedHash = "635139E40F93DE453BDC9FFAEC70321E67026287694DCCC5BC1075453161FB15";

    // Item 2: the engine writes each live body from the owned kernel: a box, an extrude of a sketch, a translate and a cut,
    // with the counts of the B-Rep of each body. The export changes neither the version nor the log.
    [NativeManifoldFact]
    public async Task The_Engine_Writes_Each_Live_Body_From_The_Owned_Kernel()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var plate = await Body(session, new CreateBoxCommand { SizeX = 20, SizeY = 10, SizeZ = 2 });
        var tool = await Body(session, new CreateBoxCommand { SizeX = 4, SizeY = 4, SizeZ = 10 });
        var moved = await Body(session, new TranslateCommand { BodyId = tool, Dx = 3, Dy = 0, Dz = 0 });
        await Body(session, new SubtractCommand { MinuendBodyId = plate, SubtrahendBodyId = moved });
        var sketch = await Output(session, new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        var corners = new[] { (30.0, 0.0), (36.0, 0.0), (36.0, 4.0), (30.0, 4.0) };
        var points = new List<Guid>();
        foreach (var (x, y) in corners)
            points.Add(await Output(session, new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId"));
        for (var i = 0; i < points.Count; i++)
            await Output(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Count] }, "lineId");
        await Body(session, new ExtrudeCommand { SketchId = sketch, Distance = 5 });

        var before = await session.Read((document, _) => document.Version);
        var (content, error) = await session.ReadGeometry((document, _) => StepExport.Write(document));
        var solids = await session.ReadGeometry((document, _) => document.Bodies
            .OrderBy(body => body.Handle.Id)
            .Select(body => (body.Handle.Id, Brep.Of(KernelProjection.Of(SectionView.Live(document), body.Handle.Id).Solid!)))
            .ToArray());

        Assert.True(error is null, $"{error?.Code} {error?.Message}");
        Assert.Equal(2, solids.Length);
        Matches(content!, solids);
        Assert.Equal(before, await session.Read((document, _) => document.Version));
    }

    // ADR-0269 item 2 (phase K6d, TASK-0586): a name is a string of ISO 10303-21 in ASCII. An apostrophe and a reverse solidus
    // are doubled, a character outside printable ASCII is a directive \X2\ or \X4\ that \X0\ ends, and one run of such
    // characters is one directive.
    [Theory]
    [InlineData("Shelf", "Shelf")]
    [InlineData("Bob's \\ part", "Bob''s \\\\ part")]
    [InlineData("\u00C9tag\u00E8re", "\\X2\\00C9\\X0\\tag\\X2\\00E8\\X0\\re")]
    [InlineData("\u00E9\u00E8", "\\X2\\00E900E8\\X0\\")]
    [InlineData("a\tb", "a\\X2\\0009\\X0\\b")]
    [InlineData("\U0001F600!", "\\X4\\0001F600\\X0\\!")]
    [InlineData("\u00E9\U0001F600", "\\X2\\00E9\\X0\\\\X4\\0001F600\\X0\\")]
    [InlineData("", "")]
    public void A_Name_Is_A_String_Of_The_Standard_In_Ascii(string name, string text)
        => Assert.Equal(text, StepExport.Text(name));

    // ADR-0269 item 1: the solid of a body with a name has that name, and the solid of a body with no name has the identifier of
    // its body, as before K6d; the file stays ASCII.
    [NativeManifoldFact]
    public async Task Each_Solid_Has_The_Name_Of_Its_Body_Or_Its_Identifier()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var named = await Body(session, new CreateBoxCommand { SizeX = 20, SizeY = 10, SizeZ = 2 });
        var plain = await Body(session, new CreateBoxCommand { SizeX = 4, SizeY = 4, SizeZ = 4 });
        Assert.Equal(CommandStatus.Applied, (await session.Apply(new RenameBodyCommand { BodyId = named, NewName = "Bob's \u00E9tag\u00E8re" })).Status);

        var (content, error) = await session.ReadGeometry((document, _) => StepExport.Write(document));

        Assert.True(error is null, $"{error?.Code} {error?.Message}");
        Assert.All(content!, value => Assert.True(value < 0x80, $"The byte {value} is not ASCII."));
        var text = Encoding.ASCII.GetString(content!);
        Assert.Contains("MANIFOLD_SOLID_BREP('Bob''s \\X2\\00E9\\X0\\tag\\X2\\00E8\\X0\\re',", text, StringComparison.Ordinal);
        Assert.Contains($"MANIFOLD_SOLID_BREP('{plain:D}',", text, StringComparison.Ordinal);
        Assert.DoesNotContain($"'{named:D}'", text, StringComparison.Ordinal);
        Assert.Equal(2, StepReader.Parse(content!).Count("MANIFOLD_SOLID_BREP"));
    }

    // Items 2 and 3: a body with a fault gives E-EXPORT-BODY-FAILED with its reason, and a document with no body gives a
    // file with no solid.
    [NativeManifoldFact]
    public async Task A_Body_With_A_Fault_Is_Refused_And_No_Body_Gives_No_Solid()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var (empty, emptyError) = await session.ReadGeometry((document, _) => StepExport.Write(document));
        var sketch = await Output(session, new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        var corners = new[] { (1.0, 2.0), (11.0, 2.0), (11.0, 8.0), (1.0, 8.0) };
        var points = new List<Guid>();
        foreach (var (x, y) in corners)
            points.Add(await Output(session, new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId"));
        for (var i = 0; i < points.Count; i++)
            await Output(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Count] }, "lineId");
        var body = await Body(session, new ExtrudeCommand { SketchId = sketch, Distance = 3 });

        // The second corner moves above the third, so two lines cross and the rebuild gives the body a fault.
        await session.Apply(new MoveSketchPointCommand { SketchId = sketch, PointId = points[1], X = 5, Y = 12 });
        var (content, error) = await session.ReadGeometry((document, _) => StepExport.Write(document));

        Assert.Null(emptyError);
        Assert.Equal(0, StepReader.Parse(empty!).Count("MANIFOLD_SOLID_BREP"));
        Assert.Null(content);
        Assert.Equal(DiagnosticCodes.ExportBodyFailed, error?.Code);
        Assert.Contains(body.ToString(), error!.Message, StringComparison.Ordinal);
    }

    // Item 4: GET /export/step gives the bytes of the writer as model/step, and a body that the export does not write
    // gives 422 with the envelope. Since K6b a void is written, so a body with a fault is the body that is refused.
    [NativeManifoldFact]
    public async Task The_Route_Gives_The_File_And_422_For_A_Body_It_Does_Not_Write()
    {
        var host = new DesignHost(new ManifoldGeometryBackend());
        await Body(host.Session, new CreateBoxCommand { SizeX = 10, SizeY = 20, SizeZ = 30 });
        await using var app = await StartSurface(host);
        using var http = new HttpClient();

        using var file = await http.GetAsync(app.Urls.First() + "/export/step");
        var expected = (await host.Session.ReadGeometry((document, _) => StepExport.Write(document))).Content;

        var sketch = await Output(host.Session, new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        var points = new List<Guid>();
        foreach (var (x, y) in new[] { (1.0, 2.0), (11.0, 2.0), (11.0, 8.0), (1.0, 8.0) })
            points.Add(await Output(host.Session, new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId"));
        for (var i = 0; i < points.Count; i++)
            await Output(host.Session, new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Count] }, "lineId");
        await Body(host.Session, new ExtrudeCommand { SketchId = sketch, Distance = 3 });
        await host.Session.Apply(new MoveSketchPointCommand { SketchId = sketch, PointId = points[1], X = 5, Y = 12 });
        using var refused = await http.GetAsync(app.Urls.First() + "/export/step");

        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal("model/step", file.Content.Headers.ContentType?.MediaType);
        Assert.Equal(expected, await file.Content.ReadAsByteArrayAsync());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        Assert.Equal(DiagnosticCodes.ExportBodyFailed, JsonDocument.Parse(await refused.Content.ReadAsStringAsync()).RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    // Item 5: the command line reads a document file and writes its STEP file, with { file, bodies, warnings }; the
    // document file does not change, and a file that cannot be written gives E-EXPORT-WRITE-FAILED.
    [NativeManifoldFact]
    public async Task The_Command_Line_Writes_The_Step_File_Of_A_Document_File()
    {
        var document = Path.Combine(_folder, "part" + DocumentFile.Extension);
        byte[] expected;
        using (var backend = new ManifoldGeometryBackend())
        {
            var session = Session(backend);
            DocumentFile.Create(session, document);
            await Body(session, new CreateBoxCommand { SizeX = 10, SizeY = 20, SizeZ = 30 });
            expected = (await session.ReadGeometry((read, _) => StepExport.Write(read))).Content!;
            session.Close();
        }

        var before = File.ReadAllBytes(document);
        var step = Path.Combine(_folder, "part.step");
        var (exit, output) = Run("export", "step", document, step);
        var (writeExit, writeOutput) = Run("export", "step", document, Path.Combine(_folder, "absent", "part.step"));
        var (usageExit, _) = Run("export", "iges", document, step);

        Assert.Equal(0, exit);
        var result = JsonDocument.Parse(output).RootElement;
        Assert.Equal((step, 1, 0), (result.GetProperty("file").GetString(), result.GetProperty("bodies").GetInt32(), result.GetProperty("warnings").GetArrayLength()));
        Assert.Equal(before, File.ReadAllBytes(document));

        Assert.Equal(expected, File.ReadAllBytes(step));
        Assert.Equal((1, DiagnosticCodes.ExportWriteFailed), (writeExit, JsonDocument.Parse(writeOutput).RootElement.GetProperty("error").GetProperty("code").GetString()));
        Assert.Equal(2, usageExit);
    }

    private static async Task<Guid> Output(DocumentSession session, Command command, string name)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(name, out var id) ? id : throw new InvalidOperationException($"No output {name}.");
    }

    private static Task<Guid> Body(DocumentSession session, Command command) => Output(session, command, "bodyId");

    private static (int Exit, string Output) Run(params string[] args)
    {
        var stdout = new StringWriter();
        var exit = global::Design.Cli.Cli.Run(args, stdout, new StringWriter());
        return (exit, stdout.ToString());
    }

    private static async Task<WebApplication> StartSurface(DesignHost host)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.AddDesignSurface(_ => host);
        var app = builder.Build();
        app.MapDesignSurface();
        await app.StartAsync();
        return app;
    }
}
