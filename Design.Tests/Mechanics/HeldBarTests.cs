using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Design.Mechanics.Bars;
using Design.Values;

namespace Design.Tests.Mechanics;

// ADR-0803 items 6 to 9 (row S4.1, TASK-1617): the answer for one held bar. The judge knows the true bar: it takes each true number in its range,
// adds the small pieces of the bar one by one, and compares its bend and its stretch with the answer.
public sealed class HeldBarTests
{
    private const double Most = 0.00465, Breaks = 0.03128;

    private static LowHigh Range(double? low, double? high, ValueState state = ValueState.Published) => new(low, null, high, state);

    private static Section Rectangle(double width, double thick, double off = 0, double beside = 0)
        => Section.Of([[new(beside - (width / 2), off), new(beside + (width / 2), off), new(beside + (width / 2), off + thick), new(beside - (width / 2), off + thick)]])!;

    private static Section Tee(double flange, double flangeThick, double web, double high)
        => Section.Of([[
            new(-web / 2, 0), new(web / 2, 0), new(web / 2, high - flangeThick), new(flange / 2, high - flangeThick), new(flange / 2, high), new(-flange / 2, high),
            new(-flange / 2, high - flangeThick), new(-web / 2, high - flangeThick),
        ]])!;

    private static HeldBar Bar(double low, double high, double length, params IReadOnlyList<Section>[] sections) => new()
    {
        Sections = sections.Length == 1 ? [sections[0], sections[0]] : sections,
        LengthMm = length,
        CornersMm = 0,
        RadiusMm = null,
        OneCorner = false,
        HolderIsDrawn = true,
        HolderBend = 0,
        CarriedMm4 = 0,
        ForceN = Range(low, high, ValueState.Typed),
        DensityKgPerM3 = Range(null, 1240, ValueState.Chosen),
        StiffnessMPa = Range(1890, 2910, ValueState.Sheet),
        SideContraction = Range(0.37, 0.43, ValueState.Chosen),
        StretchLimit = Range(Most, Breaks, ValueState.Chosen),
        FillingIsKnown = true,
    };

    // A bar of 10 x 3 with round corners of 2 and a length of 30.
    private static HeldBar Good(double high = 1) => Bar(0, high, 30, [Rectangle(10, 3)]) with { RadiusMm = (2, 2), CornersMm = 2, CarriedMm4 = 30 * 32 * 32 / 2.0 };

    private static (Verdict, string?, string) Word(HeldBar bar)
    {
        var answer = bar.Answer();
        return (answer.Verdict, answer.Decides, string.Join(",", answer.Limits));
    }

    [Fact]
    public void A_Good_Bar_Loses_Its_Word_When_One_Thing_Is_Not_Known()
    {
        Assert.Equal((Verdict.Good, null, ""), Word(Good()));

        // The held end, the corner, and the filling of a bar that is thicker than two closed skins.
        Assert.Equal((Verdict.Depends, HeldBar.Holder, ""), Word(Good() with { HolderIsDrawn = false }));
        Assert.Equal((Verdict.Depends, HeldBar.Corner, ""), Word(Good() with { RadiusMm = null }));
        Assert.Equal((Verdict.Depends, HeldBar.Corner, ""), Word(Good() with { RadiusMm = (1.5, 2) }));
        Assert.Equal((Verdict.Depends, HeldBar.Corner, ""), Word(Good() with { RadiusMm = (2, 3) }));
        Assert.Equal((Verdict.Depends, HeldBar.Filling, ""), Word(Good() with { FillingIsKnown = false }));
        var thin = Good(0.5) with { Sections = [[Rectangle(10, 2.4)], [Rectangle(10, 2.4)]], RadiusMm = (1.8, 1.8) };
        Assert.Equal((Verdict.Good, null, ""), Word(thin with { FillingIsKnown = false }));
        Assert.Equal((Verdict.Depends, HeldBar.Filling, ""), Word(thin with { FillingIsKnown = false, Sections = [[Rectangle(10, 2.41)], [Rectangle(10, 2.41)]] }));

        // A state that proves nothing, and a side that nobody knows.
        Assert.Equal(Verdict.Depends, (Good() with { StiffnessMPa = Range(1890, 2910, ValueState.Supposed) }).Answer().Verdict);
        Assert.Equal(Verdict.NotVerified, (Good() with { StiffnessMPa = Range(1890, 2910, ValueState.Unconfirmed) }).Answer().Verdict);
        Assert.Equal(Verdict.NotVerified, (Good() with { StiffnessMPa = Range(null, 2910) }).Answer().Verdict);
        Assert.Equal(Verdict.NotVerified, (Good() with { DensityKgPerM3 = Range(null, null) }).Answer().Verdict);
        Assert.Equal(Verdict.NotVerified, (Good() with { StretchLimit = Range(null, null, ValueState.Unknown) }).Answer().Verdict);

        // Four times the thickness: the factor of the corner is not known there.
        Assert.Equal((Verdict.Depends, HeldBar.Length, ""), Word(Good() with { LengthMm = 12, Sections = [[Rectangle(6, 3)], [Rectangle(6, 3)]] }));
    }

    // The largest force of the word "good" is the one of the formula: 1.3 F (L + corner + error) c / (I E), with the limit over 1.2. The far fibre is
    // the one of the thickest bar and the second moment is the one of the thinnest bar.
    [Fact]
    public void The_Force_Decides_Between_The_Three_Words()
    {
        var most = Most / 1.2 / 1.3 * 1890 * (9.82 * 2.875 * 2.875 * 2.875 / 12 / 1.5625) / (30 + 2 + 0.26);
        Assert.InRange(most, 1.0, 3.0);
        Assert.Equal(Verdict.Good, (Good(most * 0.995) with { CarriedMm4 = 0 }).Answer().Verdict);
        Assert.Equal((Verdict.Depends, HeldBar.Force, ""), Word(Good(most * 1.005) with { CarriedMm4 = 0 }));
        Assert.Equal((Verdict.Depends, HeldBar.Stiffness, ""), Word(Good(most * 1.005) with { CarriedMm4 = 0, ForceN = Range(most, most * 1.005, ValueState.Typed) }));

        // The largest good force is this one, also when the force of the question is far above it or is past a limit.
        foreach (var asked in new[] { most * 1.2, 20, 1000 })
            Assert.InRange((Good(asked) with { CarriedMm4 = 0 }).GoodForceN()!.Value, most * 0.99, most * 1.0001);
        Assert.Equal(most / 2, (Good(most / 2) with { CarriedMm4 = 0 }).GoodForceN());
        Assert.Null((Good() with { RadiusMm = null }).GoodForceN());
        Assert.True((Good(1000) with { CarriedMm4 = 1e6 }).GoodForceN() < most * 0.9);

        // The weight of a heavy end can also decide.
        Assert.Equal(Verdict.Depends, (Good(most * 0.995) with { CarriedMm4 = 1e5 }).Answer().Verdict);

        // The bars of the person need no margin.
        Assert.Equal(Verdict.Good, (Good(most * 1.19) with { CarriedMm4 = 0, StiffnessMPa = Range(1890, 2910, ValueState.Measured) }).Answer().Verdict);

        // It breaks only when each side says it: the smallest stretch is above the limit. This plastic breaks early, so the bend is still small. The low
        // side also counts that a bent bar has a shorter arm.
        var breaks = 0.006 * 2910 * (10.18 * 3.125 * 3.125 * 3.125 / 12 / 1.4375) / (30 - 0.26);
        Verdict Breaking(double part) => (Good() with { CarriedMm4 = 0, StretchLimit = Range(0.003, 0.006), ForceN = Range(breaks * part, breaks * part, ValueState.Typed) }).Answer().Verdict;
        Assert.Equal((Verdict.Refused, Verdict.Depends), (Breaking(1.04), Breaking(0.995)));
    }

    // Our plane calculation gives up to 1.37 for a bar with one corner (ADR-0803 item 7). The radius of the card is the one that the person draws.
    [Fact]
    public void One_Corner_Has_A_Larger_Factor_And_Each_Thickness_Has_Its_Radius()
    {
        Assert.Equal(1.4 / 1.3, (Good() with { OneCorner = true }).Answer().Stretch.High!.Value / Good().Answer().Stretch.High!.Value, 1e-12);

        foreach (var (thick, from, to) in new[] { (3, 1.625, 2.875), (2, 1.125, 1.875), (6.5, 3.4, 6.32) })
        {
            Assert.Equal((from, to), HeldBar.Corners(thick)!.Value);
            Verdict With(double radius) => (Good(0.2) with { LengthMm = 60, Sections = [[Rectangle(10, thick)], [Rectangle(10, thick)]], RadiusMm = (radius, radius) }).Answer().Verdict;
            Assert.Equal([Verdict.Good, Verdict.Good, Verdict.Depends, Verdict.Depends], new[] { from, to, from - 0.01, to + 0.01 }.Select(With));
        }
        Assert.Null(HeldBar.Corners(0.4));
    }

    // One third of the force that turns a tall thin bar over: 4.013 (E I_side G J)^0.5 / L^2, with the numbers of a bar of 1 x 20 and 100 long.
    [Fact]
    public void A_Tall_Thin_Bar_Stops_At_One_Third_Of_The_Force_That_Turns_It_Over()
    {
        const double Turn = 20.0 * 20 * 20 * 20 / (40 * ((8000 + 20) / 12.0));
        var most = 4.013 * 1890 * Math.Sqrt(20 / 12.0 * Turn / (2 * 1.43)) / (100.435 * 100.435) / 3;
        Assert.DoesNotContain(HeldBar.Sideways, Bar(0, most * 0.999, 100, [Rectangle(1, 20)]).Answer().Limits);
        Assert.Contains(HeldBar.Sideways, Bar(0, most * 1.001, 100, [Rectangle(1, 20)]).Answer().Limits);
    }

    [Fact]
    public void Each_Limit_Of_The_Sheet_Is_Named()
    {
        void Is(string limit, HeldBar bar)
        {
            var answer = bar.Answer();
            Assert.Equal((Verdict.NotVerified, null), (answer.Verdict, answer.Decides));
            Assert.Contains(limit, answer.Limits);
            Assert.Null(answer.Stretch.High);
        }
        Is(HeldBar.Short, Bar(0, 1, 8.9, [Rectangle(3, 3)]));
        Is(HeldBar.Short, Bar(0, 1, 100, [Tee(8, 1, 1, 30)]));
        Is(HeldBar.Wide, Bar(0, 1, 30, [Rectangle(15.1, 3)]));
        Is(HeldBar.Wide, Bar(0, 1, 60, [Tee(6.1, 1, 1, 8)]));
        Is(HeldBar.TooLarge, Bar(0, 1, 501, [Rectangle(15, 30)]));
        Is(HeldBar.Beside, Bar(0, 1, 30, [Rectangle(10, 3, beside: 0.31)]));
        Is(HeldBar.Beside, Bar(0, 1, 60, [Section.Of([[new(-1, 0), new(3, 0), new(3, 1), new(0, 1), new(0, 5), new(3, 5), new(3, 6), new(-1, 6)]])!]));
        Is(HeldBar.LargeBend, Good(20));
        Is(HeldBar.Hole, Bar(0, 1, 60, [Section.Of([[new(-3, -3), new(3, -3), new(3, 3), new(-3, 3)], [new(-2.5, -2.5), new(-2.5, 2.5), new(2.5, 2.5), new(2.5, -2.5)]])!]));
        Is(HeldBar.Askew, Bar(0, 1, 60, [Section.Of([[new(-3, 0), new(0, -1), new(3, 0.5), new(0, 1.5)]])!]));
        Is(HeldBar.Sideways, Bar(0, 10, 100, [Rectangle(1, 20)]));
        Is(HeldBar.ThinWall, Bar(0, 2, 160, [Tee(8, 1, 1, 30)]));

        // The middle goes away by more than one twentieth of the length.
        Is(HeldBar.NotStraight, Bar(0, 0.1, 40, [.. Enumerable.Range(0, 41).Select(i => (IReadOnlyList<Section>)[Rectangle(5, 3, i * 2.2 / 40)])]));

        // At the limit, each one is still in the range.
        Assert.NotEqual(Verdict.NotVerified, Bar(0, 0.5, 10, [Rectangle(3, 3)]).Answer().Verdict);
        Assert.NotEqual(Verdict.NotVerified, Bar(0, 0.5, 30, [Rectangle(15, 3)]).Answer().Verdict);
        Assert.NotEqual(Verdict.NotVerified, Bar(0, 0.5, 60, [Tee(6, 1, 1, 8)]).Answer().Verdict);
        Assert.NotEqual(Verdict.NotVerified, Bar(0, 0.5, 30, [Rectangle(10, 3, beside: 0.3)]).Answer().Verdict);
    }

    private sealed record Shape(double Flange, double FlangeThick, double Web, double High, double Taper, double Length)
    {
        // The section at a part of the way, from the force (0) to the held end (1).
        public Section At(double part)
        {
            var scale = 1 - (Taper * (1 - part));
            return Flange > 0 ? Tee(Flange, FlangeThick, Web, High * scale) : Rectangle(Web * scale, High * scale);
        }
    }

    private static double Error(double size)
    {
        (double UpTo, double Error)[] table = [(3, 0.125), (6, 0.15), (10, 0.18), (18, 0.215), (30, 0.26), (50, 0.31), (80, 0.37), (120, 0.435), (180, 0.5)];
        return table.First(row => size <= row.UpTo).Error;
    }

    // Each true bar in the ranges bends and stretches between the two sides of the answer, and no bar with the word "good" stretches above the limit.
    // The true held end gives way by up to 0.4 of the thickness, and the true round corner has at most 1.25.
    [Fact]
    public void No_True_Bar_Is_Outside_The_Answer()
    {
        var random = new Random(0803);
        double Of(double low, double high) => random.Next(4) == 0 ? (random.Next(2) == 0 ? low : high) : low + ((high - low) * random.NextDouble());
        var words = new Dictionary<Verdict, int>();
        for (var i = 0; i < 200; i++)
        {
            var tee = random.Next(3) == 0;
            var taper = random.Next(2) == 0 ? 0 : Of(0, 0.4);
            var length = Of(18, 90);
            var shape = tee
                ? new Shape(Of(0.05, 0.1) * length, Of(0.8, 2), Of(0.8, 1.2), Of(length / 30, length / 6), 0, length)
                : new Shape(0, 0, Of(2, length / 2), Of(length / 40, length / 4), taper, length);
            if (tee && (shape.Flange <= shape.Web || shape.High < 2 * shape.FlangeThick))
                continue;
            var high = Of(0.02, 1) * 0.004 * 1890 * shape.At(1).SecondMomentMm4 / shape.At(1).FarthestFibreMm / length;
            var (low, radius) = (high * Of(0, 1), Of(0.55, 0.95) * shape.High);
            var places = Enumerable.Range(0, 41).Select(k => shape.At(k / 40.0)).ToList();
            var volume = places.Average(section => section.AreaMm2) * length;
            var bar = Bar(low, high, length, [.. Enumerable.Range(0, 21).Select(k => (IReadOnlyList<Section>)[places[2 * k], .. places.Skip((2 * k) - 1).Take(k == 0 ? 2 : 3).Where(section => section != places[2 * k])])])
                with { RadiusMm = (radius, radius), CornersMm = radius, CarriedMm4 = volume * length / 2 };
            var answer = bar.Answer();
            words[answer.Verdict] = words.GetValueOrDefault(answer.Verdict) + 1;
            if (answer.Verdict == Verdict.NotVerified)
                continue;

            for (var k = 0; k < 4; k++)
            {
                double Made(double size) => size + (Error(size) * Of(-1, 1));
                var real = shape with { Flange = tee ? Made(shape.Flange) : 0, FlangeThick = tee ? Made(shape.FlangeThick) : 0, Web = Made(shape.Web), High = Made(shape.High) };
                var (force, stiff, corner, contraction, sign) = (Of(low, high), Of(1890, 2910), Of(1, 1.25), Of(0.37, 0.43), Of(-1, 1));
                var span = Made(length) + (radius * Of(0, 1));
                var root = real.At(1);
                var (bend, slope, stretch, step) = (0.0, 0.0, 0.0, 1 / 60.0);
                for (var at = step / 2; at < 1; at += step)
                {
                    var section = taper > 0 ? real.At(at) : root;
                    var x = at * span;
                    var moment = (force * x) + (sign * 1240 * 9.81e-9 * section.AreaMm2 * x * x / 2);
                    stretch = Math.Max(stretch, Math.Abs(moment) * section.FarthestFibreMm / (stiff * section.SecondMomentMm4) * corner);
                    bend += moment * x / (stiff * section.SecondMomentMm4) * step * span;
                    slope += 2 * (1 + contraction) * force / (stiff * section.ShearAreaMm2) * step * span;
                }
                bend = Math.Abs(bend + slope) + (force * span * span * Of(0, 0.4) * shape.High / (stiff * root.SecondMomentMm4));
                Assert.True(answer.BendMm.Low * (1 - 1e-3) <= bend && bend <= answer.BendMm.High * (1 + 1e-3), $"{i} bend {answer.BendMm.Low} {bend} {answer.BendMm.High} {shape}");
                Assert.True(answer.Stretch.High is null || stretch <= answer.Stretch.High * (1 + 1e-3), $"{i} stretch {stretch} {answer.Stretch.High} {shape}");
                Assert.False(answer.Verdict == Verdict.Good && stretch > Most, $"{i} false good {stretch} {shape}");
            }
        }
        Assert.True(words[Verdict.Good] > 25 && words[Verdict.Depends] > 25, string.Join(", ", words));
    }

    // The three systems of GitHub give the same bits.
    [Fact]
    public void The_Answers_Have_One_Hash()
    {
        var text = new StringBuilder();
        void Add(params double?[] numbers) => text.AppendLine(string.Join(' ', numbers.Select(number => number?.ToString("R", CultureInfo.InvariantCulture) ?? "-")));
        for (var i = 0; i < 40; i++)
        {
            var shape = i % 3 == 0 ? new Shape(5 + (i / 9.0), 1.1, 1.3, 7 + (i / 7.0), 0, 90) : new Shape(0, 0, 9 + (i / 11.0), 3 + (i / 13.0), i % 3 / 9.0, 41 + (i / 3.0));
            var end = shape.At(1);
            Add(end.AreaMm2, end.SecondMomentMm4, end.SideMomentMm4, end.MixedMomentMm4, end.ShearAreaMm2, end.Centre.V, end.ThinnestMm());
            var answer = (Bar(0.3, 0.3 + (i / 7.0), shape.Length, [.. Enumerable.Range(0, 41).Select(k => (IReadOnlyList<Section>)[shape.At(k / 40.0)])]) with { RadiusMm = (2.5, 2.5), CarriedMm4 = 1000 * i }).Answer();
            text.Append(answer.Verdict).Append(answer.Decides).AppendLine(string.Join(',', answer.Limits));
            Add(answer.BendMm.Low, answer.BendMm.High, answer.Stretch.Low, answer.Stretch.High);
        }
        Assert.Equal("29BB5A130E1710C61514EE27C5886CCD", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.Replace("\r\n", "\n").ToString())))[..32]);
    }
}
