using System.Buffers.Binary;
using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Requirements;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Kernel;

namespace Design.Tests.Queries.PlantedFaults;

// Row P0.275 (TASK-0801): the objects of docs/design/objects.md, sections 3 to 5, and the small objects of the planted faults, made
// with the commands of the Document. Each size is a coordinate of that file, in mm.
internal sealed class PlantedObjects : IDisposable
{
    private readonly ManifoldGeometryBackend _backend = new();
    private readonly AssetBytes _assets = new();

    public PlantedObjects() => Session = new DocumentSession(DesignHosting.CreateDefault(_backend, assets: _assets));

    public DocumentSession Session { get; }

    public void Dispose() => _backend.Dispose();

    // The backend loses the triangles of a body, so a later step that reads them fails in the backend. The owned kernel keeps its solid.
    public void Lose(Guid body) => _backend.Release(new BodyHandle(body));

    public async Task<Guid> Made(Command command, string output = "bodyId")
    {
        var result = await Session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(output, out var id) ? id : throw new InvalidOperationException($"No output {output}.");
    }

    public async Task<T> Asked<T>(Query query) where T : class
    {
        var result = await Session.Query<T>(query);
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return result.Result!;
    }

    public Task<KernelSolid> Solid(Guid body) => Session.Read((document, _) => MeasureTarget.SolidOf(SectionView.Live(document), body).Solid!);

    // The first screw of the body with no known way out. The order of assembly asks this for its bodies.
    public Task<Guid?> HeldScrew(Guid body) => Session.Read((document, _) =>
        ScrewWay.Held(SectionView.Live(document), _backend, [CheckAssemblyOrderQueryHandler.Part.Of(body, MeasureTarget.SolidOf(SectionView.Live(document), body).Solid!)], CancellationToken.None));

    // A block between two values on each axis.
    public async Task<Guid> Block(double x0, double x1, double y0, double y1, double z0, double z1)
        => await Moved(await Made(new CreateBoxCommand { SizeX = x1 - x0, SizeY = y1 - y0, SizeZ = z1 - z0 }), (x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2);

    public Task<Guid> Moved(Guid body, double dx, double dy, double dz)
        => Made(new TranslateCommand { BodyId = body, Dx = dx, Dy = dy, Dz = dz });

    public async Task<Guid> Cut(Guid body, params Guid[] tools)
    {
        foreach (var tool in tools)
            body = await Made(new SubtractCommand { MinuendBodyId = body, SubtrahendBodyId = tool });
        return body;
    }

    public async Task<Guid> Joined(Guid body, params Guid[] others)
    {
        foreach (var other in others)
            body = await Made(new UnionCommand { FirstBodyId = body, SecondBodyId = other });
        return body;
    }

    // A round bar along z, from z0 to z1.
    public async Task<Guid> Bar(double diameter, double x, double y, double z0, double z1)
        => await Moved(await Made(new CreateCylinderCommand { Radius = diameter / 2, Height = z1 - z0 }), x, y, (z0 + z1) / 2);

    // A straight bar along z whose section is a closed line of points (x, y), from z = 0.
    public Task<Guid> Profile(double height, params (double X, double Y)[] corners) => Profile(Datums.XY, height, corners);

    // The same bar, from the plane of a datum along its normal, with the corners in that plane.
    public async Task<Guid> Profile(Datum plane, double height, params (double X, double Y)[] corners)
    {
        var sketch = await Made(new CreateSketchCommand { DatumId = plane.Id }, "sketchId");
        var points = new Guid[corners.Length];
        for (var i = 0; i < points.Length; i++)
            points[i] = await Made(new AddSketchPointCommand { SketchId = sketch, X = corners[i].X, Y = corners[i].Y }, "pointId");
        for (var i = 0; i < points.Length; i++)
            await Made(new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Length] }, "lineId");
        return await Made(new ExtrudeCommand { SketchId = sketch, Distance = height });
    }

    // The 12 triangles of a block. The bits 1, 2 and 4 of a corner say that it is on the high side of x, y and z.
    public static readonly int[][] BoxTriangles = [[0, 2, 3], [0, 3, 1], [4, 5, 7], [4, 7, 6], [0, 1, 5], [0, 5, 4], [2, 6, 7], [2, 7, 3], [0, 4, 6], [0, 6, 2], [1, 3, 7], [1, 7, 5]];

    // A cube of an STL file, from its lowest corner.
    public Task<Guid> MeshCube(float x, float y, float z, float size)
        => Mesh([.. BoxTriangles.Select(triangle => triangle.SelectMany(c => (float[])[x + ((c & 1) * size), y + (((c >> 1) & 1) * size), z + ((c >> 2) * size)]).ToArray())]);

    // The mesh body of a binary STL file with these triangles, nine numbers for each.
    public Task<Guid> Mesh(float[][] triangles)
    {
        var bytes = new byte[84 + (50 * triangles.Length)];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(80), (uint)triangles.Length);
        for (var t = 0; t < triangles.Length; t++)
        {
            for (var i = 0; i < 9; i++)
                BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(84 + (50 * t) + 12 + (i * 4)), triangles[t][i]);
        }

        return Made(new ImportStlCommand { Asset = _assets.Add(bytes) });
    }

    // Box 1 with no catch (section 4.1): the outside, less the free room, the groove and the opening above the lid.
    public async Task<Guid> Box1()
        => await Cut(await Block(0, 106.4, 0, 66.4, 0, 37.32), await Block(3.2, 103.2, 3.2, 63.2, 2.4, 40),
            await Block(1.6, 110, 1.6, 64.8, 32.4, 34.92), await Block(100, 110, 3.2, 63.2, 32.4, 40));

    // The lid of box 1 with no catch, closed, in the middle of its groove.
    public Task<Guid> Lid1(double width) => Block(1.6, 106.4, 33.2 - (width / 2), 33.2 + (width / 2), 32.4, 34.8);

    // The two bumps of the catch, in the walls of box 1 (section 3.2).
    public async Task<Guid> Bumps(Guid box)
    {
        (double X, double Y)[] contour = [(4.0, 1.1), (6.4, 1.1), (6.4, 1.6), (5.4, 2.6), (5.0, 2.6), (4.0, 1.6)];
        var near = await Moved(await Profile(2.72, contour), 0, 0, 32.2);
        var far = await Moved(await Profile(2.72, [.. contour.Select(p => (p.X, 66.4 - p.Y)).Reverse()]), 0, 0, 32.2);
        return await Joined(box, near, far);
    }

    // The two arms of the catch and the finger notch, cut from the lid of box 1 (section 3.2).
    public async Task<Guid> Catches(Guid lid)
        => await Cut(lid,
            await Block(0, 58.6, 7.365, 8.965, 30, 40), await Bar(5.6, 58.6, 10.165, 30, 40), await Block(3.6, 6.8, 0, 3.165, 30, 40),
            await Block(0, 58.6, 57.435, 59.035, 30, 40), await Bar(5.6, 58.6, 56.235, 30, 40), await Block(3.6, 6.8, 63.235, 70, 30, 40),
            await Block(80, 90, 23.2, 43.2, 34, 40));

    // A screw M5 with a socket head (8.5 wide, 5 high) on the face z = 5 of a plate of 40 x 40 x 10 about the origin, in a
    // hole of 5.5 through the plate. The axis is the z axis, and the screw goes down.
    public async Task<(Guid Plate, Guid Screw)> Screwed(double length)
    {
        var plate = await Made(new CreateBoxCommand { SizeX = 40, SizeY = 40, SizeZ = 10 });
        var holed = await Made(new HoleCommand { BodyId = plate, FeatureId = plate, Element = "+z", X = 0, Y = 0, Z = 5, Diameter = 5.5 });
        var screw = await Made(new AddScrewCommand
        {
            BodyId = holed, HoleFeatureId = holed, HoleElement = "wall", SeatFeatureId = plate, SeatElement = "+z", Size = "M5", Length = length, Head = ScrewRecord.SocketHead,
        }, "screwId");
        return (holed, screw);
    }

    // A block of 40 x 40 under the screw, from z0 to z1, with a tapped hole of 4.2 through it.
    public async Task<Guid> Tapped(double z0, double z1) => await Cut(await Block(-20, 20, -20, 20, z0, z1), await Bar(4.2, 0, 0, z0 - 1, z1 + 1));

    // The walls and gaps of each body, with a least wall of 1.2 and a least gap of 0.07 on each side of a lid (section 4.2).
    public async Task<(LimitCheck Wall, LimitCheck Gap, WallsAndGapsInfo Info)> Measures()
    {
        var info = await Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { WallRequirementId = await Limit(1.2), GapRequirementId = await Limit(0.07) });
        return (info.Limits[0], info.Limits[1], info);
    }

    public Task<Guid> Limit(double value) => Made(new AddRequirementCommand
    {
        Text = "A limit of the making.",
        Value = value,
        Unit = "mm",
        Status = RequirementRecord.Estimated,
    }, "requirementId");
}
