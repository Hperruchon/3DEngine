using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Look;
using Design.Contracts.Schema;
using Design.Core.Data;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0874 item 2 (row B18.1, TASK-1734): the command that gives the colour and the texture of a body.
public sealed class SetBodyLookCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetBodyLook";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
            ["colour"] = new("string"),
            ["texture"] = new("string"),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs => MakingResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (SetBodyLookCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["bodyId"] = typed.BodyId,
            ["colour"] = typed.Colour,
            ["texture"] = typed.Texture,
        };
    }

    public Command Create(CommandInput input) => new SetBodyLookCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        Colour = input.Parameters.GetValueOrDefault("colour") as string,
        Texture = input.Parameters.GetValueOrDefault("texture") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((SetBodyLookCommand)command, document));

    private static CommandHandlerResult Result(SetBodyLookCommand set, Document document)
    {
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == set.BodyId) is not { } body)
            return DataSheetResults.Failure(DiagnosticCodes.GeomBodyNotFound, $"No live body has the id '{set.BodyId}'.");
        var (typed, texture) = (DataValues.Known(set.Colour), DataValues.Known(set.Texture));
        var colour = typed is null ? null : LookResults.Colour(typed);
        if (typed is not null && colour is null)
            return DataSheetResults.Failure(DiagnosticCodes.LookInvalid, $"The colour '{typed}' is not '#' and six hexadecimal digits, such as #4f7fe8.");
        if (texture is not null && !LookRecord.Textures.Contains(texture))
            return DataSheetResults.Failure(DiagnosticCodes.LookInvalid, $"The texture '{texture}' is not one of: {string.Join(", ", LookRecord.Textures)}.");

        var before = LookResults.Find(document, body);
        var origin = MakingResults.OriginOf(body);
        var after = colour is null && texture is null ? null : new LookRecord(origin, colour, texture);
        // The same look again is applied and changes nothing: one group gives a look to parts of which one has it already.
        return CommandHandlerResult.Success(new Outputs(new Dictionary<string, object?> { ["bodyId"] = set.BodyId }), changes:
            before == after ? [] : [after is null ? RecordChange.Removed<LookRecord>(origin) : before is null ? RecordChange.Created(after) : RecordChange.Changed(after)]);
    }
}
