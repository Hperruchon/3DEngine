using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Commands;

// The cylinder is a primitive of plane facets (ADR-0076, phase K5a, TASK-0238). ADR-0076 names this file in
// enforced-by. The refusals, the record of the inputs, the three face names, the polygon of ADR-0040, a datum on the
// top and a refusal on the side, and a cut of a plate by a cylinder.
public sealed class CreateCylinderCommandTests
{
    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string name)
        => result.Outputs.TryGet<Guid>(name, out var id) ? id : throw new InvalidOperationException($"No output {name}.");

    private static DocumentSession NewSession(IGeometryBackend backend) => new(DesignHosting.CreateDefault(backend));

    private static async Task<Guid> Cylinder(DocumentSession session, double radius, double height)
        => Output(await Applied(session, new CreateCylinderCommand { Radius = radius, Height = height }), "bodyId");

    private static async Task<IReadOnlyList<FaceEntry>> Faces(DocumentSession session, Guid body)
    {
        var result = await session.Query<FacesInfo>(new GetFacesQuery { BodyId = body });
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return result.Result!.Faces;
    }

    private static FaceEntry Named(IReadOnlyList<FaceEntry> faces, Guid feature, string element)
        => Assert.Single(faces, face => face.Reference == new DatumReference(feature, element, null));

    // Item 3 with ADR-0057: a cylinder through a plate cuts a hole of 64 walls with the name side into +z and -z of the
    // plate, and the kernel volume is the plate less the prism.
    [NativeManifoldFact]
    public async Task A_Cylinder_Cuts_A_Hole_Of_One_Name()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var plate = Output(await Applied(session, new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 4 }), "bodyId");
        var tool = await Cylinder(session, 3, 10);
        var cut = Output(await Applied(session, new SubtractCommand { MinuendBodyId = plate, SubtrahendBodyId = tool }), "bodyId");

        var faces = await Faces(session, cut);

        Assert.Equal((1, 1), (Named(faces, plate, "+z").Holes, Named(faces, plate, "-z").Holes));
        Assert.Equal((1, (DatumAxis?)null), (Named(faces, tool, "side").Parts, Named(faces, tool, "side").Normal));
        Assert.DoesNotContain(faces, face => face.Reference.FeatureId == tool && face.Reference.Element != "side");
        var area = 400 - (32 * 9 * Math.Sin(Math.PI / 32));
        Assert.True(Math.Abs(Named(faces, plate, "+z").Area - area) < 1e-9 * area, $"{Named(faces, plate, "+z").Area} against {area}");
    }

    // Item 6: the regeneration passes a cylinder as it passes a box. A plate extruded from a sketch and cut by a cylinder
    // takes a new distance, and the result keeps its hole at the new height.
    [NativeManifoldFact]
    public async Task An_Edit_Upstream_Of_A_Cut_By_A_Cylinder_Rebuilds_The_Hole()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var sketch = Output(await Applied(session, new CreateSketchCommand { DatumId = Datums.XY.Id }), "sketchId");
        (double X, double Y)[] corners = [(-10, -10), (10, -10), (10, 10), (-10, 10)];
        var points = new Guid[4];
        for (var i = 0; i < 4; i++)
            points[i] = Output(await Applied(session, new AddSketchPointCommand { SketchId = sketch, X = corners[i].X, Y = corners[i].Y }), "pointId");
        for (var i = 0; i < 4; i++)
            await Applied(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % 4] });
        var plate = Output(await Applied(session, new ExtrudeCommand { SketchId = sketch, Distance = 4 }), "bodyId");
        var tool = await Cylinder(session, 3, 20);
        var cut = Output(await Applied(session, new SubtractCommand { MinuendBodyId = plate, SubtrahendBodyId = tool }), "bodyId");

        await Applied(session, new SetExtrudeDistanceCommand { ExtrudeId = plate, Distance = 6 });

        var faces = await Faces(session, cut);
        var top = Named(faces, plate, "end");
        Assert.Equal((6.0, 1), (top.Point.Z, top.Holes));
        Assert.Equal(1, Named(faces, tool, "side").Parts);
    }
}
