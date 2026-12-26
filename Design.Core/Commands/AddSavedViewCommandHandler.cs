using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

public sealed class AddSavedViewCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddSavedView";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = SavedViewResults.Fields;

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = SavedViewResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command) =>
        SavedViewResults.Encode(((AddSavedViewCommand)command).View);

    public Command Create(CommandInput input) => new AddSavedViewCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        View = SavedViewResults.Read(input.Parameters, input.CommandId),
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct) =>
        Task.FromResult(SavedViewResults.Add((AddSavedViewCommand)command, document));
}
