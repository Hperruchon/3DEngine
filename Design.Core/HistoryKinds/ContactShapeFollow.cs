using Design.Contracts;
using Design.Contracts.Making;
using Design.Contracts.Mechanics;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;

namespace Design.Core.HistoryKinds;

// ADR-0810 item 3 (row S7.5, TASK-1632): what a step does to the contact shapes of its bodies, as MakingFollow does for the making. The changes are a part of the step, so
// one Undo reverses them with the step. The Document still has the state before the step.
// A step that is no move gives a new geometry key, so the numbers of a ball or of a wheel stay and are of another shape. ContactShapeResults.Of says it.
internal static class ContactShapeFollow
{
    public static IReadOnlyList<RecordEdit> With(Document document, RecordKinds kinds, Command command, IReadOnlyList<RecordEdit> edits)
    {
        var consumed = edits.Where(edit => edit.After is null).Select(edit => edit.Before).OfType<BodyRecord>().ToList();
        if (consumed.Count == 0 || !((IDocumentView)document).Records<ContactShapeRecord>().Any())
            return edits;

        var result = new List<RecordEdit>(edits);
        var made = edits.Where(edit => edit.Before is null).Select(edit => edit.After).OfType<BodyRecord>().FirstOrDefault();
        var kept = made is null ? (Guid?)null : MakingResults.OriginOf(made);
        foreach (var origin in consumed.Select(MakingResults.OriginOf).Where(origin => origin != kept))
            Add(origin, null);
        var graph = FeatureGraph.Of(document);
        var instances = document.Bodies.Where(item => item.Source is not null)
            .Select(item => (Body: item, Place: consumed.FindIndex(body => body.Handle.Id == KernelProjection.Source(graph, item.Source!.Value))))
            .Where(item => item.Place >= 0).ToList();
        if (made is null)
        {
            // A copy keeps its last shape when its source goes away, so it keeps the wheel and the surface that it used.
            foreach (var (instance, place) in instances.Where(item => Own(item.Body) is null))
                if (ContactShapeResults.Of(document, instance) is ({ } used, _, var current))
                    Add(MakingResults.OriginOf(instance), current && used.Geometry is not null ? used with { Geometry = Key(instance, consumed[place]) } : used);
            return result;
        }

        var step = ShapeStepList.Of(command);
        var (first, _, isCurrent) = ContactShapeResults.Of(document, consumed[0]);
        if (step?.Freezes == true)
            // The instance used the shape of its source. The new body has no source, so it takes a copy.
            Add(kept!.Value, isCurrent && first?.Geometry is not null ? first with { Geometry = made.GeometryKey } : first);
        else if (step is { Operands.Count: 2, Removal: null })
        {
            var second = ContactShapeResults.Of(document, consumed[1]).Shape;
            Add(kept!.Value, Joined(first, second, consumed[0]));
            // A mirrored copy receives the numbers of the other body without its mirror. They are old after a union, so no check reads them.
            foreach (var (instance, place) in instances)
                if (Own(instance) is { } own)
                    Add(own.BodyId, Joined(own, place == 0 ? second : first, instance));
        }
        else if (step?.Move is { } move)
        {
            var placement = Placements.Of(consumed[0]);
            var hasFault = consumed[0].OwnFault() is not null;
            foreach (var body in instances.Select(item => item.Body).Prepend(consumed[0]))
                if (Own(body) is { Geometry: { } geometry } own && !hasFault && geometry == Key(body, consumed[0]))
                    Add(own.BodyId, own with { Centre = Point(own.Centre!, body.Mirror), Axis = own.Axis is { } axis ? Direction(axis, body.Mirror) : null, Geometry = Key(body, made) });

            // A move makes the shape again in the frame of the project, so the place of the body comes before the move. A mirrored copy has the mirrored shape of its source,
            // about a plane through the origin of the shape: the mirror of a point is then the mirror of a direction.
            DatumPoint Point(DatumPoint point, BodyDirection? mirror)
            {
                var from = Mirrored(new(point.X, point.Y, point.Z), mirror);
                var (x, y, z) = Placements.Apply(placement, from.X, from.Y, from.Z);
                (x, y, z) = move.Point(x, y, z);
                var to = Mirrored(new(x, y, z), mirror);
                return new(to.X, to.Y, to.Z);
            }

            BodyDirection Direction(BodyDirection axis, BodyDirection? mirror)
            {
                var from = Mirrored(axis, mirror);
                var (x, y, z) = Placements.Direction(placement, from.X, from.Y, from.Z);
                (x, y, z) = move.Direction(x, y, z);
                return Mirrored(new(x, y, z), mirror);
            }
        }

        return result;

        ContactShapeRecord? Own(BodyRecord body) => (ContactShapeRecord?)document.FindRecord(typeof(ContactShapeRecord), MakingResults.OriginOf(body));

        void Add(Guid origin, ContactShapeRecord? shape)
        {
            var after = shape is null ? null : shape with { BodyId = origin };
            var before = document.FindRecord(typeof(ContactShapeRecord), origin);
            if (!Equals(before, after))
                result.Add(new RecordEdit(kinds.Of(typeof(ContactShapeRecord)), origin, before, after));
        }
    }

    // The matter of two bodies is in one shape, and nobody knows which one touches the floor. With two surfaces, the surface is not known: the one of the first body could give
    // a "good" for the wrong matter.
    // The numbers of the first body stay, or those of the second body when the first one has none. Their old key says that they are of another shape.
    private static ContactShapeRecord? Joined(ContactShapeRecord? own, ContactShapeRecord? other, BodyRecord body)
    {
        var numbers = own?.Geometry is null && other?.Geometry is not null ? other : own;
        return own?.Surface == other?.Surface ? numbers
            : (numbers ?? new(MakingResults.OriginOf(body), ContactShapeRecord.Faces, null, null, null, null, null, null)) with { Surface = FloorRecord.UnknownSurface };
    }

    private static BodyDirection Mirrored(BodyDirection numbers, BodyDirection? mirror) => mirror is null ? numbers : Mirrors.Direction(numbers, mirror);

    // The shape of a mirrored copy has its own key.
    private static Guid Key(BodyRecord owner, BodyRecord shape) => owner.Mirror is { } mirror ? Mirrors.Key(shape.GeometryKey, mirror) : shape.GeometryKey;
}
