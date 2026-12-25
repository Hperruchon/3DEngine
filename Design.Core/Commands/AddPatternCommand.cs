using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0263 item 1 (phase K21, TASK-0579): makes a pattern of a live body in one step. Each copy is an instance of the source
// at its own placement. Kind is "linear", "grid" or "radial". Count is the count of places along the first direction,
// the source included. A linear pattern moves each copy by (Dx, Dy, Dz) from the copy before it. A grid pattern also has Count2
// places along (Ex, Ey, Ez). A radial pattern turns each copy by the quaternion (Qw, Qx, Qy, Qz) about the point (Cx, Cy, Cz)
// from the copy before it. The log holds the numbers of one step and no angle (CLAUDE.md, determinism rule 2).
public sealed record AddPatternCommand : Command
{
    public override string Name => "AddPattern";
    public override int SchemaVersion => 1;

    public const string Linear = "linear";
    public const string Grid = "grid";
    public const string Radial = "radial";

    public required Guid SourceId { get; init; }
    public required string Kind { get; init; }
    public required long Count { get; init; }
    public double? Dx { get; init; }
    public double? Dy { get; init; }
    public double? Dz { get; init; }
    public long? Count2 { get; init; }
    public double? Ex { get; init; }
    public double? Ey { get; init; }
    public double? Ez { get; init; }
    public double? Qw { get; init; }
    public double? Qx { get; init; }
    public double? Qy { get; init; }
    public double? Qz { get; init; }
    public double? Cx { get; init; }
    public double? Cy { get; init; }
    public double? Cz { get; init; }
}
