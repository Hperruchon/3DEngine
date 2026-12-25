using Design.Values;

namespace Design.Mechanics.Bars;

// A place on a cut across a bar, in mm: U goes across the force, and V goes along it.
public readonly record struct SectionPoint(double U, double V);

// The cut of a bar by a plane (docs/design/sheets/resistance.md, A6; ADR-0803). An outer outline goes counter-clockwise and the outline of a
// hole goes clockwise. Each number is a sum over the sides of the outlines, with + - * / and a square root only.
public sealed class Section
{
    private const double Same = 1e-9;

    // A wide flange does not carry on its whole width. For a flange of L/10, the bend is less than 1 % larger, and the stretch at the held end
    // at most 6 % larger (the rule of Eurocode 3, part 1-5, for a bar with one held end gives 5.5 %). The two factors together give this 6 %.
    private const double FlangeBend = 1.01;
    private const double FlangeFibre = 1.05;

    private readonly (SectionPoint From, SectionPoint To)[] _sides;
    private double? _shearArea;

    public double AreaMm2 { get; }

    public SectionPoint Centre { get; }

    // For a bend along V, for a bend along U, and the mixed one. The mixed one is 0 when the bar bends along the force.
    public double SecondMomentMm4 { get; }

    public double SideMomentMm4 { get; }

    public double MixedMomentMm4 { get; }

    // The corners of the box around the section.
    public SectionPoint Least { get; }

    public SectionPoint Most { get; }

    public double WidthMm => Most.U - Least.U;

    public double ThicknessMm => Most.V - Least.V;

    public double FarthestFibreMm { get; }

    // The area that resists the shear. For a layer at the height v, Q is the first moment of the part above it, and b is its width. The area is
    // I^2 / (integral of Q^2 / b): 5/6 of a rectangle.
    public double ShearAreaMm2 => _shearArea ??= ShearArea();

    public double HoleAreaMm2 { get; }

    // One outline with no inner corner: such a bar has no flange and no thin wall that can fold.
    public bool Solid { get; }

    // Null when the outlines hold no area.
    public static Section? Of(IReadOnlyList<IReadOnlyList<SectionPoint>> outlines)
    {
        var clean = outlines.Select(WithoutStraightCorners).Where(outline => outline.Count > 2).ToList();
        return clean.Sum(outline => Twice(outline)) > 0 ? new(clean) : null;
    }

    private Section(IReadOnlyList<IReadOnlyList<SectionPoint>> outlines)
    {
        _sides = [.. outlines.SelectMany(Pairs)];
        var points = outlines.SelectMany(outline => outline).ToList();
        var (left, right, bottom, top) = (points.Min(p => p.U), points.Max(p => p.U), points.Min(p => p.V), points.Max(p => p.V));
        (Least, Most) = (new(left, bottom), new(right, top));

        // The sums start from the middle, so a section far from the origin loses no digit.
        var middle = new SectionPoint((left + right) / 2, (bottom + top) / 2);
        var (area, firstU, firstV, uu, vv, uv, holes) = (0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0);
        foreach (var (from, to) in _sides)
        {
            var (a, b, c, d) = (from.U - middle.U, from.V - middle.V, to.U - middle.U, to.V - middle.V);
            var cross = a * d - c * b;
            area += cross / 2;
            firstU += (a + c) * cross / 6;
            firstV += (b + d) * cross / 6;
            uu += (a * a + a * c + c * c) * cross / 12;
            vv += (b * b + b * d + d * d) * cross / 12;
            uv += (a * d + 2 * a * b + 2 * c * d + c * b) * cross / 24;
        }
        foreach (var outline in outlines)
            holes += Math.Max(0, -Twice(outline) / 2);

        var (atU, atV) = (firstU / area, firstV / area);
        (AreaMm2, HoleAreaMm2, Centre) = (area, holes, new(middle.U + atU, middle.V + atV));
        (SideMomentMm4, SecondMomentMm4, MixedMomentMm4) = (uu - area * atU * atU, vv - area * atV * atV, uv - area * atU * atV);
        FarthestFibreMm = Math.Max(top - Centre.V, Centre.V - bottom);
        Solid = outlines.Count == 1 && Turns(outlines[0]).All(turn => turn >= -Same);
    }

    private static double Twice(IReadOnlyList<SectionPoint> outline)
        => Pairs(outline).Sum(side => (side.From.U - outline[0].U) * (side.To.V - outline[0].V) - (side.To.U - outline[0].U) * (side.From.V - outline[0].V));

    private static IEnumerable<(SectionPoint From, SectionPoint To)> Pairs(IReadOnlyList<SectionPoint> outline)
        => outline.Select((from, i) => (from, outline[(i + 1) % outline.Count]));

    private static double Length(SectionPoint a, SectionPoint b) => Math.Sqrt((b.U - a.U) * (b.U - a.U) + (b.V - a.V) * (b.V - a.V));

    // How much the outline turns at each corner: the sine of the angle, above 0 to the left.
    private static IEnumerable<double> Turns(IReadOnlyList<SectionPoint> outline)
        => outline.Select((at, i) => Turn(outline[(i + outline.Count - 1) % outline.Count], at, outline[(i + 1) % outline.Count]));

    private static double Turn(SectionPoint before, SectionPoint at, SectionPoint after)
        => ((at.U - before.U) * (after.V - at.V) - (at.V - before.V) * (after.U - at.U)) / (Length(before, at) * Length(at, after));

    // The faces of one plane can meet inside a side, and two places can be nearly the same. Such a place is no corner.
    private static List<SectionPoint> WithoutStraightCorners(IReadOnlyList<SectionPoint> outline)
    {
        var size = outline.Count == 0 ? 0 : outline.Max(p => p.U) - outline.Min(p => p.U) + outline.Max(p => p.V) - outline.Min(p => p.V);
        var kept = outline.ToList();
        for (var i = 0; i < kept.Count && kept.Count > 2;)
        {
            var (before, at, after) = (kept[(i + kept.Count - 1) % kept.Count], kept[i], kept[(i + 1) % kept.Count]);
            if (Length(before, at) <= Same * size || Length(at, after) <= Same * size || Math.Abs(Turn(before, at, after)) <= Same)
            {
                kept.RemoveAt(i);
                i = Math.Max(0, i - 1);
            }
            else
                i++;
        }
        return kept;
    }

    private double ShearArea()
    {
        var levels = _sides.Select(side => side.From.V).Order().ToList();
        var (sum, above) = (0.0, 0.0);

        // The width at a height, from the sides that pass a level inside the same band: a side that goes up has the material on its left.
        for (var i = levels.Count - 1; i > 0; i--)
        {
            var (low, high) = (levels[i - 1], levels[i]);
            if (high - low <= Same * ThicknessMm)
                continue;
            var middle = (low + high) / 2;
            var crossing = _sides.Where(side => (side.From.V > middle) != (side.To.V > middle)).ToList();
            double Width(double v) => crossing.Sum(side =>
                (side.To.V > side.From.V ? 1 : -1) * (side.From.U + (side.To.U - side.From.U) * (v - side.From.V) / (side.To.V - side.From.V)));

            // The first moment of the part of the band above a height, by the rule of Simpson, which is exact here.
            double Part(double v)
            {
                double At(double w) => Width(w) * (w - Centre.V);
                return (high - v) / 6 * (At(v) + 4 * At((v + high) / 2) + At(high));
            }

            // The rule of Gauss with three places.
            var reach = (high - low) / 2 * Math.Sqrt(0.6);
            foreach (var (v, weight) in new[] { (middle - reach, 5.0), (middle, 8.0), (middle + reach, 5.0) })
            {
                var moment = above + Part(v);
                sum += moment * moment / Width(v) * weight * (high - low) / 18;
            }
            above += Part(low);
        }
        return SecondMomentMm4 * SecondMomentMm4 / sum;
    }

    // A force through the centre does not turn an open section only if the two halves are the same.
    public bool Mirrored()
    {
        var close = 1e-6 * (WidthMm + ThicknessMm);
        return _sides.All(side => _sides.Any(other => Distance(new(2 * Centre.U - side.From.U, side.From.V), other) <= close));
    }

    public IEnumerable<SectionPoint> Corners => _sides.Select(side => side.From);

    // True when the way from one place to another one goes along the outline.
    public bool HasOnSide(SectionPoint from, SectionPoint to, double close)
        => new[] { from, new((from.U + to.U) / 2, (from.V + to.V) / 2), to }.All(place => _sides.Any(side => Distance(place, side) <= close));

    // The distance from a place to the material: 0 inside an outline.
    public double Away(SectionPoint place)
        => Contains(place) ? 0 : _sides.Min(side => Distance(place, side));

    // A place on a side can be inside or outside.
    public bool Contains(SectionPoint place)
        => _sides.Count(side => (side.From.V > place.V) != (side.To.V > place.V)
            && place.U < side.From.U + (side.To.U - side.From.U) * (place.V - side.From.V) / (side.To.V - side.From.V)) % 2 == 1;

    // A place that is well inside: the middle of the widest part, among the middles of the bands between the corners.
    public SectionPoint Inside()
    {
        var levels = _sides.Select(side => side.From.V).Order().ToList();
        var (best, widest) = (Centre, 0.0);
        foreach (var (low, high) in levels.Zip(levels.Skip(1)))
        {
            var v = (low + high) / 2;
            var places = _sides.Where(side => (side.From.V > v) != (side.To.V > v))
                .Select(side => side.From.U + (side.To.U - side.From.U) * (v - side.From.V) / (side.To.V - side.From.V)).Order().ToList();
            for (var i = 0; i + 1 < places.Count; i += 2)
            {
                var room = Math.Min(places[i + 1] - places[i], high - low);
                if (room > widest)
                    (best, widest) = (new((places[i] + places[i + 1]) / 2, v), room);
            }
        }
        return best;
    }

    private static double Distance(SectionPoint place, (SectionPoint From, SectionPoint To) side)
    {
        var (u, v) = (side.To.U - side.From.U, side.To.V - side.From.V);
        var along = Math.Clamp(((place.U - side.From.U) * u + (place.V - side.From.V) * v) / (u * u + v * v), 0, 1);
        return Length(place, new(side.From.U + along * u, side.From.V + along * v));
    }

    // The thinnest wall: the shortest way through the material between two sides whose normals are at least 120 degrees apart.
    public double ThinnestMm()
    {
        var thinnest = Math.Min(WidthMm, ThicknessMm);
        foreach (var a in _sides)
        {
            foreach (var b in _sides)
            {
                var cosine = ((a.To.U - a.From.U) * (b.To.U - b.From.U) + (a.To.V - a.From.V) * (b.To.V - b.From.V)) / (Length(a.From, a.To) * Length(b.From, b.To));
                if (cosine > -0.5 || a == b)
                    continue;
                foreach (var end in new[] { a.From, a.To })
                {
                    var (u, v) = (b.To.U - b.From.U, b.To.V - b.From.V);
                    var along = Math.Clamp(((end.U - b.From.U) * u + (end.V - b.From.V) * v) / (u * u + v * v), 0, 1);
                    var near = new SectionPoint(b.From.U + along * u, b.From.V + along * v);
                    if (Length(end, near) < thinnest && Contains(new((end.U + near.U) / 2, (end.V + near.V) / 2)))
                        thinnest = Length(end, near);
                }
            }
        }
        return thinnest;
    }

    // The numbers of the section as it is made. The error of a size is half of its range, so each face moves by at most half of the larger error.
    // A strip along each side then goes away or comes. It can also move the centre.
    public BarSection Made(double widthError, double thicknessError)
    {
        static LowHigh Size(double size, double error) => new(size - error, size, size + error, ValueState.Chosen);
        if (Solid && _sides.Length == 4 && _sides.All(side =>
                Math.Min(Math.Abs(side.To.U - side.From.U), Math.Abs(side.To.V - side.From.V)) <= Same * (WidthMm + ThicknessMm))
            && WidthMm > widthError && ThicknessMm > thicknessError)
            return BarSection.Rectangle(Size(WidthMm, widthError), Size(ThicknessMm, thicknessError));

        var move = Math.Max(widthError, thicknessError) / 2;
        var (strip, first, second) = (0.0, 0.0, 0.0);
        foreach (var (from, to) in _sides)
        {
            // The mean of the squares of the heights along the side, and the two ends of the strip at the largest height.
            var (a, b) = (from.V - Centre.V, to.V - Centre.V);
            var (area, ends) = (move * Length(from, to), 2 * move * move);
            var (arm, far) = (Math.Sqrt((a * a + a * b + b * b) / 3) + move, Math.Max(Math.Abs(a), Math.Abs(b)) + move);
            (strip, first, second) = (strip + area + ends, first + area * arm + ends * far, second + area * arm * arm + ends * far * far);
        }

        var least = AreaMm2 - strip;
        var shift = first / least;
        var (bend, fibre) = Solid ? (1.0, 1.0) : (FlangeBend, FlangeFibre);
        double? Known(double number) => least > 0 && number > 0 ? number : null;
        double Part(double part) => part * part / (AreaMm2 * AreaMm2) * ShearAreaMm2;
        return new(
            new(Known(Part(least)), ShearAreaMm2, Part(AreaMm2 + strip), ValueState.Chosen),
            new(Known((SecondMomentMm4 - second - first * shift) / bend), SecondMomentMm4, SecondMomentMm4 + second, ValueState.Chosen),
            new(Known(FarthestFibreMm - move - shift), FarthestFibreMm, least > 0 ? (FarthestFibreMm + move + shift) * fibre : null, ValueState.Chosen),
            new(WidthMm, WidthMm, WidthMm, ValueState.Chosen),
            new(ThicknessMm, ThicknessMm, ThicknessMm, ValueState.Chosen));
    }
}
