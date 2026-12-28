using Design.Contracts;
using Design.Contracts.Joints;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Core.Mechanics;

// ADR-0809 items 1 and 2: the bodies that tight joints tie to a held body, and their joints. Part 0 is the ground, and the bodies follow it in the order of the walk.
internal sealed class MachineTree
{
    private const double FullTurn = 2 * Math.PI;

    // An angle comes back from its cosine and its sine with an error of some 1e-16.
    private const double Tiny = 1e-9;

    // Piece is the first part of the piece that moves as one. Reach is null for a part that stands still.
    private sealed record Place(int Part, int Piece, MachineReach? Reach);

    private readonly Dictionary<Guid, Place> places = [];

    public List<Guid> Bodies { get; } = [];

    public List<MachineJoint> Joints { get; } = [];

    // The joints that arrive at a body which has its place already.
    public List<JointRecord> Closing { get; } = [];

    public bool Has(Guid body) => places.ContainsKey(body);

    public bool Moves(Guid body) => places.GetValueOrDefault(body)?.Reach is not null;

    public MachineReach ReachOf(Guid body) => places[body].Reach!;

    public bool AreOnePiece(Guid first, Guid second) => places.TryGetValue(first, out var a) && places.TryGetValue(second, out var b) && a.Piece == b.Piece;

    public int? JointOf(Guid joint) => Joints.FindIndex(item => item.JointId == joint) is var index and >= 0 ? index : null;

    public static MachineTree Of(IReadOnlyList<Guid> held, IReadOnlyList<JointRecord> edges, IReadOnlyDictionary<Guid, BodyRecord> live, Find find)
    {
        var tree = new MachineTree();
        foreach (var body in held)
        {
            tree.Add(body, 0, null);
            tree.Joints.Add(new(null, new("held:" + body, JointKind.Fixed, 0, tree.Bodies.Count, new(default, new(1, 0, 0, 0)), new(default, new(1, 0, 0, 0))), 0, 0, 0));
        }

        var used = new HashSet<Guid>();
        for (var at = 0; at < tree.Bodies.Count; at++)
        {
            var body = tree.Bodies[at];
            foreach (var edge in edges.Where(edge => (edge.ParentBodyId == body || edge.ChildBodyId == body) && used.Add(edge.Id)))
                tree.Follow(edge, body, live, find);
        }

        return tree;
    }

    private void Add(Guid body, int piece, MachineReach? reach)
    {
        Bodies.Add(body);
        places[body] = new(Bodies.Count, piece, reach);
    }

    private void Follow(JointRecord edge, Guid from, IReadOnlyDictionary<Guid, BodyRecord> live, Find find)
    {
        var to = edge.ParentBodyId == from ? edge.ChildBodyId : edge.ParentBodyId;
        if (Has(to))
        {
            Closing.Add(edge);
            return;
        }

        var frame = Frame(Placements.Compose(Placements.Of(live[edge.ParentBodyId]), JointTree.Placement(edge.Parent.Frame)));
        var (kind, now, low, high) = Values(edge);
        if (!JointTree.InLimits(edge.Kind, edge.Value, edge.Limits))
            find(MachineWords.OutOfStops, Verdict.NotVerified, [edge.Id]);

        var parent = places[from];
        if (JointKinds.Of(kind, @fixed: true, pivot: false, slider: false))
            Add(to, parent.Piece, parent.Reach);
        else
            Add(to, Bodies.Count + 1, MachineReach.After(parent.Reach, frame.Position, JointKinds.Of(kind, @fixed: false, pivot: false, slider: true) ? Math.Max(Math.Abs(low - now), Math.Abs(high - now)) : 0));

        // The child goes along the axis z of the frame of the parent. Its own frame is that frame after the move of now, because the two bodies are at their places of now.
        var axis = new Vector3D(0, 0, 1);
        var child = kind switch
        {
            JointKind.Pivot => frame with { Turn = frame.Turn * UnitQuaternion.About(axis, now) },
            JointKind.Slider => frame with { Position = frame.Position + frame.Turn * axis * now },
            JointKind.Fixed => frame,
            _ => throw JointKinds.Unknown(kind.ToString()),
        };
        Joints.Add(new(edge.Id, new("joint:" + edge.Id, kind, places[edge.ParentBodyId].Part, places[edge.ChildBodyId].Part, frame, child), now, low, high));
    }

    private static JointFrame Frame(BodyPlacement placement)
    {
        var (w, x, y, z) = (placement.Qw, placement.Qx, placement.Qy, placement.Qz);
        var length = Math.Sqrt(w * w + x * x + y * y + z * z);
        return new(new Vector3D(placement.Dx, placement.Dy, placement.Dz) * 1e-3, new(w / length, x / length, y / length, z / length));
    }

    // The value and the stops, in rad or in m. A planar joint counts as fixed at its place.
    internal static (JointKind Kind, double Now, double Low, double High) Values(JointRecord joint)
    {
        var (value, limits) = (joint.Value, joint.Limits);
        // A planar joint, a ball and a turning slide count as fixed here, and MachineReader says so (CountedAsFixed, FreeCountedAsFixed).
        var kind = JointKinds.Of(joint.Kind, @fixed: JointKind.Fixed, pivot: JointKind.Pivot, slider: JointKind.Slider, planar: JointKind.Fixed, ball: JointKind.Fixed, turningSlide: JointKind.Fixed);
        if (JointKinds.Of(kind, @fixed: false, pivot: false, slider: true))
            return (JointKind.Slider, value.Distance / 1000, limits?.Lower.Distance / 1000 ?? double.NegativeInfinity, limits?.Upper.Distance / 1000 ?? double.PositiveInfinity);
        if (JointKinds.Of(kind, @fixed: true, pivot: false, slider: false))
            return (JointKind.Fixed, 0, 0, 0);
        if (limits is null)
            return (JointKind.Pivot, Half(value), double.NegativeInfinity, double.PositiveInfinity);

        var (low, room, turn) = (Half(limits.Lower), Turn(limits.Lower, limits.Upper), Turn(limits.Lower, value));
        // JointTree.InLimits is exact. A value on a stop can pass it here by one rounding, and by one almost full turn at the low stop.
        if (turn > room && JointTree.InLimits(joint.Kind, value, limits))
            turn = turn - room < FullTurn - turn ? room : 0;
        // Stops of 160 and 460 degrees are -200 and 100, which hold 0. Stops of 0 and 360 hold it already.
        if (low > Tiny && low + room >= FullTurn - Tiny)
            low -= FullTurn;
        return (JointKind.Pivot, low + turn, low, low + room);
    }

    // What a spring permits on a pivot. The place that a person typed keeps its full turns, and the record of the pivot keeps none. Null when only this turn is near.
    internal static Verdict? OfTurn(double free, double now, double low, double high)
    {
        var stops = !double.IsInfinity(low);
        var (from, to) = stops ? (low, high) : (now, now);
        double Apart(double place) => Math.Max(0, Math.Max(from - place, place - to));
        // With stops of one full turn, the two ends are one place.
        var twoPlaces = stops && (high - low < Tiny || now - FullTurn >= low - Tiny || now + FullTurn <= high + Tiny);
        if (twoPlaces || Math.Min(Apart(free - FullTurn), Apart(free + FullTurn)) <= Apart(free) + Tiny)
            return Verdict.NotVerified;
        // With no stops, nothing says that the pivot did not make some full turns.
        return stops ? null : Verdict.Depends;
    }

    // The angle above -180 and at most 180 degrees.
    private static double Half(JointValue value) => MeasureCurve.Angle(value.Cos, value.Sin) is var angle && angle > Math.PI + Tiny ? angle - FullTurn : angle;

    // The turn from one direction to another, counterclockwise.
    private static double Turn(JointValue from, JointValue to) => MeasureCurve.Angle(from.Cos * to.Cos + from.Sin * to.Sin, from.Cos * to.Sin - from.Sin * to.Cos);
}
