using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0265 items 1 and 2 (phase P20b, TASK-0581): the command that makes an instance independent. The new body takes the
// geometry key that the instance has at this step, which is the key of the shape of its source now, so the handler changes no
// solid of the backend and needs no capability. The owned kernel builds the same shape from the steps in effect before this
// step (item 2). The order of the checks: the body, then the instance, then its source.
public sealed class MakeIndependentCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "MakeIndependent";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
        => new Dictionary<string, object?>(StringComparer.Ordinal) { ["bodyId"] = ((MakeIndependentCommand)command).BodyId };

    public Command Create(CommandInput input) => new MakeIndependentCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var make = (MakeIndependentCommand)command;
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == make.BodyId) is not { } instance)
            return Failure(DiagnosticCodes.GeomBodyNotFound, $"No live body has the id '{make.BodyId}'. MakeIndependent names a live instance (ADR-0265 item 1).");
        if (instance.Source is null)
            return Failure(DiagnosticCodes.InstanceExpected, $"The body '{make.BodyId}' is not an instance, so it has a shape of its own already (ADR-0265 item 1).");
        if (instance.OwnFault() is { } fault)
            return Failure(fault.Code == DiagnosticCodes.InstanceSourceGone ? DiagnosticCodes.InstanceSourceGone : DiagnosticCodes.GeomBodyFaulted,
                $"The instance '{make.BodyId}' has the fault {fault.Code}, so it has no shape to keep (ADR-0265 item 1).");

        var handle = new BodyHandle(make.CommandId);
        var outputs = new Outputs(new Dictionary<string, object?> { ["bodyId"] = handle.Id });
        return Task.FromResult(CommandHandlerResult.Success(
            outputs,
            createdBodies: [new BodyRecord(handle, "Solid", instance.Name, instance.Visible, Role: instance.Role, Geometry: instance.GeometryKey, Placement: instance.Placement)],
            consumedBodies: [instance.Handle]));
    }

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}
