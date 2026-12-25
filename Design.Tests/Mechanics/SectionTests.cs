using Design.Mechanics.Bars;

namespace Design.Tests.Mechanics;

// ADR-0803 item 2 (row S4.1, TASK-1617): the numbers of a cut. The judge is another calculation: it cuts the shape into triangles from a place
// outside, and it takes the middles of their sides.
public sealed class SectionTests
{
    private const double Close = 1e-4;

    private static Section Of(params (double U, double V)[][] outlines)
        => Section.Of([.. outlines.Select(outline => (IReadOnlyList<SectionPoint>)[.. outline.Select(corner => new SectionPoint(corner.U, corner.V))])])!;

    private static (double U, double V)[] Box(double left, double right, double bottom, double top) => [(left, bottom), (right, bottom), (right, top), (left, top)];

    // A T: a flange over a web.
    private static (double U, double V)[] Tee(double flange, double flangeThick, double web, double webHigh)
        => [(-web / 2, 0), (web / 2, 0), (web / 2, webHigh), (flange / 2, webHigh), (flange / 2, webHigh + flangeThick), (-flange / 2, webHigh + flangeThick), (-flange / 2, webHigh), (-web / 2, webHigh)];

    private sealed record Sums(double Area, double U, double V, double Vv, double Uu, double Uv);

    // For a triangle, one third of its area times the sum over the middles of its sides is exact for each square.
    private static Sums Judge((double U, double V)[][] outlines)
    {
        var (area, u, v, vv, uu, uv) = (0.0, 0.0, 0.0, 0.0, 0.0, 0.0);
        var from = (U: -7.3, V: 11.9);
        foreach (var outline in outlines)
        {
            for (var i = 0; i < outline.Length; i++)
            {
                var (a, b) = (outline[i], outline[(i + 1) % outline.Length]);
                var third = ((a.U - from.U) * (b.V - from.V) - (b.U - from.U) * (a.V - from.V)) / 6;
                foreach (var (p, q) in new[] { (from, a), (a, b), (b, from) })
                {
                    var (x, y) = ((p.U + q.U) / 2, (p.V + q.V) / 2);
                    (area, u, v, vv, uu, uv) = (area + third, u + third * x, v + third * y, vv + third * y * y, uu + third * x * x, uv + third * x * y);
                }
            }
        }
        var (cu, cv) = (u / area, v / area);
        return new(area, cu, cv, vv - area * cv * cv, uu - area * cu * cu, uv - area * cu * cv);
    }

    private static bool Agrees(Sums judge, double area, double u, double v, double vv, double uu, double uv)
    {
        var size = Math.Sqrt(judge.Area);
        bool Near(double a, double b, double scale) => Math.Abs(a - b) <= 1e-9 * scale;
        return Near(judge.Area, area, judge.Area) && Near(judge.U, u, size) && Near(judge.V, v, size)
            && Near(judge.Vv, vv, judge.Vv + judge.Uu) && Near(judge.Uu, uu, judge.Vv + judge.Uu) && Near(judge.Uv, uv, judge.Vv + judge.Uu);
    }

    // A shape around a place, with a hole when there is room, and sometimes with a deep inner corner.
    private static (double U, double V)[][] Shape(Random random)
    {
        var count = random.Next(3, 12);
        var (x, y) = (random.NextDouble() * 20 - 10, random.NextDouble() * 20 - 10);
        (double, double)[] Ring(double least, double most, bool turned)
        {
            var angles = Enumerable.Range(0, count).Select(i => 2 * Math.PI * (i + 0.8 * random.NextDouble()) / count);
            return [.. (turned ? angles.Reverse() : angles).Select(angle => (Radius: least + (most - least) * random.NextDouble(), angle))
                .Select(p => (x + p.Radius * Math.Cos(p.angle), y + 0.4 * p.Radius * Math.Sin(p.angle)))];
        }
        var outer = Ring(3, 9, false);
        return count > 4 && random.Next(2) == 0 ? [outer, Ring(0.5, 0.9, true)] : [outer];
    }

    [Fact]
    public void Each_Section_Agrees_With_The_Judge_And_Each_Planted_Error_Fails()
    {
        var random = new Random(1617);
        var seen = new bool[6];
        for (var i = 0; i < 400; i++)
        {
            var shape = Shape(random);
            var (section, judge) = (Of(shape), Judge(shape));
            var (area, centre) = (section.AreaMm2, section.Centre);
            bool Same(double a, double u, double v, double vv, double uu, double uv) => Agrees(judge, a, u, v, vv, uu, uv);
            Assert.True(Same(area, centre.U, centre.V, section.SecondMomentMm4, section.SideMomentMm4, section.MixedMomentMm4), $"shape {i}");

            // Planted: the hole counts as material, the moment is about the middle of the box, the two moments change places, the mixed one is
            // forgotten, the centre is the middle of the box, and the area is 0.01 % too large.
            var middle = new SectionPoint((section.Least.U + section.Most.U) / 2, (section.Least.V + section.Most.V) / 2);
            var off = area * (middle.V - centre.V) * (middle.V - centre.V);
            seen[0] |= !Same(area + (2 * section.HoleAreaMm2), centre.U, centre.V, section.SecondMomentMm4, section.SideMomentMm4, section.MixedMomentMm4);
            seen[1] |= !Same(area, centre.U, centre.V, section.SecondMomentMm4 + off, section.SideMomentMm4, section.MixedMomentMm4);
            seen[2] |= !Same(area, centre.U, centre.V, section.SideMomentMm4, section.SecondMomentMm4, section.MixedMomentMm4);
            seen[3] |= !Same(area, centre.U, centre.V, section.SecondMomentMm4, section.SideMomentMm4, 0);
            seen[4] |= !Same(area, middle.U, middle.V, section.SecondMomentMm4, section.SideMomentMm4, section.MixedMomentMm4);
            seen[5] |= !Same(area * (1 + Close), centre.U, centre.V, section.SecondMomentMm4, section.SideMomentMm4, section.MixedMomentMm4);
        }
        Assert.All(seen, Assert.True);
    }

    [Fact]
    public void Known_Shapes_Have_The_Numbers_Of_Their_Formulas()
    {
        var full = Of(Box(1, 11, -3, 1));
        Assert.Equal((40, 10 * 64 / 12.0, 4 * 1000 / 12.0, 0, 2, 10, 4), (full.AreaMm2, full.SecondMomentMm4, full.SideMomentMm4, Math.Round(full.MixedMomentMm4, 9), full.FarthestFibreMm, full.WidthMm, full.ThicknessMm));
        Assert.Equal(40 * 5 / 6.0, full.ShearAreaMm2, 9);
        Assert.Equal(new SectionPoint(6, -1), full.Centre);
        Assert.True(full.Solid && full.Mirrored());

        // A square tube.
        var tube = Of(Box(0, 12, 0, 12), [.. Box(2, 10, 2, 10).Reverse()]);
        Assert.Equal((80, 64, 2), (tube.AreaMm2, tube.HoleAreaMm2, tube.ThinnestMm()));
        Assert.Equal((20736 - 4096) / 12.0, tube.SecondMomentMm4, 9);
        Assert.False(tube.Solid);

        // A T of 12 x 2 over a web of 2 x 8: the centre is at (16 x 4 + 24 x 9) / 40 = 7.
        var tee = Of(Tee(12, 2, 2, 8));
        Assert.Equal((40, 7), (tee.AreaMm2, tee.Centre.V));
        Assert.Equal((2 * 512 / 12.0) + (16 * 9) + (12 * 8 / 12.0) + (24 * 4), tee.SecondMomentMm4, 9);
        Assert.Equal((7, 2), (tee.FarthestFibreMm, tee.ThinnestMm()));
        Assert.True(tee.Mirrored());

        // A channel on its side is not the same on its two sides, and an outline with no area is no section.
        Assert.False(Of([(0, 0), (6, 0), (6, 1), (1, 1), (1, 7), (6, 7), (6, 8), (0, 8)]).Mirrored());
        Assert.Null(Section.Of([[new(0, 0), new(1, 0), new(2, 0)]]));
    }

    // The place of the shear: many thin layers, with the width of each one from the sides that it crosses.
    [Fact]
    public void The_Shear_Area_Agrees_With_Thin_Layers()
    {
        var random = new Random(803);
        for (var i = 0; i < 12; i++)
        {
            var shape = Shape(random);
            var section = Of(shape);
            var (count, moment, sum) = (3000, 0.0, 0.0);
            var step = section.ThicknessMm / count;
            for (var layer = 0; layer < count; layer++)
            {
                var v = section.Most.V - (step * (layer + 0.5));
                var places = shape.SelectMany(outline => outline.Select((a, k) => (A: a, B: outline[(k + 1) % outline.Length]))).Where(side => side.A.V > v != side.B.V > v)
                    .Select(side => side.A.U + ((side.B.U - side.A.U) * (v - side.A.V) / (side.B.V - side.A.V))).Order().ToList();
                var width = Enumerable.Range(0, places.Count / 2).Sum(k => places[(2 * k) + 1] - places[2 * k]);
                var part = width * step * (v - section.Centre.V);
                sum += (moment + (part / 2)) * (moment + (part / 2)) / width * step;
                moment += part;
            }
            Assert.InRange(section.SecondMomentMm4 * section.SecondMomentMm4 / sum / section.ShearAreaMm2, 0.999, 1.001);
        }
    }

    // Each true shape in the errors has its numbers between the low and the high side of the made section.
    [Fact]
    public void The_Made_Section_Holds_Each_Shape_In_The_Errors()
    {
        // A flange does not carry on its whole width: 1 % more bend and 6 % more stretch. A full bar has no flange.
        var (tee, full) = (Of(Tee(12, 2, 2, 8)), Of([(0, 0), (4, 0), (4, 3), (0, 3)]));
        Assert.Equal((1.01, 1.0605, 1.0), (Math.Round(tee.SecondMomentMm4 / tee.Made(0, 0).SecondMomentMm4.Low!.Value, 9),
            Math.Round(tee.Made(0, 0).FarthestFibreMm.High!.Value / tee.Made(0, 0).SecondMomentMm4.Low!.Value * tee.SecondMomentMm4 / tee.FarthestFibreMm, 9),
            Math.Round(full.Made(0, 0).FarthestFibreMm.High!.Value / full.FarthestFibreMm, 9)));

        var random = new Random(41);
        for (var i = 0; i < 600; i++)
        {
            double Size(double least, double most) => least + ((most - least) * random.NextDouble());
            double[] drawn = [Size(6, 14), Size(1.5, 3), Size(1.5, 3), Size(4, 10)];
            static double Error(double size) => size <= 3 ? 0.125 : size <= 6 ? 0.15 : size <= 10 ? 0.18 : 0.215;
            double[] made = [.. drawn.Select(size => size + (Error(size) * (random.Next(3) == 0 ? (2 * random.Next(2)) - 1 : Size(-1, 1))))];
            foreach (var shape in new Func<double[], (double U, double V)[][]>[]
                {
                    s => [Tee(s[0], s[1], s[2], s[3])],
                    s => [Box(0, s[0], 0, s[1])],
                    s => [Box(-s[0] / 2, s[0] / 2, -s[3] / 2, s[3] / 2), [.. Box(-(s[0] / 2) + s[1], (s[0] / 2) - s[1], -(s[3] / 2) + (s[2] / 2), (s[3] / 2) - (s[2] / 2)).Reverse()]],
                })
            {
                var (section, real) = (Of(shape(drawn)).Made(Error(drawn[0]), Error(Math.Max(drawn[0], drawn[3]))), Of(shape(made)));
                void Holds(Design.Values.LowHigh range, double number) => Assert.True((range.Low ?? 0) <= number * (1 + 1e-12) && number * (1 - 1e-12) <= (range.High ?? double.MaxValue), $"{range.Low} {number} {range.High}");
                Holds(section.SecondMomentMm4, real.SecondMomentMm4);
                Holds(section.FarthestFibreMm, real.FarthestFibreMm);
                Holds(section.ShearAreaMm2, real.ShearAreaMm2);
            }
        }
    }
}
