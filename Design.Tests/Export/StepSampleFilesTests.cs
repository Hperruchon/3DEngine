using System.Text;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Export;
using Design.Core.Hosting;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Export;

// ADR-0273 (phase P0.226, TASK-0592): the STEP files that a reader of another vendor reads in continuous integration. Each
// sample is a shape of the engine, with the count of its solids and of its faces in the file, and the volume of its exact
// shape (the curves of the design, not the facets of the kernel). When STEP_SAMPLES_DIR names a
// folder, the test writes each file and the list "samples.json" there; the step "Read the STEP files with Open CASCADE" of
// the workflow then reads each file with eng/step-reader/check.js.
public sealed class StepSampleFilesTests
{
    private sealed record Sample(string Name, int Solids, int Faces, int Cylinders, int Coloured, double Volume, byte[] Content, string? Colour = null);

    [NativeManifoldFact]
    public async Task Each_Sample_Has_The_Counts_Of_Its_List()
    {
        // Each shape has a backend and a session of its own, so the test makes the shapes at the same time. The result keeps their order.
        var samples = await Task.WhenAll(Shapes().Select(shape => Task.Run(() => Make(shape.Name, shape.Volume, shape.Build))));
        // COL-9 (ADR-0898): a part with a colour and its instance. The reader of continuous integration reads this colour from each solid.
        samples = [.. samples, await Make("coloured-parts", 2000, ColouredParts) with { Colour = "#4f7fe8" }];

        Assert.Equal(
            [("box", 1, 6, 0, 0), ("hollow-box", 1, 12, 0, 0), ("named-box", 1, 6, 0, 0), ("cylinder", 1, 3, 1, 0), ("plate-with-hole", 1, 7, 1, 0), ("turned-round", 1, 7, 1, 0),
             ("bulge", 1, 6, 1, 0), ("bite", 1, 6, 1, 0), ("rounded-corner", 1, 7, 1, 0), ("slot-with-hole", 1, 7, 3, 0), ("flat-shaft", 1, 4, 1, 0),
             ("hole-opened-by-slot", 1, 10, 1, 0), ("coloured-parts", 2, 12, 0, 2)],
            samples.Select(sample => (sample.Name, sample.Solids, sample.Faces, sample.Cylinders, sample.Coloured)));

        if (Environment.GetEnvironmentVariable("STEP_SAMPLES_DIR") is { Length: > 0 } folder)
        {
            Directory.CreateDirectory(folder);
            var list = new StringBuilder("[\n");
            for (var i = 0; i < samples.Length; i++)
            {
                var sample = samples[i];
                File.WriteAllBytes(Path.Combine(folder, sample.Name + ".step"), sample.Content);
                list.Append($"  {{\"file\": \"{sample.Name}.step\", \"solids\": {sample.Solids}, \"faces\": {sample.Faces}, \"volume\": {sample.Volume.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}{(sample.Colour is null ? "" : $", \"colour\": \"{sample.Colour}\"")}}}")
                    .Append(i + 1 < samples.Length ? ",\n" : "\n");
            }

            File.WriteAllText(Path.Combine(folder, "samples.json"), list.Append("]\n").ToString());
        }
    }

    // One shape through the commands, with its file and the counts that the reader of the tests finds in it.
    private static async Task<Sample> Make(string name, double volume, Func<DocumentSession, Task> build)
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        await build(session);
        var (content, error) = await session.ReadGeometry((document, _) => StepExport.Write(document));
        Assert.True(error is null, $"{name}: {error?.Code} {error?.Message}");
        var file = StepReader.Parse(content!);
        return new Sample(name, file.Solids().Count, file.Count("ADVANCED_FACE"), file.Count("CYLINDRICAL_SURFACE"), file.Count("STYLED_ITEM"), volume, content!);
    }

    private static async Task ColouredParts(DocumentSession session)
    {
        var box = await Body(session, new CreateBoxCommand { SizeX = 20, SizeY = 10, SizeZ = 5 });
        await Apply(session, new SetBodyLookCommand { BodyId = box, Colour = "#4F7FE8" });
        await Body(session, new AddInstanceCommand { SourceId = box, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 30, Dy = 0, Dz = 0 });
    }

    // The exact volume of each shape. A half disc of radius 5 is 12.5 pi; the flat at x = 7 of a disc of radius 10 cuts a segment
    // of 100 acos(0.7) - 7 sqrt(51); the slot of width 4 through the hole of radius 5 keeps, for x > 0, the part 2 sqrt(21) +
    // 25 asin(0.4) of the hole. acos(0.7) and asin(0.4) are written as numbers.
    private const double Acos07 = 0.79539883018414355;
    private const double Asin04 = 0.41151684606748806;

    private static IEnumerable<(string Name, double Volume, Func<DocumentSession, Task> Build)> Shapes()
    {
        yield return ("box", 1000, async session => await Body(session, new CreateBoxCommand { SizeX = 20, SizeY = 10, SizeZ = 5 }));
        yield return ("hollow-box", 8000 - 512, async session =>
        {
            var outer = await Body(session, new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 20 });
            var inner = await Body(session, new CreateBoxCommand { SizeX = 8, SizeY = 8, SizeZ = 8 });
            await Body(session, new SubtractCommand { MinuendBodyId = outer, SubtrahendBodyId = inner });
        });
        yield return ("named-box", 1000, async session =>
        {
            var box = await Body(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 });
            await Apply(session, new RenameBodyCommand { BodyId = box, NewName = "Bracket l'été" });
        });
        yield return ("cylinder", Math.PI * 100 * 20, async session => await Body(session, new CreateCylinderCommand { Radius = 10, Height = 20 }));
        yield return ("plate-with-hole", 12000 - (Math.PI * 9 * 10), async session =>
        {
            var plate = await Body(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 });
            await Body(session, new HoleCommand { BodyId = plate, FeatureId = plate, Element = "+z", X = 5, Y = -3, Z = 5, Diameter = 6 });
        });
        yield return ("turned-round", 180000 - ((1 - (Math.PI / 4)) * 9 * 30), async session =>
        {
            var box = await Body(session, new CreateBoxCommand { SizeX = 100, SizeY = 60, SizeZ = 30 });
            var round = await Body(session, new RoundEdgesCommand { BodyId = box, Edges = $"face:{box}:+x,face:{box}:+y", Radius = 3 });
            await Body(session, new RotateCommand { BodyId = round, Qw = 0.9, Qx = 0.3, Qy = 0.2, Qz = 0.1 });
        });
        yield return ("bulge", (100 + (12.5 * Math.PI)) * 4, session => ArcExtrude(session, bite: false));
        yield return ("bite", (100 - (12.5 * Math.PI)) * 4, session => ArcExtrude(session, bite: true));
        yield return ("rounded-corner", (100 - 25 + (Math.PI * 25 / 4)) * 3, async session =>
        {
            var sketch = await Output(session, new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
            var p = new List<Guid>();
            foreach (var (x, y) in new[] { (0.0, 0.0), (10.0, 0.0), (10.0, 5.0), (5.0, 10.0), (0.0, 10.0), (5.0, 5.0) })
                p.Add(await Output(session, new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId"));
            foreach (var (start, end) in new[] { (0, 1), (1, 2), (3, 4), (4, 0) })
                await Apply(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = p[start], EndPointId = p[end] });
            await Apply(session, new AddSketchArcCommand { SketchId = sketch, CenterPointId = p[5], StartPointId = p[2], EndPointId = p[3] });
            await Body(session, new ExtrudeCommand { SketchId = sketch, Distance = 3 });
        });
        yield return ("slot-with-hole", ((160 + (Math.PI * 16)) * 6) - (Math.PI * 2.25 * 6), async session =>
        {
            var sketch = await Output(session, new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
            var p = new List<Guid>();
            foreach (var (x, y) in new[] { (-10.0, -4.0), (10.0, -4.0), (10.0, 4.0), (-10.0, 4.0), (10.0, 0.0), (-10.0, 0.0) })
                p.Add(await Output(session, new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId"));
            await Apply(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = p[0], EndPointId = p[1] });
            await Apply(session, new AddSketchArcCommand { SketchId = sketch, CenterPointId = p[4], StartPointId = p[1], EndPointId = p[2] });
            await Apply(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = p[2], EndPointId = p[3] });
            await Apply(session, new AddSketchArcCommand { SketchId = sketch, CenterPointId = p[5], StartPointId = p[3], EndPointId = p[0] });
            var slot = await Body(session, new ExtrudeCommand { SketchId = sketch, Distance = 6 });
            var pin = await Body(session, new CreateCylinderCommand { Radius = 1.5, Height = 20 });
            await Body(session, new SubtractCommand { MinuendBodyId = slot, SubtrahendBodyId = pin });
        });
        yield return ("flat-shaft", ((Math.PI * 100) - ((100 * Acos07) - (7 * Math.Sqrt(51)))) * 20, async session =>
        {
            var cylinder = await Body(session, new CreateCylinderCommand { Radius = 10, Height = 20 });
            var box = await Body(session, new CreateBoxCommand { SizeX = 10, SizeY = 30, SizeZ = 30 });
            var moved = await Body(session, new TranslateCommand { BodyId = box, Dx = 12, Dy = 0, Dz = 0 });
            await Body(session, new SubtractCommand { MinuendBodyId = cylinder, SubtrahendBodyId = moved });
        });
        yield return ("hole-opened-by-slot", 12000 - (((Math.PI * 25) + 80 - ((2 * Math.Sqrt(21)) + (25 * Asin04))) * 10), async session =>
        {
            var plate = await Body(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 });
            var pin = await Body(session, new CreateCylinderCommand { Radius = 5, Height = 20 });
            var holed = await Body(session, new SubtractCommand { MinuendBodyId = plate, SubtrahendBodyId = pin });
            var slot = await Body(session, new CreateBoxCommand { SizeX = 30, SizeY = 4, SizeZ = 20 });
            var placed = await Body(session, new TranslateCommand { BodyId = slot, Dx = 15, Dy = 0, Dz = 0 });
            await Body(session, new SubtractCommand { MinuendBodyId = holed, SubtrahendBodyId = placed });
        });
    }

    // The extrude by 4 of the square (0, 0), (10, 0), (10, 10), (0, 10) whose right side is a half circle about (10, 5).
    private static async Task ArcExtrude(DocumentSession session, bool bite)
    {
        var sketch = await Output(session, new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        var p = new List<Guid>();
        foreach (var (x, y) in new[] { (0.0, 0.0), (10.0, 0.0), (10.0, 10.0), (0.0, 10.0), (10.0, 5.0) })
            p.Add(await Output(session, new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId"));
        foreach (var (start, end) in new[] { (0, 1), (2, 3), (3, 0) })
            await Apply(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = p[start], EndPointId = p[end] });
        await Apply(session, new AddSketchArcCommand { SketchId = sketch, CenterPointId = p[4], StartPointId = bite ? p[2] : p[1], EndPointId = bite ? p[1] : p[2] });
        await Body(session, new ExtrudeCommand { SketchId = sketch, Distance = 4 });
    }

    private static async Task<CommandResult> Apply(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static async Task<Guid> Output(DocumentSession session, Command command, string name)
        => (await Apply(session, command)).Outputs.TryGet<Guid>(name, out var id) ? id : throw new InvalidOperationException($"No output {name}.");

    private static Task<Guid> Body(DocumentSession session, Command command) => Output(session, command, "bodyId");
}
