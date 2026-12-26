using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;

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

    // Row B2.12 (TASK-0678): « Percer » as the window does it: a circle on the top of a plate of 60 x 40 x 10 mm becomes a hole through the
    // plate, in one group with the end of the circle. One Undo gives the circle back, and Redo makes the hole again.
    internal static async Task<IReadOnlyDictionary<string, Guid>> Drilled(DocumentSession session)
    {
        var plate = await Extruded(session, Box, 10, Datums.XY.Id, (0, 0), (60, 0), (60, 40), (0, 40));
        async Task<IReadOnlyList<FaceEntry>> Faces() => (await session.Query<FacesInfo>(new GetFacesQuery { BodyId = plate.Body })).Result!.Faces;
        var top = (await Faces()).Single(face => face.Normal is { Z: > 0.5 }).Reference!;
        var datum = await Made(session, new CreateDatumCommand { FeatureId = top.FeatureId, Element = top.Element, ItemId = top.ItemId }, "datumId");
        var sketch = await Made(session, new CreateSketchCommand { DatumId = datum }, "sketchId");
        var centre = await Made(session, new AddSketchPointCommand { SketchId = sketch, X = 0, Y = 0 }, "pointId");
        await Made(session, new AddSketchCircleCommand { SketchId = sketch, CenterPointId = centre, Radius = 4 }, "circleId");
        async Task<SketchInfo> Drawing() => (await session.Query<SketchInfo>(new GetSketchQuery { SketchId = sketch })).Result!;
        var at = (await Drawing()).Frame!.Origin;
        var group = Guid.NewGuid();
        await Send(session, new HoleCommand
        {
            BodyId = plate.Body, FeatureId = top.FeatureId, Element = top.Element, ItemId = top.ItemId, X = at.X, Y = at.Y, Z = at.Z, Diameter = 8, GroupId = group,
        });
        await Send(session, new DeleteSketchItemCommand { SketchId = sketch, ItemId = centre, GroupId = group });
        Assert.Equal((7, 0), ((await Faces()).Count, (await Drawing()).Circles.Count));
        await Send(session, new UndoCommand());
        Assert.Equal((6, 1), ((await Faces()).Count, (await Drawing()).Circles.Count));
        await Send(session, new RedoCommand());
        Assert.Equal((7, 0), ((await Faces()).Count, (await Drawing()).Circles.Count));
        return new Dictionary<string, Guid>(StringComparer.Ordinal) { [Box] = plate.Body };
    }

    // Row B2.11 (TASK-0679): the outline that sticks, as the window writes it: a box of 104 x 64 x 32 mm with a hollow that leaves walls of
    // 2 mm, and a rectangle on its front wall between four edges, with no size of its own. The box goes to 144 mm, and the tongue goes too.
    internal static async Task<IReadOnlyDictionary<string, Guid>> Stuck(DocumentSession session)
    {
        var box = await Made(session, new CreateBoxCommand { SizeX = 104, SizeY = 64, SizeZ = 32 }, "bodyId");
        await Send(session, new RenameBodyCommand { BodyId = box, NewName = Box });
        var hollow = await Extruded(session, "Creux", 30, Datums.XY.Id, (-50, -30), (50, -30), (50, 30), (-50, 30));
        await Send(session, new SubtractCommand { MinuendBodyId = box, SubtrahendBodyId = hollow.Body });
        var top = (await session.Query<FacesInfo>(new GetFacesQuery { BodyId = box })).Result!.Faces.Single(face => face.Reference?.Element == "+z").Reference!;
        var datum = await Made(session, new CreateDatumCommand { FeatureId = top.FeatureId, Element = top.Element }, "datumId");
        var group = Guid.NewGuid();
        var sketch = await Made(session, new CreateSketchCommand { DatumId = datum, GroupId = group }, "sketchId");
        async Task<Guid> Edge(Guid feature, string element, Guid? item)
        {
            await Send(session, new AddSketchReferenceCommand { SketchId = sketch, FeatureId = feature, Element = element, ItemId = item, GroupId = group });
            return (await session.Query<SketchInfo>(new GetSketchQuery { SketchId = sketch })).Result!.References[^1].Line!.Value;
        }

        var corners = new List<Guid>();
        foreach (var (x, y) in new[] { (-52d, -32d), (52, -32), (52, -30), (-52, -30) })
            corners.Add(await Made(session, new AddSketchPointCommand { SketchId = sketch, X = x, Y = y, GroupId = group }, "pointId"));
        for (var side = 0; side < 4; side++)
        {
            var line = await Made(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = corners[side], EndPointId = corners[(side + 1) % 4], GroupId = group }, "lineId");
            await Send(session, new AddSketchConstraintCommand { SketchId = sketch, Kind = side % 2 == 0 ? "horizontal" : "vertical", First = line, GroupId = group });
        }

        // The wall of the hollow has the name "face:<feature>:side:<line>".
        var inner = hollow.Faces[0].Split(':');
        foreach (var (corner, edge) in new[]
        {
            (0, await Edge(box, "-x+z", null)), (1, await Edge(box, "+x+z", null)), (1, await Edge(box, "-y+z", null)),
            (2, await Edge(Guid.Parse(inner[1]), "startEdge", Guid.Parse(inner[3]))),
        })
            await Send(session, new AddSketchConstraintCommand { SketchId = sketch, Kind = "pointOn", First = corners[corner], Second = edge, GroupId = group });
        var tongue = await Made(session, new ExtrudeCommand { SketchId = sketch, Distance = 5 }, "bodyId");
        await Send(session, new RenameBodyCommand { BodyId = tongue, NewName = Lid });
        await Send(session, new SetBoxSizeCommand { BoxId = box, SizeX = 144, SizeY = 64, SizeZ = 32 });
        return new Dictionary<string, Guid>(StringComparer.Ordinal) { [Box] = box, [Lid] = tongue };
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
