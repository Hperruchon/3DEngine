using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0414 (row S6.3, TASK-0833): does the wire of a path follow the joints that it goes through, for their whole travel. FirstPoint: the index of the path point
// of the first clamp, to ask about one section only. FreeLength: the length of the wire between the two clamps of that section, in mm.
public sealed record CheckWireMotionQuery : Query
{
    public override string Name => "CheckWireMotion";
    public override int SchemaVersion => 1;

    public required Guid WirePathId { get; init; }
    public long? FirstPoint { get; init; }
    public double? FreeLength { get; init; }
}

// One reason of the word, with the part of the travel in degrees of the joint, and its bodies.
// "short": the wire is too short, and Value is the missing length at this angle. "tube": the wire can touch the body. "bend": the wire can bend too much, or bends too much for sure at one angle;
// Value is the largest radius of its arcs, in mm. "not-flat": the clamps do not hold the wire in one plane at right angles to the axis, so nobody knows its bend. "twist": Value is in degrees for each metre.
// "other-joints": another joint of the project can move a body into the wire. "clamp-direction": no drawn point gives the direction of the wire in a clamp. "bend-radius-missing", "diameter-unknown",
// "body-unread", "body-missing", "too-much-work": the check could not run. "several-joints", "joint-kind", "limits-missing", "joint-loose", "joint-loop": the check does not know the travel.
public sealed record WireMotionFinding(string Verdict, string Reason, double? FromAngle, double? ToAngle, double? Value, IReadOnlyList<Guid> BodyIds);

// The wire between two clamps in a row that a joint moves. The points are indexes in the path. LargestDistance: between the two clamps, at the angle LargestDistanceAngle. Twist: in degrees for each metre, if
// the whole turn of the joint goes into the wire. Inputs holds the numbers that limit the word.
public sealed record WireMotionSection(string Verdict, IReadOnlyList<WireMotionFinding> Findings, int FirstPoint, int LastPoint, Guid? JointId, double? FreeLength, double? LargestDistance,
    double? LargestDistanceAngle, double? Twist, IReadOnlyList<ElectricInput> Inputs);

// Sections is empty, and the word is "not-verified", when no joint moves the wire. Life is always "unknown": no sheet tells how many times a wire can bend.
public sealed record WireMotionInfo(string Verdict, IReadOnlyList<WireMotionSection> Sections, string Life);
