using System.Numerics;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Queries;
using Client.Core.Input;
using Client.Core.Sketching;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0104 (the redesign, phase R16q, TASK-0325): the history arc, with no GPU. The steps of a body come from the rows of
// GetFeatures (HistorySteps); the arc shows them inside the ring of the body. ADR-0104 names this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class HistoryArcTests
{
    private static readonly Vector2 Display = new(1440, 900);
    private static readonly Vector2 Centre = new(640, 360);

    private static readonly Guid Sketch = Guid.Parse("71000000-0000-0000-0000-000000000001");
    private static readonly Guid Bracket = Guid.Parse("71000000-0000-0000-0000-000000000002");
    private static readonly Guid Moved = Guid.Parse("71000000-0000-0000-0000-000000000003");
    private static readonly Guid Base = Guid.Parse("71000000-0000-0000-0000-000000000004");
    private static readonly Guid Datum = Guid.Parse("71000000-0000-0000-0000-000000000005");
    private static readonly Guid FaceSketch = Guid.Parse("71000000-0000-0000-0000-000000000006");
    private static readonly Guid Boss = Guid.Parse("71000000-0000-0000-0000-000000000007");

    private static FeatureInfo Feature(Guid id, string kind, Guid? consumedBy = null, string state = GetFeaturesQueryHandler.Correct, params Guid[] inputs)
        => new(id, kind, inputs, consumedBy, consumedBy is null ? state : GetFeaturesQueryHandler.Consumed, null);

    private static SketchInfo SketchRecord(Guid id, Guid datum, string? name) => new(id, datum, name, [], [], [], [], [], true, 0);

    private static readonly SketchInfo Plate = SketchRecord(Sketch, Datums.XY.Id, "Plate");

    // The bracket of the render: a sketch "Plate" on XY and its extrude "Bracket".
    private static readonly FeaturesInfo Extruded = new(
    [
        Feature(Sketch, "CreateSketch", inputs: Datums.XY.Id),
        Feature(Bracket, "Extrude", inputs: Sketch),
    ]);

    private static readonly LiveBody BracketBody = new(Bracket, "Extrude", "Bracket", true);

    private static void Frame(WindowUi ui, IReadOnlyList<LiveBody> bodies, Guid? selection, IReadOnlyList<HistoryStep> steps, Vector2 display, SketchPanel? sketch = null, params InputSample[] samples)
    {
        ui.Route(samples);
        ui.Frame(1f / 60f, display, Vector2.One, bodies, selection, null, sketchPanel: sketch, history: steps);
    }

    // Item 1: the steps of an extrude are its feature and its sketch, the newest first; the text of a body is its name, and
    // the text of a sketch is its name, or "Sketch", with "on" and its plane: an origin plane, or "a face".
    [Fact]
    public void The_Steps_Of_An_Extrude_Go_Back_To_Its_Sketch_And_Its_Plane()
    {
        var steps = HistorySteps.Of(Extruded, [BracketBody], [Plate], Bracket);

        Assert.Equal(
            [
                new HistoryStep(Bracket, "Extrude", "Bracket", GetFeaturesQueryHandler.Correct, null, HistoryTap.SelectBody),
                new HistoryStep(Sketch, "CreateSketch", "Plate on XY", GetFeaturesQueryHandler.Correct, null, HistoryTap.EditSketch, MadeFrom: true),
            ],
            steps);

        // A sketch with no name on XZ, and a body with no name, which gives the word of its kind.
        var other = HistorySteps.Of(Extruded with { Features = [Feature(Sketch, "CreateSketch", inputs: Datums.XZ.Id), Extruded.Features[1]] },
            [BracketBody with { Name = null }], [Plate with { Name = null }], Bracket);
        Assert.Equal(["Extrude", "Sketch on XZ"], other.Select(step => step.Text));

        // A sketch on a datum of a face reads the datum, which reads the body of the face: each one is a step, and a live body
        // that is not consumed takes the tap of a selection.
        var onFace = new FeaturesInfo(
        [
            Feature(Base, "CreateBox"),
            Feature(Datum, "CreateDatum", inputs: Base),
            Feature(FaceSketch, "CreateSketch", inputs: Datum),
            Feature(Boss, "Extrude", inputs: FaceSketch),
        ]);
        var face = HistorySteps.Of(onFace, [new LiveBody(Base, "Box", null, true), new LiveBody(Boss, "Extrude", "Boss", true)], [], Boss);
        Assert.Equal(["Boss", "Sketch on a face", "Datum", "Box"], face.Select(step => step.Text));
        Assert.Equal([HistoryTap.SelectBody, HistoryTap.EditSketch, HistoryTap.None, HistoryTap.SelectBody], face.Select(step => step.Tap));

        // No selection, or a selection that is not a feature, gives no step; another body of the Document is not a step.
        Assert.Empty(HistorySteps.Of(Extruded, [BracketBody], [Plate], null));
        Assert.Empty(HistorySteps.Of(Extruded, [BracketBody], [Plate], Guid.NewGuid()));
        Assert.Empty(HistorySteps.Of(null, [BracketBody], [Plate], Bracket));
        Assert.DoesNotContain(Base, HistorySteps.Of(onFace with { Features = [.. onFace.Features, .. Extruded.Features] }, [BracketBody], [Plate], Bracket).Select(step => step.Id));
    }

    // Item 1: a move reads the body that it moves, and a cut reads its two bodies; a consumed body is a step with no tap.
    [Fact]
    public void A_Move_And_A_Cut_Give_The_Steps_Of_Their_Bodies()
    {
        var moved = new FeaturesInfo([.. Extruded.Features.Take(1), Feature(Bracket, "Extrude", consumedBy: Moved, inputs: Sketch), Feature(Moved, "Translate", inputs: Bracket)]);
        var steps = HistorySteps.Of(moved, [new LiveBody(Moved, "Solid", "Bracket", true)], [Plate], Moved);
        Assert.Equal(["Bracket", "Extrude", "Plate on XY"], steps.Select(step => step.Text));
        Assert.Equal([HistoryTap.SelectBody, HistoryTap.None, HistoryTap.EditSketch], steps.Select(step => step.Tap));
        Assert.Equal(GetFeaturesQueryHandler.Consumed, steps[1].State);

        var cut = Guid.NewGuid();
        var subtracted = new FeaturesInfo(
        [
            Feature(Base, "CreateBox", consumedBy: cut),
            Feature(Boss, "CreateCylinder", consumedBy: cut),
            Feature(cut, "Subtract", inputs: [Base, Boss]),
        ]);
        var parts = HistorySteps.Of(subtracted, [new LiveBody(cut, "Solid", null, true)], [], cut);
        Assert.Equal(["Cut", "Cylinder", "Box"], parts.Select(step => step.Text));
        Assert.Equal([HistoryTap.SelectBody, HistoryTap.None, HistoryTap.None], parts.Select(step => step.Tap));
    }

    // Item 1: at most six steps, the six newest, in the order of the log with the newest first.
    [Fact]
    public void At_Most_Six_Steps_Show_The_Newest_First()
    {
        var ids = Enumerable.Range(0, 9).Select(i => Guid.Parse($"72000000-0000-0000-0000-00000000000{i}")).ToArray();
        var features = new List<FeatureInfo> { Feature(ids[0], "CreateBox", consumedBy: ids[1]) };
        for (var i = 1; i < ids.Length; i++)
            features.Add(Feature(ids[i], "Translate", consumedBy: i + 1 < ids.Length ? ids[i + 1] : null, inputs: ids[i - 1]));

        var steps = HistorySteps.Of(new FeaturesInfo(features), [new LiveBody(ids[^1], "Solid", null, true)], [], ids[^1]);

        Assert.Equal(HistorySteps.Most, steps.Count);
        Assert.Equal(ids.Reverse().Take(HistorySteps.Most), steps.Select(step => step.Id));
    }

    // Finding V168 of the codebase review of 2026-11-12 (ADR-0123 item 1, TASK-0350): a plate from a sketch cut three times by
    // boxes has a chain of eight steps. The six newest go on the arc, and the sketch that made the plate comes after them,
    // marked; the arc draws six nodes, and the row "Made from" and "Edit sketch" still give the sketch. With two cuts the
    // sketch is one of the six. Until TASK-0350 a third cut lost the row and the tool.
    [Fact]
    public void A_Plate_Cut_Three_Times_Keeps_The_Sketch_That_Made_It()
    {
        var ids = Enumerable.Range(0, 6).Select(i => Guid.Parse($"73000000-0000-0000-0000-00000000000{i}")).ToArray();
        var (box1, cut1, box2, cut2, box3, cut3) = (ids[0], ids[1], ids[2], ids[3], ids[4], ids[5]);
        FeaturesInfo Cuts(int count)
        {
            var features = new List<FeatureInfo> { Feature(Sketch, "CreateSketch", inputs: Datums.XY.Id), Feature(Bracket, "Extrude", consumedBy: cut1, inputs: Sketch) };
            var (boxes, cuts) = (new[] { box1, box2, box3 }, new[] { cut1, cut2, cut3 });
            for (var i = 0; i < count; i++)
            {
                features.Add(Feature(boxes[i], "CreateBox", consumedBy: cuts[i]));
                features.Add(Feature(cuts[i], "Subtract", consumedBy: i + 1 < count ? cuts[i + 1] : null, inputs: [i == 0 ? Bracket : cuts[i - 1], boxes[i]]));
            }

            return new FeaturesInfo(features);
        }

        var two = HistorySteps.Of(Cuts(2), [new LiveBody(cut2, "Solid", "Plate", true)], [Plate], cut2);
        Assert.Equal(HistorySteps.Most, two.Count);
        Assert.Equal(Sketch, Assert.Single(two, step => step.MadeFrom).Id);

        var three = HistorySteps.Of(Cuts(3), [new LiveBody(cut3, "Solid", "Plate", true)], [Plate], cut3);
        Assert.Equal(HistorySteps.Most + 1, three.Count);
        Assert.Equal([cut3, box3, cut2, box2, cut1, box1], three.Take(HistorySteps.Most).Select(step => step.Id));
        Assert.Equal(new HistoryStep(Sketch, "CreateSketch", "Plate on XY", GetFeaturesQueryHandler.Correct, null, HistoryTap.EditSketch, MadeFrom: true), three[^1]);

        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        var plate = new LiveBody(cut3, "Solid", "Plate", true);
        ui.Pieces.PartFold.Open = true;
        Frame(ui, [plate], cut3, three, Display);
        Frame(ui, [plate], cut3, three, Display);
        Assert.Equal(three[^1], ui.SketchStep);
        Assert.NotNull(ui.ItemRectangle(PartFold.MadeFromItem));
        Assert.Contains(WindowUi.EditSketchLabel, ui.Names([plate], cut3));
    }

    // V168: a cut whose tool is an extrude of a newer sketch is made from the sketch of the body that it cuts, not from the
    // sketch of the tool; a box cut by an extrude has no sketch that made it. Until TASK-0350 the row "Made from" gave the
    // newest sketch of the chain, the sketch of the tool.
    [Fact]
    public void A_Cut_Is_Made_From_The_Sketch_Of_The_Body_That_It_Cuts()
    {
        var (toolSketch, tool, cut) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var features = new FeaturesInfo(
        [
            Feature(Sketch, "CreateSketch", inputs: Datums.XY.Id),
            Feature(Bracket, "Extrude", consumedBy: cut, inputs: Sketch),
            Feature(toolSketch, "CreateSketch", inputs: Datums.XY.Id),
            Feature(tool, "Extrude", consumedBy: cut, inputs: toolSketch),
            Feature(cut, "Subtract", inputs: [Bracket, tool]),
        ]);
        var steps = HistorySteps.Of(features, [new LiveBody(cut, "Solid", "Plate", true)], [Plate], cut);
        Assert.Equal(Sketch, Assert.Single(steps, step => step.MadeFrom).Id);

        var boxed = new FeaturesInfo(
        [
            Feature(Base, "CreateBox", consumedBy: cut),
            Feature(toolSketch, "CreateSketch", inputs: Datums.XY.Id),
            Feature(tool, "Extrude", consumedBy: cut, inputs: toolSketch),
            Feature(cut, "Subtract", inputs: [Base, tool]),
        ]);
        Assert.DoesNotContain(HistorySteps.Of(boxed, [new LiveBody(cut, "Solid", null, true)], [], cut), step => step.MadeFrom);
    }

    // Item 1: a failed step and an unresolved step say so with the code of their fault, as the rows do.
    [Fact]
    public void A_Failed_Or_Unresolved_Step_Says_So()
    {
        var fault = new FeatureFault("E-FEATURE-REBUILD", "The profile is open.");
        var features = new FeaturesInfo(
        [
            new FeatureInfo(Sketch, "CreateSketch", [Datums.XY.Id], null, GetFeaturesQueryHandler.Unresolved, new FeatureFault("E-REF-LOST", "The edge is gone.")),
            new FeatureInfo(Bracket, "Extrude", [Sketch], null, GetFeaturesQueryHandler.Failed, fault),
        ]);

        var steps = HistorySteps.Of(features, [BracketBody with { Fault = new BodyFault(fault.Code, fault.Message) }], [Plate], Bracket);

        Assert.Equal((GetFeaturesQueryHandler.Failed, "E-FEATURE-REBUILD"), (steps[0].State, steps[0].Code));
        Assert.Equal((GetFeaturesQueryHandler.Unresolved, "E-REF-LOST"), (steps[1].State, steps[1].Code));
        Assert.Null(HistorySteps.Of(Extruded, [BracketBody], [Plate], Bracket)[0].Code);
    }

    // Item 1: the host computes the steps again only for a new version of the Document or a new selection.
    [Fact]
    public void The_Steps_Come_Again_Only_For_A_New_Version_Or_Selection()
    {
        var cache = new HistoryCache();
        Task<IReadOnlyList<HistoryStep>> Compute() => Task.FromResult(HistorySteps.Of(Extruded, [BracketBody], [Plate], Bracket));

        var first = cache.Steps(4, Bracket, Compute);
        Assert.Same(first, cache.Steps(4, Bracket, Compute));
        Assert.Equal(1, cache.Computed);

        cache.Steps(5, Bracket, Compute);
        Assert.Equal(2, cache.Computed);
        // Finding V161 (TASK-0331): with no selection there is no read.
        Assert.Empty(cache.Steps(5, null, Compute));
        Assert.Equal(2, cache.Computed);
        Assert.Empty(cache.Steps(6, null, Compute));
        Assert.Equal(2, cache.Computed);
    }

    // Finding V161 of the codebase review of 2026-11-09 (b) (TASK-0331): the frame does not wait for the read of the features.
    // While a read runs, the frame keeps the steps of the last read of the same selection, or none for a new selection; the
    // steps of a complete read come in the next frame, and a failed read gives none. Until TASK-0331 the frame waited for the
    // query, which waits for the serial lock of the session.
    [Fact]
    public void The_Frame_Does_Not_Wait_For_The_Read()
    {
        var cache = new HistoryCache();
        var steps = HistorySteps.Of(Extruded, [BracketBody], [Plate], Bracket);
        var first = new TaskCompletionSource<IReadOnlyList<HistoryStep>>();
        Assert.Empty(cache.Steps(4, Bracket, () => first.Task));
        Assert.Empty(cache.Steps(4, Bracket, () => throw new InvalidOperationException("A second read of one key.")));
        first.SetResult(steps);
        Assert.Same(steps, cache.Steps(4, Bracket, () => throw new InvalidOperationException("A second read of one key.")));

        // A new version of the same body keeps the old steps until its read is complete.
        var second = new TaskCompletionSource<IReadOnlyList<HistoryStep>>();
        Assert.Same(steps, cache.Steps(5, Bracket, () => second.Task));
        second.SetException(new InvalidOperationException("The session closed."));
        Assert.Empty(cache.Steps(5, Bracket, () => throw new InvalidOperationException("A second read of one key.")));

        // A new selection shows no steps of the last body while its read runs.
        Assert.Same(steps, cache.Steps(6, Bracket, () => Task.FromResult(steps)));
        Assert.Empty(cache.Steps(6, Guid.NewGuid(), () => new TaskCompletionSource<IReadOnlyList<HistoryStep>>().Task));
        Assert.Equal(4, cache.Computed);
    }
}
