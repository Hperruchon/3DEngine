using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0315 item 1 (row B5.12, TASK-0693): the command of the change of a tongue. A size that the tongue or one of its grooves refuses changes nothing.
public sealed class SetTongueCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetTongue";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["tongueId"] = new("guid", Required: true),
        ["thickness"] = new("number", Required: true, Unit: UnitKinds.Length),
        ["height"] = new("number", Required: true, Unit: UnitKinds.Length),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["tongueId"] = new("guid") };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (SetTongueCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal) { ["tongueId"] = typed.TongueId, ["thickness"] = typed.Thickness, ["height"] = typed.Height };
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => new SetTongueCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        TongueId = (Guid)input.Parameters["tongueId"]!,
        Thickness = (double)input.Parameters["thickness"]!,
        Height = (double)input.Parameters["height"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var set = (SetTongueCommand)command;
        var (code, message, unjudged) = TongueShape.Resized(document, set);
        if (code is not null)
            return Task.FromResult(PrimitiveSize.Failure(code, message!));

        var result = PrimitiveSize.Apply(set, document, backend, set.TongueId, "AddTongue", "tongueId", new(DiagnosticCodes.FeatureIdInUse, DiagnosticCodes.TongueNotFound, DiagnosticCodes.FeatureRebuildFailed));
        // The size is stored, and the answer says which later steps the check did not follow.
        return Task.FromResult(result.Error is not null || unjudged.Count == 0 ? result : result with
        {
            Diagnostics = [.. result.Diagnostics, new Diagnostic(
                Severity.Warning, DiagnosticCodes.TongueNotJudged,
                $"The wall of the tongue is not judged after {string.Join(" and ", unjudged.Select(step => $"{step.GetType().Name[..^"Command".Length]} '{step.CommandId}'").Distinct())}: the check cannot follow the part through that step.")],
        });
    }
}
