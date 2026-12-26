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

// ADR-0606 item 11 (row B6.3, TASK-1219): the command of the change of a row of ribs. The new values obey the law of the first apply, on the solid
// before the step, so a row that cannot be is refused and the step keeps its row. Then the step and the steps after it run again (PrimitiveSize).
public sealed class SetRepeatCommandHandler : ICommandHandler, ICommandEncoder
{
    private static readonly PrimitiveSize.Codes Codes = new(DiagnosticCodes.RepeatIdInUse, DiagnosticCodes.RepeatNotFound, DiagnosticCodes.FeatureRebuildFailed);

    public string CommandName => "SetRepeat";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["repeatId"] = new("guid", Required: true),
            ["shape"] = new("string", Required: true),
            ["section"] = new("string"),
            ["width"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["height"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["directionX"] = new("number", Required: true, Unit: UnitKinds.Direction),
            ["directionY"] = new("number", Required: true, Unit: UnitKinds.Direction),
            ["directionZ"] = new("number", Required: true, Unit: UnitKinds.Direction),
            ["mode"] = new("string"),
            ["pitch"] = new("number", Unit: UnitKinds.Length),
            ["count"] = new("integer", Unit: UnitKinds.Count),
            ["margin"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["marginLow"] = new("number", Unit: UnitKinds.Length),
            ["marginHigh"] = new("number", Unit: UnitKinds.Length),
            ["clearance"] = new("number", Unit: UnitKinds.Length),
            ["pitch2"] = new("number", Unit: UnitKinds.Length),
            ["count2"] = new("integer", Unit: UnitKinds.Count),
            ["skip"] = new("string"),
        };

    // The row that the engine made, as RepeatShape gives it.
    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["repeatId"] = new("guid"),
            ["copies"] = new("integer", Unit: UnitKinds.Count),
            ["pitch"] = new("number", Unit: UnitKinds.Length),
            ["space"] = new("number", Unit: UnitKinds.Length),
            ["along"] = new("integer", Unit: UnitKinds.Count),
            ["across"] = new("integer", Unit: UnitKinds.Count),
            ["pitch2"] = new("number", Unit: UnitKinds.Length),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (SetRepeatCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["repeatId"] = typed.RepeatId,
            ["shape"] = typed.Shape,
            ["section"] = typed.Section,
            ["width"] = typed.Width,
            ["height"] = typed.Height,
            ["directionX"] = typed.DirectionX,
            ["directionY"] = typed.DirectionY,
            ["directionZ"] = typed.DirectionZ,
            ["mode"] = typed.Mode,
            ["pitch"] = typed.Pitch,
            ["count"] = typed.Count,
            ["margin"] = typed.Margin,
            ["marginLow"] = typed.MarginLow,
            ["marginHigh"] = typed.MarginHigh,
            ["clearance"] = typed.Clearance,
            ["pitch2"] = typed.Pitch2,
            ["count2"] = typed.Count2,
            ["skip"] = typed.Skip,
        };
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => new SetRepeatCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        RepeatId = (Guid)input.Parameters["repeatId"]!,
        Shape = (string)input.Parameters["shape"]!,
        Section = input.Parameters.GetValueOrDefault("section") as string,
        Width = (double)input.Parameters["width"]!,
        Height = (double)input.Parameters["height"]!,
        DirectionX = (double)input.Parameters["directionX"]!,
        DirectionY = (double)input.Parameters["directionY"]!,
        DirectionZ = (double)input.Parameters["directionZ"]!,
        Mode = input.Parameters.GetValueOrDefault("mode") as string,
        Pitch = input.Parameters.GetValueOrDefault("pitch") as double?,
        Count = input.Parameters.GetValueOrDefault("count") as long?,
        Margin = (double)input.Parameters["margin"]!,
        MarginLow = input.Parameters.GetValueOrDefault("marginLow") as double?,
        MarginHigh = input.Parameters.GetValueOrDefault("marginHigh") as double?,
        Clearance = input.Parameters.GetValueOrDefault("clearance") as double?,
        Pitch2 = input.Parameters.GetValueOrDefault("pitch2") as double?,
        Count2 = input.Parameters.GetValueOrDefault("count2") as long?,
        Skip = input.Parameters.GetValueOrDefault("skip") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var set = (SetRepeatCommand)command;
        var target = set.RepeatId;

        // An identifier that is not a row in effect goes to the refusal of Apply.
        if (ShapeStepList.Of(FeatureList.Of(document).Step(target)?.Edited(set))?.Row is not { } repeat)
            return Task.FromResult(Rebuilt());

        if (RaisedRibs.ValueFault(repeat) is { } wrong)
            return Failure(DiagnosticCodes.RepeatValueInvalid, wrong);
        var walk = KernelWalk.Of(document);
        var (before, reason) = KernelProjection.Solid(walk, repeat.BodyId);
        if (before is null)
            return Failure(DiagnosticCodes.GeomFacesFailed, $"The owned kernel cannot build the body before the RepeatShape '{target}', so repair the earlier step first: {reason}");
        var (ribs, solid, code, message) = RaisedRibs.Made(repeat, before, walk);
        if (ribs is null)
            return Failure(code!, message!);
        if (backend.TryGet<ISolidMeshOps>() is null || backend.TryGet<IBooleanOps>() is null)
            return Failure(DiagnosticCodes.GeomCapMissing, "Active backend does not implement ISolidMeshOps and IBooleanOps; cannot change the row.");
        if (FaceReaders.Record(document, Gone(document, walk, target, before, solid!)) is { } reader)
            return Failure(DiagnosticCodes.FeatureNotRemovable, $"{reader} names a face that the new row of the RepeatShape '{target}' takes out. Change it or remove it first.");

        var result = Rebuilt();
        return Task.FromResult(result.Error is not null ? result : result with
        {
            Outputs = new Outputs(new Dictionary<string, object?>
            {
                ["repeatId"] = target,
                ["copies"] = (long)ribs.Copies.Count,
                ["pitch"] = ribs.Row.Pitch?.ToDouble(),
                ["space"] = ribs.Row.Space?.ToDouble(),
                ["along"] = ribs.Second is null ? null : (long)ribs.Row.Copies,
                ["across"] = (long?)ribs.Second?.Copies,
                ["pitch2"] = ribs.Second?.Pitch?.ToDouble(),
            }),
        });

        CommandHandlerResult Rebuilt() => PrimitiveSize.Apply(set, document, backend, target, "RepeatShape", "repeatId", Codes);
    }

    // ADR-0606 item 11: a record that names the face of a rib that leaves, or a face of the body that the new ribs cover, would point at nothing. A
    // name that is no face of the step now does not count. When the present row breaks a law of item 8, each face of the body or of the row can be such a face.
    private static Func<DatumReference, bool> Gone(Document document, KernelWalk walk, Guid target, KernelSolid before, KernelSolid after)
    {
        var made = KernelProjection.Tags(after);
        var now = new Lazy<IReadOnlySet<FaceTag>?>(() => FeatureList.Of(document).Step(target)?.Row is { } old && RaisedRibs.Made(old, before, walk).Result is { } solid
            ? KernelProjection.Tags(solid)
            : null);
        var body = new Lazy<IReadOnlySet<FaceTag>>(() => KernelProjection.Tags(before));
        return face =>
        {
            var tag = new FaceTag(face.FeatureId, face.Element, face.ItemId);
            return !made.Contains(tag) && (now.Value is { } present ? present.Contains(tag) : tag.Feature == target || body.Value.Contains(tag));
        };
    }

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}
