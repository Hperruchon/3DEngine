using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Preview;

namespace Design.Core.HistoryKinds;

// The sketches. ADR-0033 item 9: a client reads the content of a sketch with GetSketch.
internal sealed class SketchKind : RecordKind<SketchRecord>
{
    public override string Name => "sketch";

    public override string Decisions => "ADR-0033 items 5 and 8";

    // Only an Undo removes a record of this kind.
    public override bool CommandRemoves => false;

    // ADR-0033 item 8: a change keeps the datum.
    protected override bool Keeps(SketchRecord before, SketchRecord after) => before.DatumId == after.DatumId;

    public override bool Same(SketchRecord before, SketchRecord after) => SketchContent.Same(before, after);

    protected override Dictionary<string, object?> CreatedFields(SketchRecord sketch) => new()
    {
        ["sketchId"] = sketch.Id,
        ["datumId"] = sketch.DatumId,
        ["name"] = sketch.Name,
    };

    protected override Dictionary<string, object?> ChangedFields(SketchRecord sketch) => new() { ["sketchId"] = sketch.Id };
}
