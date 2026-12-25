using Design.Contracts;
using Design.Contracts.Making;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;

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
                Add(body, Common(first, In(1, MakingResults.Of(document, consumed[1]).Making)));
            else if (step?.Move is not null)
                Follow(0, consumed[0]);

            // An instance follows its source, which is now in the frame of the result.
            var graph = FeatureGraph.Of(document);
            foreach (var instance in document.Bodies.Where(item => item.Source is not null))
                if (consumed.FindIndex(body => body.Handle.Id == KernelProjection.Source(graph, instance.Source!.Value)) is >= 0 and var place)
                    Follow(place, instance);

            void Follow(int place, BodyRecord owner)
            {
                if (document.FindRecord(typeof(MakingRecord), MakingResults.OriginOf(owner)) is not MakingRecord own)
                    return;
                // ADR-0805 item 2 (row S3.1, TASK-1622): a move gives a new key to the same shape, so a typed mass is still the one of the body.
                // An instance follows its source to the new key. A body with a fault shows its last good shape, so its mass gets no new key.
                var stays = step?.Move is not null && consumed[0].OwnFault() is null && own.MassGeometry == Key(owner, consumed[0]);
                Add(own.BodyId, Through(owner.Mirror, In(place, Through(owner.Mirror, own))) with { MassGeometry = stays ? Key(owner, made!) : own.MassGeometry });
            }

            // ADR-0617 item 4: the shape of a mirrored copy has its own key.
            static Guid Key(BodyRecord owner, BodyRecord shape) => owner.Mirror is { } mirror ? Mirrors.Key(shape.GeometryKey, mirror) : shape.GeometryKey;

            // ADR-0617 item 8: a mirrored copy keeps its own direction in its mirrored shape, and the step turns the shape of the source.
            static MakingRecord Through(BodyDirection? mirror, MakingRecord? making)
                => mirror is null || making!.Down is not { } down ? making! : making with { Down = Mirrors.Direction(down, mirror) };

            // ADR-0610 item 5 (row B7.1, TASK-1216): the direction down in the frame of the result. A move makes the shape again in the frame of the
            // project, so the place of the body turns the direction before the move does. Each other step has the frame of its first body.
            // A body that already has this frame keeps its numbers as typed: the calculation of the frame can change the last digits.
            MakingRecord? In(int place, MakingRecord? making)
            {
                var (frame, placement) = (Placements.Of(consumed[0]), Placements.Of(consumed[place]));
                if (making?.Down is not { } down || step is null || (step.Move is null && placement == frame))
                    return making;
                if (step.Move is null)
                    placement = Placements.Relative(frame, placement);
                var (x, y, z) = Placements.Direction(placement, down.X, down.Y, down.Z);
                if (step.Move is { } move)
                    (x, y, z) = move.Direction(x, y, z);
                return making with { Down = new BodyDirection(x, y, z) };
            }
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
            ProcessId = first.ProcessId == second.ProcessId ? first.ProcessId : null,
            Down = SameWay(first.Down, second.Down) ? first.Down : null,
        };

    // Two directions that are equal in the numbers of the two, whatever their lengths. A very small difference is a difference, so the direction is
    // then not known.
    private static bool SameWay(BodyDirection? a, BodyDirection? b)
        => a is not null && b is not null
            && a.X * b.Y == a.Y * b.X && a.Y * b.Z == a.Z * b.Y && a.Z * b.X == a.X * b.Z
            && (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z) > 0;
}
