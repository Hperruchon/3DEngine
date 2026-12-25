using Design.Contracts;
using Design.Contracts.Making;
using Design.Core.Commands;
using Design.Core.ShapeSteps;

namespace Design.Core.HistoryKinds;

// ADR-0604 item 6 (row B2.1, TASK-1205): what a step does to the making of its bodies. The key of a record is the origin of the body, so a step
// with one body needs nothing here. The changes are a part of the step, so one Undo reverses them with the step. The Document still has the
// state before the step.
internal static class MakingFollow
{
    public static IReadOnlyList<RecordEdit> With(Document document, RecordKinds kinds, Command command, IReadOnlyList<RecordEdit> edits)
    {
        var consumed = edits.Where(edit => edit.After is null).Select(edit => edit.Before).OfType<BodyRecord>().ToList();
        if (consumed.Count == 0 || !((IDocumentView)document).Records<MakingRecord>().Any())
            return edits;

        var result = new List<RecordEdit>(edits);
        var made = edits.Where(edit => edit.Before is null).Select(edit => edit.After).OfType<BodyRecord>().FirstOrDefault();
        var kept = made is null ? (Guid?)null : MakingResults.OriginOf(made);

        // A body that goes takes its record with it: no body can use the record again, and it would hold its data sheet.
        foreach (var origin in consumed.Select(MakingResults.OriginOf).Where(origin => origin != kept))
            Add(origin, null);

        if (kept is { } body)
        {
            var step = ShapeStepList.Of(command);
            var first = MakingResults.Of(document, consumed[0]).Making;
            if (step?.Freezes == true)
                // The instance used the record of its source. The new body has no source, so it takes a copy.
                Add(body, first);
            else if (step is { Operands.Count: 2, Removal: null })
                // The matter of the two bodies is in the result.
                Add(body, Common(first, MakingResults.Of(document, consumed[1]).Making));
            else if (step?.Move is not null && consumed[0].OwnFault() is null)
                // ADR-0805 item 2 (row S3.1, TASK-1622): a move gives a new key to the same shape, so a typed mass is still the one of the body.
                // An instance follows its source to the new key. A body with a fault shows its last good shape, so its mass gets no new key.
                foreach (var owner in document.Bodies.Where(item => item == consumed[0] || (item.Source is not null && item.GeometryKey == consumed[0].GeometryKey)))
                    if (document.FindRecord(typeof(MakingRecord), MakingResults.OriginOf(owner)) is MakingRecord own && own.MassGeometry == consumed[0].GeometryKey)
                        Add(own.BodyId, own with { MassGeometry = made!.GeometryKey });
        }

        return result;

        void Add(Guid origin, MakingRecord? making)
        {
            var after = MakingResults.Stored(making is null ? null : making with { BodyId = origin });
            var before = document.FindRecord(typeof(MakingRecord), origin);
            if (!Equals(before, after))
                result.Add(new RecordEdit(kinds.Of(typeof(MakingRecord)), origin, before, after));
        }
    }

    // Each field that has the same value in the two records. A field that differs, or that one body does not have, is not known for the result:
    // the value of the first body could give a "good" for the wrong matter. The mass of the result is not known: the two bodies can share matter.
    private static MakingRecord? Common(MakingRecord? first, MakingRecord? second)
        => first is null || second is null ? null : first with
        {
            MaterialId = first.MaterialId == second.MaterialId ? first.MaterialId : null,
            Filling = MakingResults.Number(first.Filling) == MakingResults.Number(second.Filling) ? first.Filling : null,
            Mass = null,
            MassGeometry = null,
        };
}
