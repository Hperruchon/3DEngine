using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Sketch;
using Engine.Core;
using Engine.Core.Assets;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Persistence;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;

namespace Engine.Tests.Commands;

// ADR-0191 (phase P11.0, TASK-0474): the placement of a body. ADR-0191 names this file in enforced-by. Item 7 gives the list
// of the readers of the geometry, and each test of a reader builds one scene two times: once with the moves of before P11.0,
// a Rotate and then a Translate, and once with one PlaceBody of the same seven numbers. A reader that does not apply the
// placement gives the shape at the origin for the second scene, so its test fails. The other tests hold the command: its
// refusals, the booleans and the moves of a placed body, the regeneration, undo and redo, an open, the events and the cost.
public sealed class PlaceBodyTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-place-" + Guid.NewGuid().ToString("N"));

    public PlaceBodyTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    // A general turn and an offset with no exact value in a short decimal.
    private static readonly BodyPlacement Where = new(0.9, 0.3, -0.2, 0.25, 12.5, -3.25, 7.1);

    // A second placement, for the second operand of a boolean.
    private static readonly BodyPlacement There = new(0.7, -0.1, 0.4, 0.2, 14, -2, 6.5);

    // The identifiers of the commands that create the shapes, the same in each scene, so a face has the same name in both.
    private static readonly Guid BoxId = new("0f6d8a51-2b47-4c1e-9a33-5d7e0c4b1a01");
    private static readonly Guid OtherId = new("0f6d8a51-2b47-4c1e-9a33-5d7e0c4b1a02");
    private static readonly Guid FixedId = new("0f6d8a51-2b47-4c1e-9a33-5d7e0c4b1a03");

    // A move of a body to a placement: it gives the identifier of the live body after the move.
    private delegate Task<Guid> Move(DocumentSession session, Guid body, BodyPlacement placement);

    // The moves of before P11.0: a Rotate, then a Translate. Each makes a new body.
    private static async Task<Guid> ByCommands(DocumentSession session, Guid body, BodyPlacement p)
    {
        var turned = Output(await Applied(session, new RotateCommand { BodyId = body, Qw = p.Qw, Qx = p.Qx, Qy = p.Qy, Qz = p.Qz }));
        return Output(await Applied(session, new TranslateCommand { BodyId = turned, Dx = p.Dx, Dy = p.Dy, Dz = p.Dz }));
    }

    // Item 3: one PlaceBody. The body keeps its handle.
    private static async Task<Guid> ByPlacement(DocumentSession session, Guid body, BodyPlacement p)
    {
        Assert.Equal(body, Output(await Applied(session, Place(body, p))));
        return body;
    }

    private static PlaceBodyCommand Place(Guid body, BodyPlacement p)
        => new() { BodyId = body, Qw = p.Qw, Qx = p.Qx, Qy = p.Qy, Qz = p.Qz, Dx = p.Dx, Dy = p.Dy, Dz = p.Dz };

    // The scene with each form of the move, each in a session of its own.
    private static async Task<(T Moved, T Placed)> Both<T>(Func<DocumentSession, Move, Task<T>> scene)
    {
        using var first = new ManifoldGeometryBackend();
        using var second = new ManifoldGeometryBackend();
        return (await scene(NewSession(first), ByCommands), await scene(NewSession(second), ByPlacement));
    }

    private static DocumentSession NewSession(IGeometryBackend backend, IAssetSource? assets = null)
        => new(EngineHosting.CreateDefault(backend, assets: assets));

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string name = "bodyId")
        => result.Outputs.TryGet<Guid>(name, out var id) ? id : throw new InvalidOperationException($"No output {name}.");

    private static async Task<T> Read<T>(DocumentSession session, Query query)
        where T : class
    {
        var result = await session.Query<T>(query);
        Assert.True(result.Error is null, $"{query.GetType().Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Result!;
    }

    private static Task<Guid> Box(DocumentSession session, Guid id, double x = 40, double y = 30, double z = 10)
        => Applied(session, new CreateBoxCommand { CommandId = id, SizeX = x, SizeY = y, SizeZ = z }).ContinueWith(task => Output(task.Result), TaskScheduler.Default);

    private static void Near(double expected, double actual, double tolerance, string what)
        => Assert.True(Math.Abs(expected - actual) <= tolerance, $"{what}: {expected.ToString("R", CultureInfo.InvariantCulture)} and {actual.ToString("R", CultureInfo.InvariantCulture)}");

    private static void Near(DatumPoint expected, DatumPoint actual, double tolerance, string what)
    {
        Near(expected.X, actual.X, tolerance, what + ".X");
        Near(expected.Y, actual.Y, tolerance, what + ".Y");
        Near(expected.Z, actual.Z, tolerance, what + ".Z");
    }

    private static void Near(DatumAxis expected, DatumAxis actual, double tolerance, string what)
        => Near(new DatumPoint(expected.X, expected.Y, expected.Z), new DatumPoint(actual.X, actual.Y, actual.Z), tolerance, what);

    private static void Near(Aabb expected, Aabb actual, double tolerance, string what)
    {
        Near(new DatumPoint(expected.MinX, expected.MinY, expected.MinZ), new DatumPoint(actual.MinX, actual.MinY, actual.MinZ), tolerance, what + ".Min");
        Near(new DatumPoint(expected.MaxX, expected.MaxY, expected.MaxZ), new DatumPoint(actual.MaxX, actual.MaxY, actual.MaxZ), tolerance, what + ".Max");
    }

    // The box of 40 by 30 by 10, with a move, and its live identifier.
    private static async Task<Guid> MovedBox(DocumentSession session, Move move, BodyPlacement placement)
        => await move(session, await Box(session, BoxId), placement);

    // Item 7, GetTessellation: each vertex of the mesh of the placed box is a vertex of the mesh of the moved box.
    [NativeManifoldFact]
    public async Task The_Triangles_Of_A_Placed_Body_Are_In_Its_Place()
    {
        var (moved, placed) = await Both(async (session, move) => await Read<Tessellation>(session, new GetTessellationQuery { BodyId = await MovedBox(session, move, Where) }));

        Assert.Equal(moved.TriangleCount, placed.TriangleCount);
        for (var i = 0; i < placed.VertexCount; i++)
        {
            var nearest = Enumerable.Range(0, moved.VertexCount).Min(j =>
                Math.Abs(moved.Positions[3 * j] - placed.Positions[3 * i]) + Math.Abs(moved.Positions[(3 * j) + 1] - placed.Positions[(3 * i) + 1])
                + Math.Abs(moved.Positions[(3 * j) + 2] - placed.Positions[(3 * i) + 2]));
            Assert.True(nearest < 1e-9, $"vertex {i} is {nearest} from each vertex of the moved box");
        }
    }

    // Item 7, GetBoundingBox: the box along the axes of the Document.
    [NativeManifoldFact]
    public async Task The_Box_Of_A_Placed_Body_Is_The_Box_Of_The_Moved_Body()
    {
        var (moved, placed) = await Both(async (session, move) => (Aabb)await Read<object>(session, new GetBoundingBoxQuery { BodyId = await MovedBox(session, move, Where) }));

        Near(moved, placed, 1e-9, "box");
        // The box of the shape has its centre at the origin, so the box of the body has its centre at the offset.
        Near(new DatumPoint(Where.Dx, Where.Dy, Where.Dz), new DatumPoint((placed.MinX + placed.MaxX) / 2, (placed.MinY + placed.MaxY) / 2, (placed.MinZ + placed.MaxZ) / 2), 1e-9, "centre");
    }

    // Item 7, GetFaces: each face and each edge in the Document. The exact solid is the same in the two scenes, so the
    // values are equal bit for bit. Finding T204 of the codebase review of 2026-11-28 (TASK-0477): the outline of each face and
    // the segments of each edge, which the window draws, are compared too; until TASK-0477 the test compared the sum of the
    // lengths of the edges, which a placement does not change.
    [NativeManifoldFact]
    public async Task The_Faces_Of_A_Placed_Body_Are_In_Its_Place()
    {
        var (moved, placed) = await Both(async (session, move) => await Read<FacesInfo>(session, new GetFacesQuery { BodyId = await MovedBox(session, move, Where) }));

        Assert.Equal(moved.Faces.Count, placed.Faces.Count);
        foreach (var face in moved.Faces)
        {
            var other = Assert.Single(placed.Faces, f => f.Reference == face.Reference);
            Assert.Equal(face.Area, other.Area);
            Assert.Equal(face.Point, other.Point);
            Assert.Equal(face.Normal, other.Normal);
            Assert.Equal(face.Outline, other.Outline);
        }

        Assert.Equal(moved.Edges.Count, placed.Edges.Count);
        foreach (var edge in moved.Edges)
        {
            var other = Assert.Single(placed.Edges, e => e.First == edge.First && e.Second == edge.Second);
            Assert.Equal(edge.Length, other.Length);
            Assert.Equal(edge.Segments, other.Segments);
        }
    }

    // Item 7, GetFaceAt: a point on the top face of the placed box, with the normal of that face, finds the top face.
    [NativeManifoldFact]
    public async Task A_Pick_On_A_Placed_Body_Finds_The_Face_In_Its_Place()
    {
        var (x, y, z) = Placements.Apply(Where, 3, 4, 5);
        var (nx, ny, nz) = Placements.Direction(Where, 0, 0, 1);
        var (moved, placed) = await Both(async (session, move) => await Read<FaceInfo>(session,
            new GetFaceAtQuery { BodyId = await MovedBox(session, move, Where), X = x, Y = y, Z = z, Nx = nx, Ny = ny, Nz = nz }));

        Assert.Equal("+z", moved.Reference.Element);
        Assert.Equal(moved.Reference, placed.Reference);
    }

    // Item 7, GetMassProperties: the volume and the centre of a box from the exact solid, and of a cylinder from its design
    // curve (MeasureCurve.DesignMass).
    [NativeManifoldFact]
    public async Task The_Mass_Of_A_Placed_Body_Has_Its_Centre_In_Its_Place()
    {
        var (moved, placed) = await Both(async (session, move) =>
        {
            var box = await Read<MassProperties>(session, new GetMassPropertiesQuery { BodyId = await MovedBox(session, move, Where) });
            var cylinder = Output(await Applied(session, new CreateCylinderCommand { CommandId = OtherId, Radius = 3, Height = 8 }));
            return (box, await Read<MassProperties>(session, new GetMassPropertiesQuery { BodyId = await move(session, cylinder, There) }));
        });

        Assert.Equal(moved.box, placed.box);
        Near(moved.Item2.Volume, placed.Item2.Volume, 1e-9, "the volume of the cylinder");
        Near(moved.Item2.Centre, placed.Item2.Centre, 1e-9, "the centre of the cylinder");
        Near(There.Dx, placed.Item2.Centre.X, 1e-9, "the centre is at the offset");
    }

    // Item 7, GetDistance: the distance and the two nearest points between a placed box and a box that does not move.
    [NativeManifoldFact]
    public async Task The_Distance_To_A_Placed_Body_Is_From_Its_Place()
    {
        var (moved, placed) = await Both(async (session, move) =>
        {
            var body = await MovedBox(session, move, Where);
            var far = Output(await Applied(session, new TranslateCommand { BodyId = await Box(session, FixedId, 4, 4, 4), Dx = 80, Dy = 0, Dz = 0 }));
            return await Read<DistanceInfo>(session, new GetDistanceQuery { BodyIdA = body, BodyIdB = far });
        });

        Near(moved.Distance, placed.Distance, 1e-9, "distance");
        Near(moved.PointA, placed.PointA, 1e-9, "point A");
        Near(moved.PointB, placed.PointB, 1e-9, "point B");
        Assert.True(placed.Distance > 0, "the placed box is apart from the box at the origin");
    }

    // Item 7, GetAngle: the angle between the top face of the placed box and the top face of a box that does not move.
    [NativeManifoldFact]
    public async Task The_Angle_Of_A_Face_Of_A_Placed_Body_Turns_With_It()
    {
        var (moved, placed) = await Both(async (session, move) =>
        {
            var body = await MovedBox(session, move, Where);
            var fixedBox = await Box(session, FixedId, 4, 4, 4);
            return await Read<AngleInfo>(session, new GetAngleQuery
            {
                BodyIdA = body, FeatureIdA = BoxId, ElementA = "+z", BodyIdB = fixedBox, FeatureIdB = FixedId, ElementB = "+z",
            });
        });

        Near(moved.Cosine, placed.Cosine, 1e-12, "cosine");
        Near(moved.Sine, placed.Sine, 1e-12, "sine");
        Assert.True(placed.Cosine < 0.999, "the face turned");
    }

    // Item 7, CheckInterference: a placed box and a box that does not move share a volume, as the moved box does.
    [NativeManifoldFact]
    public async Task The_Interference_Of_A_Placed_Body_Is_From_Its_Place()
    {
        var (moved, placed) = await Both(async (session, move) =>
        {
            var body = await MovedBox(session, move, Where);
            var fixedBox = await Box(session, FixedId, 20, 20, 20);
            await Applied(session, new TranslateCommand { BodyId = fixedBox, Dx = 12, Dy = -3, Dz = 7 });
            return Assert.Single((await Read<InterferenceInfo>(session, new CheckInterferenceQuery())).Pairs);
        });

        Assert.Equal(PairClass.Overlapping, placed.Class);
        Assert.Equal(moved.Class, placed.Class);
        Near(moved.Volume, placed.Volume, 1e-9, "shared volume");
        Near(moved.Box!.Value, placed.Box!.Value, 1e-9, "shared box");
    }

    // Items 4 and 7: a mesh body of an STL file takes a placement, and its check reads its triangles in its place. A Rotate
    // refuses a mesh body (ADR-0112 item 1), so the other scene imports the cube with its points already moved. TASK-0516
    // (ADR-0210 item 3): the other body is a mesh cube of 1 at (10.5, 4.5, 4.5), inside the cube from x = 2 to x = 12 and
    // outside the cube from x = 0 to x = 10. So the check finds it inside only in the place of the cube, with the exact
    // volume 1. Before TASK-0516 the other body was a native box that crosses the cube, which now gives no volume.
    [NativeManifoldFact]
    public async Task A_Placed_Mesh_Body_Is_Checked_In_Its_Place()
    {
        float[][] small = [.. Cube(0).Select(triangle => triangle.Select((v, i) => (v / 10) + (i % 3 == 0 ? 10.5f : 4.5f)).ToArray())];
        var offset = new BodyPlacement(1, 0, 0, 0, 2, 0, 0);
        async Task<PairCheck> Scene(bool place)
        {
            using var backend = new ManifoldGeometryBackend();
            var assets = new AssetBytes();
            var session = NewSession(backend, assets);
            var mesh = Output(await Applied(session, new ImportStlCommand { Asset = assets.Add(Stl(Cube(place ? 0 : 2))) }));
            if (place)
                await Applied(session, Place(mesh, offset));
            await Applied(session, new ImportStlCommand { Asset = assets.Add(Stl(small)) });
            return Assert.Single((await Read<InterferenceInfo>(session, new CheckInterferenceQuery())).Pairs);
        }

        var (moved, placed) = (await Scene(false), await Scene(true));
        Assert.Equal((PairClass.Overlapping, 1.0, CheckBasis.Guaranteed), (placed.Class, placed.Volume, placed.Basis));
        Near(moved.Volume, placed.Volume, 1e-9, "shared volume");
        Near(moved.Box!.Value, placed.Box!.Value, 1e-9, "shared box");
    }

    // Item 7, GetConnectors: the point and the direction of each face of a placed body.
    [NativeManifoldFact]
    public async Task The_Connectors_Of_A_Placed_Body_Are_In_Its_Place()
    {
        var (moved, placed) = await Both(async (session, move) =>
        {
            var cylinder = Output(await Applied(session, new CreateCylinderCommand { CommandId = OtherId, Radius = 3, Height = 8 }));
            return await Read<ConnectorsInfo>(session, new GetConnectorsQuery { BodyId = await move(session, cylinder, Where) });
        });

        Assert.Equal(moved.Faces.Count, placed.Faces.Count);
        foreach (var face in moved.Faces)
        {
            var other = Assert.Single(placed.Faces, f => f.Reference == face.Reference);
            Assert.Equal(face.Kind, other.Kind);
            if (face.Point is { } point)
                Near(point, other.Point!, 1e-9, "point of " + face.Reference.Element);
            if (face.Direction is { } direction)
                Near(direction, other.Direction!, 1e-12, "direction of " + face.Reference.Element);
            Near(face.Radius ?? 0, other.Radius ?? 0, 1e-12, "radius of " + face.Reference.Element);
        }
    }

    // Item 7, GetViewLines: the lines of a view of a placed body, which the views of a sheet and its section read too. T204
    // (TASK-0477): a placed cylinder too, whose curved side gives its lines from the curves of the design.
    [NativeManifoldFact]
    public async Task The_Lines_Of_A_View_Of_A_Placed_Body_Are_In_Its_Place()
    {
        var (moved, placed) = await Both(async (session, move) =>
        {
            await MovedBox(session, move, Where);
            var cylinder = Output(await Applied(session, new CreateCylinderCommand { CommandId = OtherId, Radius = 3, Height = 8 }));
            await move(session, cylinder, There);
            return await Read<ViewLinesInfo>(session, new GetViewLinesQuery { RightX = 1, RightY = 0, RightZ = 0, UpX = 0, UpY = 0, UpZ = 1, EyeX = 0, EyeY = -1, EyeZ = 0 });
        });

        static string Text(ViewLinesInfo info) => string.Join("\n", info.Lines
            .Select(line => FormattableString.Invariant($"{Math.Round(line.FromX, 6)} {Math.Round(line.FromY, 6)} {Math.Round(line.ToX, 6)} {Math.Round(line.ToY, 6)} {line.Visible} {line.Kind}"))
            .Order(StringComparer.Ordinal));
        Assert.NotEmpty(placed.Lines);
        Assert.Equal(Text(moved), Text(placed));
    }

    // Item 7 and T204 (TASK-0477): a section of a sheet cuts a placed body in its place. A box of 20 by 10 by 6 has a quarter turn
    // about z and its centre at x = 30, and the plane x = 30 cuts it in the middle. The cut face is 20 wide and 6 high. A box that
    // did not move is behind that plane, and it has no cut face.
    [Fact]
    public async Task A_Section_Cuts_A_Placed_Body_In_Its_Place()
    {
        var session = NewSession(new InProcessMeshBackend());
        await ByPlacement(session, await Box(session, BoxId, 20, 10, 6), new BodyPlacement(1, 0, 0, 1, 30, 0, 0));
        var sheet = Output(await Applied(session, new CreateSheetCommand { SheetName = "Placed", Paper = "A3" }), "sheetId");
        var front = Output(await Applied(session, new AddSheetViewCommand
        {
            SheetId = sheet, RightX = 1, RightY = 0, RightZ = 0, UpX = 0, UpY = 0, UpZ = 1, EyeX = 0, EyeY = -1, EyeZ = 0,
            ScaleNumerator = 1, ScaleDenominator = 1, X = 100, Y = 100,
        }), "viewId");
        await Applied(session, new AddSheetSectionCommand { SheetId = sheet, ViewId = front, Look = "left", PointX = 30, PointY = 0, PointZ = 0, X = 200, Y = 100 });

        var section = (await Read<SheetInfo>(session, new GetSheetQuery { SheetId = sheet })).Views[1];

        Assert.Contains(section.Lines, line => line.Kind == "hatch");
        var ends = section.Lines.Where(line => line.Kind == "edge").SelectMany(line => new[] { (X: line.FromX, Y: line.FromY), (X: line.ToX, Y: line.ToY) }).ToList();
        Assert.Equal((190.0, 97.0, 210.0, 103.0), (ends.Min(p => p.X), ends.Min(p => p.Y), ends.Max(p => p.X), ends.Max(p => p.Y)));
    }

    // Item 7, the export to STEP: the exact solid is the same, so the file is the same but for the identifier of the body.
    [NativeManifoldFact]
    public async Task The_Step_File_Of_A_Placed_Body_Is_The_File_Of_The_Moved_Body()
    {
        var (moved, placed) = await Both(async (session, move) =>
        {
            var body = await MovedBox(session, move, Where);
            var (content, error) = await session.Read((document, _) => Engine.Core.Export.StepExport.Write(document));
            Assert.True(error is null, error?.Message);
            return (Body: body, Text: Encoding.UTF8.GetString(content!));
        });

        Assert.Equal(moved.Text.Replace(moved.Body.ToString(), placed.Body.ToString(), StringComparison.OrdinalIgnoreCase), placed.Text);
    }

    // Item 7, the export to STL: each corner of each triangle in its place, within the rounding of a float.
    [NativeManifoldFact]
    public async Task The_Stl_File_Of_A_Placed_Body_Is_In_Its_Place()
    {
        var (moved, placed) = await Both(async (session, move) =>
        {
            await MovedBox(session, move, Where);
            var (content, error) = await session.ReadGeometry(Engine.Core.Export.StlExport.Write);
            Assert.True(error is null, error?.Message);
            return content!;
        });

        Assert.Equal(moved.Length, placed.Length);
        var count = BinaryPrimitives.ReadUInt32LittleEndian(placed.AsSpan(80));
        for (var t = 0; t < count; t++)
        {
            for (var i = 3; i < 12; i++)
            {
                var at = 84 + (50 * t) + (4 * i);
                Near(BinaryPrimitives.ReadSingleLittleEndian(moved.AsSpan(at)), BinaryPrimitives.ReadSingleLittleEndian(placed.AsSpan(at)), 1e-4, $"triangle {t} value {i}");
            }
        }
    }

    // Item 5, a datum on a face: the frame of the face in its place, and a pocket from that datum opens the face in the exact
    // solid, as after a Rotate and a Translate (finding E200 of the codebase review of 2026-11-10).
    [NativeManifoldFact]
    public async Task A_Datum_On_A_Face_Of_A_Placed_Body_Has_The_Frame_In_Its_Place()
    {
        var (moved, placed) = await Both(async (session, move) =>
        {
            var body = await MovedBox(session, move, Where);
            var datum = Output(await Applied(session, new CreateDatumCommand { FeatureId = BoxId, Element = "+z" }), "datumId");
            var frame = (await Read<DatumRecord>(session, new GetDatumQuery { DatumId = datum })).Frame;
            var tool = await Square(session, datum, 5, -2);
            var cut = Output(await Applied(session, new SubtractCommand { MinuendBodyId = body, SubtrahendBodyId = tool }));
            var top = (await Read<FacesInfo>(session, new GetFacesQuery { BodyId = cut })).Faces.Single(face => face.Reference.Element == "+z");
            return (frame, top.Holes, top.Area);
        });

        Near(moved.frame.Origin, placed.frame.Origin, 1e-12, "origin");
        Near(moved.frame.U, placed.frame.U, 1e-12, "u");
        Near(moved.frame.V, placed.frame.V, 1e-12, "v");
        Near(moved.frame.Normal, placed.frame.Normal, 1e-12, "normal");
        Assert.Equal((1, 1100.0), (placed.Holes, Math.Round(placed.Area, 6)));
        Assert.Equal((moved.Holes, Math.Round(moved.Area, 6)), (placed.Holes, Math.Round(placed.Area, 6)));
    }

    // Item 6: a Subtract, a Union and an Intersect of two placed bodies give the result of the two moved bodies. The result is
    // in the frame of the first body and has its placement.
    [NativeManifoldTheory]
    [InlineData("Subtract")]
    [InlineData("Union")]
    [InlineData("Intersect")]
    public async Task A_Boolean_Of_Two_Placed_Bodies_Is_The_Boolean_Of_The_Moved_Bodies(string kind)
    {
        var (moved, placed) = await Both(async (session, move) =>
        {
            var first = await MovedBox(session, move, Where);
            var second = await move(session, await Box(session, OtherId, 20, 20, 20), There);
            Command boolean = kind switch
            {
                "Subtract" => new SubtractCommand { MinuendBodyId = first, SubtrahendBodyId = second },
                "Union" => new UnionCommand { FirstBodyId = first, SecondBodyId = second },
                _ => new IntersectCommand { FirstBodyId = first, SecondBodyId = second },
            };
            var result = Output(await Applied(session, boolean));
            var record = await session.Read((document, _) => document.Bodies.Single(body => body.Handle.Id == result));
            return (Record: record,
                Mass: await Read<MassProperties>(session, new GetMassPropertiesQuery { BodyId = result }),
                Box: (Aabb)await Read<object>(session, new GetBoundingBoxQuery { BodyId = result }),
                Faces: (await Read<FacesInfo>(session, new GetFacesQuery { BodyId = result })).Faces.Count);
        });

        Assert.Null(moved.Record.Placement);
        Assert.Equal(Where, placed.Record.Placement);
        Near(moved.Mass.Volume, placed.Mass.Volume, 1e-6, "volume");
        Near(moved.Mass.Centre, placed.Mass.Centre, 1e-6, "centre");
        Near(moved.Box, placed.Box, 1e-6, "box");
        Assert.Equal(moved.Faces, placed.Faces);
    }

    // Item 6: a Translate and a Rotate of a placed body move its shape in its place, and the new body is at the identity.
    [NativeManifoldFact]
    public async Task A_Move_Of_A_Placed_Body_Moves_It_From_Its_Place()
    {
        var (moved, placed) = await Both(async (session, move) =>
        {
            var body = await MovedBox(session, move, Where);
            var turned = Output(await Applied(session, new RotateCommand { BodyId = body, Qw = 1, Qx = 0, Qy = 1, Qz = 0 }));
            var last = Output(await Applied(session, new TranslateCommand { BodyId = turned, Dx = -4, Dy = 2, Dz = 1 }));
            var record = await session.Read((document, _) => document.Bodies.Single(b => b.Handle.Id == last));
            return (record.Placement, Box: (Aabb)await Read<object>(session, new GetBoundingBoxQuery { BodyId = last }),
                Faces: await Read<FacesInfo>(session, new GetFacesQuery { BodyId = last }));
        });

        Assert.Null(placed.Placement);
        Near(moved.Box, placed.Box, 1e-9, "box");
        Assert.Equal(
            moved.Faces.Faces.Select(face => (face.Reference.Element, face.Point, face.Normal)).OrderBy(face => face.Element, StringComparer.Ordinal),
            placed.Faces.Faces.Select(face => (face.Reference.Element, face.Point, face.Normal)).OrderBy(face => face.Element, StringComparer.Ordinal));
    }

    // Items 5 and 6: an edit of an extrude that a placed body and a Translate consume runs the regeneration again from the
    // placement, so the result follows the new distance in its place.
    [NativeManifoldFact]
    public async Task An_Edit_Under_A_Placed_Body_Rebuilds_It_In_Its_Place()
    {
        var (moved, placed) = await Both(async (session, move) =>
        {
            var square = await Square(session, Datums.XY.Id, 6, 5);
            var body = await move(session, square, Where);
            var last = Output(await Applied(session, new TranslateCommand { BodyId = body, Dx = 1, Dy = 2, Dz = 3 }));
            await Applied(session, new SetExtrudeDistanceCommand { ExtrudeId = square, Distance = 9 });
            return (Box: (Aabb)await Read<object>(session, new GetBoundingBoxQuery { BodyId = last }),
                Mass: await Read<MassProperties>(session, new GetMassPropertiesQuery { BodyId = last }));
        });

        Near(moved.Box, placed.Box, 1e-9, "box");
        Near(moved.Mass.Volume, placed.Mass.Volume, 1e-9, "volume");
        Near(12 * 12 * 9, placed.Mass.Volume, 1e-9, "the volume of the new distance");
        Near(moved.Mass.Centre, placed.Mass.Centre, 1e-9, "centre");
    }

    // Finding E246 of the codebase review of 2026-11-28 (TASK-0476): the design mass (CutMass) of a cut of a body that a step made
    // and that has its own PlaceBody. The step joins a box of 20 by 20 by 10 and a box of 5 by 5 by 20 at (6, 6, 0). It has no
    // curved tool, so its result is a first body, and its solid has its placement already. The parameters are the volume of the
    // step, the moment of that volume along x and y, and the place of a hole of radius 1 along the two axes. Until TASK-0476 the
    // placement moved the cut two times.
    [NativeManifoldTheory]
    [InlineData("Subtract", 3750, -1500, 0, -4)]
    [InlineData("Union", 4250, 1500, 0, -4)]
    [InlineData("Intersect", 250, 1500, 6, 6)]
    public async Task The_Mass_Of_A_Cut_Of_A_Placed_Step_Moves_One_Time(string step, double volume, double moment, double x, double y)
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var first = await Box(session, BoxId, 20, 20, 10);
        var second = Output(await Applied(session, new TranslateCommand { BodyId = await Box(session, OtherId, 5, 5, 20), Dx = 6, Dy = 6, Dz = 0 }));
        var made = Output(await Applied(session, step switch
        {
            "Subtract" => new SubtractCommand { MinuendBodyId = first, SubtrahendBodyId = second },
            "Union" => new UnionCommand { FirstBodyId = first, SecondBodyId = second },
            _ => (Command)new IntersectCommand { FirstBodyId = first, SecondBodyId = second },
        }));
        await ByPlacement(session, made, new BodyPlacement(1, 0, 0, 0, 100, 0, 0));
        var tool = Output(await Applied(session, new CreateCylinderCommand { CommandId = FixedId, Radius = 1, Height = 40 }));
        tool = Output(await Applied(session, new TranslateCommand { BodyId = tool, Dx = 100 + x, Dy = y, Dz = 0 }));
        var cut = Output(await Applied(session, new SubtractCommand { MinuendBodyId = made, SubtrahendBodyId = tool }));

        var mass = await Read<MassProperties>(session, new GetMassPropertiesQuery { BodyId = cut });

        var (hole, left) = (10 * Math.PI, volume - (10 * Math.PI));
        Near(left, mass.Volume, 1e-9, "volume");
        Near(new DatumPoint(100 + ((moment - (hole * x)) / left), (moment - (hole * y)) / left, 0), mass.Centre, 1e-9, "centre");
    }

    // Finding E246 (TASK-0476): a Subtract of a cylinder gives its cut in the place of its first body at that step, and a later
    // PlaceBody moves the cut from there. A box of 20 by 20 by 10 has a quarter turn about z and an offset of (-7, -1). A hole of
    // radius 0.25 at (-5, 0) of the Document is at (1, -2) of the box. Then the result has a half turn about x and an offset of 50
    // along z, so the hole goes to (1, 2). A second hole of that radius goes through (-5, 0), where the first hole was. The first
    // hole has moved, so the two holes do not meet, and the body keeps the closed form. Each hole is 10 long, with its centre at z = 50.
    [NativeManifoldFact]
    public async Task The_Mass_Of_A_Placed_Cut_Moves_From_The_Place_Of_Its_First_Body()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        async Task<Guid> Holed(Guid body, Guid tool)
        {
            var cylinder = Output(await Applied(session, new CreateCylinderCommand { CommandId = tool, Radius = 0.25, Height = 140 }));
            cylinder = Output(await Applied(session, new TranslateCommand { BodyId = cylinder, Dx = -5, Dy = 0, Dz = 0 }));
            return Output(await Applied(session, new SubtractCommand { MinuendBodyId = body, SubtrahendBodyId = cylinder }));
        }

        var box = await ByPlacement(session, await Box(session, BoxId, 20, 20, 10), new BodyPlacement(1, 0, 0, 1, -7, -1, 0));
        var first = await ByPlacement(session, await Holed(box, OtherId), new BodyPlacement(0, 1, 0, 0, 0, 0, 50));
        var second = await Holed(first, FixedId);

        var mass = await Read<MassProperties>(session, new GetMassPropertiesQuery { BodyId = second });

        var hole = 0.25 * 0.25 * Math.PI * 10;
        var left = 4000 - (2 * hole);
        Near(left, mass.Volume, 1e-9, "volume");
        Near(new DatumPoint(4 * hole / left, -2 * hole / left, 50), mass.Centre, 1e-9, "centre");
    }

    // Item 3: the refusals. The bus refuses an unknown body, a quaternion that gives no turn and an offset that is not finite.
    [Fact]
    public async Task A_Place_With_No_Body_Or_With_A_Bad_Value_Is_Refused()
    {
        var session = NewSession(new InProcessMeshBackend());
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 }));

        Assert.Equal(DiagnosticCodes.GeomBodyNotFound, (await session.Apply(Place(Guid.NewGuid(), Where))).Error?.Code);
        Assert.Equal(DiagnosticCodes.GeomInvalidParam, (await session.Apply(Place(box, Where with { Qw = 0, Qx = 0, Qy = 0, Qz = 0 }))).Error?.Code);
        Assert.Equal(DiagnosticCodes.GeomQuaternionTooSmall, (await session.Apply(Place(box, Where with { Qw = 1e-300, Qx = 0, Qy = 0, Qz = 0 }))).Error?.Code);
        Assert.Equal(DiagnosticCodes.GeomInvalidParam, (await session.Apply(Place(box, Where with { Dy = double.NaN }))).Error?.Code);
        Assert.Equal(DiagnosticCodes.GeomInvalidParam, (await session.Apply(Place(box, Where with { Dz = double.PositiveInfinity }))).Error?.Code);
        Assert.Null(await session.Read((document, _) => document.Bodies.Single().Placement));
    }

    // Items 3 and 8: the record keeps its handle, its key and its shape; a placement back to the identity stores null, so the
    // record is the record of a body that never moved. Undo and Redo move the placement as for a rename.
    [Fact]
    public async Task A_Place_Changes_Only_The_Record_And_Undo_And_Redo_Move_It()
    {
        var session = NewSession(new InProcessMeshBackend());
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 }));
        var before = await session.Read((document, _) => document.Bodies.Single());

        await Applied(session, Place(box, Where));
        var after = await session.Read((document, _) => document.Bodies.Single());
        Assert.Equal(before with { Placement = Where }, after);

        await Applied(session, new UndoCommand());
        Assert.Equal(before, await session.Read((document, _) => document.Bodies.Single()));
        await Applied(session, new RedoCommand());
        Assert.Equal(after, await session.Read((document, _) => document.Bodies.Single()));

        await Applied(session, Place(box, BodyPlacement.Identity));
        Assert.Equal(before, await session.Read((document, _) => document.Bodies.Single()));
    }

    // Item 2: the log holds the seven numbers, so an open of the file gives the same records and the same box.
    [NativeManifoldFact]
    public async Task An_Open_Gives_The_Same_Placement()
    {
        var path = Path.Combine(_folder, "place" + DocumentFile.Extension);
        IReadOnlyList<BodyRecord> bodies;
        Aabb box;
        Guid body;
        using (var backend = new ManifoldGeometryBackend())
        {
            var live = NewSession(backend);
            DocumentFile.Create(live, path);
            body = await MovedBox(live, ByPlacement, Where);
            bodies = await live.Read((document, _) => document.Bodies.ToList());
            box = (Aabb)await Read<object>(live, new GetBoundingBoxQuery { BodyId = body });
            live.Close();
        }

        using (var backend = new ManifoldGeometryBackend())
        {
            var opened = NewSession(backend);
            await DocumentFile.Open(opened, path);
            Assert.Equal(bodies, await opened.Read((document, _) => document.Bodies.ToList()));
            Assert.Equal(box, (Aabb)await Read<object>(opened, new GetBoundingBoxQuery { BodyId = body }));
            opened.Close();
        }
    }

    // Item 8: body.changed carries the seven numbers, and body.created of a boolean carries the placement of its first body;
    // a body at the identity carries null.
    [NativeManifoldFact]
    public async Task The_Events_Of_A_Body_Carry_Its_Placement()
    {
        using var host = new Engine.Api.Http.EngineHost(new ManifoldGeometryBackend());
        var session = host.Session;
        var records = new List<EventRecord>();
        using var subscription = host.Subscribe(records.Add);
        var first = await Box(session, BoxId);
        var second = await Box(session, OtherId, 5, 5, 40);
        await Applied(session, Place(first, Where));
        await Applied(session, new SubtractCommand { MinuendBodyId = first, SubtrahendBodyId = second });

        static IReadOnlyDictionary<string, object?> Payload(EventRecord record) => (IReadOnlyDictionary<string, object?>)record.Payload!;
        var created = records.Where(record => record.Kind == "body.created").Select(Payload).ToList();
        Assert.Null(created[0]["placement"]);
        var changed = Payload(Assert.Single(records, record => record.Kind == "body.changed"));
        var expected = new Dictionary<string, object?> { ["qw"] = Where.Qw, ["qx"] = Where.Qx, ["qy"] = Where.Qy, ["qz"] = Where.Qz, ["dx"] = Where.Dx, ["dy"] = Where.Dy, ["dz"] = Where.Dz };
        Assert.Equal(expected, (IReadOnlyDictionary<string, object?>)changed["placement"]!);
        Assert.Equal(expected, (IReadOnlyDictionary<string, object?>)created[^1]["placement"]!);
    }

    // Item 8: GetBodyInfo gives the placement, so a client reads where a body is before it sends an absolute placement.
    [Fact]
    public async Task The_Information_Of_A_Body_Gives_Its_Placement()
    {
        var session = NewSession(new InProcessMeshBackend());
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 }));
        Assert.Null((await Read<BodyInfo>(session, new GetBodyInfoQuery { BodyId = box })).Placement);

        await Applied(session, Place(box, Where));
        Assert.Equal(Where, (await Read<BodyInfo>(session, new GetBodyInfoQuery { BodyId = box })).Placement);
        Assert.Equal(Where, Assert.Single((await Read<BodiesInfo>(session, new GetBodiesQuery())).Bodies).Placement);
    }

    // Item 5: the plan of a preview counts a new placement as a new solid, so the fork reads the measures and the pairs of the
    // body again; a rename keeps the solid.
    [Fact]
    public void A_Preview_Counts_A_New_Placement_As_A_New_Solid()
    {
        var (box, other) = (new BodyRecord(new BodyHandle(BoxId), "Solid"), new BodyRecord(new BodyHandle(OtherId), "Solid"));
        var placed = Engine.Core.Preview.PreviewPlan.Of([box, other], [box with { Placement = Where }, other], [], []);
        Assert.DoesNotContain(BoxId, placed.SameSolid);
        Assert.Contains(BoxId, placed.Measured);
        Assert.Contains(placed.Pairs, pair => pair.A == BoxId || pair.B == BoxId);

        var renamed = Engine.Core.Preview.PreviewPlan.Of([box, other], [box with { Name = "Shelf" }, other], [], []);
        Assert.Contains(BoxId, renamed.SameSolid);
        Assert.Empty(renamed.Pairs);
    }

    // Finding E248 of the codebase review of 2026-11-28 (TASK-0477): the JSON of the answer of GetBodyInfo gives the placement as
    // an object of the seven numbers of ADR-0191 item 8, with no other member; until TASK-0477 it had "isIdentity" too.
    [Fact]
    public void The_Json_Of_A_Placement_Has_The_Seven_Numbers_Only()
    {
        var info = new BodyInfo(BoxId, "Box", null, true, null, Where);
        using var json = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(info, Engine.Api.Http.Json.ApiJson.Options));
        Assert.Equal(
            ["dx", "dy", "dz", "qw", "qx", "qy", "qz"],
            json.RootElement.GetProperty("placement").EnumerateObject().Select(member => member.Name).Order(StringComparer.Ordinal));
    }

    // Finding E249 of the codebase review of 2026-11-28 (TASK-0477, the answer Q2 A): two quaternions that PlaceBody accepts, with
    // parts of 1e80, give a boolean as the same turns with small parts do. Until TASK-0477 their product left the range of a
    // turn, and the Subtract was refused with E-GEOM-NATIVE-OP.
    [NativeManifoldFact]
    public async Task A_Boolean_Of_Two_Bodies_With_Large_Quaternions_Is_The_Boolean_Of_The_Same_Turns()
    {
        async Task<(double Volume, Aabb Box)> Scene(double scale)
        {
            using var backend = new ManifoldGeometryBackend();
            var session = NewSession(backend);
            var a = await Box(session, BoxId, 10, 10, 10);
            var b = await Box(session, OtherId, 4, 4, 20);
            await Applied(session, new PlaceBodyCommand { BodyId = a, Qw = scale, Qx = scale, Qy = 0, Qz = 0, Dx = 1, Dy = 0, Dz = 0 });
            await Applied(session, new PlaceBodyCommand { BodyId = b, Qw = scale, Qx = 0, Qy = scale, Qz = 0, Dx = 0, Dy = 1, Dz = 0 });
            var cut = Output(await Applied(session, new SubtractCommand { MinuendBodyId = a, SubtrahendBodyId = b }));
            return ((await Read<MassProperties>(session, new GetMassPropertiesQuery { BodyId = cut })).Volume,
                (Aabb)await Read<object>(session, new GetBoundingBoxQuery { BodyId = cut }));
        }

        var (small, large) = (await Scene(1), await Scene(1e80));
        Assert.Equal(small.Volume, large.Volume);
        Assert.Equal(small.Box, large.Box);
    }

    // A square of the half size at the origin of the datum, extruded by the distance.
    private static async Task<Guid> Square(DocumentSession session, Guid datum, double half, double distance)
    {
        var sketch = Output(await Applied(session, new CreateSketchCommand { DatumId = datum }), "sketchId");
        (double X, double Y)[] corners = [(-half, -half), (half, -half), (half, half), (-half, half)];
        var points = new Guid[4];
        for (var i = 0; i < 4; i++)
            points[i] = Output(await Applied(session, new AddSketchPointCommand { SketchId = sketch, X = corners[i].X, Y = corners[i].Y }), "pointId");
        for (var i = 0; i < 4; i++)
            await Applied(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % 4] });
        return Output(await Applied(session, new ExtrudeCommand { SketchId = sketch, Distance = distance }));
    }

    // The 12 triangles of the cube from x to x + 10, each counter-clockwise when seen from outside.
    private static float[][] Cube(float x) =>
    [
        [x, 0, 0, x, 10, 0, x + 10, 10, 0], [x, 0, 0, x + 10, 10, 0, x + 10, 0, 0],
        [x, 0, 10, x + 10, 0, 10, x + 10, 10, 10], [x, 0, 10, x + 10, 10, 10, x, 10, 10],
        [x, 0, 0, x + 10, 0, 0, x + 10, 0, 10], [x, 0, 0, x + 10, 0, 10, x, 0, 10],
        [x, 10, 0, x, 10, 10, x + 10, 10, 10], [x, 10, 0, x + 10, 10, 10, x + 10, 10, 0],
        [x, 0, 0, x, 0, 10, x, 10, 10], [x, 0, 0, x, 10, 10, x, 10, 0],
        [x + 10, 0, 0, x + 10, 10, 0, x + 10, 10, 10], [x + 10, 0, 0, x + 10, 10, 10, x + 10, 0, 10],
    ];

    // A binary STL file of the triangles, with a normal of zero for each.
    private static byte[] Stl(float[][] triangles)
    {
        var bytes = new byte[84 + (50 * triangles.Length)];
        Encoding.ASCII.GetBytes("a test file").CopyTo(bytes, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(80), (uint)triangles.Length);
        for (var t = 0; t < triangles.Length; t++)
        {
            for (var i = 0; i < 9; i++)
                BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(84 + (50 * t) + 12 + (i * 4)), triangles[t][i]);
        }

        return bytes;
    }
}
