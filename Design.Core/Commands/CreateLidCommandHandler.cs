using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Features;
using Design.Core.Persistence;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0616 item 4 (row B5.2, TASK-1225): the command that makes the lid of a CutForLid, in its closed place in the box. The sizes are those of the
// cut, so the lid follows the box.
public sealed class CreateLidCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "CreateLid";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["cutId"] = new("guid", Required: true),
        ["bodyName"] = new("string", Required: false),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["bodyId"] = new("guid") };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (CreateLidCommand)command;
        var fields = new Dictionary<string, object?>(StringComparer.Ordinal) { ["cutId"] = typed.CutId };
        if (typed.BodyName is { } name)
            fields["bodyName"] = name;
        return fields;
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => new CreateLidCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        CutId = (Guid)input.Parameters["cutId"]!,
        BodyName = input.Parameters.GetValueOrDefault("bodyName") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var lid = (CreateLidCommand)command;
        var list = FeatureList.Of(document);
        if (list.Holds(lid.CommandId))
            return Failure(DiagnosticCodes.FeatureIdInUse, $"The identifier '{lid.CommandId}' is that of a feature of the Document.");
        var name = string.IsNullOrWhiteSpace(lid.BodyName) ? null : lid.BodyName;
        if (name is not null && BodyNames.Refusal(name) is { } refusal)
            return Failure(DiagnosticCodes.ValBodyNameInvalid, refusal);
        if (list.Step(lid.CutId)?.LidCut is not { } cut)
            return Failure(DiagnosticCodes.LidNotFound, $"No CutForLid in effect has the id '{lid.CutId}'.");

        // Item 5: the lid is made in the frame of the cut, so the box must still be there.
        if (LidShape.BoxOf(list, lid.CutId, int.MaxValue) is not { } end || document.Bodies.FirstOrDefault(body => body.Handle.Id == end) is not { } box)
            return Failure(DiagnosticCodes.LidNotFound, $"The body of the CutForLid '{lid.CutId}' was moved, joined or removed after the cut, so its lid has no place. Make the lid before that step.");
        if (box.OwnFault() is { } broken)
            return Failure(DiagnosticCodes.GeomBodyFaulted, $"The body '{end}' has the fault {broken.Code}, so its solid comes from an earlier state and its lid cannot be made.");

        var (shape, code, message) = LidShape.Of(cut, KernelWalk.Of(document).Graph);
        if (shape is null)
            return Failure(code!, message!);
        var (calls, missing) = shape.PlateCalls(backend);
        if (calls is null)
            return Failure(DiagnosticCodes.GeomCapMissing, $"Cannot make the lid: {missing}.");
        var handle = new BodyHandle(lid.CommandId);
        try
        {
            calls(handle.Id);
        }
        catch (Exception ex)
        {
            // The inputs and the capabilities are checked above, so a throw here is a fault of the backend.
            return Failure(DiagnosticCodes.GeomNativeOp, $"Geometry backend failed to make the lid: {ex.Message}");
        }

        return Task.FromResult(CommandHandlerResult.Success(
            new Outputs(new Dictionary<string, object?> { ["bodyId"] = handle.Id }),
            createdBodies: [new BodyRecord(handle, "Solid", name, Placement: box.Placement)]));
    }

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}
