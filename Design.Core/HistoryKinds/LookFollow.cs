using Design.Contracts;
using Design.Contracts.Look;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;

namespace Design.Core.HistoryKinds;

// ADR-0874 item 3 (row B18.1, TASK-1734): what a step does to the look of its bodies. The key of a record is the origin of the body, so a step
// with one body needs nothing here. The Document still has the state before the step.
internal static class LookFollow
{
    public static IReadOnlyList<RecordEdit> With(Document document, RecordKinds kinds, Command command, IReadOnlyList<RecordEdit> edits, out Diagnostic? dropped)
    {
        dropped = null;
        var consumed = edits.Where(edit => edit.After is null).Select(edit => edit.Before).OfType<BodyRecord>().ToList();
        if (consumed.Count == 0 || !((IDocumentView)document).Records<LookRecord>().Any())
            return edits;

        var result = new List<RecordEdit>(edits);
        var made = edits.Where(edit => edit.Before is null).Select(edit => edit.After).OfType<BodyRecord>().FirstOrDefault();
        var kept = made is null ? (Guid?)null : MakingResults.OriginOf(made);
        foreach (var origin in consumed.Select(MakingResults.OriginOf).Where(origin => origin != kept))
            Add(origin, null);

        var (step, first) = (ShapeStepList.Of(command), LookResults.Of(document, consumed[0]).Look);
        if (kept is not { } body)
        {
            // An instance that used the look of a removed source keeps a copy, so its picture does not change.
            var graph = FeatureGraph.Of(document);
            foreach (var instance in document.Bodies.Where(item => item.Source is not null && consumed.All(gone => gone.Handle != item.Handle)))
                if (LookResults.Find(document, instance) is null
                    && consumed.Find(gone => gone.Handle.Id == KernelProjection.Source(graph, instance.Source!.Value)) is { } source)
                    Add(MakingResults.OriginOf(instance), LookResults.Find(document, source));
        }
        else if (step?.Freezes == true)
        {
            Add(body, first);
        }
        else if (step is { Operands.Count: 2, Removal: null })
        {
            var second = LookResults.Of(document, consumed[1]).Look;
            var (colour, texture) = (first?.Colour == second?.Colour, first?.Texture == second?.Texture);
            Add(body, new LookRecord(body, colour ? first?.Colour : null, texture ? first?.Texture : null));
            string[] fields = [.. colour ? [] : new[] { "colour" }, .. texture ? [] : new[] { "texture" }];
            if (fields.Length > 0)
                dropped = new Diagnostic(Severity.Info, DiagnosticCodes.LookDropped,
                    $"The parts '{Label(consumed[0])}' and '{Label(consumed[1])}' did not have the same {string.Join(" and ", fields)}, so the new part has the usual one.",
                    Data: new Dictionary<string, object?> { ["fields"] = fields });
        }

        return result;

        void Add(Guid origin, LookRecord? look)
        {
            var after = look is null or { Colour: null, Texture: null } ? null : look with { BodyId = origin };
            var before = document.FindRecord(typeof(LookRecord), origin);
            if (!Equals(before, after))
                result.Add(new RecordEdit(kinds.Of(typeof(LookRecord)), origin, before, after));
        }
    }

    private static string Label(BodyRecord body) => body.Name ?? body.Handle.Id.ToString();
}
