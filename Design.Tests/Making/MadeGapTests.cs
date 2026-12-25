using System.Globalization;
using System.Text.RegularExpressions;
using Design.Making;
using Design.Values;

namespace Design.Tests.Making;

// ADR-0613 items 1 to 6 (row B7.2, TASK-1221): the widths of the grades, the word of a made gap and the test of a surface in the air, without a body.
public sealed partial class MadeGapTests
{
    private static readonly FitRange Slide = new(0.14, 0.52);

    [GeneratedRegex(@"^IT(\d+), (?:above (\d+) )?to (\d+)$")]
    private static partial Regex Cell();

    // FIT-106. Each band has its upper end, and a size just above its lower end. IT14 has no width up to 1 mm.
    [Fact]
    public void Each_Width_Of_FIT_106_Is_In_The_Table()
    {
        var test = MakingCase.Read("FIT-106");
        foreach (var name in test.Names)
        {
            var cell = Cell().Match(name);
            Assert.True(cell.Success, name);
            var (grade, upTo) = (int.Parse(cell.Groups[1].Value, CultureInfo.InvariantCulture), double.Parse(cell.Groups[3].Value, CultureInfo.InvariantCulture));
            test.Is(name, FitTable.Width(grade, upTo));
            test.Is(name, FitTable.Width(grade, cell.Groups[2].Success ? double.Parse(cell.Groups[2].Value, CultureInfo.InvariantCulture) + 0.001 : 1.001));
        }

        test.Whole();
        Assert.Equal((0.1, null, null), (FitTable.Width(12, 1), FitTable.Width(14, 1), FitTable.Width(9, 500.001)));
        Assert.Equal((null, null, null, null), (FitTable.Width(5, 20), FitTable.Width(15, 20), FitTable.Width(9, 0), FitTable.Width(9, -4)));
    }

    // M7-13 and M7-14: the errors that measured parts have. Row B7.9 calculates them from the measures.
    [Fact]
    public void Measured_Parts_Have_The_Gaps_Of_M7_13_And_M7_14()
    {
        var (five, ten) = (MakingCase.Read("M7-13"), MakingCase.Read("M7-14"));
        var few = new MadeGap(0.33, Slide, Measured(-0.160543212, 0.060543212), Measured(-0.060543212, 0.160543212));
        five.Is("drawn 0.33 becomes, low", few.Worst.Low);
        five.Is("drawn 0.33 becomes, high", few.Worst.High);
        five.Is("drawn 0.33: answer", Verdicts.Token(few.Word()));
        Assert.Null(few.PermittedDrawn());

        MadeGap Many(double drawn) => new(drawn, Slide, Measured(-0.130415879, 0.030415879), Measured(-0.030415879, 0.130415879));
        ten.Is("drawn 0.33: answer", Verdicts.Token(Many(0.33).Word()));
        ten.Is("drawn 0.33 becomes, low", Many(0.33).Worst.Low);
        ten.Is("drawn 0.33 becomes, high", Many(0.33).Worst.High);
        ten.Is("drawn 0.43: answer", Verdicts.Token(Many(0.43).Word()));
        ten.Is("permitted drawn gap, low", Many(0.33).PermittedDrawn()!.Value.Low);
        ten.Is("permitted drawn gap, high", Many(0.33).PermittedDrawn()!.Value.High);
        // The middle is below the range, so more care does not repair the drawing.
        Assert.Equal(Verdict.Refused, Many(0.2).Word());
    }

    private static PartError Measured(double low, double high) => PartError.OfLimits(low, high, ValueState.Measured, measured: true);

    // M7-16. SurfacesInAirTests has the areas.
    [Fact]
    public void Each_Direction_Of_M7_16_Hangs_Or_Not()
    {
        var test = MakingCase.Read("M7-16");
        foreach (var name in test.Names.Where(name => name.StartsWith("normal (", StringComparison.Ordinal)))
        {
            var n = name[8..name.IndexOf(')', StringComparison.Ordinal)].Split(',').Select(number => double.Parse(number, CultureInfo.InvariantCulture)).ToArray();
            test.Is(name, SurfaceInAir.Hangs((n[0], n[1], n[2]), (0, 0, -1)) ? "yes" : "no");
            // The lengths have no meaning, and the plate can be on another side.
            Assert.Equal(SurfaceInAir.Hangs((n[0], n[1], n[2]), (0, 0, -1)), SurfaceInAir.Hangs((n[1] * 8, n[2] * 8, n[0] * 8), (0, -0.25, 0)));
        }

        test.Whole([.. test.Names.Where(name => !name.StartsWith("normal (", StringComparison.Ordinal))]);
    }

    // The word again in a second way: a part is made with each error inside its limits, and the word says what is true for all of them. "Good" is for a pair
    // where no choice leaves the range. "Refused" is for a pair where also the best parts do not all stay in it. The planted fault is a calculation that
    // counts one error only.
    [Fact]
    public void The_Word_Agrees_With_Each_Choice_Inside_The_Limits()
    {
        var random = new Random(72);
        double Any(double low, double high) => low + (random.Next(0, 5) / 4.0 * (high - low));
        var (words, planted) = (new Dictionary<Verdict, int>(), 0);
        for (var turn = 0; turn < 4000; turn++)
        {
            var range = new FitRange(random.Next(-4, 20) / 100.0, random.Next(20, 60) / 100.0);
            var drawn = random.Next(-10, 70) / 100.0;
            PartError Part() => random.Next(3) == 0
                ? PartError.OfLimits(random.Next(-20, 1) / 100.0, random.Next(0, 15) / 100.0, ValueState.Sheet, false)
                : PartError.OfClass(random.Next(0, 8) / 100.0, random.Next(0, 20) / 100.0, ValueState.Chosen);

            var (inside, outside) = (Part(), Part());
            bool Stays(LowHigh own, LowHigh other)
            {
                for (var choice = 0; choice < 25; choice++)
                {
                    var (a, b) = choice < 4 ? (choice < 2 ? own.Low!.Value : own.High!.Value, choice % 2 == 0 ? other.Low!.Value : other.High!.Value)
                        : (Any(own.Low!.Value, own.High!.Value), Any(other.Low!.Value, other.High!.Value));
                    var gap = drawn + a - b;
                    if (gap < range.Minimum - 1.5e-6 || gap > range.Maximum + 1.5e-6)
                        return false;
                }

                return true;
            }

            var made = new MadeGap(drawn, range, inside, outside);
            var word = made.Word();
            words[word] = words.GetValueOrDefault(word) + 1;
            Assert.Equal(Stays(inside.Worst, outside.Worst), word == Verdict.Good);
            if (word == Verdict.Refused)
                Assert.False(Stays(inside.Best, outside.Best));
            if (word == Verdict.Depends && inside.Kind == ErrorKind.Class && outside.Kind == ErrorKind.Class)
                Assert.True(Stays(inside.Best, outside.Best));
            if (range.VerdictOf(LowHigh.Exact(drawn).Plus(inside.Worst)) == Verdict.Good && word != Verdict.Good)
                planted++;

            // The drawn gaps that the errors permit: each end is good, and a gap outside them is not.
            if (made.PermittedDrawn() is { } permitted)
            {
                foreach (var (at, good) in new[] { (permitted.Low, true), (permitted.High, true), (permitted.Low - 0.001, false), (permitted.High + 0.001, false) })
                    Assert.Equal(good, new MadeGap(at, range, inside, outside).Word() == Verdict.Good);
                Assert.Equal(word == Verdict.Good, drawn >= permitted.Low - 2e-6 && drawn <= permitted.High + 2e-6);
            }
            else
            {
                Assert.NotEqual(Verdict.Good, word);
            }

            // The error that each size can have: with it the pair is good, and with a larger one it is not.
            if (made.PermittedError(true) is { } half)
            {
                MadeGap With(double error) => new(drawn, range, PartError.OfClass(0, error, ValueState.Chosen), outside.Kind == ErrorKind.Class ? PartError.OfClass(0, error, ValueState.Chosen) : outside);
                Assert.Equal((Verdict.Good, true), (With(half).Word(), With(half + 0.001).Word() != Verdict.Good));
            }
        }

        Assert.True(words.Count == 3 && words.Values.All(count => count > 200) && planted > 100, string.Join(", ", words) + ", " + planted);
    }

    // A value that is not sure never gives "good", and it never gives "refused" when it is a guess.
    [Theory]
    [InlineData(ValueState.Unknown, Verdict.NotVerified, Verdict.NotVerified)]
    [InlineData(ValueState.Unconfirmed, Verdict.NotVerified, Verdict.NotVerified)]
    [InlineData(ValueState.Supposed, Verdict.Depends, Verdict.Depends)]
    [InlineData(ValueState.Chosen, Verdict.Good, Verdict.Refused)]
    [InlineData(ValueState.Sheet, Verdict.Good, Verdict.Refused)]
    public void The_State_Of_An_Error_Limits_The_Word(ValueState state, Verdict near, Verdict far)
    {
        var sure = PartError.OfClass(0.01, 0.02, ValueState.Standard);
        foreach (var unsure in new[] { PartError.OfClass(0.01, 0.02, state), PartError.OfLimits(-0.02, 0.02, state, false) })
        {
            Assert.Equal((near, near), (new MadeGap(0.33, Slide, unsure, sure).Word(), new MadeGap(0.33, Slide, sure, unsure).Word()));
            Assert.Equal((far, far), (new MadeGap(0.05, Slide, unsure, sure).Word(), new MadeGap(0.05, Slide, sure, unsure).Word()));
        }
    }

    // A sheet with the best and the worst grade in the wrong order gives the same word. A bought part with one limit outside asks for a look at the part.
    [Fact]
    public void The_Order_Of_The_Grades_And_The_Limits_Of_A_Product_Count()
    {
        var turned = new MadeGap(0.33, Slide, PartError.OfClass(0.37, 0.037, ValueState.Chosen), PartError.OfClass(0.37, 0.037, ValueState.Chosen));
        Assert.Equal((Verdict.Depends, 0.33 - 0.074), (turned.Word(), Math.Round(turned.Best.Low!.Value, 9)));

        static Verdict Bought(double low, double high) => new MadeGap(0.33, Slide, PartError.OfClass(0, 0, ValueState.Standard), PartError.OfLimits(low, high, ValueState.Sheet, false)).Word();
        Assert.Equal((Verdict.Good, Verdict.Depends, Verdict.Refused), (Bought(-0.19, 0.19), Bought(-0.1, 0.2), Bought(-0.2, 0.2)));
    }
}
