using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0264 item 1 (row K20, TASK-0580): the check that a tool reaches a screw. The tool is a cylinder of the diameter Diameter on
// the axis of the screw ScrewId, from the top of the head away from the seat, of the length Length, in mm. Pose is the state of
// the assembly to check: one pose in the form of CheckPoses, "jointId:cos:sin" or "jointId:distance" separated by ','. With no
// value, or an empty text, the query checks the Document as it is.
public sealed record CheckToolAccessQuery : Query
{
    public override string Name => "CheckToolAccess";
    public override int SchemaVersion => 1;

    public required Guid ScrewId { get; init; }
    public required double Diameter { get; init; }
    public required double Length { get; init; }
    public string? Pose { get; init; }
}

// ADR-0264 item 2: one body in the cylinder of the tool. Distance is the distance along the axis from the top of the head to the
// nearest material of the body in the cylinder, in mm.
public sealed record ToolObstacle(Guid BodyId, double Distance);

// ADR-0264 items 1 and 2: Outcome is pass, fail or undecided (a screw with no place now, a body that the check cannot read, or a tool with no straight way to its place; Fault says why). Obstacles are in the
// order of Distance.
public sealed record ToolAccessInfo(Guid ScrewId, string Outcome, IReadOnlyList<ToolObstacle> Obstacles, string? Fault);
