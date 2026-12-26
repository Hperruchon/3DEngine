using System.Text.Json.Serialization;
using Design.Contracts;
using Design.Contracts.Joints;

namespace Design.Core.Queries;

// ADR-0195 items 1 to 5 (phase K12a, TASK-0490): the travel of a pivot from its lower limit to its upper limit. The query turns the
// child of the joint and each body under it in memory and changes nothing: no command, no fork. Tolerance is the gap in
// millimetres at which the travel stops at a contact, 0.01 mm by default.
public sealed record CheckTravelQuery : Query
{
    public override string Name => "CheckTravel";
    public override int SchemaVersion => 1;

    public required Guid JointId { get; init; }
    public double? Tolerance { get; init; }

    // ADR-0206 item 6 (phase K24, TASK-0493): the most tests of one sample, the limit of one pair check. A client cannot give it,
    // because the binder knows no such parameter; a test gives a smaller limit.
    internal long WorkLimit { get; init; } = CheckInterferenceQueryHandler.WorkLimit;

    // ADR-0619 item 7: the most cells and the most distances of the turn of a pivot. A test gives a smaller limit.
    internal int CellLimit { get; init; } = TravelCells.CellLimit;
    internal long DistanceLimit { get; init; } = TravelCells.DistanceLimit;
}

// ADR-0195 item 4: the answer of a travel. Free is true when no body that turns comes within the tolerance of a body that does
// not turn, from the lower to the upper limit. Else Contact is the first value of the joint found with a gap of at most the tolerance; no
// contact comes before it. MovingBodyId and FixedBodyId are the pair there, and Gap its gap in millimetres. A body that lies on another
// one at a limit of a pivot, and that goes away from it in at most 1 mm of travel, may touch it there (ADR-0619 item 5). Samples is the count of the
// places that the travel looked at: of a pivot its cells plus one (ADR-0619). Radius is the largest distance in millimetres of a point that
// turns from the axis, and Tolerance the tolerance of the travel. Lower and Upper are the limits of the joint as directions of a
// length of one.
// ADR-0807 item 6 (row S3.2, TASK-1626): WaitingJoints are the waiting joints between a body that moves and a body that does not. The travel
// leaves them out, so each body behind them stays where it is. Transmissions are the ones that would move another
// joint too, which the travel does not do. With one of the two, Free is null when no contact is found: the travel is not verified.
public sealed record TravelInfo(
    Guid JointId,
    bool? Free,
    JointValue? Contact,
    Guid? MovingBodyId,
    Guid? FixedBodyId,
    double? Gap,
    int Samples,
    double Radius,
    double Tolerance,
    JointValue Lower,
    JointValue Upper)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<Guid>? WaitingJoints { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<Guid>? Transmissions { get; init; }

    // ADR-0618 item 6 (row B5.5, TASK-1229): the hooks of a lid that bend past their bumps on the way, up to the contact when there is one. The two bodies
    // overlap there on purpose. The travel does not say that the arms hold it.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<CatchTouch>? Catches { get; init; }

    // ADR-0619 item 7 (row B5.11, TASK-1637): a limit of the calculation stopped the travel of a pivot. The travel is proved from the lower limit up to this
    // value only. With no contact, Free is null: the travel is not verified.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JointValue? VerifiedTo { get; init; }

    // ADR-0859 (phase P0.536): the short and shallow overlaps that the child of a slider passes on its way, up to the contact when there is one. Two shapes pass
    // over each other there as a catch can do. No calculation knows if a part bends enough, so with no contact, Free is null.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<ShallowTouch>? Shallow { get; init; }
}

// ADR-0859: a moving body passes over a still one between two values of the slider, in mm. Depth is the bend across the way that frees them, in mm.
public sealed record ShallowTouch(Guid MovingBodyId, Guid FixedBodyId, double From, double To, double Depth);
