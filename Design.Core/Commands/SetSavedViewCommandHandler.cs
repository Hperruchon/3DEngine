using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

public sealed class SetSavedViewCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetSavedView";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>(SavedViewResults.Fields) { ["savedViewId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = SavedViewResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command) =>
        new Dictionary<string, object?>(SavedViewResults.Encode(((SetSavedViewCommand)command).View), StringComparer.Ordinal) { ["savedViewId"] = ((SetSavedViewCommand)command).View.Id };

    public Command Create(CommandInput input) => new SetSavedViewCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        View = SavedViewResults.Read(input.Parameters, (Guid)input.Parameters["savedViewId"]!),
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct) =>
        Task.FromResult(SavedViewResults.Set((SetSavedViewCommand)command, document));
}
