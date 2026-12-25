using Design.Contracts;
using Design.Contracts.Requirements;
using Design.Contracts.Sketch;

namespace Design.Core.Commands;

// ADR-0609 item 4 (row B3.5, TASK-1214): the records that name a face. A command that takes a face away asks here first, because a record whose
// face is gone has no fault that a person sees.
internal static class FaceReaders
{
    // The first joint, screw, fit or requirement that names such a face, for a message, or null.
    public static string? Record(Document document, Func<DatumReference, bool> gone)
    {
        bool Reads(params DatumReference?[] faces) => faces.Any(face => face is not null && gone(face));
        if (document.Joints.FirstOrDefault(joint => Reads(joint.Parent.Face, joint.Child.Face)) is { } joint)
            return $"The joint '{joint.Id}'";
        if (document.Screws.FirstOrDefault(screw => Reads(screw.Hole, screw.Seat)) is { } screw)
            return $"The screw '{screw.Id}'";
        if (FitResults.All(document).FirstOrDefault(fit => Reads(fit.FaceA, fit.FaceB, fit.OppositeA, fit.OppositeB)) is { } fit)
            return $"The fit '{fit.Id}'";
        return document.Requirements.FirstOrDefault(item => item.References.Any(reference
            => reference.Kind == RequirementReference.Face && Reads(new DatumReference(reference.Id, reference.Element ?? "", reference.ItemId)))) is { } requirement
            ? $"The requirement '{requirement.Id}'"
            : null;
    }
}
