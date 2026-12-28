using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
using Design.Contracts.Wiring;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Electric;
using Design.Kernel;
using Design.Values;

namespace Design.Core.Wiring;

// The wire of a path for the whole travel of the joints that it goes through (ADR-0414). It reads the Document in the constructor only, so the long part runs outside the section.
internal sealed class WireMotion
{
    // The rounding of the angle between the axis and a line that is drawn at right angles to it.
    private const double Flat = 1e-9;

    private sealed record Obstacle(Guid Id, CheckInterferenceQueryHandler.Part Part, double Depth);

    // Stay and Move are the two clamps in the coordinates of the axis of the joint, in the present position. The travel goes from Start to Start and Range, in radians from the present position.
    private sealed record Travel(WireSection Section, double Length, bool IsDrawn, BodyPlacement Axis, (double X, double Y, double Z) Stay, (double X, double Y, double Z) Move, double Start, double Range, double LowerDegrees,
        PlaneClamps? Clamps, string? BendFault, HashSet<Guid> Near)
    {
        public double Shown(double angle) => LowerDegrees + ((angle - Start) / SineCosine.Degree);
    }

    private readonly List<(WireSection Section, Travel? Travel)> _sections = [];
    private readonly List<Obstacle> _obstacles = [];
    private readonly HashSet<ElectricInput> _inputs = [];
    private readonly HashSet<Guid> _unread = [];
    private readonly double? _thick;
    private readonly double? _radius;
    private readonly double? _twistMax;
    private readonly bool _isRadiusAssumed;
    private readonly bool _hasOtherJoints;
    private readonly Guid _path;

    public WireMotion(Document document, IGeometryBackend backend, WirePathRecord path, List<WireSection> sections, double? freeLength)
    {
        _path = path.Id;
        var plan = WirePlan.Of(document, path);
        _sections = sections.ConvertAll(section => (section, section.Fault is null ? TravelOf(document, path, plan, section, freeLength) : null));
        if (_sections.TrueForAll(one => one.Travel is null))
            return;

        _hasOtherJoints = document.Joints.Count(joint => !JointKinds.Of(joint.Kind, @fixed: true, pivot: false, slider: false, planar: false, ball: false, turningSlide: false)) > 1;
        _thick = WireClearance.Together(document, path, _inputs).High;
        var sheets = WirePlan.Sheets(document, path);
        var typed = path.BendRadius is { } text ? ElectricSheet.Real(text) : null;
        var (own, _) = WirePlan.SheetRadius(document, path);
        (_radius, _twistMax) = (typed is null || own > typed ? own : typed, sheets.Min(sheet => sheet?.Number("twistMax").Low));
        _isRadiusAssumed = !(typed >= own) && sheets.Any(sheet => sheet?.Number("bendRadius") is not { High: not null, IsSupposed: false });
        if (_isRadiusAssumed)
            _inputs.Add(new("bendRadius", path.Id));

        foreach (var record in LogOrder.Bodies(document))
        {
            var id = record.Handle.Id;
            foreach (var travel in _sections.Select(one => one.Travel).OfType<Travel>())
            {
                // The wire is never farther from a clamp than its length.
                var (reach, (x, y, z)) = (travel.Length + ((_thick ?? 0) / 2), World(travel, travel.Section.Moves.Contains(id) ? travel.Move : travel.Stay));
                if (record.HasExactSolid() || UnreadBodies.CanBeIn(document, backend, record, new((x - reach, y, z), (x + reach, y, z), reach)))
                    travel.Near.Add(id);
            }

            var (part, _) = CheckInterferenceQueryHandler.Prepare(document, backend, record);
            if (part is null)
                _unread.Add(id);
            else
                _obstacles.Add(new(id, part, part.Solid is { } solid ? new RoundFaces(solid, Features.KernelProjection.Curves(document, id)).Depth : 0));
        }
    }

    public List<WireMotionSection> Judge(CancellationToken ct)
    {
        var isTooMuch = _obstacles.Sum(body => body.Part.Pieces) > CheckInterferenceQueryHandler.PieceLimit;
        List<(CheckInterferenceQueryHandler.Body Body, double Depth)> read = [];
        if (!isTooMuch && _thick is not null)
        {
            foreach (var body in _obstacles)
            {
                ct.ThrowIfCancellationRequested();
                if (CheckInterferenceQueryHandler.Resolve(body.Part, ct).Body is { } solid)
                    read.Add((solid, body.Depth));
                else
                    _unread.Add(body.Id);
            }
        }

        return _sections.ConvertAll(one => one.Travel is { } travel ? Judge(travel, isTooMuch, read, ct)
            : new(Verdicts.Token(Verdict.NotVerified), [Finding(Verdict.NotVerified, one.Section.Fault ?? WirePlan.BodyMissing)], one.Section.First, one.Section.Last, one.Section.Joint?.Id, null, null, null, null, []));
    }

    private WireMotionSection Judge(Travel travel, bool isTooMuch, List<(CheckInterferenceQueryHandler.Body Body, double Depth)> read, CancellationToken ct)
    {
        var (stay, move, end) = (travel.Stay, travel.Move, travel.Start + travel.Range);
        ClampTravel clamps = new(ToAxis(stay), ToAxis(move), move.Z - stay.Z);
        var between = PlaneAngle.Of(move.X, move.Y) - PlaneAngle.Of(stay.X, stay.Y);
        var (_, largest, at) = clamps.Extremes(between + travel.Start, between + end);
        at -= between;
        var twist = travel.Clamps is null ? travel.Range / SineCosine.Degree * 1000 / travel.Length : 0;
        List<WireMotionFinding> findings = [];
        if (largest > travel.Length + FitTable.OnLimit)
        {
            Add(travel.IsDrawn ? Verdict.Depends : Verdict.Refused, "short", (at, at), largest - travel.Length);
        }
        else
        {
            Bend(travel, Add);
            if (twist > _twistMax)
                Add(Verdict.Depends, "twist", null, twist);
            Tube();
            if (_hasOtherJoints)
                Add(Verdict.Depends, "other-joints");
        }

        HashSet<ElectricInput> inputs = [.. _inputs];
        if (travel.IsDrawn)
            inputs.Add(new("freeLength", _path));
        var word = findings.Count > 0 ? Verdicts.Worst([.. findings.Select(finding => Verdicts.Of(finding.Verdict))]) : inputs.Count > 0 ? Verdict.Depends : Verdict.Good;
        return new(Verdicts.Token(word), findings, travel.Section.First, travel.Section.Last, travel.Section.Joint!.Id, travel.Length, largest, travel.Shown(at), twist, [.. inputs]);

        void Add(Verdict word, string reason, (double From, double To)? part = null, double? value = null, params Guid[] bodies)
            => findings.Add(new(Verdicts.Token(word), reason, part is { } one ? travel.Shown(one.From) : null, part is { } two ? travel.Shown(two.To) : null, value, bodies));

        void Tube()
        {
            if (_thick is not { } thick || isTooMuch)
            {
                Add(Verdict.NotVerified, _thick is null ? "diameter-unknown" : "too-much-work");
                return;
            }

            if (_unread.Intersect(travel.Near).ToArray() is { Length: > 0 } unread)
                Add(Verdict.NotVerified, "body-unread", null, null, unread);
            foreach (var (body, depth) in read)
            {
                // A body that turns with the joint stays in its place here, and the other clamp turns back.
                var (held, other) = travel.Section.Moves.Contains(body.Id) ? (move, stay) : (stay, move);
                var side = held == move ? -1 : 1;
                var free = MovingWire.Unproved(travel.Start, end, (middle, half) =>
                {
                    var tube = MovingWire.TubeRadius(travel.Length, clamps.Extremes(between + middle - half, between + middle + half).Least);
                    var needed = tube + (thick / 2) + depth + MovingWire.HiddenDistance(ToAxis(other), 2 * half) + FitTable.OnLimit;
                    var line = WireClearance.Piece(World(travel, held), World(travel, Turned(other, side * middle)), default);
                    return NearestPoints.Gap(line.Low, line.High, body.Low, body.High) >= Rational.FromDouble(needed * needed) || WireClearance.Distance([line], body, ct) >= needed;
                });
                if (free is not null)
                    Add(Verdict.Depends, "tube", free, null, body.Id);
            }
        }
    }

    private void Bend(Travel travel, Action<Verdict, string, (double From, double To)?, double?, Guid[]> add)
    {
        if (travel.BendFault is { } fault)
        {
            add(fault == "not-flat" ? Verdict.Depends : Verdict.NotVerified, fault, null, null, []);
        }
        else if (_radius is not { } radius)
        {
            add(Verdict.NotVerified, WirePlan.NoRadius, null, null, []);
        }
        else if (WireArcs.Bend(travel.Clamps!.Value, travel.Start, travel.Start + travel.Range, travel.Length, radius) is { Word: not Verdict.Good } bend)
        {
            // A refusal must not come from a number that nobody typed.
            add(travel.IsDrawn || _isRadiusAssumed ? Verdict.Depends : bend.Word, "bend", (bend.From, bend.To), bend.Radius, []);
        }
    }

    // Null: a body of the drawn line is missing.
    private static Travel? TravelOf(Document document, WirePathRecord path, WirePlan plan, WireSection section, double? freeLength)
    {
        var joint = section.Joint!;
        var drawn = 0.0;
        for (var i = section.First; i < section.Last && freeLength is null; i++)
        {
            if (plan.Points[i] is not { } a || plan.Points[i + 1] is not { } b)
                return null;
            drawn += WireLine.Far(a, b);
        }

        var axis = Placements.Compose(Placements.Of(MotionResults.BodyOf(document, joint.ParentBodyId)!), JointTree.Placement(joint.Parent.Frame));
        var back = Placements.Inverse(axis);
        var isFirst = section.Moves.Contains(MotionResults.BodyOf(document, path.Points[section.First].BodyId)!.Handle.Id);
        var (first, last) = (Clamp(section.First, section.First - 1), Clamp(section.Last, section.Last + 1));
        var (stay, move) = isFirst ? (last, first) : (first, last);
        var (lower, upper, now) = (Turn(joint.Limits!.Lower), Turn(joint.Limits.Upper), Turn(joint.Value));
        var turn = Turns.Divide(upper, lower);
        var range = PlaneAngle.Of(turn.C, turn.S);
        // The order of two near stops is exact, as in JointTree.InLimits: equal stops lock the joint, and an upper stop just below the lower one gives a full turn.
        if (turn.C > 0 && Math.Abs(turn.S) < 1e-12)
            range = Exact(joint.Limits.Upper.Sin, joint.Limits.Lower.Cos) < Exact(joint.Limits.Upper.Cos, joint.Limits.Lower.Sin) ? 2 * Math.PI : 0;
        var degrees = PlaneAngle.Of(lower.C, lower.S) / SineCosine.Degree;
        PlaneClamps? clamps = null;
        string? fault = null;
        if (stay.Out is not { } from || move.Out is not { } to)
            fault = "clamp-direction";
        else if (Math.Abs(move.At.Z - stay.At.Z) > FitTable.OnLimit || Math.Abs(from.Z) > Flat || Math.Abs(to.Z) > Flat)
            fault = "not-flat";
        else
            clamps = new(stay.At.X, stay.At.Y, PlaneAngle.Of(from.X, from.Y), move.At.X, move.At.Y, PlaneAngle.Of(-to.X, -to.Y));
        return new(section, freeLength ?? drawn, freeLength is null, axis, stay.At, move.At, PlaneAngle.Of(lower.C, lower.S) - PlaneAngle.Of(now.C, now.S), range, degrees > 180 ? degrees - 360 : degrees, clamps, fault, []);

        static Rational Exact(double a, double b) => Rational.FromDouble(a) * Rational.FromDouble(b);
        static (double C, double S) Turn(JointValue value) => Turns.Unit((value.Cos, value.Sin));

        // A clamp holds the wire along the line that the person drew to it on the same body. Out: the unit direction of the wire from the clamp into the section.
        ((double X, double Y, double Z) At, (double X, double Y, double Z)? Out) Clamp(int point, int beside)
        {
            var (x, y, z) = plan.Points[point]!.Value;
            var at = Placements.Apply(back, x, y, z);
            if (beside < 0 || beside >= plan.Points.Count || path.Points[beside].BodyId != path.Points[point].BodyId || plan.Points[beside] is not { } other)
                return (at, null);
            var far = WireLine.Far(other, (x, y, z));
            return (at, far <= FitTable.OnLimit ? null : Placements.Direction(back, (x - other.X) / far, (y - other.Y) / far, (z - other.Z) / far));
        }
    }

    private static WireMotionFinding Finding(Verdict word, string reason) => new(Verdicts.Token(word), reason, null, null, null, []);

    private static double ToAxis((double X, double Y, double Z) point) => Math.Sqrt((point.X * point.X) + (point.Y * point.Y));

    private static (double X, double Y, double Z) World(Travel travel, (double X, double Y, double Z) point) => Placements.Apply(travel.Axis, point.X, point.Y, point.Z);

    private static (double X, double Y, double Z) Turned((double X, double Y, double Z) point, double angle)
    {
        var (sine, cosine) = SineCosine.Of(angle);
        return ((point.X * cosine) - (point.Y * sine), (point.X * sine) + (point.Y * cosine), point.Z);
    }
}
