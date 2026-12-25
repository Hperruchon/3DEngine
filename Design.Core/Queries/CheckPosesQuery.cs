using System.Text.Json.Serialization;
using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0215 items 1 to 6 (phase K28 step 2, TASK-0524): the pair check of a sequence of poses. Each pose gives values to joints of
// the Document; the query places the bodies of each pose in memory and checks their pairs. It changes nothing: no command, no
// entry in the log and no fork. A parameter of a query is flat (ADR-0016), so each list is one text:
// - Poses: the poses separated by '|', at most PoseLimit. A pose is a list of values separated by ',': "jointId:cos:sin" for a
//   pivot and "jointId:distance" for a slider. An empty pose is the Document as it is. A joint that a pose does not name keeps
//   its value in the Document.
// - BodyIds: the bodies to check, separated by commas, as in CheckInterference. With no value, each live body.
// - IntendedPairs: the pairs whose contact or overlap is intended, "a:b", separated by commas, as in CheckInterference. ADR-0239
//   item 4 (phase P11e, TASK-0552): a joint no longer adds the pair of its two bodies, so the pose checks that pair.
// - Margin: in millimetres, 1 by default. A pair whose boxes are apart by more than the margin on one axis is clear, with no
//   other test.
public sealed record CheckPosesQuery : Query
{
    public override string Name => "CheckPoses";
    public override int SchemaVersion => 1;

    public required string Poses { get; init; }
    public string? BodyIds { get; init; }
    public string? IntendedPairs { get; init; }
    public double? Margin { get; init; }

    // ADR-0215 item 4: the most tests of one pair of a pose, and of the test of the shells of one body: the limit of one pair check.
    // A client cannot give it; a test gives a smaller one.
    internal long WorkLimit { get; init; } = CheckInterferenceQueryHandler.WorkLimit;
}

// ADR-0215 item 5: the answer for one pose. State is "checked", or "limit" when the tests of a pair or of a body passed the limit
// of one check: Limited holds each such pair, and a body whose shells passed it is the pair of the body with itself; such a pair
// has no answer. State is "not-verified" when a waiting joint or a transmission decides (ADR-0807 item 6). Faults holds each pair that overlaps and is not intended. Near holds each other pair that the pose checked with a gap of at most the margin. Closest
// is the pair of the smallest gap that the pose checked and that is not a fault, or null. Clear is the count of the pairs whose
// boxes are apart by more than the margin, Intended the count of the intended pairs, which the pose does not check, and Checked
// the count of the pairs that it checked. Work is the count of the tests of the pose (item 4). Each answer is of the
// pose, and not of the path between two poses.
public sealed record PoseCheck(
    int Index,
    string State,
    IReadOnlyList<PairCheck> Faults,
    IReadOnlyList<PairCheck> Near,
    PairCheck? Closest,
    int Clear,
    int Intended,
    int Checked,
    long Work,
    IReadOnlyList<PairIds> Limited)
{
    // ADR-0807 item 6 (row S3.2, TASK-1626): the waiting joints of a body that the pose moves. The pose leaves them out, so it does not know
    // if the bodies behind them can be there, and its state is "not-verified" in place of "checked".
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<Guid>? WaitingJoints { get; init; }

    // ADR-0807 item 6: the transmissions from a joint of the pose to a joint that the pose gives no value. The state is "not-verified" then too.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<Guid>? Transmissions { get; init; }
}

// ADR-0215 item 5: a pair of bodies with no answer, A before B in the order of the bodies of the check.
public sealed record PairIds(Guid BodyIdA, Guid BodyIdB);

// The answer of the query: one PoseCheck for each pose, in the order of Poses, and the margin in millimetres.
public sealed record PosesInfo(IReadOnlyList<PoseCheck> Poses, double Margin);
