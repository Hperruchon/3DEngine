using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core.Features;
using Design.Core.Persistence;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.Commands;

// ADR-0314 (row B4.4, TASK-0690): the command of the change of a hollow. The new values obey the law of HollowBody on the body before the step, so a
// wall that cannot be is refused and the step keeps its wall. Then the step and the steps after it run again (PrimitiveSize).
public sealed class SetHollowCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetHollow";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["hollowId"] = new("guid", Required: true),
            ["thickness"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["openFaces"] = new("string", Required: true),
            ["keep"] = new("string", Required: true),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["hollowId"] = new("guid") };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (SetHollowCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["hollowId"] = typed.HollowId,
            ["thickness"] = typed.Thickness,
            ["openFaces"] = typed.OpenFaces,
            ["keep"] = typed.Keep,
        };
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => new SetHollowCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        HollowId = (Guid)input.Parameters["hollowId"]!,
        Thickness = (double)input.Parameters["thickness"]!,
        OpenFaces = (string)input.Parameters["openFaces"]!,
        Keep = (string)input.Parameters["keep"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var set = (SetHollowCommand)command;
        var target = set.HollowId;
        var list = FeatureList.Of(document);

        // An identifier that is not a hollow in effect goes to the refusal of Apply.
        if (list.Step(target)?.Hollow is not { } old || ShapeStepList.Of(list.Step(target)!.Edited(set))?.Hollow is not { } hollow)
            return Task.FromResult(Rebuilt());

        var walk = KernelWalk.Of(document);
        var (before, reason) = KernelProjection.Solid(walk, hollow.BodyId);
        if (before is null)
            return Failure(DiagnosticCodes.GeomFacesFailed, $"The owned kernel cannot build the body before the HollowBody '{target}', so repair the earlier step first: {reason}");
        var (shape, code, message) = HollowShape.Of(hollow, walk);
        if (shape is null)
            return Failure(code!, message!);
        if (shape.Solid(document.DocumentId, hollow) is not { } solid)
            return Failure(DiagnosticCodes.HollowInvalid, $"The hollow leaves nothing of the body '{hollow.BodyId}'.");
        if (shape.Calls(backend) is { Item1: null, Item2: var missing })
            return Failure(DiagnosticCodes.GeomCapMissing, $"Cannot change a hollow: {missing}.");
        if (hollow.Keep != old.Keep && Turned(document, list, target, before) is { } turned)
            return Failure(DiagnosticCodes.FeatureNotRemovable, $"{turned} names a face that goes to the other side of the wall when 'keep' of the HollowBody '{target}' changes. Change it or remove it first.");
        if (FaceReaders.Record(document, Gone(document, walk, old, before, solid)) is { } reader)
            return Failure(DiagnosticCodes.FeatureNotRemovable, $"{reader} names a face that the new state of the HollowBody '{target}' takes out. Change it or remove it first.");

        var result = Rebuilt();
        return Task.FromResult(result.Error is null && shape.SharpCorner(hollow.Thickness) is { } sharp ? result with { Diagnostics = [.. result.Diagnostics, sharp] } : result);

        CommandHandlerResult Rebuilt() => PrimitiveSize.Apply(set, document, backend, target, "HollowBody", "hollowId", PrimitiveSize.Feature);
    }

    // ADR-0314 item 3: with a new "keep" the same names are on the other side of the wall. The first later step or record that names one of them, or
    // null. The cut of a lid names an axis of the box and reads "keep" itself, so it follows.
    private static string? Turned(Document document, FeatureList list, Guid target, KernelSolid before)
    {
        HashSet<Guid> features = [target, .. KernelProjection.Tags(before).Select(tag => tag.Feature)];
        return list.Steps.FirstOrDefault(step => list.Order(step.CommandId) > list.Order(target)
                && list.Step(step.CommandId) is { LidCut: null } later && later.Names.Any(features.Contains)) is { } reader
            ? $"The {reader.Name} '{reader.CommandId}'"
            : FaceReaders.Record(document, face => features.Contains(face.FeatureId));
    }

    // ADR-0314 item 4: a record that names a face that leaves would point at nothing. A name that is no face of the step now does not count. When the
    // present hollow cannot be made, each face of the body or of the hollow can be such a face.
    private static Func<DatumReference, bool> Gone(Document document, KernelWalk walk, HollowBodyCommand old, KernelSolid before, KernelSolid after)
    {
        var made = KernelProjection.Tags(after);
        var now = HollowShape.Of(old, walk).Shape?.Solid(document.DocumentId, old) is { } present ? KernelProjection.Tags(present) : null;
        var body = KernelProjection.Tags(before);
        return face =>
        {
            var tag = new FaceTag(face.FeatureId, face.Element, face.ItemId);
            return !made.Contains(tag) && (now?.Contains(tag) ?? (tag.Feature == old.CommandId || body.Contains(tag)));
        };
    }

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}
