using Design.Contracts;
using Design.Contracts.Joints;
using Design.Contracts.Wiring;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Design.Core.Wiring;

// The wire between two clamps in a row that a joint moves. First and Last are indexes in the points of the path. Moves holds the bodies that turn with the joint.
// Fault: why the travel is not known, and then Joint is null when it is not one joint.
internal sealed record WireSection(int First, int Last, JointRecord? Joint, HashSet<Guid> Moves, string? Fault)
{
    // The two end points of a path are in a plug, so they hold the wire as a clamp does.
    public static List<WireSection> Moving(Document document, WirePathRecord path, long? firstPoint)
    {
        List<int> clamps = [.. Enumerable.Range(0, path.Points.Count).Where(i => i == 0 || i == path.Points.Count - 1 || path.Points[i].Clamp)];
        // A loose joint still holds its two bodies in the machine, so it counts here.
        List<JointRecord> held = [.. document.Joints.Select(joint => joint with { State = JointRecord.Tight })];
        var joints = document.Joints.Where(joint => !JointKinds.Of(joint.Kind, @fixed: true, pivot: false, slider: false, planar: false, ball: false, turningSlide: false)).ToList().ConvertAll(joint => (Joint: joint, Moves: Below(document, held, joint.ChildBodyId)));
        List<WireSection> sections = [];
        foreach (var (first, last) in clamps.Zip(clamps.Skip(1)))
        {
            if (firstPoint is { } asked && asked != first)
                continue;
            if (Body(first) is not { } a || Body(last) is not { } b)
            {
                sections.Add(new(first, last, null, [], WirePlan.BodyMissing));
                continue;
            }

            var between = joints.FindAll(one => one.Moves.Contains(a) != one.Moves.Contains(b));
            if (between.Count == 1)
                sections.Add(new(first, last, between[0].Joint, between[0].Moves, FaultOf(document, between[0].Joint, between[0].Moves)));
            else if (between.Count > 1)
                sections.Add(new(first, last, null, [], "several-joints"));
        }

        return sections;

        Guid? Body(int point) => MotionResults.BodyOf(document, path.Points[point].BodyId)?.Handle.Id;
    }

    private static HashSet<Guid> Below(Document document, IReadOnlyCollection<JointRecord> joints, Guid child)
        => [child, .. JointTree.Subtree(document, joints, child, BodyPlacement.Identity).Select(one => one.Body.Handle.Id)];

    private static string? FaultOf(Document document, JointRecord joint, HashSet<Guid> moves)
        => !JointKinds.Of(joint.Kind, @fixed: false, pivot: true, slider: false, planar: false, ball: false, turningSlide: false) ? "joint-kind"
            : MotionResults.BodyOf(document, joint.ParentBodyId) is null ? WirePlan.BodyMissing
            : joint.Limits is null ? "limits-missing"
            : JointTree.SeveralParentsBelow(document, joint.ChildBodyId) is not null ? "joint-loop"
            : joint.State != JointRecord.Tight || !Below(document, document.Joints, joint.ChildBodyId).SetEquals(moves) ? "joint-loose" : null;
}
