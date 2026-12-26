using Design.Contracts;
using Design.Contracts.Wiring;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Values;

namespace Design.Core.Wiring;

// The line of a path in the project of now, from the places of its bodies and from the sheets of its wires (ADR-0834 items 3 and 4).
internal sealed record WirePlan(
    IReadOnlyList<(double X, double Y, double Z)?> Points, double? Radius, string? RadiusFrom, double Slack, WireLine? Line, string State, int? PointIndex)
{
    public const string Known = "known";
    public const string BodyMissing = "body-missing";
    public const string NoRadius = "bend-radius-missing";
    public const string NoRoom = "no-room";

    // Sheet 4.12: the bend radius is 10 times the diameter, and 10 mm at each end let a person make the plug again.
    private const double DiametersOfBend = 10;
    private const double UsualSlack = 10;

    public double? LengthToCut => Line is null ? null : WireLine.ToCut(Line.Length, Slack);

    public static WirePlan Of(Document document, WirePathRecord path)
    {
        List<(double X, double Y, double Z)?> points = [.. path.Points.Select(point => MotionResults.BodyOf(document, point.BodyId) is { } body
            ? Placements.Apply(Placements.Of(body), point.X, point.Y, point.Z) : ((double X, double Y, double Z)?)null)];
        var (radius, from) = path.BendRadius is { } typed ? (ElectricSheet.Real(typed), "typed") : SheetRadius(document, path);
        var slack = path.Slack is { } kept ? ElectricSheet.Real(kept)!.Value : UsualSlack;
        var missing = points.IndexOf(null);
        if (missing >= 0)
            return new(points, radius, from, slack, null, BodyMissing, missing);
        if (radius is not { } bend)
            return new(points, null, null, slack, null, NoRadius, null);
        var (line, corner) = WireLine.Of([.. points.Select(point => point!.Value)], bend);
        return line is null ? new(points, radius, from, slack, null, NoRoom, corner) : new(points, radius, from, slack, line, Known, null);
    }

    // The length of a wire in millimetres for the electric check, or null when nobody knows it. A drawn path replaces the typed length, also when its length is not known.
    // Somebody bought a cable with its length, so a path never makes it shorter.
    public static double? LengthOf(Document document, ConnectionRecord wire)
    {
        var typed = ElectricSheet.Real(wire.LengthMillimetres);
        if (WirePathResults.Of(document, wire) is not { } path)
            return typed;
        var drawn = Of(document, path).LengthToCut;
        return wire.CableId is null || typed is null ? drawn : Math.Max(typed.Value, drawn ?? 0);
    }

    // A ready-made cable of the path that is shorter than the line, or whose length nobody typed.
    public static bool HasShortCable(Document document, WirePathRecord path, double length)
        => path.ConnectionIds.Select(id => WiringResults.Wires(document, id)[0]).Any(wire => wire.CableId is not null && !(ElectricSheet.Real(wire.LengthMillimetres) >= length - FitTable.OnLimit));

    // The sheets of the wires of a path, one for each wire and one for each cable. Null: the wire has no sheet.
    public static IReadOnlyList<ElectricSheet?> Sheets(Document document, WirePathRecord path)
        => [.. path.ConnectionIds.Select(id => WiringResults.Wires(document, id)[0].WireSheetId is { } sheetId && DataSheetResults.Find(document, sheetId) is { } record
            ? new ElectricSheet(id, DataSheetText.Read(record.Text).Sheet!, DataValues.InEffect(record)) : null)];

    // The largest radius that one of the wires needs. One wire with no known size gives no radius.
    internal static (double? Radius, string? From) SheetRadius(Document document, WirePathRecord path)
    {
        List<(double? Radius, string From)> each = [.. Sheets(document, path).Select(sheet => sheet?.Number("bendRadius").High is { } own ? (own, "sheet")
            : ((double?)(DiametersOfBend * sheet?.Number("outerDiameter").High), "diameter"))];
        return each.Any(one => one.Radius is null) ? (null, null) : each.MaxBy(one => one.Radius);
    }
}
