using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Kernel;
using static System.FormattableString;

namespace Design.Core.ShapeSteps;

// ADR-0618 item 2 (row B5.5, TASK-1229): the three directions of a lid on the axes of its box. Along is the way of the lid, up is the way out of the
// open face, and across is the third axis.
internal sealed record LidFrame((int Index, int Sign) Way, (int Index, int Sign) Open)
{
    public int Side => 3 - Open.Index - Way.Index;

    public Vector3R Point(Rational along, Rational across, Rational up)
    {
        var point = new Rational[3];
        (point[Way.Index], point[Side], point[Open.Index]) = (Way.Sign > 0 ? along : -along, across, Open.Sign > 0 ? up : -up);
        return new(point[0], point[1], point[2]);
    }

    public KernelSolid Box(Guid feature, (Rational From, Rational To) along, (Rational From, Rational To) across, (Rational From, Rational To) up)
    {
        var size = new Rational[3];
        (size[Way.Index], size[Side], size[Open.Index]) = (along.To - along.From, across.To - across.From, up.To - up.From);
        return KernelSolid.Box(feature, size[0], size[1], size[2]).Translate(Point((along.From + along.To) / 2, (across.From + across.To) / 2, (up.From + up.To) / 2));
    }

    // The solid of a flat contour between two heights. The face of the edge i goes from the corner i to the next corner and has the name i.
    public KernelSolid Prism(Guid feature, IReadOnlyList<(Rational Along, Rational Across)> contour, (Rational From, Rational To) up, Func<int, string> name)
        => Between(feature, [.. contour.Select(corner => Point(corner.Along, corner.Across, up.From))], [.. contour.Select(corner => Point(corner.Along, corner.Across, up.To))], name, "low", "high");

    // The same solid on the third axis, from a contour along the way and up (ADR-0620). Its two ends have the name of ends with "-" and "+".
    public KernelSolid Bar(Guid feature, IReadOnlyList<(Rational Along, Rational Up)> contour, (Rational From, Rational To) across, Func<int, string> name, string ends)
        => Between(feature, [.. contour.Select(corner => Point(corner.Along, across.From, corner.Up))], [.. contour.Select(corner => Point(corner.Along, across.To, corner.Up))], name, ends + "-", ends + "+");

    // The same solid along the way of the lid, from a contour across and up (ADR-0869).
    public KernelSolid Rail(Guid feature, IReadOnlyList<(Rational Across, Rational Up)> contour, (Rational From, Rational To) along, Func<int, string> name, string ends)
        => Between(feature, [.. contour.Select(corner => Point(along.From, corner.Across, corner.Up))], [.. contour.Select(corner => Point(along.To, corner.Across, corner.Up))], name, ends + End(-1), ends + End(1));

    private string End(int side) => (side * Way.Sign > 0 ? "+" : "-") + "xyz"[Way.Index];

    private static KernelSolid Between(Guid feature, List<Vector3R> low, List<Vector3R> high, Func<int, string> name, string lowName, string highName)
    {
        var faces = new List<(string, Guid?, IReadOnlyList<Vector3R>)> { (lowName, null, [.. low.AsEnumerable().Reverse()]), (highName, null, high) };
        for (var i = 0; i < low.Count; i++)
        {
            var next = (i + 1) % low.Count;
            faces.Add((name(i), null, [low[i], low[next], high[next], high[i]]));
        }

        return KernelSolid.Closed(feature, faces);
    }
}

// ADR-0618 (row B5.5, TASK-1229): the catch of a lid that slides, in the frame of the box before its moves: two arms in the lid with a hook at their
// end, a slit with a round end beside each arm, a notch behind each hook, and one bump of the box in each notch. Each length along the lid starts at
// Back, the back end of the lid, so the arms keep their size in a longer box. Edge is half the width of the lid and Wall is the side of the groove.
internal sealed class LidArms
{
    // Items 3 and 4: the smallest wall, and the part of a slit that stays free when the bump pushes the arm.
    internal const double LeastWall = 1.2;
    private const double FreeSlit = 0.6;

    // Item 7: a body that is nearer to the arm than this length touches it.
    private const double Touching = 0.01;

    // Item 5: the notch for the finger: its distance from the front of the lid, its length, half its width and its depth.
    private const double FingerFront = 16.4;
    private const double FingerLength = 10;
    private const double FingerHalf = 10;
    private const double FingerDepth = 0.8;

    private static readonly Guid BumpKey = new("a4c61c0e-5a0b-4a52-9d0e-51f7a3d2c807");
    private static readonly int[] Sides = [1, -1];

    private readonly LidFrame _frame;
    private readonly Rational _back;
    private readonly Rational _hook;
    private readonly Rational _end;
    private readonly Rational _front;
    private readonly Rational _edge;
    private readonly Rational _arm;
    private readonly Rational _slit;
    private readonly Rational _notch;
    private readonly Rational _notchDepth;
    private readonly Rational _wall;
    private readonly Rational _depth;
    private readonly Rational _bump;
    private readonly Rational _crest;
    private readonly Rational _rim;
    private readonly Rational _plate;
    private readonly Rational _ledge;
    private readonly double _radius;
    private readonly bool _sloped;

    private LidArms(CutForLidCommand cut, LidFrame frame, (Rational Back, Rational Front, Rational Edge) lid, (Rational Rim, Rational Ledge) up, Rational wall)
    {
        _frame = frame;
        _wall = wall;
        (_back, _front, _edge) = lid;
        (_rim, _ledge) = up;
        _plate = Rational.FromDouble(cut.LidThickness!.Value);
        _hook = _back + Rational.FromDouble(cut.HookLength!.Value);
        _end = _hook + Rational.FromDouble(cut.ArmLength!.Value);
        _arm = Rational.FromDouble(cut.ArmWidth!.Value);
        _slit = Rational.FromDouble(cut.SlitWidth!.Value);
        _notch = Rational.FromDouble(cut.NotchLength!.Value);
        _notchDepth = Rational.FromDouble(cut.NotchDepth!.Value);
        _bump = Rational.FromDouble(cut.BumpHeight!.Value);
        _crest = Rational.FromDouble(cut.BumpCrest!.Value);
        _depth = Rational.FromDouble(cut.GrooveDepth!.Value);
        _radius = cut.ArmWidth!.Value / 2;
        _sloped = cut.LipRise is not null;
    }

    // Items 1 and 3: the catch, null when the cut names none, or the code and the reason of a refusal. lid is the back, the front and half the
    // width of the lid, up is the floor and the ceiling of the groove, wall and opening are half the width of the groove and of the open face.
    public static (LidArms? Arms, string? Code, string? Message) Of(
        CutForLidCommand cut, LidFrame frame, (Rational Back, Rational Front, Rational Edge) lid, (Rational Rim, Rational Ledge) up, Rational wall, Rational opening, double least)
    {
        (LidArms?, string?, string?) Invalid(string reason) => (null, DiagnosticCodes.LidInvalid, reason);
        (LidArms?, string?, string?) NoRoom(string reason) => (null, DiagnosticCodes.LidNoRoom, reason);
        (string Name, double? Value)[] sizes =
        [
            ("hookLength", cut.HookLength), ("armLength", cut.ArmLength), ("armWidth", cut.ArmWidth), ("slitWidth", cut.SlitWidth),
            ("notchLength", cut.NotchLength), ("notchDepth", cut.NotchDepth), ("bumpHeight", cut.BumpHeight), ("bumpCrest", cut.BumpCrest),
        ];
        if (cut.Catch is null or CutForLidCommand.NoCatch)
        {
            return sizes.FirstOrDefault(size => size.Value is not null).Name is { } extra
                ? Invalid($"The value {extra} is a size of the catch '{CutForLidCommand.Arms}', and the lid has no catch.")
                : (null, null, null);
        }

        if (cut.Catch != CutForLidCommand.Arms)
            return Invalid($"The catch '{cut.Catch}' of a lid is not made; the catches are '{CutForLidCommand.NoCatch}' and '{CutForLidCommand.Arms}'.");
        if (!(cut.HookLength > 0))
            return Invalid("The catch has a bump with no hook in front of it: the value hookLength must be greater than zero. Such a bump holds nothing.");
        if (!(cut.SlitWidth > 0))
            return Invalid("The arms of the catch have no slit beside them, so they cannot bend past the bumps: the value slitWidth must be greater than zero.");
        if (sizes.FirstOrDefault(size => !(double.IsFinite(size.Value ?? 0) && size.Value > 0)).Name is { } wrong)
            return Invalid($"The value {wrong} of the catch '{CutForLidCommand.Arms}' must be a finite number of millimetres greater than zero.");

        var (hook, arm, width, slit) = (cut.HookLength!.Value, cut.ArmLength!.Value, cut.ArmWidth!.Value, cut.SlitWidth!.Value);
        var (notch, deep, bump, crest) = (cut.NotchLength!.Value, cut.NotchDepth!.Value, cut.BumpHeight!.Value, cut.BumpCrest!.Value);

        // The rounding of a sum of two numbers with a decimal point is far under this length.
        static bool Under(double value, double limit) => value < limit - 1e-9;
        if (Under(hook, LeastWall))
            return NoRoom(Invariant($"The hook of {hook} mm is under the wall limit of {LeastWall} mm."));
        if (Under(slit, bump + FreeSlit))
            return NoRoom(Invariant($"The slit of {slit} mm is too narrow for the bump of {bump} mm: it must be {FreeSlit} mm more than the bump, so that the arm can bend."));
        if (slit > width)
            return NoRoom(Invariant($"The slit of {slit} mm is wider than its round end of {width} mm, which has the width of the arm."));
        if (Under(width - deep, LeastWall))
            return NoRoom(Invariant($"The arm of {width} mm has less than {LeastWall} mm left at the notch of {deep} mm."));
        if (Under(deep, bump + least))
            return NoRoom(Invariant($"The notch of {deep} mm is not deeper than the bump of {bump} mm, so the closed lid pushes on the bump."));
        if (Under(notch, crest + (2 * bump) + (2 * least)))
            return NoRoom(Invariant($"The bump of {crest + (2 * bump):0.######} mm along the lid does not fit in the notch of {notch} mm."));
        if (Under(arm - notch, LeastWall))
            return NoRoom(Invariant($"The arm of {arm} mm ends at the notch of {notch} mm."));
        if (Under(cut.GrooveDepth!.Value, bump + least))
            return NoRoom(Invariant($"The bump of {bump} mm goes past the groove of {cut.GrooveDepth} mm."));
        var (back, front, edge) = (lid.Back.ToDouble(), lid.Front.ToDouble(), lid.Edge.ToDouble());
        var (end, middle) = (back + hook + arm + (width / 2), edge - (2 * width));
        if (Under(front - end, LeastWall) || Under(2 * middle, LeastWall))
            return NoRoom(Invariant($"The lid of {front - back:0.######} mm by {2 * edge:0.######} mm has no room for two arms of {arm} mm by {width} mm and their slits."));
        var (start, floor) = (front - FingerFront - FingerLength, cut.LidThickness!.Value - FingerDepth);
        if (Under(floor, LeastWall) || FingerHalf > opening.ToDouble() || Under(start - back - hook, LeastWall) || (Under(start - end, LeastWall) && Under(middle - FingerHalf, LeastWall)))
            return NoRoom(Invariant($"The lid of {front - back:0.######} mm by {2 * edge:0.######} mm by {cut.LidThickness} mm has no room for the notch of the finger beside the arms."));
        return (new LidArms(cut, frame, lid, up, wall), null, null);
    }

    // Item 4: the bumps that stay when the groove is cut. Each one goes into the side, the floor and the ceiling of the groove, so no face of
    // it is on the plane of a face of the groove. ADR-0869: under a sloped lip the bump ends where the slope starts.
    public IEnumerable<KernelSolid> BumpTools(Guid cut)
    {
        var past = (_ledge - _rim) / 4;
        return Sides.Select(side => Bump(side, cut, _depth / 2, (_rim - past, _sloped ? _ledge : _ledge + past)));
    }

    // The bump in the groove only, as the box holds it.
    public KernelSolid Bump(int side) => Bump(side, BumpKey, Rational.Zero, (_rim, _ledge));

    private KernelSolid Bump(int side, Guid feature, Rational into, (Rational From, Rational To) up)
    {
        var middle = _hook + (_notch / 2);
        var (crest, foot, top) = (_crest / 2, (_crest / 2) + _bump, _wall - _bump);
        List<(Rational Along, Rational Across)> contour = [(middle - foot, _wall), (middle - crest, top), (middle + crest, top), (middle + foot, _wall)];
        if (into.Sign > 0)
            contour.AddRange([(middle + foot, _wall + into), (middle - foot, _wall + into)]);
        string[] names = into.Sign > 0 ? ["back", "crest", "front", "end", "wall", "start"] : ["back", "crest", "front", "wall"];
        return _frame.Prism(feature, [.. contour.Select(corner => (corner.Along, corner.Across * side))], up, edge => $"bump{Name(side)}/{names[edge]}");
    }

    // Items 2 and 5: the parts that the plate of the lid loses, in the order of the cuts, with the names of the faces that they give.
    public IEnumerable<KernelSolid> LidTools(Guid lid)
    {
        foreach (var side in Sides)
        {
            foreach (var tool in Slit(lid, side, _back - _arm, Through))
                yield return tool;
            yield return Cell(lid, "notch" + Name(side), (_hook, _hook + _notch), side, (_edge - _notchDepth, _edge + _arm), Through);
        }

        var start = _front - Rational.FromDouble(FingerFront) - Rational.FromDouble(FingerLength);
        var half = Rational.FromDouble(FingerHalf);
        var top = _rim + _plate;
        yield return Named(_frame.Box(lid, (start, start + Rational.FromDouble(FingerLength)), (-half, half), (top - Rational.FromDouble(FingerDepth), top + _plate)), "finger");
    }

    // Item 6: the parts that fill the slit and its round end again, for the checks.
    public IEnumerable<KernelSolid> Fill(int side) => Slit(BumpKey, side, _back, (_rim, _rim + _plate));

    private IEnumerable<KernelSolid> Slit(Guid feature, int side, Rational from, (Rational From, Rational To) up)
    {
        var inner = _edge - _arm;
        yield return Cell(feature, "slit" + Name(side), (from, _end), side, (inner - _slit, inner), up);
        var middle = Round(side);
        yield return _frame.Prism(feature, [.. CylinderStep.Circle(_radius).Select(corner => (_end + corner.X, middle + corner.Y))], up, _ => "round" + Name(side));
    }

    // Item 6: the part of the lid that the bump may touch: the hook at the end of the arm.
    public KernelSolid HookCell(int side) => Cell(BumpKey, "hook", (_back - _arm, _hook), side, (_edge - _notchDepth, _edge + _arm), Through);

    // Item 6: the place of the arms and of their slits, where a part that another step adds to the lid stops the arms.
    public KernelSolid ArmZone(int side)
        => Cell(BumpKey, "zone", (_back - _arm, _end + _arm), side, (_edge - (_arm * 2), _edge + _arm), (_rim - _plate, _rim + (_plate * 2)));

    // Item 7: the arm with its hook and its notch, and its slit. A body in this place stops the arm. A body that is fixed to the lid also stops the arm when
    // it only touches it, so its place goes a little past the arm.
    public IEnumerable<KernelSolid> Place(int side, bool touched)
    {
        var past = touched ? Rational.FromDouble(Touching) : Rational.Zero;
        return Fill(side).Prepend(Cell(BumpKey, "arm", (_back - past, _end), side, (_edge - _arm, _edge + past), (_rim - past, _rim + _plate + past)));
    }

    // The curve of the round end of each slit, as a drawing shows it.
    public IEnumerable<(string Element, SideCurve Curve)> Rounds()
        => Sides.Select(side => ("round" + Name(side), new SideCurve(
            SideCurveKind.Cylinder, _frame.Point(_end, Round(side), Through.From), _frame.Point(0, 0, Through.To - Through.From), Rational.FromDouble(_radius), IsArc: true)));

    // The directions from the middle of the lid to its side, and out of the box.
    public Vector3R Across(int side) => _frame.Point(0, side, 0);

    public Vector3R Along => _frame.Point(1, 0, 0);

    // ADR-0869: the ribs of a lid under a sloped lip start here, after the round end of each slit, and stay beside the notch of the finger.
    public Rational RibsFrom => _end + (_arm / 2) + 1;

    public static Rational RibsPast => Rational.FromDouble(FingerHalf);

    private (Rational From, Rational To) Through => (_rim - (_plate / 2), _rim + _plate + (_plate / 2));

    private Rational Round(int side) => (_edge - _arm - (_arm / 2)) * side;

    private string Name(int side) => (side > 0 ? "+" : "-") + "xyz"[_frame.Side];

    private KernelSolid Cell(Guid feature, string name, (Rational From, Rational To) along, int side, (Rational From, Rational To) across, (Rational From, Rational To) up)
        => Named(_frame.Box(feature, along, side > 0 ? across : (-across.To, -across.From), up), name);

    private static KernelSolid Named(KernelSolid solid, string name) => solid.Retagged(tag => tag with { Element = $"{name}/{tag.Element}" });
}
