using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0197 item 2 (phase P14, TASK-0494): the command of the role, in the form of SetBodyVisibilityCommandHandler. The order of
// the checks: the role, the body. The record stores null for the role print, so a body set back to print has the record of a body
// that never had a role. A role that the body has already is applied, as a visibility is.
public sealed class SetBodyRoleCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetBodyRole";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
            ["role"] = new("string", Required: true),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid"),
        };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var role = (SetBodyRoleCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["bodyId"] = role.BodyId,
            ["role"] = role.Role,
        };
    }

    public Command Create(CommandInput input) => new SetBodyRoleCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        Role = (string)input.Parameters["role"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var set = (SetBodyRoleCommand)command;
        if (!BodyRecord.Roles.Contains(set.Role))
            return Failure(DiagnosticCodes.ValBodyRoleInvalid, $"The role '{set.Role}' is not a role of a body: print, context, excluded or bought (ADR-0197 item 1, ADR-0876 item 5).");
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == set.BodyId) is not { } body)
            return Failure(DiagnosticCodes.GeomBodyNotFound, $"No body with id '{set.BodyId}' exists in the Document.");

        var outputs = new Outputs(new Dictionary<string, object?> { ["bodyId"] = set.BodyId });
        return Task.FromResult(CommandHandlerResult.Success(
            outputs,
            changedBodies: [body with { Role = set.Role == BodyRecord.Print ? null : set.Role }]));
    }

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}
