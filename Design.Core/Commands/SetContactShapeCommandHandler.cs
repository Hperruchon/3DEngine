using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0810 item 2 (row S7.5, TASK-1632): the command that gives the contact shape of a body.
public sealed class SetContactShapeCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetContactShape";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["bodyId"] = new("guid", Required: true),
        ["kind"] = new("string", Required: true),
        ["centreX"] = new("number", Unit: UnitKinds.Length),
        ["centreY"] = new("number", Unit: UnitKinds.Length),
        ["centreZ"] = new("number", Unit: UnitKinds.Length),
        ["axisX"] = new("number", Unit: UnitKinds.Direction),
        ["axisY"] = new("number", Unit: UnitKinds.Direction),
        ["axisZ"] = new("number", Unit: UnitKinds.Direction),
        ["radius"] = new("number", Unit: UnitKinds.Length),
        ["width"] = new("number", Unit: UnitKinds.Length),
        ["surface"] = new("string"),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs => MakingResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (SetContactShapeCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["bodyId"] = typed.BodyId,
            ["kind"] = typed.Kind,
            ["centreX"] = typed.CentreX,
            ["centreY"] = typed.CentreY,
            ["centreZ"] = typed.CentreZ,
            ["axisX"] = typed.AxisX,
            ["axisY"] = typed.AxisY,
            ["axisZ"] = typed.AxisZ,
            ["radius"] = typed.Radius,
            ["width"] = typed.Width,
            ["surface"] = typed.Surface,
        };
    }

    public Command Create(CommandInput input) => new SetContactShapeCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        Kind = (string)input.Parameters["kind"]!,
        CentreX = input.Parameters.GetValueOrDefault("centreX") as double?,
        CentreY = input.Parameters.GetValueOrDefault("centreY") as double?,
        CentreZ = input.Parameters.GetValueOrDefault("centreZ") as double?,
        AxisX = input.Parameters.GetValueOrDefault("axisX") as double?,
        AxisY = input.Parameters.GetValueOrDefault("axisY") as double?,
        AxisZ = input.Parameters.GetValueOrDefault("axisZ") as double?,
        Radius = input.Parameters.GetValueOrDefault("radius") as double?,
        Width = input.Parameters.GetValueOrDefault("width") as double?,
        Surface = input.Parameters.GetValueOrDefault("surface") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((SetContactShapeCommand)command, document));

    private static CommandHandlerResult Result(SetContactShapeCommand set, Document document)
    {
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == set.BodyId) is not { } body)
            return MechanicsResults.Failure(DiagnosticCodes.MakingBodyNotFound, $"No live body has the id '{set.BodyId}'.");
        if (Reason(set) is { } reason)
            return ContactShapeResults.Invalid(reason);
        if (set.Kind != ContactShapeRecord.Faces && body.OwnFault() is { } fault)
            return ContactShapeResults.Invalid($"The shape of the body '{set.BodyId}' has the fault {fault.Code}, so nobody can give a ball or a wheel for it.");

        var before = ContactShapeResults.Own(document, body);
        var after = new ContactShapeRecord(
            MakingResults.OriginOf(body),
            set.Kind,
            set.CentreX is { } x ? new(x, set.CentreY!.Value, set.CentreZ!.Value) : null,
            set.AxisX is { } along ? new(along, set.AxisY!.Value, set.AxisZ!.Value) : null,
            set.Radius,
            set.Width,
            set.Surface,
            set.Kind == ContactShapeRecord.Faces ? null : body.GeometryKey);
        return before == after
            ? ContactShapeResults.Invalid($"The body '{set.BodyId}' already has this contact shape, so the command changes nothing.")
            : CommandHandlerResult.Success(new Outputs(new Dictionary<string, object?> { ["bodyId"] = set.BodyId }), changes: [before is null ? RecordChange.Created(after) : RecordChange.Changed(after)]);
    }

    private static string? Reason(SetContactShapeCommand set)
    {
        double?[] centre = [set.CentreX, set.CentreY, set.CentreZ], axis = [set.AxisX, set.AxisY, set.AxisZ];
        var (hasBall, isWheel) = (set.Kind is ContactShapeRecord.Ball or ContactShapeRecord.Wheel, set.Kind == ContactShapeRecord.Wheel);
        if (!hasBall && set.Kind != ContactShapeRecord.Faces)
            return $"The kind '{set.Kind}' of a contact shape is not in the list: {ContactShapeRecord.Faces}, {ContactShapeRecord.Ball}, {ContactShapeRecord.Wheel}.";
        if (centre.Any(number => number is not null != hasBall) || set.Radius is not null != hasBall)
            return "A ball and a wheel have the three numbers of a centre and a radius. The faces have none.";
        if (axis.Any(number => number is not null != isWheel) || set.Width is not null != isWheel)
            return "A wheel has the three numbers of its axis and a width. A ball and the faces have none.";
        if (centre.Any(number => number is { } known && !double.IsFinite(known)))
            return "The centre has a number that is not finite.";
        if (isWheel && !FloorResults.IsDirection(set.AxisX!.Value, set.AxisY!.Value, set.AxisZ!.Value))
            return "The axis has a length of 0, or a length that is too small or not finite.";
        if (new[] { set.Radius, set.Width }.Any(size => size is { } known && !(double.IsFinite(known) && known > 0)))
            return "The radius and the width are finite numbers above 0 mm.";
        return set.Surface is { } surface ? FloorResults.SurfaceRefusal(surface) : null;
    }
}
