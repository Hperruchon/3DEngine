using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0834 item 4 (row S5.13, TASK-1669): the drawn path of each wire, with its length and its bends.
public sealed record GetWirePathsQuery : Query
{
    public override string Name => "GetWirePaths";
    public override int SchemaVersion => 1;
}

// A point in the frame of the project, in millimetres. X, Y and Z are null when the body is not in the project now.
public sealed record WirePointPlace(Guid BodyId, double? X, double? Y, double? Z, bool Clamp, bool BodyMissing);

// A corner: PointIndex counts from 0 in the points. ArcStart is the distance from the corner to the start of its arc.
public sealed record WireBendInfo(int PointIndex, double TurnDegrees, double ArcStart, double ArcLength);

// State: "known", or why Length is null: "body-missing" and "no-room" name a point with PointIndex, "bend-radius-missing" asks for a radius or for the size of the wire.
// BendRadiusFrom: "typed", "sheet" or "diameter", which is 10 times the diameter of the wire. Slack is the wire kept at each end.
public sealed record WirePathInfo(Guid WirePathId, IReadOnlyList<Guid> ConnectionIds, IReadOnlyList<WirePointPlace> Points, IReadOnlyList<WireBendInfo> Bends,
    double? BendRadius, string? BendRadiusFrom, double Slack, double? Length, double? LengthToCut, string State, int? PointIndex);

// In the order of the log.
public sealed record WirePathsInfo(IReadOnlyList<WirePathInfo> Paths);
