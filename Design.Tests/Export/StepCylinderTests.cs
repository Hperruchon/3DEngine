using System.Text;
using Design.Contracts;
using Design.Contracts.Geometry;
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

// ADR-0270 (phase K6e, TASK-0587): a ring of plane facets of a cylinder of the design is one face on a CYLINDRICAL_SURFACE
// between two CIRCLE edges in the STEP file; any other set of facets stays planes.
public sealed class StepCylinderTests
{
    // Items 1 to 3: a cylinder is two planes and one cylindrical face, with two circles and no line; the face points away from
    // the axis, and each circle is at the radius.
    [NativeManifoldFact]
    public async Task A_Cylinder_Is_One_Cylindrical_Face_Between_Two_Circles()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        await Body(session, new CreateCylinderCommand { Radius = 10, Height = 20 });

        var file = await Written(session);

        Assert.Equal(1, file.Count("CYLINDRICAL_SURFACE"));
        Assert.Equal(2, file.Count("PLANE"));
        Assert.Contains(StepExport.CylindricalDescription, Encoding.ASCII.GetString(await Bytes(session)), StringComparison.Ordinal);
        Assert.Equal(3, file.Count("ADVANCED_FACE"));
        Assert.Equal(2, file.Count("CIRCLE"));
        Assert.Equal(0, file.Count("LINE"));
        Assert.Equal(2, file.Count("VERTEX_POINT"));
        Assert.Equal(".T.", Sense(file));
        foreach (var circle in file.Of("CIRCLE"))
            Assert.Equal(10, StepReader.Real(file.Instances[circle].Attributes[2]));
        foreach (var vertex in file.Of("VERTEX_POINT"))
        {
            var (x, y, _) = file.Point(StepReader.Id(file.Instances[vertex].Attributes[1]));
            Assert.Equal(10, Math.Sqrt((x * x) + (y * y)), 9);
        }

        EachEdgeIsUsedTwiceOneEachWay(file);
        EachCircleTurnsWithItsPlane(file);
    }

    // Items 1 to 3: a hole through a plate is a cylindrical face that points to the axis, and each face of the plate that it
    // passes holds the circle as an inner bound.
    [NativeManifoldFact]
    public async Task A_Hole_Through_A_Plate_Is_A_Cylindrical_Face_That_Points_To_Its_Axis()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var plate = await Body(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 });
        await Body(session, new HoleCommand { BodyId = plate, FeatureId = plate, Element = "+z", X = 5, Y = -3, Z = 5, Diameter = 6 });

        var file = await Written(session);

        Assert.Equal(1, file.Count("CYLINDRICAL_SURFACE"));
        Assert.Equal(6, file.Count("PLANE"));
        Assert.Equal(7, file.Count("ADVANCED_FACE"));
        Assert.Equal(2, file.Count("CIRCLE"));
        Assert.Equal(12, file.Count("LINE"));
        Assert.Equal(".F.", Sense(file));
        Assert.Equal(2 + 2, file.Count("FACE_BOUND"));
        foreach (var circle in file.Of("CIRCLE"))
            Assert.Equal(3, StepReader.Real(file.Instances[circle].Attributes[2]), 12);
        EachEdgeIsUsedTwiceOneEachWay(file);
        EachCircleTurnsWithItsPlane(file);
    }

    // Item 1: a translated cylinder keeps its ring, with the axis and the circles at the new place.
    [NativeManifoldFact]
    public async Task A_Moved_Cylinder_Has_Its_Circles_At_The_New_Place()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var cylinder = await Body(session, new CreateCylinderCommand { Radius = 4, Height = 8 });
        await Body(session, new TranslateCommand { BodyId = cylinder, Dx = 100, Dy = -50, Dz = 7 });

        var file = await Written(session);

        Assert.Equal(1, file.Count("CYLINDRICAL_SURFACE"));
        foreach (var vertex in file.Of("VERTEX_POINT"))
        {
            var (x, y, z) = file.Point(StepReader.Id(file.Instances[vertex].Attributes[1]));
            Assert.Equal(4, Math.Sqrt(((x - 100) * (x - 100)) + ((y + 50) * (y + 50))), 9);
            Assert.True(Math.Abs(z - 3) < 1e-9 || Math.Abs(z - 11) < 1e-9, $"The vertex is at z = {z}.");
        }

        EachEdgeIsUsedTwiceOneEachWay(file);
        EachCircleTurnsWithItsPlane(file);
    }

    // Item 2: a cylinder that a slab cuts in two pieces has four whole loops on its side, not two, so its facets stay planes.
    [NativeManifoldFact]
    public async Task A_Cylinder_That_A_Slab_Cuts_In_Two_Stays_Planes()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var cylinder = await Body(session, new CreateCylinderCommand { Radius = 10, Height = 20 });
        var slab = await Body(session, new CreateBoxCommand { SizeX = 30, SizeY = 30, SizeZ = 4 });
        await Body(session, new SubtractCommand { MinuendBodyId = cylinder, SubtrahendBodyId = slab });

        var file = await Written(session);

        Assert.Equal(0, file.Count("CYLINDRICAL_SURFACE"));
        Assert.Equal(2, file.Solids().Count);
        EachEdgeIsUsedTwiceOneEachWay(file);
    }

    // Item 2: a box on the top of a cylinder that passes its rim takes a part of the top circle, so the loop of the top is not
    // a whole loop of the ring, and the facets stay planes.
    [NativeManifoldFact]
    public async Task A_Box_Over_The_Rim_Of_A_Cylinder_Keeps_Its_Facets_Planes()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var cylinder = await Body(session, new CreateCylinderCommand { Radius = 10, Height = 20 });
        var box = await Body(session, new CreateBoxCommand { SizeX = 10, SizeY = 6, SizeZ = 6 });
        var moved = await Body(session, new TranslateCommand { BodyId = box, Dx = 10, Dy = 0, Dz = 13 });
        await Body(session, new UnionCommand { FirstBodyId = cylinder, SecondBodyId = moved });

        var file = await Written(session);

        Assert.Equal(0, file.Count("CYLINDRICAL_SURFACE"));
        EachEdgeIsUsedTwiceOneEachWay(file);
    }

    // ADR-0304 item 8: the turn of a body has the rounding of nine doubles, and the file still holds one true cylinder.
    [NativeManifoldFact]
    public async Task A_Turned_Cylinder_Is_One_Cylindrical_Face()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var cylinder = await Body(session, new CreateCylinderCommand { Radius = 10, Height = 20 });
        await Body(session, new RotateCommand { BodyId = cylinder, Qw = 0.9, Qx = 0.3, Qy = 0.2, Qz = 0.1 });

        var file = await Written(session);

        Assert.Equal((1, 2), (file.Count("CYLINDRICAL_SURFACE"), file.Count("PLANE")));
        EachEdgeIsUsedTwiceOneEachWay(file);
        EachCircleTurnsWithItsPlane(file);
    }

    // ADR-0304 item 8: a hole through a round, and two holes that meet, share a line, and each cylinder has its own place for the ends of it. One is a
    // band and the other one stays planes. Each end of an arc is on its circle. Radius 0 is a first hole. In the third and
    // the fourth case, one cylinder has a corner on the line, so the other one only moves it.
    [NativeManifoldTheory]
    [InlineData(3, 19, 12, 3)]
    [InlineData(5, 17, 10, 6)]
    [InlineData(5, 19.9774392573, 9.4790630651, 3)]
    [InlineData(5, 19.9399250177, 9.2327686559, 3)]
    [InlineData(0, 18, 12, 2)]
    public async Task Two_Cylinders_That_Meet_On_A_Line_Are_One_Band_And_Planes(double radius, double x, double y, double diameter)
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var box = await Body(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 20 });
        var first = await Body(session, radius > 0
            ? new RoundEdgesCommand { BodyId = box, Edges = $"face:{box}:+x,face:{box}:+y", Radius = radius }
            : new HoleCommand { BodyId = box, FeatureId = box, Element = "+z", X = 16, Y = 12, Z = 10, Diameter = 3 });
        await Body(session, new HoleCommand { BodyId = first, FeatureId = box, Element = "+z", X = x, Y = y, Z = 10, Diameter = diameter });

        var file = await Written(session);

        Assert.Equal(1, file.Count("CYLINDRICAL_SURFACE"));
        EachEdgeIsUsedTwiceOneEachWay(file);
        EachCircleTurnsWithItsPlane(file);
        foreach (var edge in file.Of("EDGE_CURVE").Select(id => file.Instances[id].Attributes))
        {
            var circle = file.Instances[StepReader.Id(edge[3])];
            if (circle.Name != "CIRCLE")
                continue;
            var centre = file.Point(StepReader.Id(file.Instances[StepReader.Id(circle.Attributes[1])].Attributes[1]));
            Assert.All(new[] { file.Vertex(StepReader.Id(edge[1])), file.Vertex(StepReader.Id(edge[2])) }, end =>
                Assert.Equal(StepReader.Real(circle.Attributes[2]), Math.Sqrt(Math.Pow(end.X - centre.X, 2) + Math.Pow(end.Y - centre.Y, 2) + Math.Pow(end.Z - centre.Z, 2)), 9));
        }
    }

    // Item 2: the ring needs the curve of the design: a radius that the vertices do not have, or an axis that is not at a right
    // angle to the planes of the two loops, gives no ring, and the true curve gives one.
    [NativeManifoldFact]
    public async Task A_Curve_That_The_Facets_Do_Not_Follow_Gives_No_Ring()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var cylinder = await Body(session, new CreateCylinderCommand { Radius = 10, Height = 20 });
        var (brep, curves) = await session.ReadGeometry((document, _) =>
            (Brep.Of(KernelProjection.Of(SectionView.Live(document), cylinder).Solid!), KernelProjection.Curves(SectionView.Live(document), cylinder)));
        var (tag, curve) = curves.Single();
        IReadOnlyList<StepRings.Ring> Rings(SideCurve changed) => StepRings.Of(brep, new Dictionary<FaceTag, SideCurve> { [tag] = changed }, new HashSet<int>());

        Assert.Single(Rings(curve));
        Assert.Empty(Rings(curve with { Radius = curve.Radius + Rational.FromDouble(1e-6) }));
        Assert.Empty(Rings(curve with { Axis = curve.Axis + new Vector3R(Rational.FromDouble(1e-3), Rational.Zero, Rational.Zero) }));
        Assert.Empty(Rings(curve with { Axis = curve.Axis + new Vector3R(Rational.FromDouble(1e-12), Rational.Zero, Rational.Zero) }));
    }

    // Item 3: a circle that bounds a plane turns counter-clockwise about the normal of the plane in an outer bound, and
    // clockwise in an inner bound, so the plane keeps its side of the solid.
    private static void EachCircleTurnsWithItsPlane(StepReader file)
    {
        var circles = file.Of("EDGE_CURVE").Where(id => file.Instances[StepReader.Id(file.Instances[id].Attributes[3])].Name == "CIRCLE").ToHashSet();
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

    private static async Task<Guid> Body(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>("bodyId", out var id) ? id : throw new InvalidOperationException("No body.");
    }
}
