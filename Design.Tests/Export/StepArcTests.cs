using System.Text;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Export;
using Design.Core.Features;
using Design.Core.Hosting;
using Design.Geometry.Manifold;
using Design.Kernel;
using Design.Tests.Geometry;

namespace Design.Tests.Export;

// ADR-0271 (phase K6f, TASK-0588): the facets of an arc of a sketch that an extrude made are one face on a CYLINDRICAL_SURFACE
// between two arcs of a CIRCLE and two lines in the STEP file; any other set of facets stays planes.
public sealed class StepArcTests
{
    // Items 1 to 3: a square with a half circle on its right side (a bulge) is five planes and one cylindrical face that points
    // away from its axis, with two arcs at the radius; a half circle into the square (a bite) gives a face that points to it.
    [NativeManifoldTheory]
    [InlineData(false, ".T.")]
    [InlineData(true, ".F.")]
    public async Task An_Extruded_Arc_Is_One_Cylindrical_Face_Between_Two_Arcs_And_Two_Lines(bool bite, string sense)
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        await ArcExtrude(session, bite);

        var file = await Written(session);

        Assert.Equal(1, file.Count("CYLINDRICAL_SURFACE"));
        Assert.Equal(5, file.Count("PLANE"));
        Assert.Equal(6, file.Count("ADVANCED_FACE"));
        Assert.Equal(2, file.Count("CIRCLE"));
        Assert.Equal(8, file.Count("VERTEX_POINT"));
        Assert.Equal(12, file.Count("EDGE_CURVE"));
        Assert.Equal(sense, Sense(file));
        foreach (var circle in file.Of("CIRCLE"))
            Assert.Equal(5, StepReader.Real(file.Instances[circle].Attributes[2]));
        Assert.Contains(StepExport.CylindricalDescription, Encoding.ASCII.GetString(await Bytes(session)), StringComparison.Ordinal);
        EachEdgeIsUsedTwiceOneEachWay(file);
        EachCircleTurnsWithItsPlane(file);
        EachArcGoesTheWayOfItsCircle(file);
    }

    // Item 1: a slot of two half circles and two lines is two cylindrical faces, each between two arcs, and a hole through the
    // slot is a third cylindrical face with whole circles.
    [NativeManifoldFact]
    public async Task A_Slot_With_A_Hole_Has_Two_Bands_And_One_Ring()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var sketch = await Output(session, new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        async Task<Guid> Point(double x, double y) => await Output(session, new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId");
        var (a, b, c, d) = (await Point(-10, -4), await Point(10, -4), await Point(10, 4), await Point(-10, 4));
        var (right, left) = (await Point(10, 0), await Point(-10, 0));
        await Output(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = a, EndPointId = b }, "lineId");
        await Output(session, new AddSketchArcCommand { SketchId = sketch, CenterPointId = right, StartPointId = b, EndPointId = c }, "arcId");
        await Output(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = c, EndPointId = d }, "lineId");
        await Output(session, new AddSketchArcCommand { SketchId = sketch, CenterPointId = left, StartPointId = d, EndPointId = a }, "arcId");
        var slot = await Output(session, new ExtrudeCommand { SketchId = sketch, Distance = 6 }, "bodyId");
        var pin = await Output(session, new CreateCylinderCommand { Radius = 1.5, Height = 20 }, "bodyId");
        await Output(session, new SubtractCommand { MinuendBodyId = slot, SubtrahendBodyId = pin }, "bodyId");

        var file = await Written(session);

        Assert.Equal(3, file.Count("CYLINDRICAL_SURFACE"));
        Assert.Equal(4, file.Count("PLANE"));
        Assert.Equal(2 + 2, file.Count("FACE_BOUND"));
        Assert.Equal(6, file.Count("CIRCLE"));
        EachEdgeIsUsedTwiceOneEachWay(file);
        EachCircleTurnsWithItsPlane(file);
        EachArcGoesTheWayOfItsCircle(file);
    }

    // Item 2: the band needs the curve of the design: a radius that the vertices do not have, or an axis that is not at a right
    // angle to the planes of the two arcs, gives no band, and the true curve gives one.
    [NativeManifoldFact]
    public async Task A_Curve_That_The_Facets_Do_Not_Follow_Gives_No_Band()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var bulge = await ArcExtrude(session, bite: false);
        var (brep, curves) = await session.ReadGeometry((document, _) =>
            (Brep.Of(KernelProjection.Of(SectionView.Live(document), bulge).Solid!), KernelProjection.Curves(SectionView.Live(document), bulge)));
        var (tag, curve) = curves.Single();
        IReadOnlyList<StepRings.Band> Bands(SideCurve changed) => StepRings.Bands(brep, new Dictionary<FaceTag, SideCurve> { [tag] = changed }, new HashSet<int>());

        Assert.Equal(4, Assert.Single(Bands(curve)).Runs.Count);
        Assert.Empty(Bands(curve with { Radius = curve.Radius + Rational.FromDouble(1e-6) }));
        Assert.Empty(Bands(curve with { Axis = curve.Axis + new Vector3R(Rational.FromDouble(1e-12), Rational.Zero, Rational.Zero) }));
    }

    // Items 1 and 3: a square with a quarter circle for its corner is one cylindrical face, and each arc of a quarter turn goes
    // the way of its circle.
    [NativeManifoldFact]
    public async Task A_Rounded_Corner_Is_One_Cylindrical_Face_With_Arcs_Of_A_Quarter_Turn()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var sketch = await Output(session, new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        async Task<Guid> Point(double x, double y) => await Output(session, new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId");
        var (p0, p1, p2, p3, p4, centre) = (await Point(0, 0), await Point(10, 0), await Point(10, 5), await Point(5, 10), await Point(0, 10), await Point(5, 5));
        foreach (var (start, end) in new[] { (p0, p1), (p1, p2), (p3, p4), (p4, p0) })
            await Output(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = start, EndPointId = end }, "lineId");
        await Output(session, new AddSketchArcCommand { SketchId = sketch, CenterPointId = centre, StartPointId = p2, EndPointId = p3 }, "arcId");
        await Output(session, new ExtrudeCommand { SketchId = sketch, Distance = 3 }, "bodyId");

        var file = await Written(session);

        Assert.Equal(1, file.Count("CYLINDRICAL_SURFACE"));
        Assert.Equal(6, file.Count("PLANE"));
        Assert.Equal(".T.", Sense(file));
        Assert.Equal(2, EachArcGoesTheWayOfItsCircle(file));
        EachEdgeIsUsedTwiceOneEachWay(file);
    }

    // Item 2: a box that cuts the bulge in two leaves two bands of one arc, and a box that cuts a notch in its top rim gives a
    // band of more than four sides, so in each case the facets stay planes.
    [NativeManifoldTheory]
    [InlineData(10, 2, 20, 16, 5, 0)]
    [InlineData(2, 2, 2, 15, 5, 4)]
    public async Task A_Bulge_That_A_Box_Cuts_Stays_Planes(double sizeX, double sizeY, double sizeZ, double dx, double dy, double dz)
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var bulge = await ArcExtrude(session, bite: false);
        var box = await Output(session, new CreateBoxCommand { SizeX = sizeX, SizeY = sizeY, SizeZ = sizeZ }, "bodyId");
        var moved = await Output(session, new TranslateCommand { BodyId = box, Dx = dx, Dy = dy, Dz = dz }, "bodyId");
        await Output(session, new SubtractCommand { MinuendBodyId = bulge, SubtrahendBodyId = moved }, "bodyId");

        var file = await Written(session);

        Assert.Single(file.Solids());
        Assert.Equal(0, file.Count("CYLINDRICAL_SURFACE"));
        Assert.Equal(0, file.Count("CIRCLE"));
        Assert.Contains(StepExport.Description, Encoding.ASCII.GetString(await Bytes(session)), StringComparison.Ordinal);
        EachEdgeIsUsedTwiceOneEachWay(file);
    }

    // The extrude by 4 of the square (0, 0), (10, 0), (10, 10), (0, 10) whose right side is a half circle about (10, 5): a bulge
    // when the arc goes from (10, 0) to (10, 10) counter-clockwise, and a bite when it goes from (10, 10) to (10, 0).
    private static async Task<Guid> ArcExtrude(DocumentSession session, bool bite)
    {
        var sketch = await Output(session, new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        async Task<Guid> Point(double x, double y) => await Output(session, new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId");
        var (p0, p1, p2, p3, centre) = (await Point(0, 0), await Point(10, 0), await Point(10, 10), await Point(0, 10), await Point(10, 5));
        foreach (var (start, end) in new[] { (p0, p1), (p2, p3), (p3, p0) })
            await Output(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = start, EndPointId = end }, "lineId");
        await Output(session, new AddSketchArcCommand { SketchId = sketch, CenterPointId = centre, StartPointId = bite ? p2 : p1, EndPointId = bite ? p1 : p2 }, "arcId");
        return await Output(session, new ExtrudeCommand { SketchId = sketch, Distance = 4 }, "bodyId");
    }

    // R-0110: the true circle of a hole goes past its facets by 0.0036 mm at a radius of 3 mm. A slope of the plate nearer than that keeps the facets,
    // because the circle would cross the line of the slope in the file.
    [NativeManifoldTheory]
    [InlineData(0.002, 0)]
    [InlineData(0.01, 1)]
    public async Task A_Hole_Beside_A_Slope_Keeps_Its_Facets_When_Its_Circle_Crosses_The_Slope(double gap, int round)
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var sketch = await Output(session, new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        var (cos, sin) = (Math.Cos(Math.PI / 64), Math.Sin(Math.PI / 64));
        async Task<Guid> Point(double along, double beside) => await Output(session, new AddSketchPointCommand { SketchId = sketch, X = (along * cos) - (beside * sin), Y = (along * sin) + (beside * cos) }, "pointId");
        var side = (3 * cos) + gap;
        Guid[] corners = [await Point(side, -10), await Point(side, 10), await Point(-10, 10), await Point(-10, -10)];
        for (var i = 0; i < 4; i++)
            await Output(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = corners[i], EndPointId = corners[(i + 1) % 4] }, "lineId");
        var plate = await Output(session, new ExtrudeCommand { SketchId = sketch, Distance = 6 }, "bodyId");
        var pin = await Output(session, new CreateCylinderCommand { Radius = 3, Height = 20 }, "bodyId");
        await Output(session, new SubtractCommand { MinuendBodyId = plate, SubtrahendBodyId = pin }, "bodyId");

        var file = await Written(session);

        Assert.Equal(round, file.Count("CYLINDRICAL_SURFACE"));
        EachEdgeIsUsedTwiceOneEachWay(file);
    }

    // R-0110: a hole beside a round bite. The gap of the facets is 0.004 mm, and the two true circles cross, so the two rounds keep their facets.
    [NativeManifoldTheory]
    [InlineData(0.004, 0)]
    [InlineData(0.02, 2)]
    public async Task A_Hole_Beside_A_Bite_Keeps_The_Facets_Of_The_Two_When_Their_Circles_Cross(double gap, int round)
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var plate = await ArcExtrude(session, bite: true);
        var (cos, sin) = (Math.Cos(Math.PI / 64), Math.Sin(Math.PI / 64));
        var between = (6 * cos) + gap;
        var pin = await Output(session, new CreateCylinderCommand { Radius = 1, Height = 20 }, "bodyId");
        pin = await Output(session, new TranslateCommand { BodyId = pin, Dx = 10 - (between * cos), Dy = 5 + (between * sin), Dz = 0 }, "bodyId");
        await Output(session, new SubtractCommand { MinuendBodyId = plate, SubtrahendBodyId = pin }, "bodyId");

        var file = await Written(session);

        Assert.Equal(round, file.Count("CYLINDRICAL_SURFACE"));
        EachEdgeIsUsedTwiceOneEachWay(file);
    }

    // Item 3: an arc that goes the way of its circle (.T.) turns counter-clockwise about the axis of the circle from its first
    // vertex to its last, and an arc of .F. turns clockwise.
    private static int EachArcGoesTheWayOfItsCircle(StepReader file)
    {
        var checkedArcs = 0;
        foreach (var id in file.Of("EDGE_CURVE"))
        {
            var edge = file.Instances[id].Attributes;
            var circle = file.Instances[StepReader.Id(edge[3])];
            if (circle.Name != "CIRCLE" || StepReader.Id(edge[1]) == StepReader.Id(edge[2]))
                continue;
            var frame = file.Instances[StepReader.Id(circle.Attributes[1])].Attributes;
            var centre = file.Point(StepReader.Id(frame[1]));
            var axis = Direction(file, StepReader.Id(frame[2]));
            var (start, end) = (file.Vertex(StepReader.Id(edge[1])), file.Vertex(StepReader.Id(edge[2])));
            var (sx, sy, sz) = (start.X - centre.X, start.Y - centre.Y, start.Z - centre.Z);
            var (ex, ey, ez) = (end.X - centre.X, end.Y - centre.Y, end.Z - centre.Z);
            var cross = (axis.X * ((sy * ez) - (sz * ey))) + (axis.Y * ((sz * ex) - (sx * ez))) + (axis.Z * ((sx * ey) - (sy * ex)));
            if (Math.Abs(cross) < 1e-9)
                continue;
            Assert.Equal(cross > 0, (string)edge[4] == ".T.");
            checkedArcs++;
        }

        return checkedArcs;
    }

    // A whole circle that bounds a plane turns counter-clockwise about the normal of the plane in an outer bound, and
    // clockwise in an inner bound, so the plane keeps its side of the solid.
    private static void EachCircleTurnsWithItsPlane(StepReader file)
    {
        var circles = file.Of("EDGE_CURVE").Where(id => file.Instances[StepReader.Id(file.Instances[id].Attributes[3])].Name == "CIRCLE"
            && StepReader.Id(file.Instances[id].Attributes[1]) == StepReader.Id(file.Instances[id].Attributes[2])).ToHashSet();
        foreach (var face in file.Of("ADVANCED_FACE"))
        {
            var surface = file.Instances[StepReader.Id(file.Instances[face].Attributes[2])];
            if (surface.Name != "PLANE")
                continue;
            var normal = Direction(file, StepReader.Id(file.Instances[StepReader.Id(surface.Attributes[1])].Attributes[2]));
            foreach (var bound in StepReader.Items(file.Instances[face].Attributes[1]).Select(StepReader.Id))
            {
                var uses = StepReader.Items(file.Instances[StepReader.Id(file.Instances[bound].Attributes[1])].Attributes[1]).Select(StepReader.Id).ToList();
                var use = file.Instances[uses[0]];
                if (!circles.Contains(StepReader.Id(use.Attributes[3])))
                    continue;
                var circle = file.Instances[StepReader.Id(file.Instances[StepReader.Id(use.Attributes[3])].Attributes[3])];
                var axis = Direction(file, StepReader.Id(file.Instances[StepReader.Id(circle.Attributes[1])].Attributes[2]));
                var counter = ((axis.X * normal.X) + (axis.Y * normal.Y) + (axis.Z * normal.Z) > 0) == ((string)use.Attributes[4] == ".T.");
                Assert.Equal(file.Instances[bound].Name == "FACE_OUTER_BOUND", counter);
            }
        }
    }

    private static (double X, double Y, double Z) Direction(StepReader file, int id)
    {
        var values = StepReader.Items(file.Instances[id].Attributes[1]).Select(StepReader.Real).ToList();
        return (values[0], values[1], values[2]);
    }

    // A closed shell of ISO 10303-42: each EDGE_CURVE is used by two ORIENTED_EDGE, one in each direction.
    private static void EachEdgeIsUsedTwiceOneEachWay(StepReader file)
    {
        var uses = file.Of("ORIENTED_EDGE")
            .Select(id => file.Instances[id].Attributes)
            .GroupBy(attributes => StepReader.Id(attributes[3]))
            .ToDictionary(group => group.Key, group => group.Select(attributes => (string)attributes[4]).Order().ToList());
        Assert.Equal(file.Of("EDGE_CURVE").Order(), uses.Keys.Order());
        Assert.All(uses, pair => Assert.Equal([".F.", ".T."], pair.Value));
    }

    // The sense of the one face on a cylindrical surface.
    private static string Sense(StepReader file)
    {
        var surface = file.Of("CYLINDRICAL_SURFACE").Single();
        var face = file.Of("ADVANCED_FACE").Single(id => StepReader.Id(file.Instances[id].Attributes[2]) == surface);
        return (string)file.Instances[face].Attributes[3];
    }

    private static async Task<StepReader> Written(DocumentSession session)
    {
        var content = await Bytes(session);
        Assert.All(content, value => Assert.True(value < 0x80));
        return StepReader.Parse(content);
    }

    private static async Task<byte[]> Bytes(DocumentSession session)
    {
        var (content, error) = await session.ReadGeometry((document, _) => StepExport.Write(document));
        Assert.True(error is null, $"{error?.Code} {error?.Message}");
        return content!;
    }

    private static DocumentSession Session(IGeometryBackend backend) => new(DesignHosting.CreateDefault(backend));

    private static async Task<Guid> Output(DocumentSession session, Command command, string name)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(name, out var id) ? id : throw new InvalidOperationException($"No output {name}.");
    }
}
