using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Requirements;
using Design.Contracts.Sketch;

namespace Design.Core.Commands;

// ADR-0609 item 4 (row B3.5, TASK-1214): the records that name a face. A command that takes a face away asks here first, because a record whose
// face is gone has no fault that a person sees.
internal static class FaceReaders
{
    // The first joint, screw, piece of hardware, fixing (it names the wall of each of its holes), fit or requirement that names such a face, for a message, or null.
    public static string? Record(Document document, Func<DatumReference, bool> gone) => Record(document, (_, face) => gone(face));

    // The same with the body of the record: a joint, a screw and a piece of hardware name it, and a fit and a requirement name the face alone.
    public static string? Record(Document document, Func<Guid?, DatumReference, bool> gone)
    {
        bool Reads(params DatumReference?[] faces) => On(null, faces);
        bool On(Guid? body, params DatumReference?[] faces) => faces.Any(face => face is not null && gone(body, face));
        if (document.Joints.FirstOrDefault(joint => On(joint.ParentBodyId, joint.Parent.Face) || On(joint.ChildBodyId, joint.Child.Face)) is { } joint)
            return $"The joint '{joint.Id}'";
        if (document.Screws.FirstOrDefault(screw => On(screw.BodyId, screw.Hole, screw.Seat)) is { } screw)
            return $"The screw '{screw.Id}'";
        if (((IDocumentView)document).Records<HardwareRecord>().FirstOrDefault(piece => On(piece.BodyId, piece.Hole, piece.Seat)) is { } hardware)
            return $"The hardware '{hardware.Id}'";
        if (((IDocumentView)document).Records<FasteningRecord>().FirstOrDefault(one => Reads([.. one.CutIds.Select(cut => new DatumReference(cut, HoleTool.Wall, null))])) is { } fastening)
            return $"The fixing '{fastening.Id}'";
        if (FitResults.All(document).FirstOrDefault(fit => Reads(fit.FaceA, fit.FaceB, fit.OppositeA, fit.OppositeB)) is { } fit)
            return $"The fit '{fit.Id}'";
        return document.Requirements.FirstOrDefault(item => item.References.Any(reference
            => reference.Kind == RequirementReference.Face && Reads(new DatumReference(reference.Id, reference.Element ?? "", reference.ItemId)))) is { } requirement
            ? $"The requirement '{requirement.Id}'"
            : null;
    }
}
