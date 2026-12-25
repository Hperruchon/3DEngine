using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Making;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Data;
using Design.Core.Persistence;
using Design.Values;

namespace Design.Core.Commands;

// ADR-0604 item 6 (row B2.1, TASK-1205): the command that gives the material and the filling of a body.
public sealed class SetBodyMaterialCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetBodyMaterial";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
            ["materialId"] = new("guid"),
            ["filling"] = new("string"),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs => MakingResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (SetBodyMaterialCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["bodyId"] = typed.BodyId,
            ["materialId"] = typed.MaterialId,
            ["filling"] = typed.Filling,
        };
    }

    public Command Create(CommandInput input) => new SetBodyMaterialCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        MaterialId = input.Parameters.GetValueOrDefault("materialId") as Guid?,
        Filling = input.Parameters.GetValueOrDefault("filling") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((SetBodyMaterialCommand)command, document));

    private static CommandHandlerResult Result(SetBodyMaterialCommand set, Document document)
    {
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == set.BodyId) is not { } body)
            return DataSheetResults.Failure(DiagnosticCodes.MakingBodyNotFound, $"No live body has the id '{set.BodyId}'.");
        if (set.MaterialId is { } chosen)
        {
            if (DataSheetResults.Find(document, chosen) is not { } sheet)
                return DataSheetResults.NotFound(chosen);
            if (sheet.Family != DataSheetRecord.Material)
                return DataSheetResults.Failure(DiagnosticCodes.DataSheetInvalid, $"The data sheet '{chosen}' has the family '{sheet.Family}', and a material has the family '{DataSheetRecord.Material}'.");
        }

        var filling = DataValues.Known(set.Filling);
        if (filling is not null and not MakingRecord.Full && !IsPercent(filling))
            return DataSheetResults.Failure(DiagnosticCodes.DataValueInvalid, $"The filling '{filling}' is not '{MakingRecord.Full}' and not a decimal number from 0 to 100, such as 15.");

        var origin = MakingResults.OriginOf(body);
        var before = (MakingRecord?)document.FindRecord(typeof(MakingRecord), origin);

        // ADR-0805 item 2 (row S3.1, TASK-1622): a typed mass stays. It is the mass of a part with the material and the filling of that time, so a
        // change of a known one says that the mass can be the one of another part.
        // An instance with no record of its own takes the mass, the process and the direction that it uses now: its new record replaces the one of
        // its source (ADR-0610 item 2).
        var used = before is null && (set.MaterialId is not null || filling is not null) ? MakingResults.Of(document, body).Making : before;
        var isOther = (used?.MaterialId is { } material && material != set.MaterialId)
            || (used?.Filling is { } old && MakingResults.Number(old) != MakingResults.Number(filling));
        var after = MakingResults.Stored(new MakingRecord(origin, set.MaterialId, filling, used?.Mass, isOther ? null : used?.MassGeometry, used?.ProcessId, used?.Down));
        if (before == after)
            return DataSheetResults.Failure(DiagnosticCodes.DataValueInvalid, $"The body '{set.BodyId}' already has these values of its own, so the command changes nothing. An instance with no values of its own uses those of its source.");
        return CommandHandlerResult.Success(new Outputs(new Dictionary<string, object?> { ["bodyId"] = set.BodyId }), changes: [MakingResults.Change(origin, before, after)]);
    }

    private static readonly DecimalText Most = DecimalText.Read("100")!;

    private static bool IsPercent(string text)
        => DecimalText.Read(text) is { } number && !number.IsAbove(Most) && !DecimalText.Read("0")!.IsAbove(number);
}
