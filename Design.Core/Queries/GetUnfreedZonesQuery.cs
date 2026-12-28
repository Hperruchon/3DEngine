using Design.Contracts;

namespace Design.Core.Queries;

/// <summary>The zones of a body with a free base that keep their original faces: one for each step after the base (section 3 of forme-libre).</summary>
public sealed record GetUnfreedZonesQuery : Query
{
    public override string Name => "GetUnfreedZones";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }

    /// <summary>The step that Depth and Thickness are about.</summary>
    public Guid? StepId { get; init; }

    /// <summary>The depth of the cut that the person needs, in mm.</summary>
    public double? Depth { get; init; }

    /// <summary>A thickness of kept matter to try, in mm. Nothing is saved.</summary>
    public double? Thickness { get; init; }
}

/// <summary>What stays of the faces of one step. The sizes are in mm.</summary>
/// <param name="Answer">The word: good when all the faces stay, or when the useful depth covers the needed one.</param>
/// <param name="Reason">Null, "useful-depth" when the needed depth is the missing value, or "unknown-depth" when no depth can be given.</param>
/// <param name="UsefulDepth">The depth over which the cut keeps its whole section, or null when there is no such depth.</param>
/// <param name="WallBefore">The smallest distance from the cut to a face of the base before the pull, or null when there is none. It is a first thickness to try.</param>
/// <param name="Thickness">The thickness of the kept matter around the cut, 0 when there is none.</param>
/// <param name="Ledge">How far the kept matter stands out of the skin, or null when no matter is kept.</param>
public sealed record UnfreedZoneInfo(Guid StepId, string Name, string Answer, string? Reason, double? UsefulDepth, double? WallBefore, double Thickness, double? Ledge);

/// <summary>The answer of GetUnfreedZones.</summary>
public sealed record UnfreedZonesInfo(IReadOnlyList<UnfreedZoneInfo> Zones);
