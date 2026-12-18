using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Handlers;
using Engine.Contracts.Schema;
using Engine.Core.Persistence;

namespace Engine.Core.Commands;

// ADR-0254 item 2 (row P13b, TASK-0570): the removal of an intended contact. No body changes.
public sealed class RemoveIntendedContactCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveIntendedContact";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["contactId"] = new("guid", Required: true),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["contactId"] = new("guid"),
        };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
        => new Dictionary<string, object?>(StringComparer.Ordinal) { ["contactId"] = ((RemoveIntendedContactCommand)command).ContactId };

    public Command Create(CommandInput input) => new RemoveIntendedContactCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        ContactId = (Guid)input.Parameters["contactId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var remove = (RemoveIntendedContactCommand)command;
        if (document.IntendedContacts.FirstOrDefault(contact => contact.Id == remove.ContactId) is not { } found)
            return ContactResults.Refused(DiagnosticCodes.ContactNotFound, $"No intended contact with id '{remove.ContactId}' exists in the document.");

        var outputs = new Outputs(new Dictionary<string, object?> { ["contactId"] = found.Id });
        return Task.FromResult(CommandHandlerResult.Success(outputs, removedContacts: [found.Id]));
    }
}
