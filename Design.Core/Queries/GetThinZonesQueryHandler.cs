using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Features;
using Design.Mechanics.Bars;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0407 (row S4.2, TASK-0820): the query GetThinZones. ThinZones finds the zones in the solid, and Plate has the laws. The part in the serial
// section reads the solid, its round faces and the values of its material (ADR-0276).
public sealed class GetThinZonesQueryHandler : IQueryHandler, ISplitQueryHandler
{
    public string QueryName => "GetThinZones";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
            ["force"] = new("number", Unit: UnitKinds.Force),
        };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid"),
            ["zones"] = new("array"),
            ["complete"] = new("boolean"),
            ["condition"] = new("string"),
            ["notCounted"] = new("array"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new GetThinZonesQuery
    {
        QueryId = input.QueryId,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        Force = input.Parameters.GetValueOrDefault("force") as double?,
    };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => SplitQuery.Whole(this, query, document, backend, ct);

    public Func<CancellationToken, QueryHandlerResult> Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var asked = (GetThinZonesQuery)query;
        if (asked.Force is { } force && !(force is > 0 and < 1e9))
            return CheckBendingQueryHandler.Refused(DiagnosticCodes.CheckForceInvalid, "The force on the face of a thin zone is above 0, in newtons.");
        var (solid, error) = MeasureTarget.SolidOf(document, asked.BodyId);
        if (solid is null)
            return SplitQuery.Done(QueryHandlerResult.Failure(error!));
        if (solid.Polygons.Count > CheckInterferenceQueryHandler.PieceLimit)
            return CheckBendingQueryHandler.Refused(DiagnosticCodes.CheckWorkLimit, $"The body '{asked.BodyId}' has {solid.Polygons.Count} pieces, above the limit of {CheckInterferenceQueryHandler.PieceLimit}. Give a body with fewer facets.");
        var (matter, reason) = CheckBendingQueryHandler.MatterOf(document, document.Bodies.First(body => body.Handle.Id == asked.BodyId));
        var curves = KernelProjection.Curves(document, asked.BodyId);
        return token =>
        {
            var (zones, complete) = ThinZones.Find(solid, curves, token);
            return QueryHandlerResult.Success(new ThinZonesInfo(asked.BodyId, [.. zones.Select(zone => Answer(zone, asked.Force, matter, reason))], complete, matter?.Condition, ThinZoneWords.NotCounted));
        };
    }

    private static ThinZone Answer(ThinZones.Zone zone, double? force, CheckBendingQueryHandler.Matter? matter, string? reason)
    {
        var (bend, whyNoBend) = Bend(zone, force, matter, reason);
        var (least, most, whyNoBuckle) = Buckle(zone, matter, reason);
        return new(zone.Kind, zone.HeldEdges, zone.Length, zone.Width, zone.Thickness, zone.Thinnest, zone.Face, zone.Opposite, new(zone.Middle[0], zone.Middle[1], zone.Middle[2]),
            bend.Low, bend.High, whyNoBend, least, most, whyNoBuckle);
    }

    private static readonly LowHigh NoNumber = new(null, null, null, ValueState.Unknown);

    // What stops each law: the shape of the zone, then the values of the material.
    private static List<string> Stops(ThinZones.Zone zone, CheckBendingQueryHandler.Matter? matter, string? reason)
    {
        List<string> stops = [.. zone.Shape];
        if (matter is null)
            stops.Add(reason!);
        // A sparse filling that nobody named makes a thick zone or a thick holder softer than its material (ADR-0803).
        else if (!matter.FillingIsKnown && zone.Along.Concat(zone.Across).Select(holder => Math.Min(holder.Width, holder.Height)).Append(zone.Thickness).Max() > HeldBar.ClosedThicknessMm + 1e-6)
            stops.Add(ThinZoneWords.NoFilling);
        if (zone.Along.Concat(zone.Across).Select(holder => holder.Span).Append(zone.Length).Append(zone.Width).Max() > HeldBar.LargestMm)
            stops.Add(ThinZoneWords.TooLarge);
        if (stops.Count == 0 && !(HeldBar.MadeSize(zone.Thickness).Low > 0))
            stops.Add(ThinZoneWords.Thickness);
        return stops;
    }

    private static (LowHigh Bend, IReadOnlyList<string> Reasons) Bend(ThinZones.Zone zone, double? force, CheckBendingQueryHandler.Matter? matter, string? reason)
    {
        if (zone.Kind == ThinZoneWords.Tongue)
            return (NoNumber, [ThinZoneWords.CheckBending]);
        if (zone.Kind is not (ThinZoneWords.Panel or ThinZoneWords.Bridge))
            return (NoNumber, [ThinZoneWords.NoLaw]);
        var stops = Stops(zone, matter, reason);
        var clean = stops.Count == 0;
        if (clean && zone is { Kind: ThinZoneWords.Panel, Ring: 0 })
            stops.Add(ThinZoneWords.LooseHolder);
        if (force is null)
            stops.Add(ThinZoneWords.NoForce);
        var (longest, shortest) = zone.Kind == ThinZoneWords.Panel ? (Math.Max(zone.Length, zone.Width), Math.Min(zone.Length, zone.Width)) : (zone.Width, zone.Length);
        var (length, width, thickness) = (HeldBar.MadeSize(shortest), HeldBar.MadeSize(longest), HeldBar.MadeSize(zone.Thickness));
        if (clean && !(length.DividedBy(thickness).Low >= (zone.Kind == ThinZoneWords.Panel ? Plate.ThinPlate : Plate.ThinBar)))
            stops.Add(ThinZoneWords.Thickness);
        if (stops.Count > 0)
            return (NoNumber, stops);

        var newtons = new LowHigh(force, force, force, ValueState.Typed);
        var (stiffness, contraction) = (matter!.Stiffness, matter.SideContraction);
        // The app does not know which holder is still, so the one with the largest bend counts.
        LowHigh Sag(IReadOnlyList<ThinZones.Holder> holders, double part) => holders.Select(holder => Plate.HolderBend(newtons.Times(LowHigh.Exact(part)), HeldBar.MadeSize(holder.Span),
            HeldBar.MadeSize(holder.Width), HeldBar.MadeSize(holder.Height), stiffness, contraction)).MaxBy(sag => sag.High ?? double.MaxValue)!;
        // One side of the ring is still. The two bars beside it carry the last one.
        LowHigh Round(double way, IReadOnlyList<ThinZones.Holder> ends, IReadOnlyList<ThinZones.Holder> bars) => Sag(ends, 1).Plus(Plate.RingBend(newtons,
            HeldBar.MadeSize(way + ends.Max(end => end.Width)), HeldBar.MadeSize(bars.Min(bar => bar.Width)), HeldBar.MadeSize(zone.Ring), stiffness, contraction));
        var bend = zone.Kind == ThinZoneWords.Panel
            ? Plate.PanelBend(newtons, width, length, thickness, stiffness, contraction,
                new[] { Round(zone.Length, zone.Along, zone.Across), Round(zone.Width, zone.Across, zone.Along) }.MaxBy(sag => sag.High ?? double.MaxValue)!)
            : Plate.BridgeBend(newtons, length, width, thickness, stiffness, contraction, Sag(zone.Along, 2), Twist(zone, matter));
        return bend.High is null ? (NoNumber, [ThinZoneWords.LargeBend]) : (bend, []);
    }

    // How far the softest holder turns.
    private static LowHigh Twist(ThinZones.Zone zone, CheckBendingQueryHandler.Matter matter)
        => zone.Along.Select(holder => Plate.HolderTwist(HeldBar.MadeSize(holder.Span), HeldBar.MadeSize(zone.Width), HeldBar.MadeSize(holder.Width), HeldBar.MadeSize(holder.Height),
            matter.Stiffness, matter.SideContraction)).MaxBy(twist => twist.High ?? double.MaxValue)!;

    // The low side has one held end and one end that moves, and the high side two held ends. The other holder of a bridge can give way to the side, so its low side
    // is the one of a tongue. The held end turns with its holder: 1 / P is at most the sum for a held end and for a stiff bar on this holder (Dunkerley).
    private static (double? Low, double? High, IReadOnlyList<string> Reasons) Buckle(ThinZones.Zone zone, CheckBendingQueryHandler.Matter? matter, string? reason)
    {
        if (zone.Kind is not (ThinZoneWords.Tongue or ThinZoneWords.Bridge))
            return (null, null, [ThinZoneWords.NoLaw]);
        var stops = Stops(zone, matter, reason);
        if (stops.Count > 0)
            return (null, null, stops);

        var (length, width, thickness) = (HeldBar.MadeSize(zone.Length), HeldBar.MadeSize(zone.Width), HeldBar.MadeSize(zone.Thickness));
        // The part behind the held end gives way (resistance.md, A5): the bar acts as a longer and softer one. A wide bar is stiffer, because it cannot
        // contract across.
        var soft = matter!.Stiffness.Times(new(0.9, 1, LowHigh.Exact(1).DividedBy(LowHigh.Exact(1).Minus(matter.SideContraction.Times(matter.SideContraction))).High, ValueState.Chosen));
        var longer = Bar.HeldLength(length, LowHigh.Exact(zone.Thickness), LowHigh.Exact(zone.Along.Min(holder => Math.Min(holder.Width, holder.Height))));
        if (longer.High is null)
            return (null, null, [ThinZoneWords.ThinHolder]);
        var low = Plate.BucklingForce(longer, width, thickness, soft, 0.25, matter.StretchLimit).Low is { } still
            ? still / (1 + (still * length.High * Twist(zone, matter).High)) : null;
        var high = Plate.BucklingForce(length, width, thickness, soft, 4, matter.StretchLimit).High;
        return low is null || high is null ? (null, null, [ThinZoneWords.MaterialFirst]) : (low, high, []);
    }
}
