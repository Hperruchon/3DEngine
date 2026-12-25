using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Making;
using Design.Contracts.Schema;
using Design.Core.Data;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0805 items 1 and 2 (row S3.1, TASK-1622): the command that gives the mass of a body.
public sealed class SetBodyMassCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetBodyMass";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
            ["mass"] = new("string"),
            ["massLow"] = new("string"),
            ["massHigh"] = new("string"),
            ["state"] = new("string"),
            ["source"] = new("string"),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs => MakingResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (SetBodyMassCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["bodyId"] = typed.BodyId,
            ["mass"] = typed.Mass,
            ["massLow"] = typed.MassLow,
            ["massHigh"] = typed.MassHigh,
            ["state"] = typed.State,
            ["source"] = typed.Source,
        };
    }

    public Command Create(CommandInput input) => new SetBodyMassCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        Mass = input.Parameters.GetValueOrDefault("mass") as string,
        MassLow = input.Parameters.GetValueOrDefault("massLow") as string,
        MassHigh = input.Parameters.GetValueOrDefault("massHigh") as string,
        State = input.Parameters.GetValueOrDefault("state") as string,
        Source = input.Parameters.GetValueOrDefault("source") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((SetBodyMassCommand)command, document));

    private static CommandHandlerResult Result(SetBodyMassCommand set, Document document)
    {
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == set.BodyId) is not { } body)
            return DataSheetResults.Failure(DiagnosticCodes.MakingBodyNotFound, $"No live body has the id '{set.BodyId}'.");

        var (value, low, high) = (DataValues.Known(set.Mass), DataValues.Known(set.MassLow), DataValues.Known(set.MassHigh));
        var (state, source) = (DataValues.Known(set.State), DataValues.Known(set.Source));
        var mass = (value ?? low ?? high ?? state ?? source) is null ? null : new DataValue("mass", value, low, high, null, "g", null, state ?? string.Empty, source ?? string.Empty, null);
        if (mass is not null && (mass.State == "unknown" ? "a mass that is not known has no value: give no field to remove it" : DataValues.Fault(new DataKeys.Rule("g"), mass)) is { } fault)
            return DataSheetResults.Failure(DiagnosticCodes.MakingMassInvalid, $"The mass of the body '{set.BodyId}' is not a value in grams: {fault}.");

        // An instance with no record of its own takes the material and the filling that it uses now. A record with a mass alone would lose them.
        var origin = MakingResults.OriginOf(body);
        var before = (MakingRecord?)document.FindRecord(typeof(MakingRecord), origin);
        var after = mass is null
            ? MakingResults.Stored(before is null ? null : before with { Mass = null, MassGeometry = null })
            : (MakingResults.Of(document, body).Making ?? new MakingRecord(origin, null, null)) with { BodyId = origin, Mass = mass, MassGeometry = body.GeometryKey };
        if (before == after)
            return DataSheetResults.Failure(DiagnosticCodes.MakingMassInvalid, $"The body '{set.BodyId}' already has this mass of its own, so the command changes nothing. An instance with no values of its own uses those of its source.");
        return CommandHandlerResult.Success(new Outputs(new Dictionary<string, object?> { ["bodyId"] = set.BodyId }), changes: [MakingResults.Change(origin, before, after)]);
    }
}
