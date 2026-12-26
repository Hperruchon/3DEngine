using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Kernel;
using Design.Mechanics.Bars;

namespace Design.Core.Queries;

// ADR-0407 (row S4.2, TASK-0820): the thin zones of a body, with how far each one bends and the force along it at which it goes out to the side.
public sealed record GetThinZonesQuery : Query
{
    public override string Name => "GetThinZones";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }

    // N. The same force for each zone, spread evenly on its whole face, its own weight included. Null gives no bend.
    public double? Force { get; init; }
}

// One zone, as it is drawn, in mm. Kind is a word of ThinZoneWords. Length goes from held side to held side, or from the held side to the free
// one. Thickness is the one between Face and Opposite, and Thinnest is the smallest one in the zone: null when a sloped face crosses it. Bend is in mm, for a
// short load, for the ends of what holds the zone. Buckle is in N: the force along Length at which a straight zone goes out to the side. A side that is not
// known is null, and then the reasons say why.
public sealed record ThinZone(
    string Kind,
    int HeldEdges,
    double Length,
    double Width,
    double Thickness,
    double? Thinnest,
    FaceTag Face,
    FaceTag Opposite,
    DatumPoint Middle,
    double? BendLow,
    double? BendHigh,
    IReadOnlyList<string> BendReasons,
    double? BuckleLow,
    double? BuckleHigh,
    IReadOnlyList<string> BuckleReasons);

// The largest zone comes first. Complete is false when the body needs too much work: then a zone can be missing.
public sealed record ThinZonesInfo(Guid BodyId, IReadOnlyList<ThinZone> Zones, bool Complete, string? Condition, IReadOnlyList<string> NotCounted);

public static class ThinZoneWords
{
    // The kinds, by the held edges: none, one, two opposite, two adjacent, three, four.
    public const string Plate = "plate", Tongue = "tongue", Bridge = "bridge", Corner = "corner", Wall = "wall", Panel = "panel";

    // Why the zone is not a clean rectangle between thick holders.
    public const string NotRectangle = "not-rectangle", PartlyHeld = "partly-held", Steps = "steps", Sloped = "sloped", ThinHolder = "thin-holder";

    // The holders of a bridge or of a panel are blocks that no thick material joins, so one of them can be a free block at the end of a bar.
    public const string LooseHolder = "loose-holder";

    // Why there is no number: no law for this kind, a law that CheckBending has, no force, a filling that nobody gave, a size that the errors of making do not cover, a zone with a thickness that the law does
    // not cover or with a large bend, a material that gives way before the zone goes out to the side.
    public const string NoLaw = "no-law", CheckBending = "check-bending", NoForce = "no-force", NoFilling = "no-filling", TooLarge = HeldBar.TooLarge, Thickness = "thickness", LargeBend = "large-bend",
        MaterialFirst = "material-first";

    // The limits that are the same for each body. A zone that is not straight goes out to the side below the force of a straight one.
    public static IReadOnlyList<string> NotCounted { get; } = [.. BendingWords.NotCounted, "not-straight", "holder-moves"];
}
