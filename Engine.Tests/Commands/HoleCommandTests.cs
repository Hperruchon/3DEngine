using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Sketch;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Features;
using Engine.Core.Hosting;
using Engine.Core.Persistence;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Engine.Kernel;
using Engine.Tests.Geometry;

namespace Engine.Tests.Commands;

// Row K23 (TASK-0496): the command Hole (ADR-0198). ADR-0198 names this file in enforced-by. The plate is the box
// [-20, 20] × [-15, 15] × [-5, 5] of 12,000 mm³. A hole of the diameter 6 has the margin 6 / 8 = 0.75 outside the face. The
// exact volume of the kernel holds the circle of 64 vertices of ADR-0040, so each expected value of the kernel is the volume
// of a cylinder of the same circle; GetMassProperties gives the volume of the true circle, so its
// expected values hold π.
public sealed class HoleCommandTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-tests-" + Guid.NewGuid().ToString("N"));

    public HoleCommandTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static DocumentSession NewSession(IGeometryBackend backend) => new(EngineHosting.CreateDefault(backend));

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string name = "bodyId")
        => result.Outputs.TryGet<Guid>(name, out var id) ? id : throw new InvalidOperationException($"No output {name}.");

    private static async Task<T> Answer<T>(DocumentSession session, Query query)
        where T : class
    {
        var result = await session.Query<T>(query);
        Assert.True(result.Error is null, $"{query.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Result!;
    }

    private static Task<MassProperties> Mass(DocumentSession session, Guid body)
        => Answer<MassProperties>(session, new GetMassPropertiesQuery { BodyId = body });

    private static async Task<Aabb> Box(DocumentSession session, Guid body)
        => (Aabb)await Answer<object>(session, new GetBoundingBoxQuery { BodyId = body });

    private static Task<FacesInfo> Faces(DocumentSession session, Guid body)
        => Answer<FacesInfo>(session, new GetFacesQuery { BodyId = body });

    private static FaceEntry Named(FacesInfo faces, Guid feature, string element)
        => faces.Faces.Single(face => face.Reference.FeatureId == feature && face.Reference.Element == element);

    private static Task<IReadOnlyList<Guid>> Live(DocumentSession session)
        => session.Read<IReadOnlyList<Guid>>((document, _) => [.. document.Bodies.Select(body => body.Handle.Id).Order()]);

    // The exact volume of the kernel solid of the live body.
    private static Task<Rational> KernelVolume(DocumentSession session, Guid body)
        => session.Read((document, _) => KernelProjection.Of(SectionView.Live(document), body).Solid!.Volume());

    // The exact volume of a cylinder of the circle of 64 vertices of ADR-0040 with the radius and the height.
    private static Rational Prism(double radius, double height)
        => KernelSolid.Cylinder(Guid.Empty, [.. CreateCylinderCommandHandler.Circle(radius).Select(p => (Rational.FromDouble(p.X), Rational.FromDouble(p.Y)))], Rational.FromDouble(height)).Volume();

    private static async Task<Guid> Plate(DocumentSession session)
        => Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 }));

    private static HoleCommand Hole(Guid body, Guid feature, string element, double x, double y, double z, double diameter, double? depth = null)
        => new() { BodyId = body, FeatureId = feature, Element = element, X = x, Y = y, Z = z, Diameter = diameter, Depth = depth };

    // Items 1, 3, 4 and 5: a blind hole of the diameter 6 and the depth 4 at (5, 3) on the top of the plate. The command consumes
    // the plate; the new body has its name, the faces wall and bottom of the hole, and a hole in the top face. The kernel removes
    // the prism of the circle from z = 1 to z = 5, and GetMassProperties gives 12,000 - 36 π. The box does not change. The wall
    // has the curve of a cylinder from the top of the tool, z = 5 + 0.75, down by 4 + 0.75.
    [NativeManifoldFact]
    public async Task A_Blind_Hole_Removes_The_Circle_From_The_Face_To_The_Depth()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var plate = await Plate(session);
        await Applied(session, new RenameBodyCommand { BodyId = plate, NewName = "Plate" });

        var hole = Output(await Applied(session, Hole(plate, plate, "+z", 5, 3, 5, 6, depth: 4)));

        Assert.Equal([hole], await Live(session));
        Assert.Equal("Plate", await session.Read((document, _) => document.Bodies.Single().Name));
        var faces = await Faces(session, hole);
        Assert.Equal(1, Named(faces, plate, "+z").Holes);
        Assert.Equal(0, Named(faces, plate, "-z").Holes);
        Assert.Null(Named(faces, hole, HoleTool.Wall).Normal);
        var bottom = Named(faces, hole, HoleTool.Bottom);
        Assert.Equal(new DatumAxis(0, 0, 1), bottom.Normal);
        Assert.Equal(1, bottom.Point.Z);
        Assert.DoesNotContain(faces.Faces, face => face.Reference.Element == "top");

        Assert.Equal((Rational)12000 - Prism(3, 4), await KernelVolume(session, hole));
        var mass = await Mass(session, hole);
        Assert.False(mass.Facets);
        Assert.Equal(12000 - (36 * Math.PI), mass.Volume, 9);
        Assert.Equal(new Aabb(-20, -15, -5, 20, 15, 5), await Box(session, hole));

        var curves = await session.Read((document, _) => KernelProjection.Curves(SectionView.Live(document), hole));
        var wall = curves[new FaceTag(hole, HoleTool.Wall)];
        Assert.Equal(Engine.Core.Drawing.SideCurveKind.Cylinder, wall.Kind);
        Assert.Equal((5.0, 3.0, 5.75), wall.Base.ToDoubles());
        Assert.Equal((0.0, 0.0, -4.75), wall.Axis.ToDoubles());
        Assert.Equal(3, wall.Radius.ToDouble());
    }

    // Item 3: with no depth the hole goes through the plate: no bottom face, a hole in the top face and in the bottom face, and the
    // volume 12,000 - 90 π. The tool goes a margin past the farthest vertex below the face.
    [NativeManifoldFact]
    public async Task A_Hole_With_No_Depth_Goes_Through_The_Body()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var plate = await Plate(session);

        var hole = Output(await Applied(session, Hole(plate, plate, "+z", 5, 3, 5, 6)));

        var faces = await Faces(session, hole);
        Assert.Equal((1, 1), (Named(faces, plate, "+z").Holes, Named(faces, plate, "-z").Holes));
        Assert.DoesNotContain(faces.Faces, face => face.Reference.Element == HoleTool.Bottom);
        Assert.Equal((Rational)12000 - Prism(3, 10), await KernelVolume(session, hole));
        Assert.Equal(12000 - (90 * Math.PI), (await Mass(session, hole)).Volume, 9);
    }

    // Items 2 and 5: the point is in the Document. The plate is placed by a half turn about z and moved by 100 on x, so its face
    // +x is the plane x = 80 with the normal -x. A blind hole of the diameter 4 and the depth 6 at (80, 2, 1) goes along +x, and
    // the result keeps the placement of the plate. GetMassProperties gives 12,000 - 24 π.
    [NativeManifoldFact]
    public async Task A_Hole_On_A_Placed_Body_Starts_On_The_Face_In_The_Document()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var plate = await Plate(session);
        await Applied(session, new PlaceBodyCommand { BodyId = plate, Qw = 0, Qx = 0, Qy = 0, Qz = 1, Dx = 100, Dy = 0, Dz = 0 });

        var hole = Output(await Applied(session, Hole(plate, plate, "+x", 80, 2, 1, 4, depth: 6)));

        var record = await session.Read((document, _) => document.Bodies.Single());
        Assert.Equal(new BodyPlacement(0, 0, 0, 1, 100, 0, 0), record.Placement);
        Assert.Equal(new Aabb(80, -15, -5, 120, 15, 5), await Box(session, hole));
        var bottom = Named(await Faces(session, hole), hole, HoleTool.Bottom);
        Assert.Equal(new DatumAxis(-1, 0, 0), bottom.Normal);
        Assert.Equal(86, bottom.Point.X, 9);
        Assert.Equal((Rational)12000 - Prism(2, 6), await KernelVolume(session, hole));
        Assert.Equal(12000 - (24 * Math.PI), (await Mass(session, hole)).Volume, 9);
    }

    // Item 7 and finding E263 of the codebase review of 2026-11-29 (TASK-0502), answer Q1 A: a through hole of the diameter 2 on a
    // box of 10 mm that Rotate turned has the volume of the true circle, 1000 - 10 π, not of the 64 facets. Before TASK-0502 the
    // axis of the measure was the unit of the normal in doubles, which was not parallel to the turned faces, and the measure
    // took the facets: 968.6345.
    [NativeManifoldFact]
    public async Task A_Hole_On_A_Turned_Body_Has_The_Volume_Of_The_True_Circle()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        var rotate = new RotateCommand { BodyId = box, Qw = 0.75, Qx = 0.25, Qy = 0.5, Qz = -0.375 };
        var turned = Output(await Applied(session, rotate));
        var (x, y, z) = RotateCommandHandler.Turn(rotate)!.Value.Apply(1, 1, 5);

        var hole = Output(await Applied(session, Hole(turned, box, "+z", x, y, z, 2)));

        var mass = await Mass(session, hole);
        Assert.False(mass.Facets);
        Assert.Equal(1000 - (10 * Math.PI), mass.Volume, 9);
    }

    // Item 3: the command accepts a point at most 1e-6 mm from the plane of the face, and the hole starts at its projection on
    // the plane, so the volume is the volume of a hole from the face itself.
    [NativeManifoldFact]
    public async Task A_Point_Near_The_Plane_Starts_The_Hole_On_The_Plane()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var plate = await Plate(session);

        var hole = Output(await Applied(session, Hole(plate, plate, "+z", 5, 3, 5 + 5e-7, 6, depth: 4)));

        Assert.Equal((Rational)12000 - Prism(3, 4), await KernelVolume(session, hole));
    }

    // Item 6: a hole on the end face of an extrude follows that face when the distance changes. The square (0, 0) to (10, 10)
    // goes up by 10, and a hole of the diameter 4 and the depth 3 starts at (5, 5, 10). By 20 the bottom of the hole is at
    // z = 17 and the volume is 2,000 - 12 π, with no fault.
    [NativeManifoldFact]
    public async Task A_Hole_Follows_The_Face_When_The_Distance_Of_The_Extrude_Changes()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var sketch = Output(await Applied(session, new CreateSketchCommand { DatumId = Datums.XY.Id }), "sketchId");
        (double X, double Y)[] corners = [(0, 0), (10, 0), (10, 10), (0, 10)];
        var points = new Guid[corners.Length];
        for (var i = 0; i < points.Length; i++)
            points[i] = Output(await Applied(session, new AddSketchPointCommand { SketchId = sketch, X = corners[i].X, Y = corners[i].Y }), "pointId");
        for (var i = 0; i < points.Length; i++)
            await Applied(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Length] });
        var extrude = Output(await Applied(session, new ExtrudeCommand { SketchId = sketch, Distance = 10 }));
        var hole = Output(await Applied(session, Hole(extrude, extrude, "end", 5, 5, 10, 4, depth: 3)));
        Assert.Equal(1000 - (12 * Math.PI), (await Mass(session, hole)).Volume, 9);

        await Applied(session, new SetExtrudeDistanceCommand { ExtrudeId = extrude, Distance = 20 });

        Assert.Null(await session.Read((document, _) => document.Bodies.Single().Fault));
        Assert.Equal(new Aabb(0, 0, 0, 10, 10, 20), await Box(session, hole));
        Assert.Equal(17, Named(await Faces(session, hole), hole, HoleTool.Bottom).Point.Z, 9);
        Assert.Equal((Rational)2000 - Prism(2, 3), await KernelVolume(session, hole));
        Assert.Equal(2000 - (12 * Math.PI), (await Mass(session, hole)).Volume, 9);
    }

    // Item 6 (P0.295): the triangles, which the window draws and the STL file holds, follow a new size of the box or of the
    // cylinder too. Before P0.295 the hole stayed at its old height in the triangles, as
    // a closed cavity, with no fault, and GetMassProperties gave the volume of a hole at the top. The triangles give the volume of
    // the circle of 64 vertices, and the lowest point of the wall is 3 below the new top.
    [NativeManifoldTheory]
    [InlineData("box")]
    [InlineData("cylinder")]
    [InlineData("two holes")]
    public async Task The_Triangles_Of_A_Hole_Follow_A_New_Size_Of_Its_Body(string shape)
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var round = shape == "cylinder";
        var body = Output(await Applied(session, round ? new CreateCylinderCommand { Radius = 10, Height = 10 } : new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 10 }));
        var (oldTop, newTop) = (5, 10);
        var hole = Output(await Applied(session, Hole(body, body, "+z", 0, 0, oldTop, 6, depth: 3)));
        var removed = Prism(3, 3).ToDouble();
        if (shape == "two holes")
        {
            hole = Output(await Applied(session, Hole(hole, hole, HoleTool.Bottom, 0, 0, oldTop - 3, 2, depth: 1)));
            removed += Prism(1, 1).ToDouble();
        }

        await Applied(session, round ? new SetCylinderSizeCommand { CylinderId = body, Radius = 10, Height = 20 } : new SetBoxSizeCommand { BoxId = body, SizeX = 20, SizeY = 20, SizeZ = 20 });

        Assert.Null(await session.Read((document, _) => document.Bodies.Single().Fault));
        var mesh = await Answer<Tessellation>(session, new GetTessellationQuery { BodyId = hole });
        Assert.Equal((round ? Prism(10, 20).ToDouble() : 8000) - removed, ManifoldTessellationTests.SignedVolume(mesh), 6);
        Assert.Contains(newTop - 3.0, Heights(mesh));
        Assert.DoesNotContain(oldTop - 3.0, Heights(mesh));
        Assert.Equal((await KernelVolume(session, hole)).ToDouble(), ManifoldTessellationTests.SignedVolume(mesh), 6);

        await Applied(session, new UndoCommand());
        var undone = Heights(await Answer<Tessellation>(session, new GetTessellationQuery { BodyId = hole }));
        Assert.Contains(oldTop - 3.0, undone);
        Assert.DoesNotContain(newTop - 3.0, undone);
    }

    // P0.295: the new size of one part of a body stays when a later edit changes another part. The part is a box or a cylinder of
    // the height 10, in a Union with a bar, with a hole on its top. The part gets the height 20, then the bar gets longer. Before
    // P0.295 the second edit gave the triangles of the part at its first height, with no hole and no fault.
    [NativeManifoldTheory]
    [InlineData("box")]
    [InlineData("cylinder")]
    public async Task A_New_Size_Stays_In_The_Triangles_When_Another_Part_Changes(string shape)
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var round = shape == "cylinder";
        var part = Output(await Applied(session, round ? new CreateCylinderCommand { Radius = 10, Height = 10 } : new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 10 }));
        var bar = Output(await Applied(session, new CreateBoxCommand { SizeX = 6, SizeY = 6, SizeZ = 30 }));
        var both = Output(await Applied(session, new UnionCommand { FirstBodyId = part, SecondBodyId = bar }));
        var hole = Output(await Applied(session, Hole(both, part, "+z", 7, 0, 5, 4, depth: 3)));
        await Applied(session, round ? new SetCylinderSizeCommand { CylinderId = part, Radius = 10, Height = 20 } : new SetBoxSizeCommand { BoxId = part, SizeX = 20, SizeY = 20, SizeZ = 20 });

        async Task Agrees(double top)
        {
            Assert.Null(await session.Read((document, _) => document.Bodies.Single().Fault));
            var mesh = await Answer<Tessellation>(session, new GetTessellationQuery { BodyId = hole });
            Assert.Equal((await KernelVolume(session, hole)).ToDouble(), ManifoldTessellationTests.SignedVolume(mesh), 6);
            Assert.Contains(7.0, Heights(mesh));
            Assert.Equal(top, Heights(mesh).Max());
        }

        await Applied(session, new SetBoxSizeCommand { BoxId = bar, SizeX = 6, SizeY = 6, SizeZ = 40 });
        await Agrees(20);
        await Applied(session, new UndoCommand());
        await Agrees(15);
        await Applied(session, new RedoCommand());
        await Agrees(20);
    }

    private static double[] Heights(Tessellation mesh) => [.. mesh.Positions.Where((_, i) => i % 3 == 2).Select(z => Math.Round(z, 9)).Distinct()];

    // Item 6 and finding T209 of the codebase review of 2026-11-29, answer 11 of 2026-12-20 (TASK-0625): a face that the edit
    // removes gives the fault of the rebuild. A blind hole of the depth 3 on the end of an extrude of 10, and a second hole on its
    // bottom. The distance 2 makes the first hole go through the body, so its bottom face goes, and the rebuild of the second hole
    // finds no face: the fault of the rebuild names the missing face.
    [NativeManifoldFact]
    public async Task A_Rebuild_That_Removes_The_Face_Of_A_Hole_Gives_The_Hole_A_Fault()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var sketch = Output(await Applied(session, new CreateSketchCommand { DatumId = Datums.XY.Id }), "sketchId");
        (double X, double Y)[] corners = [(0, 0), (10, 0), (10, 10), (0, 10)];
        var points = new Guid[corners.Length];
        for (var i = 0; i < points.Length; i++)
            points[i] = Output(await Applied(session, new AddSketchPointCommand { SketchId = sketch, X = corners[i].X, Y = corners[i].Y }), "pointId");
        for (var i = 0; i < points.Length; i++)
            await Applied(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Length] });
        var extrude = Output(await Applied(session, new ExtrudeCommand { SketchId = sketch, Distance = 10 }));
        var first = Output(await Applied(session, Hole(extrude, extrude, "end", 5, 5, 10, 6, depth: 3)));
        var second = Output(await Applied(session, Hole(first, first, HoleTool.Bottom, 5, 5, 7, 2)));
        Assert.Null(await session.Read((document, _) => document.Bodies.Single().Fault));

        await session.Apply(new SetExtrudeDistanceCommand { ExtrudeId = extrude, Distance = 2 });

        var fault = await session.Read((document, _) => document.Bodies.Single(body => body.Handle.Id == second).Fault);
        Assert.NotNull(fault);
        Assert.Equal(DiagnosticCodes.FeatureRebuildFailed, fault.Code);
        Assert.Contains("has no face", fault.Message, StringComparison.Ordinal);
    }

    // Items 4 and 7: the bottom of a hole is a plane face for a second hole. A counterbore of the diameter 10 and the depth 2, then
    // a hole of the diameter 5 through the plate from the bottom of the counterbore, on one axis: 12,000 - (25 · 2 + 6.25 · 8) π.
    [NativeManifoldFact]
    public async Task A_Second_Hole_On_The_Bottom_Of_A_Counterbore_Goes_Through()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var plate = await Plate(session);
        var counterbore = Output(await Applied(session, Hole(plate, plate, "+z", 5, 3, 5, 10, depth: 2)));

        var hole = Output(await Applied(session, Hole(counterbore, counterbore, HoleTool.Bottom, 5, 3, 3, 5)));

        var faces = await Faces(session, hole);
        Assert.Equal(1, Named(faces, counterbore, HoleTool.Bottom).Holes);
        Assert.Equal(1, Named(faces, plate, "-z").Holes);
        Assert.Equal((Rational)12000 - Prism(5, 2) - Prism(2.5, 8), await KernelVolume(session, hole));
        Assert.Equal(12000 - (((25 * 2) + (6.25 * 8)) * Math.PI), (await Mass(session, hole)).Volume, 9);
    }

    // Item 5: a datum on a face that the hole removes gets a fault, as after a Subtract. A hole of the diameter 30 and the depth 3
    // on the top of a bar of 4 × 10 × 10 removes the whole top face; the face +x stays.
    [NativeManifoldFact]
    public async Task A_Datum_On_A_Face_That_The_Hole_Removes_Gets_A_Fault()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var bar = Output(await Applied(session, new CreateBoxCommand { SizeX = 4, SizeY = 10, SizeZ = 10 }));
        var top = Output(await Applied(session, new CreateDatumCommand { FeatureId = bar, Element = "+z" }), "datumId");
        var side = Output(await Applied(session, new CreateDatumCommand { FeatureId = bar, Element = "+x" }), "datumId");

        var result = await Applied(session, Hole(bar, bar, "+z", 0, 0, 5, 30, depth: 3));

        Assert.NotEmpty(result.Diagnostics);
        var datums = await session.Read((document, _) => document.Datums.ToDictionary(datum => datum.Id));
        Assert.NotNull(datums[top].Fault);
        Assert.Null(datums[side].Fault);
        Assert.Equal(new Aabb(-2, -5, -5, 2, 5, 2), await Box(session, Output(result)));
    }

    // Item 2: each refusal, and the Document does not change.
    [NativeManifoldFact]
    public async Task A_Hole_Is_Refused_For_Bad_Sizes_A_Bad_Face_And_A_Point_Off_The_Face()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var plate = await Plate(session);
        var cylinder = Output(await Applied(session, new CreateCylinderCommand { Radius = 5, Height = 10 }));
        var cube = Output(await Applied(session, new CreateBoxCommand { SizeX = 2, SizeY = 2, SizeZ = 2 }));
        var before = await Live(session);
        var version = await session.Read((document, _) => document.Version);

        (HoleCommand Command, string Code)[] cases =
        [
            (Hole(plate, plate, "+z", 5, 3, 5, 0, depth: 4), DiagnosticCodes.GeomInvalidParam),
            (Hole(plate, plate, "+z", 5, 3, 5, 6, depth: -1), DiagnosticCodes.GeomInvalidParam),
            (Hole(plate, plate, "+z", double.NaN, 3, 5, 6), DiagnosticCodes.GeomInvalidParam),
            (Hole(Guid.NewGuid(), plate, "+z", 5, 3, 5, 6), DiagnosticCodes.GeomBodyNotFound),
            (Hole(plate, plate, "+w", 5, 3, 5, 6), DiagnosticCodes.HoleFaceNotFound),
            (Hole(plate, cylinder, "+z", 5, 3, 5, 6), DiagnosticCodes.HoleFaceNotFound),
            (Hole(cylinder, cylinder, "side", 5, 0, 0, 2), DiagnosticCodes.HoleFaceCurved),
            (Hole(plate, plate, "+z", 5, 3, 5.01, 6), DiagnosticCodes.HolePointOffFace),
            (Hole(plate, plate, "+z", 25, 3, 5, 6), DiagnosticCodes.HolePointOffFace),
            (Hole(cube, cube, "+z", 0, 0, 1, 10), DiagnosticCodes.GeomNativeOp),
        ];
        foreach (var (command, code) in cases)
        {
            var result = await session.Apply(command);
            Assert.Equal((CommandStatus.Rejected, code), (result.Status, result.Error?.Code));
        }

        Assert.Equal(before, await Live(session));
        Assert.Equal(version, await session.Read((document, _) => document.Version));
    }

    // Item 2 and finding T209 of the codebase review of 2026-11-29 (TASK-0502): a mesh body of an STL file gets
    // E-MESH-UNSUPPORTED, a body with a fault E-GEOM-BODY-FAULTED, and a backend with no extrude and no boolean
    // E-GEOM-CAP-MISSING, each before the backend changes.
    [NativeManifoldFact]
    public async Task A_Hole_Is_Refused_On_A_Mesh_Body_On_A_Body_With_A_Fault_And_On_A_Backend_With_No_Boolean()
    {
        using var backend = new ManifoldGeometryBackend();
        var assets = new Engine.Core.Assets.AssetBytes();
        var session = new DocumentSession(EngineHosting.CreateDefault(backend, assets: assets));
        float[] corners = [0f, 0f, 0f, 10f, 0f, 0f, 0f, 10f, 0f];
        var stl = new byte[84 + 50];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(stl.AsSpan(80), 1);
        for (var i = 0; i < 9; i++)
            System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(stl.AsSpan(84 + 12 + (i * 4)), corners[i]);
        var mesh = Output(await Applied(session, new ImportStlCommand { Asset = assets.Add(stl) }));
        Assert.Equal(DiagnosticCodes.MeshUnsupported, (await session.Apply(Hole(mesh, mesh, "+z", 1, 1, 0, 1))).Error?.Code);

        var sketch = Output(await Applied(session, new CreateSketchCommand { DatumId = Datums.XY.Id }), "sketchId");
        (double X, double Y)[] square = [(0, 0), (10, 0), (10, 10), (0, 10)];
        var points = new Guid[square.Length];
        for (var i = 0; i < points.Length; i++)
            points[i] = Output(await Applied(session, new AddSketchPointCommand { SketchId = sketch, X = square[i].X, Y = square[i].Y }), "pointId");
        for (var i = 0; i < points.Length; i++)
            await Applied(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Length] });
        var block = Output(await Applied(session, new ExtrudeCommand { SketchId = sketch, Distance = 3 }));
        await session.Apply(new MoveSketchPointCommand { SketchId = sketch, PointId = points[1], X = 5, Y = 12 });
        Assert.NotNull(await session.Read((document, _) => document.Bodies.Single(body => body.Handle.Id == block).Fault));
        Assert.Equal(DiagnosticCodes.GeomBodyFaulted, (await session.Apply(Hole(block, block, "end", 5, 5, 3, 1))).Error?.Code);

        var managed = NewSession(new Engine.Core.Geometry.InProcessMeshBackend());
        var plate = await Plate(managed);
        Assert.Equal(DiagnosticCodes.GeomCapMissing, (await managed.Apply(Hole(plate, plate, "+z", 5, 3, 5, 6))).Error?.Code);
    }

    // ADR-0021, ADR-0031, ADR-0012 §4 and ADR-0014: an undo gives back the plate and a redo gives the hole again; a replay of
    // the log on two new native backends gives the same bodies and boxes, and a save and an open give the same measures. The
    // command goes through the binder of ADR-0016 in the open.
    [NativeManifoldFact]
    public async Task An_Undo_A_Replay_And_An_Open_Give_The_Same_Hole()
    {
        var path = Path.Combine(_folder, "hole" + DocumentFile.Extension);
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        DocumentFile.Create(session, path);
        var plate = await Plate(session);
        var hole = Output(await Applied(session, Hole(plate, plate, "+z", 5, 3, 5, 6, depth: 4)));

        await Applied(session, new UndoCommand());
        Assert.Equal([plate], await Live(session));
        await Applied(session, new RedoCommand());
        Assert.Equal([hole], await Live(session));

        var bodies = await session.Read((document, _) => document.Bodies.ToList());
        var log = await session.Read((document, _) => document.Log.Select(entry => entry.Command).ToList());
        var box = await Box(session, hole);
        var mass = await Mass(session, hole);
        session.Close();

        foreach (var _ in new[] { 1, 2 })
        {
            using var replayBackend = new ManifoldGeometryBackend();
            var replay = await Replay.ReplayLog(log, EngineHosting.CreateDefault(replayBackend).CommandRegistry, replayBackend);
            Assert.Equal(bodies, replay.Document.Bodies);
            Assert.Equal(box, replayBackend.TryGet<IGeometryQuery>()!.GetBoundingBox(new BodyHandle(bodies.Single().GeometryKey)));
        }

        using var openBackend = new ManifoldGeometryBackend();
        var opened = NewSession(openBackend);
        Assert.Empty(await DocumentFile.Open(opened, path));
        Assert.Equal(bodies, await opened.Read((document, _) => document.Bodies.ToList()));
        Assert.Equal(mass, await Mass(opened, hole));
        Assert.Equal(box, await Box(opened, hole));
        opened.Close();
    }
}
