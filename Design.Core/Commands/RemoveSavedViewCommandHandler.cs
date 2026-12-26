using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

public sealed class RemoveSavedViewCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveSavedView";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema> { ["savedViewId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = SavedViewResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command) =>
        new Dictionary<string, object?>(StringComparer.Ordinal) { ["savedViewId"] = ((RemoveSavedViewCommand)command).SavedViewId };

    public Command Create(CommandInput input) => new RemoveSavedViewCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        SavedViewId = (Guid)input.Parameters["savedViewId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct) =>
        Task.FromResult(SavedViewResults.Remove((RemoveSavedViewCommand)command, document));
}
