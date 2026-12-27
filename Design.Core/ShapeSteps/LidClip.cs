using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Sketch;
using Design.Kernel;
using Design.Values;
using static System.FormattableString;

namespace Design.Core.ShapeSteps;

// ADR-0864 (row B5.10): the two equal clips of a lid that is put on, in the frame of the box before its moves. Each arm goes down from the plate as two
// legs with a window between them, and a cross bar at their end is the hook. A bump of the wall with two slopes of 45 degrees is in the window. The hook is
// flush with the legs, because the law of a clip does not hold for a tooth that stands out. The arm is half its thickness behind the face of the rim, so
// its root has a round on the side that the bump pulls.
internal sealed class LidClip
{
    // The least wall that a printer of plastic makes (as LidArms), and the free space of a part that moves.
    private const double Free = 0.6;

    private static readonly int[] Sides = [1, -1];

    private readonly LidFrame _frame;
    private readonly Rational _wall;
    private readonly Rational _rim;
    private readonly Rational _thick;
    private readonly Rational _top;
    private readonly Rational _plate;
    private readonly Rational _floor;
    private readonly Rational _hook;
    private readonly Rational _end;
    private readonly Rational _slope;
    private readonly Rational _crest;
    private readonly Rational _half;
    private readonly Rational _window;
    private readonly Rational _slit;
    private readonly Rational _bump;
    private readonly double _round;

    private LidClip(CutForLidCommand cut, LidFrame frame, (Rational Wall, Rational Rim) side, Rational top, Rational floor, Rational gap)
    {
        static Rational Of(double? value) => Rational.FromDouble(value!.Value);
        (_frame, _wall, _rim, _thick, _top, _floor, _plate) = (frame, side.Wall, side.Rim, Of(cut.RimThickness), top, floor, Of(cut.LidThickness));
        (Gap, _hook, _slit, _crest) = (gap, top - Of(cut.ArmLength), Of(cut.SlitWidth), Of(cut.BumpCrest));
        (_end, _slope) = (_hook - Of(cut.HookLength), (_thick / 2) + Of(cut.BumpHeight));
        (_window, _half) = (Of(cut.NotchLength) / 2, (Of(cut.NotchLength) + Of(cut.ArmWidth)) / 2);
        (_bump, _round) = (_window - gap, cut.RimThickness!.Value / 2);
    }

    // The total gap of the lid, and the opening of the box along the way.
    public Rational Gap { get; }

    public required double OpeningLength { get; init; }

    // The two clips, or the reason that they have no room. Floor is the bottom of the space of the box.
    public static (LidClip? Clip, string? Fault) Of(CutForLidCommand cut, LidFrame frame, (Rational Side, Rational End) room, Rational top, Rational floor, Rational gap)
    {
        var clip = new LidClip(cut, frame, (room.Side, room.Side - (gap / 2)), top, floor, gap) { OpeningLength = (room.Side * 2).ToDouble() };
        static bool Under(Rational value, double limit) => value.ToDouble() < limit - 1e-9;
        foreach (var (name, value, least) in ((string, double, double)[])
            [("rimThickness", cut.RimThickness!.Value, LidArms.LeastWall), ("armWidth", cut.ArmWidth!.Value, 2 * LidArms.LeastWall), ("hookLength", cut.HookLength!.Value, LidArms.LeastWall), ("slitWidth", cut.SlitWidth!.Value, Free)])
        {
            if (value < least)
                return (null, Invariant($"The value {name} must be {least} mm or more for a clip, and it is {value} mm."));
        }

        if (Under(clip._bump * 2, LidArms.LeastWall))
            return (null, Invariant($"The window notchLength of {cut.NotchLength} mm has no room for a bump of {LidArms.LeastWall} mm and the gap of {gap.ToDouble():0.###} mm on its two sides."));
        if (Under(clip._end - floor, Free))
            return (null, Invariant($"An arm of {cut.ArmLength} mm with a hook of {cut.HookLength} mm touches the bottom of the box."));
        if (Under(top - clip.Foot - (clip._slope * 2) - clip._crest, Free))
            return (null, Invariant($"The bump of {cut.BumpHeight} mm with its two slopes and its flat top is higher than the window of an arm of {cut.ArmLength} mm."));
        if (Under(clip.Foot - floor, Free))
            return (null, "The bump touches the bottom of the box.");
        if (Under(room.End - (gap / 2) - clip._thick - clip._half - clip._slit, 0))
            return (null, Invariant($"The two sides of the lid beside the clip have no room for an arm of {(clip._half * 2).ToDouble():0.###} mm and its two slits."));
        // Each arm goes inwards by the height of the bump, and the two arms do not touch.
        return Under(clip.Inner - (clip._thick / 2) - Rational.FromDouble(cut.BumpHeight!.Value), Free)
            ? (null, "The two arms have no room to go inwards: the opening is too narrow.") : (clip, null);
    }

    // The outer and the inner face of the arm, along the way. The rounds of the root go back to the face of the rim.
    private Rational Outer => _rim - (_thick / 2);

    private Rational Inner => Outer - _thick;

    // The low end of the bump. Its slope is at the edge of the hook when the lid is against that wall, so no place of the lid makes them overlap.
    private Rational Foot => _hook - (_thick / 2);

    // The bumps that the box gains, one on each of two sides.
    public IEnumerable<KernelSolid> Bumps(Guid feature)
        => Sides.Select(side =>
        {
            var (back, crest) = (_wall + (_thick / 2), _wall - _slope);
            var (from, to) = (Foot, Foot + (_slope * 2) + _crest);
            string[] names = ["hold", "crest", "close", "top", "wall", "low"];
            return _frame.Bar(feature, [.. (((Rational Along, Rational Up)[])[(_wall, from), (crest, from + _slope), (crest, to - _slope), (_wall, to), (back, to), (back, from)])
                .Select(corner => (corner.Along * side, corner.Up))], (-_bump, _bump), edge => $"bump{Name(side)}/{names[edge]}", $"bump{Name(side)}/side");
        });

    // The steps of the lid after its plate: each arm with its rounds, and its window.
    public IEnumerable<(KernelSolid Solid, bool Adds)> Arms(Guid feature)
    {
        foreach (var side in Sides)
        {
            var up = _top + (_plate / 2);
            var round = Rational.FromDouble(_round);
            var quarter = CylinderStep.Circle(_round).Where(corner => corner.X.Sign >= 0 && corner.Y.Sign >= 0).OrderBy(corner => corner.Y).ToList();
            // Up the outer face, round its root, through the plate, and down the inner face.
            List<(Rational Along, Rational Up, string Name)> contour =
            [
                (Outer, _end, "outer"),
                .. quarter.Select((corner, i) => (Outer + round - corner.X, _top - round + corner.Y, i + 1 < quarter.Count ? "round-outer" : "root-outer")),
                (_rim, up, "root"),
                (Inner - round, up, "root-inner"),
                .. quarter.AsEnumerable().Reverse().Select((corner, i) => (Inner - round + corner.X, _top - round + corner.Y, i + 1 < quarter.Count ? "round-inner" : "inner")),
                (Inner, _end, "end"),
            ];
            yield return (_frame.Bar(feature, [.. contour.Select(corner => (corner.Along * side, corner.Up))], (-_half, _half), edge => $"clip{Name(side)}/{contour[edge].Name}", $"clip{Name(side)}/side"), true);
            yield return (Named(_frame.Box(feature, Across(side, Inner - _thick, _rim + _thick), (-_window, _window), (_hook, _top)), $"window{Name(side)}"), false);
        }
    }

    // The parts that the rim loses, so the arm and its two slits have their place.
    public IEnumerable<KernelSolid> Slots(Guid feature)
        => Sides.Select(side => Named(
            _frame.Box(feature, Across(side, _rim - (_thick * 2), _rim + _thick), (-_half - _slit, _half + _slit), (_floor, _top)), $"slot{Name(side)}"));

    public IEnumerable<(string Element, SideCurve Curve)> Rounds()
        => Sides.SelectMany(side => ((string, Rational)[])[("outer", _rim), ("inner", Inner - (_thick / 2))], (side, round) => (
            $"clip{Name(side)}/round-{round.Item1}", new SideCurve(
                SideCurveKind.Cylinder, _frame.Point(round.Item2 * side, -_half, _top - (_thick / 2)), _frame.Point(0, _half * 2, 0), Rational.FromDouble(_round), IsArc: true)));

    // The way that the arm on one side looks, and the way out of the box.
    public Vector3R Way(int side) => _frame.Point(side, 0, 0);

    public Vector3R Up => _frame.Point(0, 0, 1);

    private static (Rational From, Rational To) Across(int side, Rational from, Rational to) => side > 0 ? (from, to) : (-to, -from);

    private string Name(int side) => (side > 0 ? "+" : "-") + "xyz"[_frame.Way.Index];

    private static KernelSolid Named(KernelSolid solid, string name) => solid.Retagged(tag => tag with { Element = $"{name}/{tag.Element}" });
}
