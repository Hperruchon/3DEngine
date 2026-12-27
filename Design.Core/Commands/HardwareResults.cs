using System.Globalization;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Fasteners;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core.Data;
using Design.Core.Fasteners;

namespace Design.Core.Commands;

// ADR-0876 (row B11.4, TASK-1737): what AddHardware, SetHardware and GetHardware share: the parameters, the checks and the place.
internal static class HardwareResults
{
    public static readonly IReadOnlyDictionary<string, FieldSchema> Fields = new Dictionary<string, FieldSchema>
    {
        ["kind"] = new("string", Required: true),
        ["sheetId"] = new("guid", Required: true),
        ["size"] = new("string", Required: true),
        ["length"] = new("number", Unit: UnitKinds.Length),
        ["bodyId"] = new("guid", Required: true),
        ["holeFeatureId"] = new("guid", Required: true),
        ["holeElement"] = new("string", Required: true),
        ["holeItemId"] = new("guid"),
        ["seatFeatureId"] = new("guid", Required: true),
        ["seatElement"] = new("string", Required: true),
        ["seatItemId"] = new("guid"),
        ["offset"] = new("number", Unit: UnitKinds.Length),
        ["turnX"] = new("number", Unit: UnitKinds.Direction),
        ["turnY"] = new("number", Unit: UnitKinds.Direction),
        ["turnZ"] = new("number", Unit: UnitKinds.Direction),
        ["flip"] = new("boolean"),
    };

    public static Dictionary<string, object?> Encode(HardwareRecord hardware)
    {
        var parameters = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["kind"] = hardware.Kind,
            ["sheetId"] = hardware.SheetId,
            ["size"] = hardware.Size,
            ["bodyId"] = hardware.BodyId,
            ["holeFeatureId"] = hardware.Hole.FeatureId,
            ["holeElement"] = hardware.Hole.Element,
            ["seatFeatureId"] = hardware.Seat.FeatureId,
            ["seatElement"] = hardware.Seat.Element,
            ["offset"] = hardware.Offset,
            ["flip"] = hardware.Flip,
        };
        if (hardware.Length is { } length)
            parameters["length"] = length;
        if (hardware.Hole.ItemId is { } holeItem)
            parameters["holeItemId"] = holeItem;
        if (hardware.Seat.ItemId is { } seatItem)
            parameters["seatItemId"] = seatItem;
        if (hardware.Turn is { } turn)
            (parameters["turnX"], parameters["turnY"], parameters["turnZ"]) = (turn.X, turn.Y, turn.Z);
        return parameters;
    }

    public static HardwareRecord Read(Guid id, IReadOnlyDictionary<string, object?> parameters)
    {
        var turn = new[] { "turnX", "turnY", "turnZ" }.Select(name => parameters.GetValueOrDefault(name) as double?).ToList();
        return new HardwareRecord(
            id,
            (string)parameters["kind"]!,
            (Guid)parameters["sheetId"]!,
            (string)parameters["size"]!,
            parameters.GetValueOrDefault("length") as double?,
            (Guid)parameters["bodyId"]!,
            new DatumReference((Guid)parameters["holeFeatureId"]!, (string)parameters["holeElement"]!, parameters.GetValueOrDefault("holeItemId") as Guid?),
            new DatumReference((Guid)parameters["seatFeatureId"]!, (string)parameters["seatElement"]!, parameters.GetValueOrDefault("seatItemId") as Guid?),
            parameters.GetValueOrDefault("offset") as double? ?? 0,
            // A part of a direction is not a direction: NaN makes the check refuse it.
            turn.All(value => value is null) ? null : new DatumAxis(turn[0] ?? double.NaN, turn[1] ?? double.NaN, turn[2] ?? double.NaN),
            parameters.GetValueOrDefault("flip") as bool? ?? false);
    }

    public static CommandHandlerResult NotFound(Guid id)
        => MechanicsResults.Failure(DiagnosticCodes.HardwareNotFound, $"The project has no hardware with the id '{id}'.");

    public static CommandHandlerResult Invalid(string message) => MechanicsResults.Failure(DiagnosticCodes.HardwareInvalid, message);

    // Item 3: the record to keep, with the origin of the chain of its body, or the refusal.
    public static (HardwareRecord? Hardware, CommandHandlerResult? Refusal) Checked(Document document, HardwareRecord given)
    {
        if (!HardwareRecord.Kinds.Contains(given.Kind))
            return (null, Invalid($"The kind '{given.Kind}' is not a kind of hardware: {string.Join(", ", HardwareRecord.Kinds)} (ADR-0876 item 1)."));
        if (MechanicsResults.SheetFault(document, given.SheetId, DataSheetRecord.Fastener) is { } fault)
            return (null, fault);
        var sheet = DataSheetText.Read(DataSheetResults.Find(document, given.SheetId)!.Text).Sheet!;
        if (sheet.Kind != given.Kind)
            return (null, Invalid($"The data sheet '{given.SheetId}' is one of the kind '{sheet.Kind}', and the hardware has the kind '{given.Kind}' (ADR-0876 item 3)."));
        if (SizeFault(sheet, given) is { } wrong)
            return (null, Invalid(wrong));
        if (!double.IsFinite(given.Offset))
            return (null, Invalid("The offset is not a finite number (ADR-0876 item 3)."));
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == given.BodyId) is not { } body)
            return (null, Invalid($"The body '{given.BodyId}' is not a live body (ADR-0876 item 3)."));
        return Place(document, body, given).Fault is { } noPlace
            ? (null, Invalid(noPlace))
            : (given with { BodyId = GroupResults.Identity(body) }, null);
    }

    // Item 3: the condition of a value starts with its size ("M4, fine"). The conditions of "length" of a screw are the lengths to order
    // (ADR-0873). Only the text of the sheet counts: it never changes, and a value that a person gives can go away.
    private static string? SizeFault(DataSheetText.Content sheet, HardwareRecord given)
    {
        var screw = given.Kind == HardwareRecord.Screw;
        var ofLength = sheet.Values.ToLookup(value => screw && value.Key == "length", value => value.Condition?.Split(',')[0]);
        if (!ofLength[false].Contains(given.Size))
            return $"The data sheet '{given.SheetId}' has no size '{given.Size}': {string.Join(", ", ofLength[false].OfType<string>().Distinct())} (ADR-0876 item 3).";
        if (!screw)
            return given.Length is null ? null : $"A piece of the kind '{given.Kind}' has no length to give: its sheet has it (ADR-0876 item 3).";
        if (given.Length is not { } length || !(length > 0 && length <= ScrewTable.MaxLength))
            return $"A screw needs a length above 0 and at most {ScrewTable.MaxLength} mm (ADR-0876 item 3).";
        var lengths = ofLength[true].OfType<string>().ToList();
        return lengths.Count == 0 || lengths.Any(one => double.TryParse(one, NumberStyles.Float, CultureInfo.InvariantCulture, out var listed) && listed == length)
            ? null
            : $"The data sheet '{given.SheetId}' does not list the length {length.ToString(CultureInfo.InvariantCulture)} mm: {string.Join(", ", lengths)} (ADR-0876 item 3).";
    }

    // Item 4: Rotate and Translate put the placement of the body into its shape, so the frame of the body changes. The corner of each piece
    // of the body takes the same turn: first the placement, then the turn of the command.
    public static IReadOnlyList<RecordChange> InNewFrame(Document document, BodyRecord source, Rotation? turn)
        => [.. ((IDocumentView)document).Records<HardwareRecord>()
            .Where(piece => piece.Turn is not null && piece.BodyId == GroupResults.Identity(source))
            .Select(piece =>
            {
                var (x, y, z) = Placements.Direction(Placements.Of(source), piece.Turn!.X, piece.Turn.Y, piece.Turn.Z);
                (x, y, z) = turn?.Apply(x, y, z) ?? (x, y, z);
                return (Piece: piece, Turn: new DatumAxis(x, y, z));
            })
            .Where(one => one.Turn != one.Piece.Turn)
            .Select(one => RecordChange.Changed(one.Piece with { Turn = one.Turn }))];

    // Item 4: the place of the piece on its live body: the place of a screw (ADR-0255 item 4), moved by Offset, turned over by Flip, with U
    // toward the corner that Turn gives.
    public static (DatumFrame? Frame, double? HoleDiameter, string? Fault) Place(Document document, BodyRecord body, HardwareRecord hardware)
    {
        var (place, fault) = ScrewPlace.Of(document, body, hardware.Hole, hardware.Seat);
        if (place is null)
            return (null, null, fault);
        var (o, n) = (place.Frame.Origin, place.Frame.Normal);
        var origin = new DatumPoint(o.X - (hardware.Offset * n.X), o.Y - (hardware.Offset * n.Y), o.Z - (hardware.Offset * n.Z));
        var normal = hardware.Flip ? new DatumAxis(-n.X, -n.Y, -n.Z) : n;
        if (hardware.Turn is not { } turn)
            return (hardware.Flip ? JointTree.FaceFrame(origin, normal) : place.Frame with { Origin = origin }, place.HoleDiameter, null);
        return JointTree.MeshFrame((0, 0, 0), (normal.X, normal.Y, normal.Z), Placements.Direction(Placements.Of(body), turn.X, turn.Y, turn.Z)) is { } turned
            ? (turned with { Origin = origin }, place.HoleDiameter, null)
            : (null, place.HoleDiameter, "The direction of the corner needs three finite numbers and is not along the axis of the hole (ADR-0876 item 3).");
    }
}
