using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Features;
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
        var list = FeatureList.Of(document);
        if (list.Step(set.TongueId)?.Edited(set) is AddTongueCommand edited)
        {
            var walk = KernelWalk.Of(document);
            walk = walk with { Graph = walk.Graph.With(edited) };
            var (_, code, message) = TongueShape.Of(walk, edited, atEnd: true);
            foreach (var groove in list.Steps.OfType<CutTongueGrooveCommand>().Where(groove => code is null && groove.TongueId == set.TongueId))
                (_, code, message) = GrooveShape.Of(walk, groove, atEnd: true);
            if (code is not null)
                return Task.FromResult(PrimitiveSize.Failure(code, message!));
        }

        return Task.FromResult(PrimitiveSize.Apply(set, document, backend, set.TongueId, "AddTongue", "tongueId", new(DiagnosticCodes.FeatureIdInUse, DiagnosticCodes.TongueNotFound, DiagnosticCodes.FeatureRebuildFailed)));
    }
}
