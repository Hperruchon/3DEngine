using Design.Making;
using Design.Values;

namespace Design.Tests.Making;

// ADR-0615 (row B7.4, TASK-1224): the rule of the plate against a search of each choice, and the place of a part on the plate.
public sealed class PrinterPlateTests
{
    private const double Unsure = 0.06;

    private static readonly (double C, double S)[] Angles = [.. Enumerable.Range(0, 4501).Select(i => (Math.Cos(i * Math.PI / 9000), Math.Sin(i * Math.PI / 9000)))];

    private static (double X, double Y)[] Rectangle(double p, double q, double c = 1, double s = 0)
        => [.. new[] { (0.0, 0.0), (p, 0.0), (p, q), (0.0, q) }.Select(point => ((c * point.Item1) - (s * point.Item2), (s * point.Item1) + (c * point.Item2)))];

    // M7-11, "20000 random rectangles": the rule against 4501 angles. The search says nothing when the plate is nearer than 0.06 mm to the limit.
    [Fact]
    public void The_Rule_Of_The_Turned_Part_Agrees_With_A_Search_By_Small_Turns()
    {
        var random = new Random(1224);
        var (unsure, turned, refused) = (0, 0, 0);
        for (var i = 0; i < 20000; i++)
        {
            var (x, y, p, q) = (150 + (200 * random.NextDouble()), 150 + (200 * random.NextDouble()), 5 + (445 * random.NextDouble()), 5 + (445 * random.NextDouble()));
            var word = new PrinterPlate(x, y, 100, 0, 0).Word(Rectangle(p, q), 10).Word;
            if ((p <= x && q <= y) || (q <= x && p <= y))
            {
                Assert.Equal(Verdict.Good, word);
                continue;
            }

            var needed = double.MaxValue;
            foreach (var (c, s) in Angles)
            {
                var (along, across) = ((p * c) + (q * s), (p * s) + (q * c));
                needed = Math.Min(needed, Math.Min(Math.Max(along - x, across - y), Math.Max(along - y, across - x)));
            }

            if (Math.Abs(needed) < Unsure)
                unsure++;
            else
                Assert.True(word == (needed < 0 ? Verdict.Depends : Verdict.Refused), $"{p} x {q} on {x} x {y}: {word}, and the search needs {needed}.");
            (turned, refused) = (turned + (word == Verdict.Depends ? 1 : 0), refused + (word == Verdict.Refused ? 1 : 0));
        }

        Assert.True(unsure < 40 && turned > 100 && refused > 5000, $"{unsure} not judged, {turned} turned, {refused} refused.");
    }

    // The closed corner against each place of the part on the plate, in steps of 1.
    [Fact]
    public void The_Closed_Corner_Agrees_With_Each_Place_Of_The_Part()
    {
        // No point of a torus is sure, so one point alone is its proof. It refuses nothing (found by the review: it stopped the query).
        Assert.Equal(Verdict.Good, new PrinterPlate(10, 10, 10, 0, 0).Word([(0, 0)], 0).Word);

        foreach (var (x, y) in new[] { (8, 10), (10, 8), (9, 9) })
        foreach (var cx in new[] { 0, 2, 3 })
        foreach (var cy in new[] { 0, 1, 3 })
        foreach (var p in Enumerable.Range(1, 11))
        foreach (var q in Enumerable.Range(1, 11))
        {
            bool Place(int w, int d, bool corner) => Enumerable.Range(0, Math.Max(0, x - w + 1)).Any(left => Enumerable.Range(0, Math.Max(0, y - d + 1))
                .Any(front => !corner || left >= cx || front >= cy));
            var (free, straight) = (Place(p, q, true) || Place(q, p, true), Place(p, q, false) || Place(q, p, false));

            var (word, reason, _, _) = new PrinterPlate(x, y, 5, cx, cy).Word(Rectangle(p, q, 0.6, 0.8), 5);

            Assert.True(free == (word == Verdict.Good) && (straight && !free) == (reason == PlateReason.ClosedCorner), $"{p} x {q} on {x} x {y}, corner {cx} x {cy}: {word}, {reason}.");
        }
    }

    // An outline that is no rectangle: "good" and "turned" need a place that the search finds, and "refused" needs that it finds none.
    [Fact]
    public void Other_Outlines_Have_No_Word_That_The_Search_Denies()
    {
        var random = new Random(615);
        var plate = new PrinterPlate(120, 100, 10, 0, 0);
        var words = new Dictionary<PlateReason, int>();
        for (var i = 0; i < 800; i++)
        {
            var (wide, deep) = (60 + (130 * random.NextDouble()), 10 + (110 * random.NextDouble()));
            var points = Enumerable.Range(0, 3 + (i % 6)).Select(_ => (X: wide * random.NextDouble(), Y: deep * random.NextDouble())).ToList();
            var (word, reason, _, _) = plate.Word(points, 10);
            var least = double.MaxValue;
            for (var k = 0; k < Angles.Length; k += 4)
            {
                var (c, s) = Angles[k];
                double l = 1e9, r = -1e9, f = 1e9, b = -1e9;
                foreach (var (x, y) in points)
                {
                    var (u, v) = ((c * x) + (s * y), (c * y) - (s * x));
                    (l, r, f, b) = (Math.Min(l, u), Math.Max(r, u), Math.Min(f, v), Math.Max(b, v));
                }

                least = Math.Min(least, Math.Min(Math.Max(r - l - 120, b - f - 100), Math.Max(r - l - 100, b - f - 120)));
            }

            words[reason] = words.GetValueOrDefault(reason) + 1;
            Assert.True(reason switch
            {
                PlateReason.None or PlateReason.Turned => word == (reason == PlateReason.None ? Verdict.Good : Verdict.Depends) && least < 0.1,
                PlateReason.TooLarge => word == Verdict.Refused && least > 0,
                _ => word == Verdict.Depends && reason == PlateReason.NoTurnFound && least > -1.5,
            }, $"{i}: {word}, {reason}, and the search needs {least}.");
        }

        Assert.True(words.Count == 4 && words.Values.All(count => count >= 5), string.Join(", ", words));
    }

    // M7-21: the box turns, it does not become its mirror, and its lowest point is on the plate.
    [Fact]
    public void A_Box_Stands_On_The_Face_That_Is_Down()
    {
        // The box of 10 x 20 x 30 at a place of the drawing, with each triangle out of the material.
        var corners = Enumerable.Range(0, 8).Select(i => (X: -4.0 + (10 * (i & 1)), Y: 7.0 + (20 * ((i >> 1) & 1)), Z: -15.0 + (30 * (i >> 2)))).ToList();
        int[] triangles = [0, 2, 3, 0, 3, 1, 4, 5, 7, 4, 7, 6, 0, 1, 5, 0, 5, 4, 2, 6, 7, 2, 7, 3, 0, 4, 6, 0, 6, 2, 1, 3, 7, 1, 7, 5];
        double Volume(IReadOnlyList<(double X, double Y, double Z)> at) => triangles.Chunk(3).Select(t => (A: at[t[0]], B: at[t[1]], C: at[t[2]]))
            .Sum(t => (t.A.X * ((t.B.Y * t.C.Z) - (t.B.Z * t.C.Y))) + (t.A.Y * ((t.B.Z * t.C.X) - (t.B.X * t.C.Z))) + (t.A.Z * ((t.B.X * t.C.Y) - (t.B.Y * t.C.X)))) / 6;
        Assert.Equal(6000, Volume(corners), 6);

        var box = MakingCase.Read("M7-21");
        foreach (var down in new[] { (0.0, 1.0, 0.0), (0.0, -1.0, 0.0) })
        {
            var placed = new PlatePosition(down).Placed(corners);
            box.Is("height", placed.Max(point => point.Z));
            box.Is("lowest point", placed.Min(point => point.Z));
            box.Is("volume", Volume(placed));
        }

        box.Whole();

        // Other directions, one of them at an angle: always a turn.
        var seventh = 1.0 / 7;
        foreach (var down in new[] { (0.0, 0.0, -1.0), (0.0, 0.0, 1.0), (1.0, 0.0, 0.0), (-1.0, 0.0, 0.0), (2 * seventh, -3 * seventh, 6 * seventh) })
        {
            var placed = new PlatePosition(down).Placed(corners);
            Assert.Equal((6000, 0, 0, 0), (Math.Round(Volume(placed), 6), placed.Min(point => point.X), placed.Min(point => point.Y), placed.Min(point => point.Z)));
        }
    }
}
