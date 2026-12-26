using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Mechanics.Ground;

// The motion of machines that touch the ground, or each other, with their real shapes (docs/design/sheets/sol-chocs-marche.md, section 6.6). In each step it looks
// for the places that can touch (SolidTouch) and gives them to GroundStep. A place that lands and is not on the real shape is left out, and the step goes on from
// there. At the end of each step another look, which does not use these places, says if one part went into another: a touch that nobody saw gives no number.
public sealed class SolidStep : GroundMotion
{
    // The looks of one step, and how many times further than its speed says a part can go in it.
    private const int MostLooks = 400;
    private const double MostFurther = 64;

    // How many times a step without an answer looks again at the first quarter of its time.
    private const int MostShorter = 6;

    // After this number of looks that each end with a fault and take almost no time, in s, the step has no answer. A next look finds the same fault again.
    private const int MostStuck = 4;
    private const double NoTime = 1e-12;

    // The look along a piece goes on by this move, in m, but it has no more places than this. A place that came from the side starts with a depth below the last one, in m.
    private const double LookMove = 2e-5;
    private const int MostAlong = 64;
    private const double FromTheSide = 5e-6;
    private const double DeepestAlong = 1e-4;

    private readonly GroundGroup[] groups;
    private readonly TouchingPart[] parts;
    private readonly TouchingPair[] pairs;
    private readonly GroundJoint[] joints;
    private readonly GroundPush[] pushes;
    private readonly ShockOrder order;
    private readonly bool hasSlowBounces;
    private readonly SolidTouch touch;
    private readonly GroundStep machine;

    public SolidStep(
        IReadOnlyList<GroundGroup> groups, IReadOnlyList<TouchingPart> parts, IReadOnlyList<TouchingPair> pairs, IReadOnlyList<GroundJoint> joints, IReadOnlyList<GroundPush>? pushes = null)
        : this([.. groups], [.. parts], [.. pairs], [.. joints], [.. pushes ?? []], ShockOrder.Together, false, null)
    {
    }

    private SolidStep(
        GroundGroup[] groups, TouchingPart[] parts, TouchingPair[] pairs, GroundJoint[] joints, GroundPush[] pushes, ShockOrder order, bool hasSlowBounces, SolidTouch? touch)
    {
        if (!pairs.All(pair => pair.First >= 0 && pair.First < parts.Length && pair.Second >= 0 && pair.Second < parts.Length && parts[pair.First].Of != parts[pair.Second].Of))
            throw new ArgumentException("A pair has two parts of the list.", nameof(pairs));
        if (!parts.All(part => part.Of is null ? part.Shape.IsPlane : !part.Shape.IsPlane && part.Motion is null))
            throw new ArgumentException("A floor is a plane and no part. Only a floor has its own motion.", nameof(parts));
        (this.groups, this.parts, this.pairs, this.joints, this.pushes, this.order, this.hasSlowBounces) = (groups, parts, pairs, joints, pushes, order, hasSlowBounces);
        machine = new(groups, [], joints, pushes);

        // The names of the places are the same in each run, so the runs share them.
        this.touch = touch ?? new(parts, pairs);
    }

    public override ValueState Status => (ValueState)Math.Min((int)machine.Status, (int)touch.Status);

    public override int PointCount => 0;

    public override double WeightSize => machine.WeightSize;

    // The two parts that gave no number, after MotionFault.UnknownShape or LooksRound, or when one part is in the other one.
    public UnknownPair? Unknown => touch.Unknown;

    public int GroupCount => groups.Length;

    public GroundState Start(IReadOnlyList<double[]> values, IReadOnlyList<double[]>? speeds = null) => machine.Start(values, speeds) with { Names = [] };

    // Where each part of each group is, and how it moves.
    public BodyMotion[][] Bodies(GroundState state) => machine.Bodies(state);

    public override double Kinetic(GroundState state) => machine.Kinetic(state);

    internal override double OwnKinetic(GroundState state) => machine.OwnKinetic(state);

    public override GroundMotion InOrder(ShockOrder other) => new SolidStep(groups, parts, pairs, joints, pushes, other, hasSlowBounces, touch);

    internal override GroundMotion WithSlowBounces() => new SolidStep(groups, parts, pairs, joints, pushes, order, true, touch);

    // The force on the first part of a pair at the end of a piece, in N, in the world.
    public static Vector3D ForceOf(GroundState state, int pair) => state.Contacts.Zip(state.Names ?? []).Where(contact => contact.Second.Pair == pair)
        .Aggregate(default(Vector3D), (sum, contact) => sum + (contact.Second.IsOnFirst ? contact.First.Force : -contact.First.Force));

    public override List<GroundPiece>? Next(GroundState state, double end, out MotionFault? fault)
    {
        if (!(end > state.Time && double.IsFinite(end)))
            throw new ArgumentException("A step takes more than 0 s.", nameof(end));
        fault = MotionFault.UnknownValue;
        if (Status == ValueState.Unknown)
            return null;

        var (pieces, further, shorter, stuck) = (new List<GroundPiece>(), 1.0, 0, 0);
        for (var looks = 0; state.Time < end; looks++)
        {
            fault = looks == MostLooks ? MotionFault.Limits : null;
            if (fault is not null)
                return null;
            var bodies = machine.Bodies(state);
            var until = shorter == 0 ? end : state.Time + (end - state.Time) / (1 << 2 * shorter);
            var reaches = Reaches(bodies, until - state.Time, further);
            if (touch.Near(bodies, state.Time, reaches, out fault) is not { } near)
                return null;

            // A part can go out of another one before the end of the step, so the look at the end does not see it. A place that is almost at the end of its edge is not real
            // for Near, so only this look sees a part that goes in there.
            if (touch.IsInside(bodies, state.Time))
            {
                fault = MotionFault.Limits;
                return null;
            }
            var used = touch.Used(near);
            var step = new GroundStep(groups, [.. used.Select(at => at.Point)], joints, pushes, order, hasSlowBounces ? GroundShock.Slowest : GroundShock.Slow);
            var own = step.Pieces(state with { Contacts = Known(state, used), Names = [.. used.Select(at => at.Name)] }, until, out var missing);

            // A fault after some pieces can come from a place that is not on the real shape. The next look, at the end of these pieces, leaves it out or finds the fault again.
            if (own.Count > 0 && near.Count > used.Count && SideTime(step, own, [.. near.Except(used)], out fault) is { } side)
                own = step.Pieces(state with { Contacts = Known(state, used), Names = [.. used.Select(at => at.Name)] }, side, out missing);
            if (fault is not null)
                return null;
            if (own.Count == 0)
            {
                // In a shorter time the parts go less far, so fewer places can touch.
                if (missing is MotionFault.Limits or MotionFault.NotSolved or MotionFault.TooFast && shorter < MostShorter)
                {
                    shorter++;
                    continue;
                }
                fault = missing;
                return null;
            }
            stuck = missing is not null && own[^1].End.Time - state.Time < NoTime ? stuck + 1 : 0;
            if (stuck == MostStuck)
            {
                fault = missing;
                return null;
            }
            (state, var isTooFar) = Accept(own, used, bodies, reaches, pieces, out fault);
            if (fault is not null)
                return null;
            further = isTooFar ? further * 4 : further;
            shorter = Math.Max(0, shorter - 1);
            if (further > MostFurther)
            {
                fault = MotionFault.TooFast;
                return null;
            }
        }
        if (touch.IsInside(machine.Bodies(state), state.Time))
        {
            fault = MotionFault.Limits;
            return null;
        }
        return pieces;
    }

    // A place that is under its plane and beside the real shape is left out. It can come onto the real shape from the side, and no gap goes through 0 then.
    // The time when the first of these places did it, or null.
    private double? SideTime(GroundStep step, List<GroundPiece> own, SolidTouch.Found[] left, out MotionFault? fault)
    {
        for (var i = 0; i < own.Count; i++)
        {
            if (SideTime(step, own[i], left, out fault) is { } side)
                return side;
            if (fault is null)
                continue;
            if (i == 0)
                return null;

            // A piece after a touch that is not on the real shape shows no true motion. The next look starts here, and it finds a true fault again.
            own.RemoveRange(i, own.Count - i);
            break;
        }
        fault = null;
        return null;
    }

    private double? SideTime(GroundStep step, GroundPiece piece, SolidTouch.Found[] left, out MotionFault? fault)
    {
        fault = null;
        if (!(piece.End.Time > piece.Start.Time))
            return null;
        var none = pairs.Select(_ => SolidTouch.Touch).ToArray();

        // How far the two parts of each pair go in the piece. A part can go and come back, so the piece has four parts, and twice their sum is more than the way.
        BodyMotion[][][] along = [machine.Bodies(piece.Start), .. Enumerable.Range(1, 4).Select(i => step.Along(piece, i / 4.0))];
        double[] ways = [.. pairs.Select(pair => Enumerable.Range(1, 4).Sum(i => Moved(pair.First, along[i - 1], along[i]) + Moved(pair.Second, along[i - 1], along[i])))];
        left = [.. left.Where(at => touch.Way(at, along[0], piece.Start.Time) <= 2 * ways[at.Name.Pair] + SolidTouch.Touch)];
        if (left.Length == 0)
            return null;

        // The full look is slow. No place is in when each one is over its plane, far below it or beside its face. The plane of two edges on two flat faces that lie one
        // on the other can change, so these edges have their own check.
        var (names, shapes) = (left.Select(at => at.Name.Id).ToHashSet(), new GroundShapes([.. left.Select(at => at.Point)]));

        // The largest depth of a place that was left out and that is now on the real shape.
        double Depth(double part, out MotionFault? fault)
        {
            fault = null;
            var (bodies, time) = (step.Along(piece, part), piece.Start.Time + part * (piece.End.Time - piece.Start.Time));
            bool IsOut(int i)
            {
                var gap = shapes.At(i, GroundShapes.Lowest, time, bodies).Gap;
                return !(left[i].IsOnEdges && left[i].Name.Patch >= 0) && (gap >= -SolidTouch.Touch || gap < -DeepestAlong);
            }
            if (Enumerable.Range(0, left.Length).All(i => IsOut(i) || touch.IsBeside(left[i], bodies, time)))
                return 0;
            return touch.Near(bodies, time, none, out fault, DeepestAlong)?.Where(at => at.IsReal && names.Contains(at.Name.Id)).Select(at => -at.Gap).DefaultIfEmpty(0).Max() ?? 0;
        }
        var count = (int)Math.Ceiling(Math.Min(MostAlong, ways.Max() / LookMove));
        for (var i = 1; i <= count; i++)
        {
            var depth = Depth((double)i / count, out fault);
            if (fault is not null)
                return null;
            if (depth <= SolidTouch.Touch)
                continue;
            var (low, high) = ((i - 1.0) / count, (double)i / count);
            while (depth > FromTheSide)
            {
                var middle = (low + high) / 2;
                if (!(middle > low && middle < high))
                {
                    fault = MotionFault.Limits;
                    return null;
                }
                var there = Depth(middle, out fault);
                if (fault is not null)
                    return null;
                if (there > SolidTouch.Touch)
                    (high, depth) = (middle, there);
                else
                    low = middle;
            }
            return piece.Start.Time + high * (piece.End.Time - piece.Start.Time);
        }
        return null;
    }

    // Keeps the pieces up to the first place that is not on the real shape, or up to the first move that is longer than the reach of the look.
    private (GroundState State, bool IsTooFar) Accept(
        List<GroundPiece> own, List<SolidTouch.Found> used, BodyMotion[][] bodies, double[] reaches, List<GroundPiece> pieces, out MotionFault? fault)
    {
        fault = null;
        ContactName[] names = [.. used.Select(at => at.Name)];
        var none = pairs.Select(_ => SolidTouch.Touch).ToArray();
        foreach (var next in own)
        {
            var piece = next with { Start = next.Start with { Names = names }, End = next.End with { Names = names } };
            var after = machine.Bodies(piece.End);
            if (Enumerable.Range(0, pairs.Length).Any(i => Moved(pairs[i].First, bodies, after) + Moved(pairs[i].Second, bodies, after) > reaches[i]))
                return (piece.Start, pieces.Count == 0 || pieces[^1].End.Time < piece.Start.Time || pieces[^1].End.Time == piece.Start.Time && ReferenceEquals(own[0], next));

            int[] touched = [.. Enumerable.Range(0, names.Length).Where(piece.HasTouched)];
            if (touched.Length > 0)
            {
                if (touch.Near(machine.Bodies(piece.Start), piece.Start.Time, none, out fault) is not { } near)
                    return (piece.Start, false);
                var there = near.Where(at => at.IsReal).ToDictionary(at => at.Name.Id);
                var missed = touched.Where(point => !there.ContainsKey(names[point].Id)).Select(point => (names[point].Id, Border: near.FirstOrDefault(at => at.Name.Id == names[point].Id)?.Border ?? 0)).ToArray();
                if (missed.Length > 0)
                {
                    if (pieces.Count > 0)
                        pieces[^1] = pieces[^1] with { Borders = [.. pieces[^1].Borders ?? [], .. missed.Select(at => (~at.Id, Math.Abs(at.Border)))] };
                    return (piece.Start, false);
                }
                if (piece.IsFast)
                    piece = piece with { Borders = [.. touched.Select(point => there[names[point].Id]).Where(at => double.IsFinite(at.Border)).Select(at => (~at.Name.Id, Math.Abs(at.Border)))] };
            }

            // A place that is not over the real face did not pass near it.
            if (piece.LowestGaps is { } gaps)
                piece = piece with { LowestGaps = [.. gaps.Select((gap, i) => used[i].IsReal || used[i].Border >= -Math.Max(gap, SolidTouch.Touch) ? gap : double.PositiveInfinity)] };
            pieces.Add(piece);
        }
        return (pieces[^1].End, false);
    }

    // What the last step knows of each place. The places of two flat faces that lie one on the other touch together, so a new one touched before too.
    private static ContactState[] Known(GroundState state, List<SolidTouch.Found> used)
    {
        var last = new Dictionary<int, ContactState>();
        var patches = new Dictionary<long, ContactState>();
        for (var i = 0; i < state.Contacts.Length; i++)
        {
            var (name, contact) = (state.Names![i], state.Contacts[i]);
            last[name.Id] = contact;
            if (name.Patch >= 0)
                patches[name.Patch] = new(contact.IsClosed || patches.GetValueOrDefault(name.Patch).IsClosed, default, default, false, contact.IsLeaving || patches.GetValueOrDefault(name.Patch).IsLeaving);
        }
        return [.. used.Select(at => (last.TryGetValue(at.Name.Id, out var own) ? own : at.Name.Patch >= 0 ? patches.GetValueOrDefault(at.Name.Patch) : default) is var known && at.IsReal
            ? known : known with { IsClosed = false })];
    }

    // How far the two parts of each pair can go in this time, one against the other, in m. The accelerations of small machines stay below 3 g for most steps.
    private double[] Reaches(BodyMotion[][] bodies, double time, double further) => [.. pairs.Select(pair =>
        further * ((Speed(pair.First, bodies) + Speed(pair.Second, bodies)) * time * 1.5 + 30 * time * time + 1e-6))];

    private double Speed(int part, BodyMotion[][] bodies) =>
        parts[part].Of is { } of ? bodies[of.Group][of.Part].Velocity.Length() + bodies[of.Group][of.Part].TurnRate.Length() * parts[part].Shape.Size : 0;

    private double Moved(int part, BodyMotion[][] before, BodyMotion[][] after)
    {
        if (parts[part].Of is not { } of)
            return 0;
        return (after[of.Group][of.Part].Position - before[of.Group][of.Part].Position).Length() + Turned(part, before, after);
    }

    // The largest move of a place of the part from its turn, in m.
    private double Turned(int part, BodyMotion[][] before, BodyMotion[][] after)
    {
        if (parts[part].Of is not { } of)
            return 0;
        var (one, two) = (before[of.Group][of.Part].Turn, after[of.Group][of.Part].Turn);
        var turn = new UnitQuaternion(one.W, -one.X, -one.Y, -one.Z) * two;
        return 2 * new Vector3D(turn.X, turn.Y, turn.Z).Length() * parts[part].Shape.Size;
    }
}
