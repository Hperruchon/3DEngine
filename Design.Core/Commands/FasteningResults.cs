using System.Globalization;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Fasteners;
using Design.Contracts.Handlers;
using Design.Core.Data;
using Design.Core.Features;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0881 (row B11.6, TASK-1743): what the commands and the query of a fixing share.
internal static class FasteningResults
{
    // Item 3: the hole of a screw that cuts its thread in plastic, as a part of the diameter of the screw (vis-montage, section 6.1).
    private const double DirectLow = 0.70;
    private const double DirectHigh = 0.85;

    public static CommandHandlerResult NotFound(Guid id)
        => MechanicsResults.Failure(DiagnosticCodes.FasteningNotFound, $"The project has no fixing with the id '{id}'.");

    public static CommandHandlerResult Invalid(string message) => MechanicsResults.Failure(DiagnosticCodes.FasteningInvalid, message);

    // The fixing that has the piece, or null.
    public static FasteningRecord? Owner(Document document, Guid hardwareId)
        => ((IDocumentView)document).Records<FasteningRecord>().FirstOrDefault(one => one.HardwareIds.Contains(hardwareId));

    // Item 3: why the pieces and the holes do not make this fixing now, or null. The pieces of changed take the place of those of the document.
    public static string? Fault(Document document, FasteningRecord fastening, IReadOnlyList<HardwareRecord>? changed = null)
    {
        if (!FasteningRecord.Holds.Contains(fastening.Hold))
            return $"The hold '{fastening.Hold}' is not one of these: {string.Join(", ", FasteningRecord.Holds)} (ADR-0881 item 1).";
        if (fastening.HeadBodyId == fastening.HoldBodyId)
            return "The body under the head and the body that holds are one body (ADR-0881 item 3).";
        foreach (var id in new[] { fastening.HeadBodyId, fastening.HoldBodyId })
        {
            if (GroupResults.Body(document, id) is not { } body)
                return $"No live body continues the body '{id}' of the fixing.";
            if (body.OwnFault() is { } wrong)
                return $"The body '{id}' of the fixing has a fault: {wrong}";
        }

        if (fastening.HardwareIds.Distinct().Count() != fastening.HardwareIds.Count || fastening.CutIds.Distinct().Count() != fastening.CutIds.Count)
            return "A piece or a hole is in the list two times (ADR-0881 item 3).";
        var pieces = new List<HardwareRecord>();
        foreach (var id in fastening.HardwareIds)
        {
            if ((changed?.FirstOrDefault(one => one.Id == id) ?? document.FindRecord(typeof(HardwareRecord), id)) is not HardwareRecord piece)
                return $"The project has no hardware with the id '{id}' (ADR-0881 item 3).";
            pieces.Add(piece);
        }

        int Count(string kind) => pieces.Count(piece => piece.Kind == kind);
        var nuts = fastening.Hold == FasteningRecord.Through ? 1 : 0;
        if (Count(HardwareRecord.Screw) != 1 || Count("nut") != nuts || Count("washer") != pieces.Count - 1 - nuts)
            return $"A fixing of the hold '{fastening.Hold}' has one screw, {nuts} nut and washers only (ADR-0881 item 3).";
        var screw = pieces.Single(piece => piece.Kind == HardwareRecord.Screw);
        if (pieces.FirstOrDefault(piece => piece.Size != screw.Size) is { } other)
            return $"The {other.Kind} has the size '{other.Size}' and the screw the size '{screw.Size}' (ADR-0881 item 3).";

        var list = FeatureList.Of(document);
        var cuts = new List<((Guid Id, double Diameter, double? Depth) Hole, Guid Body)>();
        foreach (var id in fastening.CutIds)
        {
            if (ShapeStepList.Of(list.Creator(id))?.Hole is not { } hole || !list.InEffect.Contains(id) || LiveBody(document, list, id) is not { } body)
                return $"The hole '{id}' of the fixing is not a Hole of a live body (ADR-0881 item 3).";
            if (body != fastening.HeadBodyId && body != fastening.HoldBodyId)
                return $"The hole '{id}' is in the body '{body}', which is not a body of the fixing (ADR-0881 item 3).";
            cuts.Add((hole, body));
        }

        var narrow = cuts.GroupBy(cut => cut.Body, cut => cut.Hole).ToDictionary(body => body.Key, body => body.MinBy(hole => hole.Diameter));
        if (!narrow.TryGetValue(fastening.HeadBodyId, out var headHole) || !narrow.TryGetValue(fastening.HoldBodyId, out var holdHole))
            return "Each of the two bodies needs one hole of the fixing or more (ADR-0881 item 3).";
        if (Sizes(document, screw, "diameter") is not { } thread)
            return $"The data sheet '{screw.SheetId}' gives no diameter for the size '{screw.Size}'.";
        if (headHole.Depth is not null || headHole.Diameter <= thread.High)
            return $"The hole of {Mm(headHole.Diameter)} mm under the head must go through and be wider than the screw of {Mm(thread.High)} mm (ADR-0881 item 3).";
        if (fastening.Hold == FasteningRecord.Through && (holdHole.Depth is not null || holdHole.Diameter <= thread.High))
            return $"The hole of {Mm(holdHole.Diameter)} mm at the nut must go through and be wider than the screw of {Mm(thread.High)} mm (ADR-0881 item 3).";
        if (fastening.Hold == FasteningRecord.Direct && (holdHole.Diameter < DirectLow * thread.High || holdHole.Diameter > DirectHigh * thread.High))
            return $"The hole of {Mm(holdHole.Diameter)} mm that takes the thread must be from {Mm(DirectLow * thread.High)} to {Mm(DirectHigh * thread.High)} mm for the screw of {Mm(thread.High)} mm (ADR-0881 item 3).";

        foreach (var piece in pieces)
        {
            var body = piece.BodyId;
            if (piece.Kind == HardwareRecord.Screw && body != fastening.HeadBodyId || piece.Kind == "nut" && body != fastening.HoldBodyId
                || body != fastening.HeadBodyId && body != fastening.HoldBodyId)
                return $"The {piece.Kind} '{piece.Id}' is on the wrong body (ADR-0881 item 3).";
            var hole = body == fastening.HeadBodyId ? headHole : holdHole;
            if (piece.Hole.FeatureId != hole.Id || piece.Hole.Element != HoleTool.Wall)
                return $"The {piece.Kind} '{piece.Id}' is not in the narrowest hole of the fixing in its body (ADR-0881 item 3).";
            if (HardwareResults.Place(document, GroupResults.Body(document, body)!, piece).Fault is { } noPlace)
                return noPlace;
            if (Outside(document, piece) is not { } outside)
                return $"The data sheet '{piece.SheetId}' gives no width of the {piece.Kind} for the size '{piece.Size}'.";
            if (outside.Low <= hole.Diameter)
                return $"The {piece.Kind} of {Mm(outside.Low)} mm goes through its hole of {Mm(hole.Diameter)} mm (ADR-0881 item 3).";
            if (piece.Seat.Element == HoleTool.Bottom && ShapeStepList.Of(list.Creator(piece.Seat.FeatureId))?.Hole is { } seat && seat.Diameter < outside.High)
                return $"The hole of {Mm(seat.Diameter)} mm around the {piece.Kind} is too small: the {piece.Kind} can be {Mm(outside.High)} mm wide (ADR-0881 item 3).";
        }

        return null;
    }

    // The origin of the chain of the live body that has the hole: each later step of the body makes a new handle.
    private static Guid? LiveBody(Document document, FeatureList list, Guid handle)
    {
        var seen = new HashSet<Guid>();
        for (Guid? at = handle; at is { } id && seen.Add(id); at = list.Consumer(id)?.CommandId)
        {
            if (document.Bodies.FirstOrDefault(body => body.Handle.Id == id) is { } live)
                return GroupResults.Identity(live);
        }

        return null;
    }

    // The smallest and the largest width across the axis. A hexagon has its corners at 2 / sqrt(3) of its flats: the sheet gives only the smallest corner.
    private static (double Low, double High)? Outside(Document document, HardwareRecord piece) => piece.Kind switch
    {
        HardwareRecord.Screw => Sizes(document, piece, "head"),
        "washer" => Sizes(document, piece, "outside"),
        _ => Sizes(document, piece, "flats") is { } flats ? (flats.Low, flats.High * 2 / Math.Sqrt(3)) : null,
    };

    // The two sides of a value of the sheet over each line of the size, or null when one line has no number.
    private static (double Low, double High)? Sizes(Document document, HardwareRecord piece, string key)
    {
        if (DataSheetResults.Find(document, piece.SheetId) is not { } record || DataSheetText.Read(record.Text).Sheet is not { } sheet)
            return null;
        var values = sheet.Values.Where(value => value.Key == key && value.Condition?.Split(',')[0] == piece.Size).ToList();
        var low = values.Select(value => Number(value.Low ?? value.Value)).ToList();
        var high = values.Select(value => Number(value.High ?? value.Value)).ToList();
        return values.Count == 0 || low.Contains(null) || high.Contains(null) ? null : (low.Min()!.Value, high.Max()!.Value);
    }

    private static double? Number(string? text)
        => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number) ? number : null;

    private static string Mm(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
}
