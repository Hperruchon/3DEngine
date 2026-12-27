using System.Globalization;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Fasteners;
using Design.Contracts.Handlers;
using Design.Contracts.Sketch;
using Design.Core.Data;
using Design.Core.Features;
using Design.Core.Queries;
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
        if (Sizes(document, screw, "diameter").High is not { } thread)
            return $"The data sheet '{screw.SheetId}' gives no diameter for the size '{screw.Size}'.";
        if (headHole.Depth is not null || headHole.Diameter <= thread)
            return $"The hole of {Mm(headHole.Diameter)} mm under the head must go through and be wider than the screw of {Mm(thread)} mm (ADR-0881 item 3).";
        if (fastening.Hold == FasteningRecord.Through && (holdHole.Depth is not null || holdHole.Diameter <= thread))
            return $"The hole of {Mm(holdHole.Diameter)} mm at the nut must go through and be wider than the screw of {Mm(thread)} mm (ADR-0881 item 3).";
        if (fastening.Hold == FasteningRecord.Direct && (holdHole.Diameter < DirectLow * thread || holdHole.Diameter > DirectHigh * thread))
            return $"The hole of {Mm(holdHole.Diameter)} mm that takes the thread must be from {Mm(DirectLow * thread)} to {Mm(DirectHigh * thread)} mm for the screw of {Mm(thread)} mm (ADR-0881 item 3).";

        foreach (var piece in pieces)
        {
            var body = piece.BodyId;
            if (piece.Kind == HardwareRecord.Screw && body != fastening.HeadBodyId || piece.Kind == "nut" && body != fastening.HoldBodyId
                || body != fastening.HeadBodyId && body != fastening.HoldBodyId)
                return $"The {piece.Kind} '{piece.Id}' is on the wrong body (ADR-0881 item 3).";
            var hole = body == fastening.HeadBodyId ? headHole : holdHole;
            if (piece.Hole.FeatureId != hole.Id || piece.Hole.Element != HoleTool.Wall)
                return $"The {piece.Kind} '{piece.Id}' is not in the narrowest hole of the fixing in its body (ADR-0881 item 3).";
            if (piece.Kind == HardwareRecord.Screw && piece.Flip)
                return $"The screw '{piece.Id}' is turned over: its shank points out of its hole (ADR-0881 item 3).";
            // The side is the side of the face of the seat: an offset, or a nut that is turned over, does not change it.
            var (frame, _, noPlace) = HardwareResults.Place(document, GroupResults.Body(document, body)!, piece with { Flip = false, Offset = 0 });
            if (frame is null)
                return noPlace;
            var (far, farHole) = body == fastening.HeadBodyId ? (fastening.HoldBodyId, holdHole) : (fastening.HeadBodyId, headHole);
            if (piece.Kind != "washer" && NotAhead(document, GroupResults.Body(document, far)!, farHole, frame) is { } side)
                return side;
            var (low, high) = Outside(document, piece);
            if (low is null || high is null)
                return $"The data sheet '{piece.SheetId}' gives no {(low is null ? "smallest" : "largest")} width of the {piece.Kind} for the size '{piece.Size}'.";
            if (low <= hole.Diameter)
                return $"The {piece.Kind} of {Mm(low.Value)} mm goes through its hole of {Mm(hole.Diameter)} mm (ADR-0881 item 3).";
            if (piece.Seat.Element == HoleTool.Bottom && ShapeStepList.Of(list.Creator(piece.Seat.FeatureId))?.Hole is { } seat && seat.Diameter <= high)
                return $"The hole of {Mm(seat.Diameter)} mm around the {piece.Kind} is too small: the {piece.Kind} can be {Mm(high.Value)} mm wide (ADR-0881 item 3).";
        }

        return null;
    }

    // Why the shank does not enter the hole: it has no wall now, a part of its wall is behind the seat, or its closed end is toward the seat.
    private static string? NotAhead(Document document, BodyRecord body, (Guid Id, double Diameter, double? Depth) hole, DatumFrame seat)
    {
        var faces = MeasureTarget.SolidOf(document, body.Handle.Id).Solid?.Polygons.Where(polygon => polygon.Tag.Feature == hole.Id).ToList() ?? [];
        List<double> Along(string element) => [.. faces.Where(face => face.Tag.Element == element).SelectMany(face => face.Vertices).Select(vertex =>
        {
            var (x, y, z) = vertex.ToDoubles();
            return ((x - seat.Origin.X) * seat.Normal.X) + ((y - seat.Origin.Y) * seat.Normal.Y) + ((z - seat.Origin.Z) * seat.Normal.Z);
        })];
        var (wall, bottom) = (Along(HoleTool.Wall), Along(HoleTool.Bottom));
        return wall.Count == 0 ? $"The hole '{hole.Id}' of the other body has no wall now (ADR-0881 item 3)."
            : wall.Min() < -1e-6 ? "A head or a nut is on the wrong side: the hole of the other body must be under its seat (ADR-0881 item 3)."
            : bottom.Count > 0 && bottom.Min() < wall.Max() - 1e-6 ? $"The hole '{hole.Id}' is closed on the side of the screw (ADR-0881 item 3)."
            : null;
    }

    // Item 6: a command that changes a part of a fixing alone says it, because its handler does not have the new parts to judge them.
    public static CommandHandlerResult Warned(CommandHandlerResult result, Document document, Func<FasteningRecord, bool> touched)
        => result.Error is not null ? result : result with
        {
            Diagnostics = [.. result.Diagnostics, .. ((IDocumentView)document).Records<FasteningRecord>().Where(touched).OrderBy(one => one.Id).Select(one => new Diagnostic(
                Severity.Warning, DiagnosticCodes.FasteningNotJudged, $"The fixing '{one.Id}' uses what this command changes, and is not judged again here. GetFastenings says if it still fits.",
                Data: new Dictionary<string, object?> { ["fasteningId"] = one.Id }))],
        };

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
    private static (double? Low, double? High) Outside(Document document, HardwareRecord piece) => piece.Kind switch
    {
        HardwareRecord.Screw when Sizes(document, piece, "head") is var head && head != (null, null) => head,
        "washer" => Sizes(document, piece, "outside"),
        _ => Corners(Sizes(document, piece, "flats")),
    };

    private static (double? Low, double? High) Corners((double? Low, double? High) flats) => (flats.Low, flats.High * 2 / Math.Sqrt(3));

    // The two sides of a value of the sheet over the lines of the size: a line can give one side only ("M3, smallest"). A side is null when no line gives it.
    private static (double? Low, double? High) Sizes(Document document, HardwareRecord piece, string key)
    {
        if (DataSheetResults.Find(document, piece.SheetId) is not { } record || DataSheetText.Read(record.Text).Sheet is not { } sheet)
            return default;
        var values = sheet.Values.Where(value => value.Key == key && value.Condition?.Split(',')[0] == piece.Size).ToList();
        var low = values.Select(value => value.Low ?? value.Value).OfType<string>().Select(Number).ToList();
        var high = values.Select(value => value.High ?? value.Value).OfType<string>().Select(Number).ToList();
        return (low.Contains(null) ? null : low.Min(), high.Contains(null) ? null : high.Max());
    }

    private static double? Number(string? text)
        => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number) ? number : null;

    private static string Mm(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
}
