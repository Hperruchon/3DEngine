using System.Text;
using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Sketch;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Drawing;
using Engine.Core.Export;
using Engine.Core.Features;
using Engine.Core.Hosting;
using Engine.Geometry.Manifold;
using Engine.Kernel;
using Engine.Tests.Geometry;

namespace Engine.Tests.Export;

// ADR-0272 (phase K6g, TASK-0589): a band of a cylinder that a plane cut along the axis opened is one cylindrical face; the ends
// of its arcs move from the chord of the facets to the circle, in the plane of the cut.
public sealed class StepOpenBandTests
{
    // Items 1 and 2: a cylinder with a flat (a box cuts it at x = 7) is one cylindrical face, two planes for its ends and one for
    // the flat; each vertex is on the circle and on the plane of the flat. Until K6g its facets stayed planes.
    [NativeManifoldFact]
    public async Task A_Cylinder_With_A_Flat_Is_One_Cylindrical_Face_With_Its_Ends_On_The_Circle()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var cylinder = await Output(session, new CreateCylinderCommand { Radius = 10, Height = 20 }, "bodyId");
        var box = await Output(session, new CreateBoxCommand { SizeX = 10, SizeY = 30, SizeZ = 30 }, "bodyId");
        var moved = await Output(session, new TranslateCommand { BodyId = box, Dx = 12, Dy = 0, Dz = 0 }, "bodyId");
        await Output(session, new SubtractCommand { MinuendBodyId = cylinder, SubtrahendBodyId = moved }, "bodyId");

        var file = await Written(session);

        Assert.Equal(1, file.Count("CYLINDRICAL_SURFACE"));
        Assert.Equal(3, file.Count("PLANE"));
        Assert.Equal(2, file.Count("CIRCLE"));
        Assert.Equal(4, file.Count("VERTEX_POINT"));
        Assert.Equal(".T.", Sense(file));
        foreach (var vertex in file.Of("VERTEX_POINT"))
        {
            var (x, y, z) = file.Point(StepReader.Id(file.Instances[vertex].Attributes[1]));
            Assert.Equal(10, Math.Sqrt((x * x) + (y * y)), 9);
            Assert.Equal(7, x, 12);
            Assert.True(Math.Abs(Math.Abs(z) - 10) < 1e-12, $"The vertex is at z = {z}.");
        }

        Assert.Equal(2, EachArcPasses(file, (-1, 0, 0)));
        EachEdgeIsUsedTwiceOneEachWay(file);
    }

    // Item 1: a hole through a plate that a slot opens on one side is one cylindrical face that points to its axis, with its ends
    // on the circle and on the faces of the slot.
    [NativeManifoldFact]
    public async Task A_Hole_That_A_Slot_Opens_Is_One_Cylindrical_Face_That_Points_To_Its_Axis()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var plate = await Output(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 }, "bodyId");
        var pin = await Output(session, new CreateCylinderCommand { Radius = 5, Height = 20 }, "bodyId");
        var holed = await Output(session, new SubtractCommand { MinuendBodyId = plate, SubtrahendBodyId = pin }, "bodyId");
        var slot = await Output(session, new CreateBoxCommand { SizeX = 30, SizeY = 4, SizeZ = 20 }, "bodyId");
        var placed = await Output(session, new TranslateCommand { BodyId = slot, Dx = 15, Dy = 0, Dz = 0 }, "bodyId");
        await Output(session, new SubtractCommand { MinuendBodyId = holed, SubtrahendBodyId = placed }, "bodyId");

        var file = await Written(session);

        Assert.Equal(1, file.Count("CYLINDRICAL_SURFACE"));
        Assert.Equal(".F.", Sense(file));
        Assert.Equal(2, file.Count("CIRCLE"));
        var onCircle = file.Of("VERTEX_POINT").Select(vertex => file.Point(StepReader.Id(file.Instances[vertex].Attributes[1])))
            .Where(p => Math.Abs(Math.Sqrt((p.X * p.X) + (p.Y * p.Y)) - 5) < 1e-9).ToList();
        Assert.Equal(4, onCircle.Count);
        Assert.All(onCircle, p => Assert.Equal(2, Math.Abs(p.Y), 12));
        Assert.Equal(2, EachArcPasses(file, (-1, 0, 0)));
        EachEdgeIsUsedTwiceOneEachWay(file);
    }

    // Item 2: the true radius gives a band with four moved ends, and a radius that the facets do not have gives none.
    [NativeManifoldFact]
    public async Task A_Radius_That_The_Facets_Do_Not_Have_Gives_No_Band()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var cylinder = await Output(session, new CreateCylinderCommand { Radius = 10, Height = 20 }, "bodyId");
        var box = await Output(session, new CreateBoxCommand { SizeX = 10, SizeY = 30, SizeZ = 30 }, "bodyId");
        var moved = await Output(session, new TranslateCommand { BodyId = box, Dx = 12, Dy = 0, Dz = 0 }, "bodyId");
        var cut = await Output(session, new SubtractCommand { MinuendBodyId = cylinder, SubtrahendBodyId = moved }, "bodyId");
        var (brep, curves) = await session.ReadGeometry((document, _) =>
            (Brep.Of(KernelProjection.Of(SectionView.Live(document), cut).Solid!), KernelProjection.Curves(SectionView.Live(document), cut)));
        var (tag, curve) = curves.Single();
        IReadOnlyList<StepRings.Band> Bands(SideCurve changed) => StepRings.Bands(brep, new Dictionary<FaceTag, SideCurve> { [tag] = changed }, new HashSet<int>());

        Assert.Equal(4, Assert.Single(Bands(curve)).Moved.Count);
        Assert.Empty(Bands(curve with { Radius = curve.Radius * new Rational(2, 1) }));
    }

    // Finding E276 of the codebase review of 2026-12-19 (P0.225, TASK-0591): a moved vertex of the flat is in the band, the face of
    // its arc and the face of its line only; the same vertex with any one of those faces left out is the corner of another face,
    // and Part refuses such a band.
    [NativeManifoldFact]
    public async Task A_Moved_Vertex_Is_The_Corner_Of_Its_Three_Faces_Only()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var cylinder = await Output(session, new CreateCylinderCommand { Radius = 10, Height = 20 }, "bodyId");
        var box = await Output(session, new CreateBoxCommand { SizeX = 10, SizeY = 30, SizeZ = 30 }, "bodyId");
        var moved = await Output(session, new TranslateCommand { BodyId = box, Dx = 12, Dy = 0, Dz = 0 }, "bodyId");
        var cut = await Output(session, new SubtractCommand { MinuendBodyId = cylinder, SubtrahendBodyId = moved }, "bodyId");
        var (brep, curves) = await session.ReadGeometry((document, _) =>
            (Brep.Of(KernelProjection.Of(SectionView.Live(document), cut).Solid!), KernelProjection.Curves(SectionView.Live(document), cut)));
        var band = Assert.Single(StepRings.Bands(brep, curves, new HashSet<int>()));
        var facets = band.Faces.ToHashSet();
        var corners = 0;
        foreach (var line in band.Runs.Where(run => !run.Arc))
        {
            foreach (var v in line.Vertices)
            {
                var arc = band.Runs.Single(run => run.Arc && (run.Vertices[0] == v || run.Vertices[^1] == v));
                Assert.True(StepRings.Corner(brep, v, facets, arc.Face, line.Face));
                Assert.False(StepRings.Corner(brep, v, facets, arc.Face, arc.Face));
                Assert.False(StepRings.Corner(brep, v, facets, line.Face, line.Face));
                Assert.False(StepRings.Corner(brep, v, new HashSet<int>(), arc.Face, line.Face));
                corners++;
            }
        }

        Assert.Equal(4, corners);
    }

    // Item 1: each arc that is no whole circle starts at the first direction of its circle, and passes the direction from its centre, in the way that its sense gives: counter-
    // clockwise about the axis of its circle from its first vertex to its last for .T., and the other way for .F.. The test
    // uses cross products only, so it holds for an arc of more than a half turn.
    private static int EachArcPasses(StepReader file, (double X, double Y, double Z) through)
    {
        var count = 0;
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
            var reference = Direction(file, StepReader.Id(frame[3]));
            var radius = StepReader.Real(circle.Attributes[2]);
            Assert.Equal(start.X, centre.X + (radius * reference.X), 9);
            Assert.Equal(start.Y, centre.Y + (radius * reference.Y), 9);
            Assert.Equal(start.Z, centre.Z + (radius * reference.Z), 9);
            var s = (start.X - centre.X, start.Y - centre.Y, start.Z - centre.Z);
            var e = (end.X - centre.X, end.Y - centre.Y, end.Z - centre.Z);
            if ((string)edge[4] != ".T.")
                (s, e) = (e, s);
            double Turn((double X, double Y, double Z) a, (double X, double Y, double Z) b)
                => (axis.X * ((a.Y * b.Z) - (a.Z * b.Y))) + (axis.Y * ((a.Z * b.X) - (a.X * b.Z))) + (axis.Z * ((a.X * b.Y) - (a.Y * b.X)));
            bool Between((double X, double Y, double Z) a, (double X, double Y, double Z) b) => Turn(a, through) > 0 && Turn(through, b) > 0;
            Assert.True(Turn(s, e) > 0 ? Between(s, e) : !Between(e, s), $"The arc #{id} does not pass {through}.");
            count++;
        }

        return count;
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

    private static DocumentSession Session(IGeometryBackend backend) => new(EngineHosting.CreateDefault(backend));

    private static async Task<Guid> Output(DocumentSession session, Command command, string name)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(name, out var id) ? id : throw new InvalidOperationException($"No output {name}.");
    }
}
