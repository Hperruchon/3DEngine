using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.HistoryKinds;
using Design.Core.Persistence;

namespace Design.Tests.History;

// A kind of record that exists only in the tests (P0.287, TASK-0657): its record, its description and its command, in this one file.
// RecordKindsTests adds it with one line in the list of the kinds.
internal sealed record NoteRecord(Guid Id, string Text) : IDesignRecord;

internal sealed class NoteKind : RecordKind<NoteRecord>
{
    public override string Name => "note";

    public override string Decisions => "ADR-0297";

    protected override Dictionary<string, object?> CreatedFields(NoteRecord note) => new() { ["noteId"] = note.Id, ["text"] = note.Text };
}

// Adds a note, or changes the note NoteId, or removes it when Text is null.
internal sealed record NoteCommand : Command
{
    public override string Name => "Note";

    public override int SchemaVersion => 1;

    public Guid? NoteId { get; init; }

    public string? Text { get; init; }
}

internal sealed class NoteHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "Note";

    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["noteId"] = new("guid", Required: false),
        ["text"] = new("string", Required: false),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, object?> Encode(Command command)
        => new Dictionary<string, object?> { ["noteId"] = ((NoteCommand)command).NoteId, ["text"] = ((NoteCommand)command).Text };

    public Command Create(CommandInput input) => new NoteCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        NoteId = (Guid?)input.Parameters.GetValueOrDefault("noteId"),
        Text = (string?)input.Parameters.GetValueOrDefault("text"),
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var note = (NoteCommand)command;
        var change = (note.NoteId, note.Text) switch
        {
            (null, { } text) => RecordChange.Created(new NoteRecord(note.CommandId, text)),
            ({ } id, { } text) => RecordChange.Changed(new NoteRecord(id, text)),
            ({ } id, null) => RecordChange.Removed<NoteRecord>(id),
            _ => throw new ArgumentException("A note needs a text or an identifier."),
        };
        return Task.FromResult(CommandHandlerResult.Success(Design.Contracts.Outputs.Empty, changes: [change]));
    }
}
