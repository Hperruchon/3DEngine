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
        if (Reader(document, list, target, Lost(document, walk, old, hollow, before, solid)) is { } reader)
            return Failure(DiagnosticCodes.FeatureNotRemovable, $"{reader} names a face that the new state of the HollowBody '{target}' takes out, opens, closes or puts on the other side of the wall. Change or remove that reader first. A plane stays with its body, so keep the state that it reads.");

        var result = Rebuilt();
        return Task.FromResult(result.Error is null && shape.SharpCorner(hollow.Thickness) is { } sharp ? result with { Diagnostics = [.. result.Diagnostics, sharp] } : result);

        CommandHandlerResult Rebuilt() => PrimitiveSize.Apply(set, document, backend, target, "HollowBody", "hollowId", PrimitiveSize.Feature);
    }

    // ADR-0314 items 3 and 4: the first later step, record, plane or sketch that reads a lost face, or null. The second value of the question is true
    // for an edge. A plane or a reference of a sketch reads the steps before it only, so one from before the hollow does not count. The cut of a lid names an axis of the box and reads "keep" itself, so it follows.
    private static string? Reader(Document document, FeatureList list, Guid target, Func<FaceTag, bool, bool> lost)
    {
        bool Reads(DatumReference face) => lost(new FaceTag(face.FeatureId, face.Element, face.ItemId), false);
        if (list.Steps.FirstOrDefault(step => list.Order(step.CommandId) > list.Order(target)
                && list.Step(step.CommandId) is { } later && later.NamedFaces.Any(face => lost(face, later.OnEdges))) is { } reader)
            return $"The {reader.Name} '{reader.CommandId}'";
        if (document.Datums.FirstOrDefault(datum => list.Order(datum.Id) > list.Order(target) && Reads(datum.Reference)) is { } plane)
            return $"The plane '{plane.Id}'";
        if (document.Sketches.FirstOrDefault(sketch => sketch.References.Any(reference => list.Order(reference.Id) > list.Order(target) && Reads(reference.Target))) is { } drawn)
            return $"The sketch '{drawn.Id}'";
        return FaceReaders.Record(document, Reads);
    }

    // The faces that a reader cannot keep. With a new "keep", each face of the body and of the hollow goes to the other side of the wall. A side that
    // opens or closes keeps its name, but the face goes to the rim or comes back from it. And a face can leave: a name that is no face of the step now
    // does not count, and when the present hollow cannot be made, each face of the body or of the hollow can be such a face.
    private static Func<FaceTag, bool, bool> Lost(Document document, KernelWalk walk, HollowBodyCommand old, HollowBodyCommand hollow, KernelSolid before, KernelSolid after)
    {
        var made = KernelProjection.Tags(after);
        var now = HollowShape.Of(old, walk).Shape?.Solid(document.DocumentId, old) is { } present ? KernelProjection.Tags(present) : null;
        var body = KernelProjection.Tags(before);
        HashSet<Guid> features = [old.CommandId, .. body.Select(tag => tag.Feature)];
        var turned = HollowShape.Opened(hollow, walk).ToHashSet(StringComparer.Ordinal);
        turned.SymmetricExceptWith(HollowShape.Opened(old, walk));
        return (tag, edge) => features.Contains(tag.Feature) && (hollow.Keep != old.Keep
            || (!edge && (turned.Contains(tag.Element) || (!made.Contains(tag) && (now?.Contains(tag) ?? (tag.Feature == old.CommandId || body.Contains(tag)))))));
    }

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}
