using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core.Fasteners;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0255 items 1 to 4 (row P19, TASK-0571, Q3 to Q5 A of 2026-12-18): the command that adds a screw as data. The order of the
// checks: the identifier, the body, the size, the head for the size, the length, then the two faces and their right angle. The
// screw makes no body.
public sealed class AddScrewCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddScrew";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
            ["holeFeatureId"] = new("guid", Required: true),
            ["holeElement"] = new("string", Required: true),
            ["holeItemId"] = new("guid"),
            ["seatFeatureId"] = new("guid", Required: true),
            ["seatElement"] = new("string", Required: true),
            ["seatItemId"] = new("guid"),
            ["size"] = new("string", Required: true),
            ["length"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["head"] = new("string", Required: true),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["screwId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads. An item identifier is in the log only when the command gives it.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var add = (AddScrewCommand)command;
        var parameters = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["bodyId"] = add.BodyId,
            ["holeFeatureId"] = add.HoleFeatureId,
            ["holeElement"] = add.HoleElement,
            ["seatFeatureId"] = add.SeatFeatureId,
            ["seatElement"] = add.SeatElement,
            ["size"] = add.Size,
            ["length"] = add.Length,
            ["head"] = add.Head,
        };
        if (add.HoleItemId is { } holeItem)
            parameters["holeItemId"] = holeItem;
        if (add.SeatItemId is { } seatItem)
            parameters["seatItemId"] = seatItem;
        return parameters;
    }

    public Command Create(CommandInput input) => new AddScrewCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        HoleFeatureId = (Guid)input.Parameters["holeFeatureId"]!,
        HoleElement = (string)input.Parameters["holeElement"]!,
        HoleItemId = input.Parameters.GetValueOrDefault("holeItemId") as Guid?,
        SeatFeatureId = (Guid)input.Parameters["seatFeatureId"]!,
        SeatElement = (string)input.Parameters["seatElement"]!,
        SeatItemId = input.Parameters.GetValueOrDefault("seatItemId") as Guid?,
        Size = (string)input.Parameters["size"]!,
        Length = (double)input.Parameters["length"]!,
        Head = (string)input.Parameters["head"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var add = (AddScrewCommand)command;

        // Item 2: a screw takes the identifier of its command, as a contact does.
        if (Features.FeatureList.Of(document).Holds(add.CommandId))
            return Refused(DiagnosticCodes.ScrewIdInUse, $"The log holds a command with the id '{add.CommandId}', and a screw takes the id of its command.");
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == add.BodyId) is not { } body)
            return Invalid($"The body '{add.BodyId}' is not a live body (ADR-0255 item 1).");

        // Item 3: the table.
        if (ScrewTable.SizeOf(add.Size) is null)
            return Invalid($"The size '{add.Size}' is not in the table: {string.Join(", ", ScrewTable.Sizes.Select(size => size.Name))} (ADR-0255 item 3).");
        if (!ScrewRecord.Heads.Contains(add.Head))
            return Invalid($"The head '{add.Head}' is not in the table: {string.Join(", ", ScrewRecord.Heads)} (ADR-0255 item 3).");
        if (ScrewTable.HeadOf(add.Head, add.Size) is not { } head)
            return Invalid($"The standard {add.Head} gives no head for the size {add.Size} (ADR-0255 item 3).");
        var shortest = add.Head == ScrewRecord.Countersunk ? head.Height : 0;
        if (!double.IsFinite(add.Length) || add.Length <= shortest || add.Length > ScrewTable.MaxLength)
            return Invalid($"The length {add.Length} is not above {shortest} and at most {ScrewTable.MaxLength} mm (ADR-0255 item 3).");

        // Item 4: the two faces give a place now.
        var hole = new DatumReference(add.HoleFeatureId, add.HoleElement, add.HoleItemId);
        var seat = new DatumReference(add.SeatFeatureId, add.SeatElement, add.SeatItemId);
        var (_, fault) = ScrewPlace.Of(document, body, hole, seat);
        if (fault is not null)
            return Invalid(fault);

        var screw = new ScrewRecord(add.CommandId, add.Size, add.Length, add.Head, GroupResults.Identity(body), hole, seat);
        var outputs = new Outputs(new Dictionary<string, object?> { ["screwId"] = screw.Id });
        return Task.FromResult(CommandHandlerResult.Success(outputs, createdScrews: [screw]));
    }

    internal static Task<CommandHandlerResult> Refused(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));

    private static Task<CommandHandlerResult> Invalid(string message) => Refused(DiagnosticCodes.ScrewInvalid, message);
}
