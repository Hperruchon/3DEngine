using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0256 (row K18, TASK-0572): the check of the screws of the Document. ScrewId gives one screw; with no value the query checks
// each screw.
public sealed record CheckScrewsQuery : Query
{
    public override string Name => "CheckScrews";
    public override int SchemaVersion => 1;

    public Guid? ScrewId { get; init; }
}

// ADR-0256 item 2: one body on the axis of the shank. From and To are the distances along the axis from the origin of the screw
// (GetScrews), in mm, of the part of the shank in the body. Class is clearance, tapped or overlap (ScrewTable). HoleDiameter
// is the diameter of the hole of the body on the axis, or null when the shank enters the material of the body with no hole there.
public sealed record ScrewCrossing(Guid BodyId, string Class, double? HoleDiameter, double From, double To);

// ADR-0256 items 1 to 5: the check of one screw. Outcome is pass, fail or undecided (a screw with no place now, or a body that the check cannot read; Fault says why).
// Bodies are in the order of From. Engagement is the length of the shortest screw of its size (ADR-0875) in tapped holes, and it also counts the part
// where a hole is open on a side. HeadSeated is true when the hole at the seat is smaller than the head and no material is in the space of the
// head (ADR-0305 item 3). TipBlocked is true when the shank reaches the end of a blind hole.
public sealed record ScrewCheck(Guid ScrewId, string Outcome, IReadOnlyList<ScrewCrossing> Bodies, double Engagement, bool HeadSeated, bool TipBlocked, string? Fault,
    ScrewHoldInfo? Hold = null);

// ADR-0882 (row B11.5): the force along its axis that the screw holds, in N, calculated and not measured, for a short time at room temperature. The engagements are the
// thread that holds for sure and the longest thread, and Needed is the length that a plastic needs, in mm. LowN and HighN are null when no value proves them.
// Weakest is the mode of failure (ScrewHold) that gives LowN, or HighN when LowN is null. Skipped gives each mode with no sure low side, or "fit" alone when the screw
// does not pass, so no force is calculated.
public sealed record ScrewHoldInfo(double EngagementLow, double EngagementHigh, double Needed, double? LowN, double? HighN, string? Weakest, IReadOnlyList<string> Skipped);

// The result of CheckScrews: one check for each screw, in the order of the log.
public sealed record ScrewChecksInfo(IReadOnlyList<ScrewCheck> Screws);
