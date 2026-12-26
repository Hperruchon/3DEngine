using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;

namespace Design.Tests.Assembly;

// Row B1.7 (TASK-0670): the box and its lid in a slot of 63.2, the example of annex 4 of the plan, built by commands only. The harness checks the
// three kept lids. KeptLidTests of Client.App.Tests builds the same three and holds the words on the screen.
internal static class LidCase
{
    internal const string Box = "Boîte";
    internal const string Lid = "Couvercle";
    internal const double Slot = 63.2;

    // One lid: its width in mm, and true when the lid has its two functions: it slides in the slot, and it rests on the floor of the slot.
    internal sealed record Kept(double Width, bool Functions);

    internal static readonly Kept Good = new(62.87, true);
    internal static readonly Kept Rubs = new(63.10, true);
    internal static readonly Kept NoFunction = new(62.87, false);

    // The lid is in the middle of the slot.
    internal static async Task<IReadOnlyDictionary<string, Guid>> Build(DocumentSession session, Kept kept)
    {
        var (left, right) = ((Slot / 2) - (kept.Width / 2), (Slot / 2) + (kept.Width / 2));
        var box = await Extruded(session, Box, 40, (-5, 0), (Slot + 5, 0), (Slot + 5, 20), (Slot, 20), (Slot, 10), (0, 10), (0, 20), (-5, 20));
        var lid = await Extruded(session, Lid, 50, (left, 10), (right, 10), (right, 14), (left, 14));
        if (kept.Functions)
        {
            await Send(session, new AddFitCommand { Function = FitRecord.SlideWide, Faces = $"{lid.Faces[3]},{box.Faces[5]},{lid.Faces[1]},{box.Faces[3]}" });
            await Send(session, new AddFitCommand { Function = FitRecord.Rest, Faces = $"{lid.Faces[0]},{box.Faces[4]}" });
        }

        return new Dictionary<string, Guid>(StringComparer.Ordinal) { [Box] = box.Body, [Lid] = lid.Body };
    }

    // Row B2.10 (TASK-0677): task 1 of docs/design/tests.md with a second box that is cut out, as the window does it at milestone 2: a block of
    // 104 x 64 x 32 mm with a hollow of 100 x 60 x 30 mm. The hollow is open at the bottom, so its sketch stays on the plane XY.
    internal static async Task<IReadOnlyDictionary<string, Guid>> Hollow(DocumentSession session)
    {
        var block = await Extruded(session, Box, 32, Datums.XY.Id, (0, 0), (104, 0), (104, 64), (0, 64));
        var second = await Extruded(session, "Creux", 30, Datums.XY.Id, (2, 2), (102, 2), (102, 62), (2, 62));
        await Send(session, new SubtractCommand { MinuendBodyId = block.Body, SubtrahendBodyId = second.Body });
        return new Dictionary<string, Guid>(StringComparer.Ordinal) { [Box] = block.Body };
    }

    // One bar on the plane XZ: its body, and its face on each side of the outline, in the order of the corners.
    private static Task<(Guid Body, List<string> Faces)> Extruded(DocumentSession session, string name, double length, params (double X, double Z)[] corners)
        => Extruded(session, name, length, Datums.XZ.Id, corners);

    private static async Task<(Guid Body, List<string> Faces)> Extruded(DocumentSession session, string name, double length, Guid plane, params (double X, double Y)[] corners)
    {
        var sketch = await Made(session, new CreateSketchCommand { DatumId = plane }, "sketchId");
        var points = new List<Guid>();
        foreach (var (x, z) in corners)
            points.Add(await Made(session, new AddSketchPointCommand { SketchId = sketch, X = x, Y = z }, "pointId"));
        var lines = new List<Guid>();
        for (var i = 0; i < points.Count; i++)
            lines.Add((await Send(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Count] })).CommandId);
        var solid = await Send(session, new ExtrudeCommand { SketchId = sketch, Distance = length });
        var body = Output(solid, "bodyId");
        await Send(session, new RenameBodyCommand { BodyId = body, NewName = name });
        return (body, [.. lines.Select(line => $"face:{solid.CommandId}:side:{line}")]);
    }

    private static async Task<CommandResult> Send(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, result.Error?.Message);
        return result;
    }

    private static async Task<Guid> Made(DocumentSession session, Command command, string key) => Output(await Send(session, command), key);

    private static Guid Output(CommandResult result, string key)
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");
}
