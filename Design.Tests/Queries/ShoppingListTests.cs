using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Xunit;

namespace Design.Tests.Queries;

// Case C24 of docs/design/sheets/vis-montage.md: each count and the missing nut come from the sheet.
public sealed class ShoppingListTests : IDisposable
{
    private readonly ManifoldGeometryBackend _backend = new();

    public void Dispose() => _backend.Dispose();

    [NativeManifoldFact]
    public async Task C24_a_rail_of_four_screws_counts_4_then_8_for_two_rails_and_12_for_three()
    {
        var session = new DocumentSession(DesignHosting.CreateDefault(_backend));
        var screw = await Sheet(session, "iso-4762");
        var rail = await Applied(session, new CreateBoxCommand { SizeX = 100, SizeY = 20, SizeZ = 20 });
        var body = rail;
        for (var i = 0; i < 4; i++)
        {
            var hole = await Applied(session, new HoleCommand { BodyId = body, FeatureId = rail, Element = "+z", X = -45 + (30 * i), Y = 0, Z = 10, Diameter = 5 });
            body = hole;
            await Add(session, HardwareRecord.Screw, screw, 12, body, hole, new DatumReference(rail, "+z", null));
        }

        Assert.Equal((4, ShoppingLine.Listed), Assert.Single(await Lines(session)));

        await Applied(session, new AddInstanceCommand { SourceId = body, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 100, Dz = 0 });
        Assert.Equal((8, ShoppingLine.Listed), Assert.Single(await Lines(session)));

        await Applied(session, new UndoCommand());
        await Applied(session, new AddPatternCommand { SourceId = body, Kind = AddPatternCommand.Linear, Count = 3, Dx = 0, Dy = 100, Dz = 0 });
        Assert.Equal((12, ShoppingLine.Listed), Assert.Single(await Lines(session)));

        async Task<List<(int, string)>> Lines(DocumentSession of) => [.. (await List(of)).Select(line => (line.Count, line.State))];
    }

    [NativeManifoldFact]
    public async Task C24_a_clamp_lists_one_screw_and_one_nut_and_says_the_nut_that_is_not_there()
    {
        var session = new DocumentSession(DesignHosting.CreateDefault(_backend));
        var screw = await Sheet(session, "iso-4762");
        var nut = await Sheet(session, "iso-4032");
        var box = await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 40, SizeZ = 50 });
        var body = await Applied(session, new HoleCommand { BodyId = box, FeatureId = box, Element = "+z", X = 0, Y = 0, Z = 25, Diameter = 6.6 });
        await Add(session, HardwareRecord.Screw, screw, 60, body, body, new DatumReference(box, "+z", null));
        var piece = await Add(session, "nut", nut, null, body, body, new DatumReference(box, "-z", null));
        // The second clamp is turned half a turn around x: its nut is above.
        await Applied(session, new AddInstanceCommand { SourceId = body, Qw = 0, Qx = 1, Qy = 0, Qz = 0, Dx = 100, Dy = 0, Dz = 0 });

        Assert.Equal([("screw", "M6", 60d, 2, "listed"), ("nut", "M6", null, 2, "listed")], await Lines());

        await Applied(session, new RemoveHardwareCommand { HardwareId = piece });
        Assert.Equal([("screw", "M6", 60d, 2, "listed"), ("nut", "M6", null, 2, "missing")], await Lines());

        async Task<List<(string, string?, double?, int, string)>> Lines() => [.. (await List(session)).Select(line => (line.Kind, line.Size, line.Length, line.Count, line.State))];
    }

    private static async Task<IReadOnlyList<ShoppingLine>> List(DocumentSession session) =>
        (await session.Query<ShoppingListInfo>(new GetShoppingListQuery())).Result!.Lines;

    private static Task<Guid> Sheet(DocumentSession session, string key) =>
        Applied(session, new AddDataSheetCommand { Sheet = RepositoryFiles.Read("Design.Values", "Library", "fastener", key + ".json") }, "sheetId");

    private static Task<Guid> Add(DocumentSession session, string kind, Guid sheet, double? length, Guid body, Guid hole, DatumReference seat)
        => Applied(session, new AddHardwareCommand { Hardware = new HardwareRecord(Guid.Empty, kind, sheet, "M6", length, body, new DatumReference(hole, "wall", null), seat) }, "hardwareId");

    private static async Task<Guid> Applied(DocumentSession session, Command command, string output = "bodyId")
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(output, out var id) ? id : default;
    }
}
