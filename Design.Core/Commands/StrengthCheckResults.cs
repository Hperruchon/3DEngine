using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Contracts.Strength;
using Design.Values;

namespace Design.Core.Commands;

// ADR-0814 items 1 and 2 (row B5.6, TASK-1639), ADR-0837 item 1: the rules of the three commands of a question about the strength.
internal static class StrengthCheckResults
{
    // The heaviest load that a question takes, in grams.
    private const string MostGrams = "1000000";

    public static IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["strengthCheckId"] = new("guid") };

    public static CommandHandlerResult Add(AddStrengthCheckCommand add, Document document)
    {
        if (Features.FeatureList.Of(document).Holds(add.CommandId))
            return MechanicsResults.Failure(DiagnosticCodes.StrengthIdInUse, $"The log holds a command with the id '{add.CommandId}', and a check of the strength takes the id of its command.");
        var (check, fault) = Read(document, new(add.CommandId, add.CheckName, add.Kind, add.BodyId, add.OtherBodyId, add.ContentsMass, add.HeldFaces, add.Forces, add.MotionId));
        return check is null ? fault! : MechanicsResults.Success("strengthCheckId", RecordChange.Created(check));
    }

    public static CommandHandlerResult Set(SetStrengthCheckCommand set, Document document)
    {
        if (Find(document, set.StrengthCheckId) is not { } before)
            return NotFound(set.StrengthCheckId);
        var (after, fault) = Read(document, new(before.Id, set.CheckName, set.Kind, set.BodyId, set.OtherBodyId, set.ContentsMass, set.HeldFaces, set.Forces, set.MotionId));
        if (after is null)
            return fault!;
        return after == before
            ? Invalid($"The check '{before.Id}' already has these values, so the command changes nothing")
            : MechanicsResults.Success("strengthCheckId", RecordChange.Changed(after));
    }

    public static CommandHandlerResult Remove(RemoveStrengthCheckCommand remove, Document document)
        => Find(document, remove.StrengthCheckId) is null
            ? NotFound(remove.StrengthCheckId)
            : MechanicsResults.Success("strengthCheckId", RecordChange.Removed<StrengthCheckRecord>(remove.StrengthCheckId));

    public static StrengthCheckRecord? Find(Document document, Guid id) => document.FindRecord(typeof(StrengthCheckRecord), id) as StrengthCheckRecord;

    // The live body that has this identifier from its first step, or null when it left the project.
    public static BodyRecord? BodyOf(Document document, Guid origin) => document.Bodies.FirstOrDefault(body => MakingResults.OriginOf(body) == origin);

    private static (StrengthCheckRecord? Check, CommandHandlerResult? Fault) Read(Document document, StrengthCheckRecord given)
    {
        var (id, name, kind, bodyId, otherBodyId, contentsMass, _, _, _) = given;
        if (BodyNames.Refusal(name) is { } text)
            return (null, Invalid(text));
        if (kind == StrengthCheckRecord.Whole)
            return Whole(document, given);
        if (kind != StrengthCheckRecord.Catch)
            return (null, Invalid($"The kind '{kind}' is not known. The kind of a check is '{StrengthCheckRecord.Catch}' or '{StrengthCheckRecord.Whole}'"));
        if (given is not { HeldFaces: null, Forces: null, MotionId: null })
            return (null, Invalid("The check of a catch takes no held faces, no forces and no motion"));
        if (otherBodyId is not { } boxId)
            return (null, Invalid("The check of a catch needs the box of the lid. Give 'otherBodyId'"));
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == bodyId) is not { } lid)
            return (null, NoBody(bodyId));
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == boxId) is not { } box)
            return (null, NoBody(boxId));
        if (bodyId == boxId)
            return (null, Invalid("The lid and the box are the same body"));
        if (contentsMass is not null && (DecimalText.Read(contentsMass) is not { } mass || Number("0").IsAbove(mass) || mass.IsAbove(Number(MostGrams))))
            return (null, Invalid($"The mass on the lid is a decimal number of grams from 0 to {MostGrams}"));
        return (new(id, name, kind, MakingResults.OriginOf(lid), MakingResults.OriginOf(box), contentsMass), null);
    }

    private static (StrengthCheckRecord? Check, CommandHandlerResult? Fault) Whole(Document document, StrengthCheckRecord given)
    {
        if (given is not { OtherBodyId: null, ContentsMass: null })
            return (null, Invalid("The check of a whole part has no other body and no contents. Give the forces in 'forces'"));
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == given.BodyId) is not { } part)
            return (null, NoBody(given.BodyId));
        if (given.MotionId is { } motion && document.FindRecord(typeof(MotionRecord), motion) is null)
            return (null, Invalid($"The project has no motion with the id '{motion}'"));
        var (faces, fault) = StrengthFaces.Read(given.HeldFaces, given.Forces, given.MotionId is not null);
        return faces is null ? (null, Invalid(fault!)) : (given with { BodyId = MakingResults.OriginOf(part), HeldFaces = faces.HeldText, Forces = faces.ForcesText }, null);
    }

    private static DecimalText Number(string text) => DecimalText.Read(text)!;

    private static CommandHandlerResult NoBody(Guid id) => Invalid($"The project has no live body with the id '{id}'");

    private static CommandHandlerResult NotFound(Guid id) => MechanicsResults.Failure(DiagnosticCodes.StrengthNotFound, $"The project has no check of the strength with the id '{id}'.");

    private static CommandHandlerResult Invalid(string message) => MechanicsResults.Failure(DiagnosticCodes.StrengthInvalid, message.TrimEnd('.') + " (ADR-0814 item 2).");
}
