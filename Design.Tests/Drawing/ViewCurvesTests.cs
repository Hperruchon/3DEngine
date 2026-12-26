using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Hosting;
using Design.Geometry.Manifold;
using Design.Kernel;
using Design.Tests.Geometry;

namespace Design.Tests.Drawing;

// ADR-0143 (phase K9b, TASK-0376): the circles of a view from the curves of the design. ADR-0143 names this file in
// enforced-by. The facets of a curved side come from a turn in doubles, so an end of an arc is compared within 1e-9; the
// centre and the radius of a circle come from the design, so they are compared exactly.
public sealed class ViewCurvesTests
{
    private const double Close = 1e-9;

    private static (Rational, Rational)[] Polygon(double radius)
        => [.. CreateCylinderCommandHandler.Circle(radius).Select(p => (Rational.FromDouble(p.X), Rational.FromDouble(p.Y)))];

    // A cylinder of the radius and the height on the z axis, as CreateCylinder makes it, with its curve.
    private static (KernelSolid Solid, FaceTag Tag, SideCurve Curve) Cylinder(Rational radius, Rational height)
    {
        var feature = Guid.NewGuid();
        var curve = new SideCurve(SideCurveKind.Cylinder, new Vector3R(0, 0, -height / 2), new Vector3R(0, 0, height), radius);
        return (KernelSolid.Cylinder(feature, Polygon(radius.ToDouble()), height), new FaceTag(feature, "side"), curve);
    }

    private static IReadOnlyList<ViewLine> Lines(StandardView view, IReadOnlyDictionary<FaceTag, SideCurve> curves, params KernelSolid[] solids)
        => Of([.. solids.Select(solid => (Guid.NewGuid(), Brep.Of(solid)))], ViewFrame.Of(view), curves);

    // Each body of the tests has its own feature, so one curve for each face name is enough here.
    internal static IReadOnlyList<ViewLine> Of(IReadOnlyList<(Guid Id, Brep Solid)> bodies, ViewFrame frame, IReadOnlyDictionary<FaceTag, SideCurve> curves)
        => ViewEdges.Of(bodies, frame, (from body in bodies from curve in curves select (Key: (body.Id, curve.Key), curve.Value)).ToDictionary(entry => entry.Key, entry => entry.Value));

    private static (double X, double Y) D((Rational X, Rational Y) p) => (p.X.ToDouble(), p.Y.ToDouble());

    private static void Near((double X, double Y) expected, (Rational X, Rational Y) actual)
    {
        var (x, y) = D(actual);
        Assert.True(Math.Abs(x - expected.X) < Close && Math.Abs(y - expected.Y) < Close, $"expected {expected}, actual ({x}, {y})");
    }

    // R-0116 (P0.512): a plate with a hole and its copy have the same face names, and a view draws the circle of each one.
    [NativeManifoldFact]
    public async Task A_Copy_Has_Its_Own_Circle()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var plate = await Output(session, new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 5 }, "bodyId");
        var holed = await Output(session, new HoleCommand { BodyId = plate, FeatureId = plate, Element = "+z", X = 3, Y = 0, Z = 2.5, Diameter = 6 }, "bodyId");
        var copy = await Output(session, new AddInstanceCommand { SourceId = holed, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 50, Dy = 0, Dz = 0 }, "bodyId");

        var (top, _) = await session.ReadGeometry((document, _) => ViewEdges.Of(SectionView.Live(document), ViewFrame.Of(StandardView.Top)));
        Assert.Equal([(holed, new ViewCircle((3, 0), 3)), (copy, new ViewCircle((53, 0), 3))], top.Where(line => line.Circle is not null).Select(line => (line.Body, line.Circle!)).OrderBy(circle => circle.Item2.Centre.X));
    }

    // Item 2: from the top, the ends of a cylinder are one whole circle with the centre and the radius of the design.
    [Fact]
    public void A_Cylinder_From_The_Top_Is_One_Whole_Circle()
    {
        var (solid, tag, curve) = Cylinder(10, 20);
        var line = Assert.Single(Lines(StandardView.Top, new Dictionary<FaceTag, SideCurve> { [tag] = curve }, solid));

        Assert.True(line.Visible);
        Assert.Equal(new ViewCircle((0, 0), 10), line.Circle);
        Assert.Equal(line.From, line.To);
        Near((10, 0), line.From);
    }

    // Item 3: from the front, each end of a cylinder is one line, and the outline is two lines, so the cylinder is one
    // rectangle of four lines.
    [Fact]
    public void A_Cylinder_From_The_Front_Is_Four_Lines()
    {
        var (solid, tag, curve) = Cylinder(10, 20);
        var lines = Lines(StandardView.Front, new Dictionary<FaceTag, SideCurve> { [tag] = curve }, solid);

        Assert.Equal(4, lines.Count);
        Assert.All(lines, line => Assert.True(line.Visible && line.Circle is null));
        foreach (var z in new[] { -10.0, 10.0 })
        {
            var end = Assert.Single(lines, line => line.Kind == ViewLineKind.Edge && D(line.From).Y == z);
            var xs = new[] { D(end.From).X, D(end.To).X }.Order().ToArray();
            Assert.True(Math.Abs(xs[0] + 10) < Close && xs[1] == 10, $"{xs[0]} {xs[1]}");
        }
    }

    // Items 2 and 4: a box over the right half of a cylinder splits its circle into a visible arc and a hidden arc, each
    // counter-clockwise from the place where the edge of the box crosses the circle.
    [Fact]
    public void A_Box_Over_Half_Of_A_Circle_Gives_A_Visible_Arc_And_A_Hidden_Arc()
    {
        var (solid, tag, curve) = Cylinder(10, 20);
        var box = KernelSolid.Box(Guid.NewGuid(), 20, 30, 2).Translate(new Vector3R(10, 0, 20));
        var arcs = Lines(StandardView.Top, new Dictionary<FaceTag, SideCurve> { [tag] = curve }, solid, box).Where(line => line.Circle is not null).ToArray();

        Assert.Equal(2, arcs.Length);
        var visible = Assert.Single(arcs, arc => arc.Visible);
        var hidden = Assert.Single(arcs, arc => !arc.Visible);
        Assert.All(arcs, arc => Assert.Equal(new ViewCircle((0, 0), 10), arc.Circle));
        Near((0, 10), visible.From);
        Near((0, -10), visible.To);
        Near((0, -10), hidden.From);
        Near((0, 10), hidden.To);
        Assert.Equal((Rational.Zero, Rational.Zero), (visible.From.X, visible.To.X));
    }

    // Item 2, amended by ADR-0164 item 1 (TASK-0400, finding E211 of the codebase review of 2026-11-17): a frame of length 2
    // scales the view by 2, so the cylinder of radius 10 from the top is one whole circle of the exact radius 20 on the view.
    // Until TASK-0400 the facets stayed, and no line had a circle.
    [Fact]
    public void A_Frame_Of_Another_Length_Gives_The_Circle_At_Its_Scale()
    {
        var (solid, tag, curve) = Cylinder(10, 20);
        var frame = new ViewFrame(new(2, 0, 0), new(0, 2, 0), new(0, 0, 1));
        var lines = Of([(Guid.NewGuid(), Brep.Of(solid))], frame, new Dictionary<FaceTag, SideCurve> { [tag] = curve });

        Assert.True(frame.IsValid);
        Assert.Equal((Rational?)2, frame.Length.Exact);
        var line = Assert.Single(lines);
        Assert.Equal(line.From, line.To);
        Assert.Equal(new ViewCircle((0, 0), 20), line.Circle);
    }

    // ADR-0164 item 1 (findings E211 and E212 of the codebase review of 2026-11-17): a frame of any length gives the curves of the
    // design, because no square of a double leaves the range. The mesh is a prism of four sides with the curve of a cylinder of
    // radius 10. From the top it is one circle of 10 times the length. In the pictorial view of the length 3, with a direction
    // toward the eye of 3 times the length, each end is an ellipse with the half axes 30 and 20.
    [Theory]
    [InlineData(1e-200)]
    [InlineData(1e200)]
    public void A_Frame_Of_Any_Length_Gives_The_Curves_Of_The_Design(double length)
    {
        var (tag, size) = (new FaceTag(Guid.NewGuid(), "side"), Rational.FromDouble(length));
        var prism = KernelSolid.Cylinder(tag.Feature, [(10, 0), (0, 10), (-10, 0), (0, -10)], 20);
        var curves = new Dictionary<FaceTag, SideCurve> { [tag] = new(SideCurveKind.Cylinder, new Vector3R(0, 0, -10), new Vector3R(0, 0, 20), 10) };
        IReadOnlyList<ViewLine> Seen(Vector3R right, Vector3R up, Vector3R eye) => Of([(Guid.NewGuid(), Brep.Of(prism))], new ViewFrame(right, up, eye), curves);

        var top = Seen(new Vector3R(1, 0, 0) * size, new Vector3R(0, 1, 0) * size, new Vector3R(0, 0, 1));
        var slant = Seen(new(2, 2, -1), new(-1, 2, 2), new Vector3R(2, -1, 2) * size);

        Assert.Equal(new ViewCircle((0, 0), 10 * size), Assert.Single(top).Circle);
        var ellipses = slant.Where(line => line.Ellipse is not null).Select(line => line.Ellipse!).ToArray();
        Assert.NotEmpty(ellipses);
        Assert.All(ellipses, ellipse =>
        {
            Assert.Equal(30, Math.Sqrt((ellipse.Major.X * ellipse.Major.X) + (ellipse.Major.Y * ellipse.Major.Y)), 9);
            Assert.Equal(20, Math.Sqrt((ellipse.Minor.X * ellipse.Minor.X) + (ellipse.Minor.Y * ellipse.Minor.Y)), 9);
        });
    }

    // Item 2: the outline of a sphere is one whole circle with the centre and the radius of the design, at the scale of the view.
    // The count of the facets has no effect, so the mesh is an octahedron of radius 10 about (5, 0, 0). Its outline from the front
    // is a square with its corners on the circle. The frame has the length 2.
    [Fact]
    public void The_Outline_Of_A_Sphere_Is_The_Circle_Of_The_Design()
    {
        var tag = new FaceTag(Guid.NewGuid(), "surface");
        Vector3R[] corners = [new(15, 0, 0), new(-5, 0, 0), new(5, 10, 0), new(5, -10, 0), new(5, 0, 10), new(5, 0, -10)];
        var sphere = KernelSolid.Mesh(tag.Feature, tag.Element, corners, [0, 2, 4, 2, 1, 4, 1, 3, 4, 3, 0, 4, 2, 0, 5, 1, 2, 5, 3, 1, 5, 0, 3, 5]);
        var curves = new Dictionary<FaceTag, SideCurve> { [tag] = new(SideCurveKind.Sphere, new Vector3R(5, 0, 0), new Vector3R(0, 0, 0), 10) };
        var frame = new ViewFrame(new(2, 0, 0), new(0, 0, 2), new(0, -1, 0));

        var line = Assert.Single(Of([(Guid.NewGuid(), Brep.Of(sphere))], frame, curves));

        Assert.Equal(new ViewCircle((10, 0), 20), line.Circle);
        Assert.True(line.Visible);
        Assert.Equal(line.From, line.To);
    }

    // Item 1: the engine gives the curves of the design through an extrude of a circle, a cylinder, a translate and a
    // subtract: the plate shows a circle of the radius of its sketch and a hole of the radius of the cylinder.
    [NativeManifoldFact]
    public async Task The_Engine_Gives_The_Circles_Of_The_Design()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var sketch = await Output(session, new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        var centre = await Output(session, new AddSketchPointCommand { SketchId = sketch, X = 20, Y = 0 }, "pointId");
        await Output(session, new AddSketchCircleCommand { SketchId = sketch, CenterPointId = centre, Radius = 7 }, "circleId");
        var disc = await Output(session, new ExtrudeCommand { SketchId = sketch, Distance = 5 }, "bodyId");
        var tool = await Output(session, new CreateCylinderCommand { Radius = 3, Height = 20 }, "bodyId");
        var moved = await Output(session, new TranslateCommand { BodyId = tool, Dx = 20, Dy = 0, Dz = 0 }, "bodyId");
        await Output(session, new SubtractCommand { MinuendBodyId = disc, SubtrahendBodyId = moved }, "bodyId");

        var (top, skipped) = await session.ReadGeometry((document, _) => ViewEdges.Of(SectionView.Live(document), ViewFrame.Of(StandardView.Top)));
        var (front, _) = await session.ReadGeometry((document, _) => ViewEdges.Of(SectionView.Live(document), ViewFrame.Of(StandardView.Front)));

        Assert.Empty(skipped);
        Assert.Equal(new[] { new ViewCircle((20, 0), 3), new ViewCircle((20, 0), 7) }, top.Select(line => line.Circle).OrderBy(circle => circle!.Radius));
        Assert.All(top, line => Assert.True(line.Visible && line.From == line.To));

        // From the front the disc is a rectangle, and the walls of the hole are two hidden lines from face to face of the disc.
        // Finding T182 of the codebase review of 2026-11-14 (e) (TASK-0380): until TASK-0380 the test counted the hidden lines
        // only, and they ran to the ends of the cylinder of 20.
        Assert.Equal(6, front.Count);
        var hidden = front.Where(line => !line.Visible).OrderBy(line => line.From.X).ToArray();
        Assert.Equal(2, hidden.Length);
        foreach (var (line, x) in hidden.Zip(new[] { 17.0, 23.0 }))
        {
            var ends = new[] { line.From, line.To }.Select(D).OrderBy(p => p.Y).ToArray();
            Assert.True(Math.Abs(ends[0].X - x) < Close && Math.Abs(ends[0].Y) < Close && Math.Abs(ends[1].X - x) < Close && Math.Abs(ends[1].Y - 5) < Close,
                $"the hidden line {ends[0]} to {ends[1]} is not at x = {x} from z = 0 to 5");
        }
    }

    private static async Task<Guid> Output(DocumentSession session, Command command, string name)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(name, out var id) ? id : throw new InvalidOperationException($"No output {name}.");
    }
}
