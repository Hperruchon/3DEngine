using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Handlers;
using Engine.Contracts.Schema;
using Engine.Core.Persistence;

namespace Engine.Core.Commands;

// ADR-0255 item 2 (row P19, TASK-0571): the removal of a screw. No body changes.
public sealed class RemoveScrewCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveScrew";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["screwId"] = new("guid", Required: true),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["screwId"] = new("guid"),
        };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
        => new Dictionary<string, object?>(StringComparer.Ordinal) { ["screwId"] = ((RemoveScrewCommand)command).ScrewId };

    public Command Create(CommandInput input) => new RemoveScrewCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        ScrewId = (Guid)input.Parameters["screwId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var remove = (RemoveScrewCommand)command;
        if (document.Screws.FirstOrDefault(screw => screw.Id == remove.ScrewId) is not { } found)
            return AddScrewCommandHandler.Refused(DiagnosticCodes.ScrewNotFound, $"No screw with id '{remove.ScrewId}' exists in the document.");

        var outputs = new Outputs(new Dictionary<string, object?> { ["screwId"] = found.Id });
        return Task.FromResult(CommandHandlerResult.Success(outputs, removedScrews: [found.Id]));
    }
}
