using System.Numerics;
using Client.App.Ui;
using Design.Contracts.Joints;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Values;

namespace Client.App;

using Place = (double X, double Y, double Z);

// Row S6.4 (TASK-1694, EL-20): the parts and the wire at one angle of the joint that the wire goes through. This is a picture only: the project does not change.
internal sealed partial class WindowDispatch
{
    private JointsInfo? _wireJoints;
    private TransmissionsInfo? _wireTransmissions;

    // The place of each part that the shown angle moves, or null when no wire shows its travel.
    public IReadOnlyDictionary<Guid, (SessionMotion.Quaterniond Turn, Vector3 Shift)>? WirePoses { get; private set; }

    // After a change of the project the machine is at its place again.
    private void ReadTravel(WiringTool tool)
    {
        _wireJoints = _host.Session.Query<JointsInfo>(new GetJointsQuery()).GetAwaiter().GetResult().Result;
        _wireTransmissions = _host.Session.Query<TransmissionsInfo>(new GetTransmissionsQuery()).GetAwaiter().GetResult().Result;
        tool.Rest();
        tool.TravelOf = id => JointOf(id) is { Limits: { } limits } joint && JointKinds.Of(joint.Kind, @fixed: false, pivot: true, slider: false, planar: false, ball: false, turningSlide: false) && Turned(TurnHandle.Degrees(limits.Upper) - TurnHandle.Degrees(limits.Lower)) is > 0 and var sweep
            ? (TurnHandle.Degrees(limits.Lower), sweep) : null;
    }

    private JointRecord? JointOf(Guid id) => _wireJoints?.Joints.FirstOrDefault(joint => joint.Id == id);

    private static double Turned(double degrees) => degrees < 0 ? degrees + 360 : degrees;

    // The section whose travel shows. The page closed, another wire or a check that runs brings the machine back.
    private WireMotionSection? PoseWire(WiringTool tool)
    {
        WirePoses = null;
        tool.FaultLine = [];
        if (tool.Travel is not { } pose)
            return null;
        if (tool.Drawing is not { } id || tool.WireOf(id) is not { } wire || tool.PathOf(wire)?.WirePathId != pose.Path
            || tool.SectionsOf(pose.Path).FirstOrDefault(section => section.FirstPoint == pose.First) is not { JointId: { } of } shown || JointOf(of) is not { } joint || tool.TravelOf(of) is not { } way)
        {
            tool.Rest();
            return null;
        }

        // The angle counts from the lower stop, so the way from the present place does too.
        var now = way.Lower + Turned(TurnHandle.Degrees(joint.Value) - way.Lower);
        WirePoses = SessionMotion.Poses(_wireJoints!.Joints, [.. (_wireTransmissions?.Transmissions ?? []).Select(entry => entry.Transmission)], new() { [of] = pose.Angle - now }, _scene.PlacementOf);
        return shown;
    }

    // Between two clamps that move, the wire shows as the shortest line: nobody knows how a loose wire hangs. Each other point goes with its part.
    private IReadOnlyList<Place> PosedPoints(WiringTool tool, WirePathInfo path, WireMotionSection? shown)
    {
        var sections = tool.SectionsOf(path.WirePathId);
        var points = path.Points.Select(Moved).ToList();
        if (shown?.LastPoint < points.Count && shown.Findings.Any(finding => Verdicts.Of(finding.Verdict) == Verdict.Refused && finding.FromAngle <= tool.Travel!.Angle && finding.ToAngle >= tool.Travel.Angle))
            tool.FaultLine = WireMarks.Line(Camera, _port.Extent.width, _port.Extent.height, [points[shown.FirstPoint], points[shown.LastPoint]], []);
        return [.. points.Where((_, i) => !sections.Any(section => i > section.FirstPoint && i < section.LastPoint))];

        Place Moved(WirePointPlace point)
        {
            var at = PlaceOf(point);
            if (LiveOf(point.BodyId) is not { } body || !WirePoses!.TryGetValue(body, out var pose))
                return at;
            var moved = pose.Turn.Of(new Vector3((float)at.X, (float)at.Y, (float)at.Z)) + pose.Shift;
            return (moved.X, moved.Y, moved.Z);
        }
    }
}
