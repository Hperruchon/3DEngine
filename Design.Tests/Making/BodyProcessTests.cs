using System.Text.Json;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Making;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;
using Design.Tests.Governance;

namespace Design.Tests.Making;

// ADR-0610 items 1, 2, 5 and 6 (row B7.1, TASK-1216): the process of a body and its direction down.
public sealed class BodyProcessTests
{
    private static DocumentSession Session(IGeometryBackend? backend = null) => new(DesignHosting.CreateDefault(backend ?? new InProcessMeshBackend()));

    private static async Task<Guid> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(command is AddDataSheetCommand ? "sheetId" : "bodyId", out var id) ? id : Guid.Empty;
    }

    private static async Task Refused(DocumentSession session, Command command, string code, string reason)
    {
        var result = await session.Apply(command);
        Assert.Equal((CommandStatus.Rejected, code), (result.Status, result.Error?.Code));
        Assert.Contains(reason, result.Error!.Message, StringComparison.Ordinal);
    }

    private static Task<Guid> Box(DocumentSession session, double size = 20) => Applied(session, new CreateBoxCommand { SizeX = size, SizeY = size, SizeZ = size });

    private static async Task<Guid> Sheet(DocumentSession session, string key)
        => await Applied(session, new AddDataSheetCommand { Sheet = (await session.Query<LibraryInfo>(new GetLibraryQuery())).Result!.Sheets.Single(sheet => sheet.Key == key).Text });

    private static SetBodyProcessCommand Down(Guid body, double x, double y, double z, Guid? process = null)
        => new() { BodyId = body, ProcessId = process, DownX = x, DownY = y, DownZ = z };

    private static async Task<BodyMaking> Of(DocumentSession session, Guid body)
        => (await session.Query<MakingInfo>(new GetMakingQuery())).Result!.Bodies.Single(item => item.BodyId == body);

    private static AddInstanceCommand Copy(Guid source, double dx) => new() { SourceId = source, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = dx, Dy = 0, Dz = 0 };

    private static JsonElement Answers() => JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Making", "Cases", "M7-27.json")).RootElement.GetProperty("answers");

    // M7-27, first part. MakingFilesTests has the copy with a mirror.
    [NativeManifoldFact]
    public async Task The_Process_Of_M7_27_Follows_The_Part()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var (print, shop) = (await Sheet(session, "desktop-print"), await Sheet(session, "precise-machining"));
        var box = await Box(session);
        await Applied(session, Down(box, 0, 0, -1, print));

        async Task<string> Word(Guid body)
        {
            var making = await Of(session, body);
            return making.ProcessId == print ? "still there" : making.ProcessId is null ? "empty, and the app says it" : "another process";
        }

        async Task<Guid> Join(Guid first, Guid process)
        {
            var second = await Box(session, 25);
            await Applied(session, Down(second, 0, 0, -1, process));
            return await Applied(session, new UnionCommand { FirstBodyId = first, SecondBodyId = second });
        }

        var answers = Answers().EnumerateArray().Where(item => item.GetProperty("name").GetString()!.StartsWith("process", StringComparison.Ordinal))
            .ToDictionary(item => item.GetProperty("name").GetString()!, item => item.GetProperty("property").GetString()!);
        Assert.Equal(4, answers.Count);

        await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 22, SizeY = 20, SizeZ = 20 });
        Assert.Equal(answers["process after a size change"], await Word(box));
        var drilled = await Applied(session, new HoleCommand { BodyId = box, FeatureId = box, Element = "+z", X = 4, Y = 4, Z = 10, Diameter = 3 });
        Assert.Equal(answers["process after a hole"], await Word(drilled));
        var same = await Join(drilled, print);
        Assert.Equal(answers["process after a union with a part of the same process"], await Word(same));
        Assert.Equal(new BodyDirection(0, 0, -1), (await Of(session, same)).Down);
        var other = await Join(same, shop);
        Assert.Equal(answers["process after a union with a part of another process"], await Word(other));

        // The direction stays, because it is the same. The empty field is in the answer and in the event of the step, and an Undo gives it again.
        Assert.Equal(new BodyDirection(0, 0, -1), (await Of(session, other)).Down);
        await Applied(session, new UndoCommand());
        Assert.Equal(answers["process after a size change"], await Word(same));
    }

    [Fact]
    public async Task A_Process_And_A_Direction_Survive_Undo_Redo_Save_And_Open()
    {
        var session = Session();
        var path = Path.Combine(Path.GetTempPath(), $"B7.1-{Guid.NewGuid()}{DocumentFile.Extension}");
        DocumentFile.Create(session, path);
        var body = await Box(session);
        var sheet = await Sheet(session, "desktop-print");
        await Applied(session, new SetBodyMaterialCommand { BodyId = body, Filling = "15" });
        await Applied(session, Down(body, 0.1, 0, -3, sheet));
        var full = await Of(session, body);
        Assert.Equal((sheet, new BodyDirection(0.1, 0, -3), "15"), (full.ProcessId, full.Down, full.Filling));

        // Another material keeps the process and the direction, and another mass too.
        await Applied(session, new SetBodyMaterialCommand { BodyId = body, Filling = "20" });
        await Applied(session, new SetBodyMassCommand { BodyId = body, Mass = "50", State = "measured", Source = "S" });
        Assert.Equal((sheet, full.Down, "20"), ((await Of(session, body)).ProcessId, (await Of(session, body)).Down, (await Of(session, body)).Filling));

        // Each command gives the two fields. The mass stays.
        await Applied(session, new SetBodyProcessCommand { BodyId = body, ProcessId = sheet });
        var changed = await Of(session, body);
        Assert.Equal((sheet, null, "50"), (changed.ProcessId, changed.Down, changed.Mass?.Value));
        await Applied(session, new UndoCommand());
        Assert.Equal(full.Down, (await Of(session, body)).Down);
        await Applied(session, new RedoCommand());
        Assert.Null((await Of(session, body)).Down);
        await Applied(session, new UndoCommand());

        var before = (await session.Query<MakingInfo>(new GetMakingQuery())).Result!;
        MakingInfo after;
        try
        {
            session.Close();
            var opened = Session();
            Assert.Empty(await DocumentFile.Open(opened, path));
            after = (await opened.Query<MakingInfo>(new GetMakingQuery())).Result!;
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }

        Assert.Equal(before.Bodies, after.Bodies);

        // The answer has the values and the errors of the process.
        var process = Assert.Single(after.Processes);
        Assert.Equal((sheet, "desktop-print"), (process.SheetId, process.Key));
        Assert.Equal("9", process.Values.Single(value => value.Key == "gradeBestInside").Value);
        Assert.Empty(process.Errors);
    }

    [Fact]
    public async Task A_Wrong_Process_Or_Direction_Is_Refused()
    {
        var session = Session();
        var body = await Box(session);
        var (material, process) = (await Sheet(session, "pla-basic"), await Sheet(session, "common-machining"));
        await Refused(session, Down(Guid.NewGuid(), 0, 0, 1), DiagnosticCodes.MakingBodyNotFound, "No live body");
        await Refused(session, Down(body, 0, 0, 1, Guid.NewGuid()), DiagnosticCodes.DataNotFound, "no data sheet");
        await Refused(session, Down(body, 0, 0, 1, material), DiagnosticCodes.DataSheetInvalid, "family 'material'");
        await Refused(session, new SetBodyMaterialCommand { BodyId = body, MaterialId = process }, DiagnosticCodes.DataSheetInvalid, "family 'process'");
        foreach (var (x, y, z) in new[] { (0.0, 0.0, 0.0), (-0.0, 0, 0), (1e-200, 0, 0), (1e200, 0, 0), (double.NaN, 0, 1), (0, double.PositiveInfinity, 0) })
            await Refused(session, Down(body, x, y, z), DiagnosticCodes.MakingDownInvalid, "length");
        foreach (var part in new[] { Down(body, 0, 0, 1) with { DownX = null }, Down(body, 0, 0, 1) with { DownY = null }, Down(body, 0, 0, 1) with { DownZ = null } })
            await Refused(session, part, DiagnosticCodes.MakingDownInvalid, "absent");
        await Refused(session, new SetBodyProcessCommand { BodyId = body }, DiagnosticCodes.DataValueInvalid, "changes nothing");
        await Applied(session, Down(body, 0, 0, 1, process));
        await Refused(session, Down(body, 0, 0, 1, process), DiagnosticCodes.DataValueInvalid, "changes nothing");

        // The answer has the 21 errors of the sheet, in its order.
        var errors = Assert.Single((await session.Query<MakingInfo>(new GetMakingQuery())).Result!.Processes).Errors;
        Assert.Equal((21, "0.5", "0.1", "2000", "1.2"), (errors.Count, errors[0].SizeFrom, errors[0].Error.High, errors[20].SizeTo, errors[20].Error.High));

        // A sheet that a body has as its process stays.
        await Refused(session, new RemoveDataSheetCommand { SheetId = process }, DiagnosticCodes.DataInUse, "as its process");
        await Applied(session, new SetBodyProcessCommand { BodyId = body });
        Assert.Equal(0, await session.Read((document, _) => document.Records<MakingRecord>().Count));
        await Applied(session, new RemoveDataSheetCommand { SheetId = process });
    }

    // Item 5: the direction is fixed to the matter of the part. The judge turns the direction in the frame of the project with its own product of
    // quaternions, and never uses the frame of a body.
    [NativeManifoldFact]
    public async Task The_Direction_Turns_With_The_Part()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var random = new Random(710);
        double[] Quaternion() => [.. Enumerable.Range(0, 4).Select(_ => (random.NextDouble() * 2) - 1)];
        var body = await Box(session);
        var world = new[] { 0.3, -0.4, 1.2 };
        await Applied(session, Down(body, world[0], world[1], world[2]));
        for (var round = 0; round < 12; round++)
        {
            var q = Quaternion();
            switch (round % 4)
            {
                case 0:
                    // A place is a new one, not a turn from the old one, so the judge starts again from the direction in the shape.
                    var own = (await Of(session, body)).Down!;
                    await Applied(session, new PlaceBodyCommand { BodyId = body, Qw = q[0], Qx = q[1], Qy = q[2], Qz = q[3], Dx = round, Dy = 2, Dz = 3 });
                    Assert.Equal(own, (await Of(session, body)).Down);
                    world = Turned(q, [own.X, own.Y, own.Z]);
                    break;
                case 1:
                    body = await Applied(session, new RotateCommand { BodyId = body, Qw = q[0], Qx = q[1], Qy = q[2], Qz = q[3] });
                    world = Turned(q, world);
                    break;
                case 2:
                    body = await Applied(session, new TranslateCommand { BodyId = body, Dx = 1, Dy = 2, Dz = 3 });
                    break;
                default:
                    await Applied(session, new UndoCommand());
                    await Applied(session, new RedoCommand());
                    break;
            }

            var down = (await Of(session, body)).Down!;
            var place = (await session.Query<BodiesInfo>(new GetBodiesQuery())).Result!.Bodies.Single(item => item.BodyId == body).Placement ?? BodyPlacement.Identity;
            var seen = Turned([place.Qw, place.Qx, place.Qy, place.Qz], [down.X, down.Y, down.Z]);
            for (var axis = 0; axis < 3; axis++)
                Assert.True(Math.Abs(seen[axis] - world[axis]) < 1e-12, $"Round {round}, axis {axis}: {seen[axis]} and not {world[axis]}.");
        }
    }

    // q v q* / |q|^2.
    private static double[] Turned(double[] q, double[] v)
    {
        static double[] Times(double[] a, double[] b) =>
        [
            (a[0] * b[0]) - (a[1] * b[1]) - (a[2] * b[2]) - (a[3] * b[3]),
            (a[0] * b[1]) + (a[1] * b[0]) + (a[2] * b[3]) - (a[3] * b[2]),
            (a[0] * b[2]) - (a[1] * b[3]) + (a[2] * b[0]) + (a[3] * b[1]),
            (a[0] * b[3]) + (a[1] * b[2]) - (a[2] * b[1]) + (a[3] * b[0]),
        ];
        var size = q.Sum(part => part * part);
        return [.. Times(Times(q, [0, .. v]), [q[0], -q[1], -q[2], -q[3]]).Skip(1).Select(part => part / size)];
    }

    // Item 5: two parts keep the direction when it is one direction in the project. The second part has a turn of 90 degrees about X, so its own
    // direction +Y is +Z of the project. The numbers of the first part stay.
    [NativeManifoldTheory]
    [InlineData(0, 2, 0, true)]
    [InlineData(0, 0, 1, false)]
    [InlineData(0, -2, 0, false)]
    [InlineData(0.001, 2, 0, false)]
    public async Task A_Union_Compares_The_Directions_In_One_Frame(double x, double y, double z, bool stays)
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var (first, second) = (await Box(session), await Box(session, 25));
        await Applied(session, new PlaceBodyCommand { BodyId = second, Qw = 1, Qx = 1, Qy = 0, Qz = 0, Dx = 0, Dy = 10, Dz = 0 });
        await Applied(session, Down(first, 0, 0, 1));
        var loner = await Applied(session, Copy(second, 90));
        await Applied(session, Down(loner, x, y, z));
        await Applied(session, Down(second, x, y, z));
        var joined = await Applied(session, new UnionCommand { FirstBodyId = first, SecondBodyId = second });
        Assert.Equal(stays ? new BodyDirection(0, 0, 1) : null, (await Of(session, joined)).Down);

        // The copy of the second part now has the shape of the result, so its own direction is in this frame too.
        Assert.Equal(new BodyDirection(x, z == 0 ? 0 : -z, y), (await Of(session, loner)).Down);
    }

    // Item 5: a step in the frame of its part writes the numbers again as they were typed. The turn has no short numbers.
    [NativeManifoldTheory]
    [InlineData(1, 0.3, 0.1, 0.7)]
    [InlineData(1, 0.2, 0.5, 0.9)]
    [InlineData(0.3, 0.7, 0.6, 0.1)]
    [InlineData(0.9, 0.1, 0.1, 0.3)]
    [InlineData(-1, 0.8, 0.6, -0.1)]
    public async Task A_Cut_In_A_Turned_Part_Keeps_The_Typed_Numbers(double w, double x, double y, double z)
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var body = await Box(session);
        await Applied(session, new PlaceBodyCommand { BodyId = body, Qw = w, Qx = x, Qy = y, Qz = z, Dx = 0, Dy = 0, Dz = 0 });
        await Applied(session, Down(body, 0.1, 0.7, 0.3));
        var tool = await Applied(session, new CreateBoxCommand { SizeX = 5, SizeY = 5, SizeZ = 60 });
        var cut = await Applied(session, new SubtractCommand { MinuendBodyId = body, SubtrahendBodyId = tool });
        Assert.Equal(new BodyDirection(0.1, 0.7, 0.3), (await Of(session, cut)).Down);
    }

    // Item 5: two parts with the same place and the same typed direction keep it. The frame of a part in itself is not exact for this turn.
    [NativeManifoldFact]
    public async Task A_Union_Of_Two_Parts_In_One_Place_Keeps_The_Typed_Numbers()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var (first, second) = (await Box(session), await Box(session, 25));
        foreach (var body in new[] { first, second })
        {
            await Applied(session, new PlaceBodyCommand { BodyId = body, Qw = 0.2, Qx = -0.3, Qy = -0.8, Qz = 0.5, Dx = 0, Dy = 0, Dz = 0 });
            await Applied(session, Down(body, 0, 0, -1));
        }

        var joined = await Applied(session, new UnionCommand { FirstBodyId = first, SecondBodyId = second });
        Assert.Equal(new BodyDirection(0, 0, -1), (await Of(session, joined)).Down);
    }

    // Item 5: the first part has a turn of 90 degrees about Z, so its own +X is +Y of the project. The result has the frame of the first part.
    [NativeManifoldTheory]
    [InlineData(0, 3, 0, true)]
    [InlineData(1, 0, 0, false)]
    [InlineData(0.001, 3, 0, false)]
    [InlineData(0, 3, 0.001, false)]
    public async Task A_Step_On_A_Turned_Part_Keeps_Its_Direction(double x, double y, double z, bool stays)
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var (first, second) = (await Box(session), await Box(session, 25));
        await Applied(session, new PlaceBodyCommand { BodyId = first, Qw = 1, Qx = 0, Qy = 0, Qz = 1, Dx = 0, Dy = 0, Dz = 0 });
        await Applied(session, Down(first, 1, 0, 0));
        await Applied(session, Down(second, x, y, z));
        var drilled = await Applied(session, new HoleCommand { BodyId = first, FeatureId = first, Element = "+z", X = 4, Y = 4, Z = 10, Diameter = 3 });
        Assert.Equal(new BodyDirection(1, 0, 0), (await Of(session, drilled)).Down);
        var joined = await Applied(session, new UnionCommand { FirstBodyId = drilled, SecondBodyId = second });
        Assert.Equal(stays ? new BodyDirection(1, 0, 0) : null, (await Of(session, joined)).Down);
    }

    // Item 5: an instance uses the direction of its source. With its own direction, it keeps it on the same matter when the source turns.
    [NativeManifoldFact]
    public async Task An_Instance_Follows_The_Turn_Of_Its_Source()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var sheet = await Sheet(session, "desktop-print");
        var source = await Box(session);
        var (one, two) = (await Applied(session, Copy(source, 50)), await Applied(session, Copy(source, 100)));
        await Applied(session, new SetBodyMaterialCommand { BodyId = source, Filling = "15" });
        await Applied(session, new SetBodyMassCommand { BodyId = source, Mass = "50", State = "measured", Source = "S" });
        await Applied(session, Down(source, 0, 0, -1, sheet));
        Assert.Equal((source, new BodyDirection(0, 0, -1)), ((await Of(session, one)).FromBodyId, (await Of(session, one)).Down));

        // The own record of the copy keeps the other values that it used. Its mass follows the move, and so does its direction.
        await Applied(session, Down(one, 0, 1, 0));
        Assert.Equal(("15", "50", null), ((await Of(session, one)).Filling, (await Of(session, one)).Mass?.Value, (await Of(session, one)).ProcessId));
        var turned = await Applied(session, new RotateCommand { BodyId = source, Qw = 1, Qx = 1, Qy = 0, Qz = 0 });
        Assert.Equal((new BodyDirection(0, 1, 0), new BodyDirection(0, 0, 1), new BodyDirection(0, 1, 0)),
            ((await Of(session, turned)).Down, (await Of(session, one)).Down, (await Of(session, two)).Down));
        Assert.Equal(1, await session.Read((document, _) => document.Records<MakingRecord>().Select(record => record.MassGeometry).Distinct().Count()));
        var free = await Applied(session, new MakeIndependentCommand { BodyId = one });
        Assert.Equal(new BodyDirection(0, 0, 1), (await Of(session, free)).Down);
        await Applied(session, new UndoCommand());
        await Applied(session, new UndoCommand());
        Assert.Equal(new BodyDirection(0, 1, 0), (await Of(session, one)).Down);

        // A cut keeps the frame of the part. The copy of a source that is gone keeps its last shape, so its direction stays.
        await Applied(session, new RemoveBodyCommand { BodyId = source });
        Assert.Equal(new BodyDirection(0, 1, 0), (await Of(session, one)).Down);
    }
}
