using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Making;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0610 item 2 (row B7.1, TASK-1216): the command that gives the process of a body and its direction down.
public sealed class SetBodyProcessCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetBodyProcess";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
            ["processId"] = new("guid"),
            ["downX"] = new("number", Unit: UnitKinds.Direction),
            ["downY"] = new("number", Unit: UnitKinds.Direction),
            ["downZ"] = new("number", Unit: UnitKinds.Direction),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs => MakingResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (SetBodyProcessCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["bodyId"] = typed.BodyId,
            ["processId"] = typed.ProcessId,
            ["downX"] = typed.DownX,
            ["downY"] = typed.DownY,
            ["downZ"] = typed.DownZ,
        };
    }

    public Command Create(CommandInput input) => new SetBodyProcessCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        ProcessId = input.Parameters.GetValueOrDefault("processId") as Guid?,
        DownX = input.Parameters.GetValueOrDefault("downX") as double?,
        DownY = input.Parameters.GetValueOrDefault("downY") as double?,
        DownZ = input.Parameters.GetValueOrDefault("downZ") as double?,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((SetBodyProcessCommand)command, document));

    private static CommandHandlerResult Result(SetBodyProcessCommand set, Document document)
    {
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == set.BodyId) is not { } body)
            return DataSheetResults.Failure(DiagnosticCodes.MakingBodyNotFound, $"No live body has the id '{set.BodyId}'.");
        if (set.ProcessId is { } chosen)
        {
            if (DataSheetResults.Find(document, chosen) is not { } sheet)
                return DataSheetResults.NotFound(chosen);
            if (sheet.Family != DataSheetRecord.Process)
                return DataSheetResults.Failure(DiagnosticCodes.DataSheetInvalid, $"The data sheet '{chosen}' has the family '{sheet.Family}', and a process has the family '{DataSheetRecord.Process}'.");
        }

        BodyDirection? down = null;
        if (set.DownX is not null || set.DownY is not null || set.DownZ is not null)
        {
            if (set is not { DownX: { } x, DownY: { } y, DownZ: { } z })
                return DataSheetResults.Failure(DiagnosticCodes.MakingDownInvalid, "The direction down has three numbers, or none. One is absent.");
            // The square of the length is finite and above 0, so each later calculation can divide by the length.
            if (!double.IsFinite((x * x) + (y * y) + (z * z)) || (x * x) + (y * y) + (z * z) <= 0)
                return DataSheetResults.Failure(DiagnosticCodes.MakingDownInvalid, "The direction down has a length of 0, or a length that is not finite. For the lower face of the shape, use 0, 0 and -1.");
            down = new BodyDirection(x, y, z);
        }

        // An instance with no record of its own takes the material, the filling and the mass that it uses now. Its new record replaces the one of its
        // source.
        var origin = MakingResults.OriginOf(body);
        var before = (MakingRecord?)document.FindRecord(typeof(MakingRecord), origin);
        var used = before is null && (set.ProcessId is not null || down is not null) ? MakingResults.Of(document, body).Making : before;
        var after = MakingResults.Stored((used ?? new MakingRecord(origin, null, null)) with { BodyId = origin, ProcessId = set.ProcessId, Down = down });
        if (before == after)
            return DataSheetResults.Failure(DiagnosticCodes.DataValueInvalid, $"The body '{set.BodyId}' already has this process and this direction of its own, so the command changes nothing. An instance with no values of its own uses those of its source.");
        return CommandHandlerResult.Success(new Outputs(new Dictionary<string, object?> { ["bodyId"] = set.BodyId }), changes: [MakingResults.Change(origin, before, after)]);
    }
}
