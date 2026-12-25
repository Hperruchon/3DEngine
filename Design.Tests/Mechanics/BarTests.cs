using System.Security.Cryptography;
using System.Text.Json;
using Design.Mechanics.Bars;
using Design.Tests.Governance;
using Design.Values;
using static System.FormattableString;

namespace Design.Tests.Mechanics;

// The laws of a bar against the cases STR-13 and STR-17 to STR-20. Another agent wrote the answers before the code (row S1.0).
public class BarTests
{
    private static readonly LowHigh NotKnown = new(null, null, null, ValueState.Unknown);
    private static readonly LowHigh One = LowHigh.Exact(1);

    private static LowHigh Of(double number) => LowHigh.Exact(number);

    private static LowHigh Range(double low, double high) => new(low, null, high, ValueState.Published);

    // A bar 1 wide and 1 thick at the held end, with the thickness of the free end. 41 sections, as the sheet asks for a real part.
    private static BarSection[] Sections(double tip = 1)
        => [.. Enumerable.Range(0, 41).Select(i => BarSection.Rectangle(One, Of(tip + (1 - tip) * i / 40)))];

    // The bar 1 x 1 with E I = 1, so the load F L^2 / (E I) is the force times the length twice.
    private static EndBend WithLoad(double load, double length = 10, double sideContraction = 0)
        => Bar.Bend(Of(load).DividedBy(Of(length * length)), Of(length), Of(12), Of(sideContraction), Sections());

    [Theory]
    [InlineData("STR-13")]
    [InlineData("STR-17")]
    [InlineData("STR-18")]
    [InlineData("STR-19")]
    [InlineData("STR-20")]
    public void Each_Answer_Of_The_Case_Holds_And_Each_Planted_Error_Fails(string name)
    {
        var file = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", name + ".json")).RootElement;
        var answers = file.GetProperty("answers").EnumerateArray().ToDictionary(answer => answer.GetProperty("name").GetString()!);
        var results = Results(name);
        Assert.Equal(answers.Keys.Order(), results.Keys.Order());
        Assert.All(results, result => Assert.True(Passes(answers[result.Key], result.Value), $"{result.Key}: {result.Value}"));

        // The number of a program with the planted error is outside the tolerance, so this test sees such a program. The task planted each
        // error in the code too.
        foreach (var planted in file.GetProperty("plantedErrors").EnumerateArray())
        {
            object wrong = planted.TryGetProperty("value", out var value) ? value.GetDouble() : planted.GetProperty("property").GetString()!;
            Assert.False(Passes(answers[planted.GetProperty("name").GetString()!], wrong), planted.GetProperty("error").GetString());
        }
    }

    private static bool Passes(JsonElement answer, object result) => result is double number
        ? Math.Abs(number - answer.GetProperty("value").GetDouble()) <= answer.GetProperty("tolerance").GetDouble()
        : answer.GetProperty("property").GetString() == (string)result;

    private static Dictionary<string, object> Results(string name) => name switch
    {
        "STR-13" => new() { ["thinner: k in y = k strain L^2 / h"] = StretchToBend(0.5), ["constant: k"] = StretchToBend(1) },
        "STR-17" => new()
        {
            ["aluminium: end moves"] = Aluminium.BendingMm.Value!,
            ["aluminium: stress"] = Aluminium.StressMPa.Value!,
            ["steel: longer by"] = Steel.Value!,
        },
        "STR-18" => new(new[] { 0.1, 0.4, 1, 2 }.SelectMany(load => new KeyValuePair<string, object>[]
        {
            new(Invariant($"load {load}: bend / L"), TrueBend(load).Bend.Value!),
            // The simple formula grows with the force, so the bend at the load 0.1 gives it for each load.
            new(Invariant($"load {load}: the simple formula is too large by"), (WithLoad(0.1).BendingMm.Value!.Value * load - TrueBend(load).Bend.Value!.Value) / TrueBend(load).Bend.Value!.Value * 100),
        }))
        {
            // The limit is so high that only a missing number can hold back the word "good".
            ["load above 0.4"] = Bar.Word(WithLoad(0.401).BendingMm, Of(1e6)) == Verdict.NotVerified ? "the simple formula is refused" : "the simple formula is used",
        },
        "STR-19" => new[] { 3, 5, 10 }.ToDictionary(length => $"L/h {length}: the shear adds", length => (object)ShearPercent(length)),
        "STR-20" => new()
        {
            ["extra length that the law uses"] = Bar.HeldLength(Of(10), One, Of(2)).High!.Value - 10,
            ["factor of the stretch, radius 0.5 h"] = Bar.CornerFactor(Of(0.5), One).High!,
            ["factor of the stretch, radius h"] = Bar.CornerFactor(One, One).High!,
        },
        _ => throw new ArgumentException(name),
    };

    private static double StretchToBend(double tip)
    {
        var bend = Bar.Bend(Of(1e-4), Of(100), Of(1000), Of(0), Sections(tip));
        return bend.BendingMm.Value!.Value / (bend.StressMPa.Value!.Value / 1000 * 100 * 100);
    }

    private static EndBend Aluminium => Bar.Bend(One, Of(100), Of(70000), NotKnown, [.. Enumerable.Repeat(BarSection.Rectangle(Of(10), Of(2)), 2)]);

    private static LowHigh Steel => Bar.Lengthening(Of(1000), Of(1000), Of(210000), Of(100));

    private static double ShearPercent(double length)
    {
        var bend = WithLoad(0.1, length, 0.35);
        return bend.ShearMm.Value!.Value / bend.BendingMm.Value!.Value * 100;
    }

    // The judge of a large bend. It is here and not in the module: above the load 0.4 the app gives no number, so no program needs it.
    // With s the sine of the slope at the free end, the length and the bend are two integrals over u, from 0 at the free end to 1. Their
    // common part is r(u) = 1 / sqrt(1 - s^2 (1 - u^2)^2). Then load = 2 s I^2 and bend / L = s J / I, where I and J are the integrals of
    // r and of (1 - u^2) r. A larger s has a larger load.
    private static (LowHigh Load, LowHigh Bend) TrueBend(double load)
    {
        var (low, high) = (0.0, 0.9);
        for (var i = 0; i < 52; i++)
        {
            var middle = (low + high) / 2;
            (low, high) = OfSine(middle).Load.Value < load ? (middle, high) : (low, middle);
        }
        return OfSine(low);
    }

    private static (LowHigh Load, LowHigh Bend) OfSine(double sine)
    {
        const int Steps = 32;
        var (first, second) = (Of(0), Of(0));
        for (var i = 0; i <= Steps; i++)
        {
            var u = i / (double)Steps;
            var fall = Of(1 - u * u);
            var slope = Of(sine).Times(fall);
            var part = Of(i is 0 or Steps ? 1 : i % 2 == 1 ? 4 : 2).DividedBy(One.Minus(slope.Times(slope)).SquareRoot());
            (first, second) = (first.Plus(part), second.Plus(part.Times(fall)));
        }
        first = first.DividedBy(Of(3 * Steps));
        return (Of(2 * sine).Times(first).Times(first), Of(sine).Times(second).DividedBy(Of(3 * Steps)).DividedBy(first));
    }

    [Fact]
    public void The_True_Bend_Is_Between_The_Two_Sides_For_Each_Load_Of_The_Range()
    {
        for (var i = 1; i <= 20; i++)
        {
            var (load, bend) = TrueBend(i * 0.02);
            var answer = WithLoad(load.Value!.Value).BendingMm;
            Assert.True(answer.Low / 10 <= bend.Low && bend.High <= answer.High / 10, $"load {load.Value}: {bend.Value} is not between {answer.Low / 10} and {answer.High / 10}");
        }
    }

    // A thin clip with a range for each input. The answer at each corner of the ranges is inside the answer of the ranges.
    [Fact]
    public void A_Range_Holds_Each_Bar_Inside_It()
    {
        double[][] ranges = [[0.05, 0.1], [29.5, 30.5], [893, 2910], [0.3, 0.4], [9.8, 10.2], [1.9, 2.1]];
        EndBend Bend(Func<int, LowHigh> input) => Bar.Bend(input(0), input(1), input(2), input(3), [.. Enumerable.Repeat(BarSection.Rectangle(input(4), input(5)), 2)]);
        var whole = Bend(i => Range(ranges[i][0], ranges[i][1]));
        for (var corner = 0; corner < 64; corner++)
        {
            var one = Bend(i => Of(ranges[i][corner >> i & 1]));
            Assert.True(Inside(one.BendingMm, whole.BendingMm) && Inside(one.ShearMm, whole.ShearMm) && Inside(one.StressMPa, whole.StressMPa), $"corner {corner}");
        }
        Assert.Equal(ValueState.Published, whole.BendingMm.State);

        static bool Inside(LowHigh one, LowHigh whole) => whole.Low <= one.Low && one.High <= whole.High;
    }

    // Two bars in one: a small step just after or just before a section. The simple formula of each part gives the exact sum.
    [Theory]
    [InlineData(1, 1.04, 34.01)]
    [InlineData(1, 1.04, 34.99)]
    [InlineData(1.04, 1, 34.01)]
    [InlineData(1.04, 1, 34.99)]
    public void A_Step_Between_Two_Sections_Is_Between_The_Sides(double free, double held, double section)
    {
        var place = section / 40;
        // The width is 1 and E is 12, so the second moment times E is the cube of the thickness.
        var bend = Bar.Bend(Of(1e-5), Of(10), Of(12), Of(0), [.. Enumerable.Range(0, 41).Select(i => BarSection.Rectangle(One, Of(i < section ? free : held)))]);
        var bending = 1e-5 * 1000 / 3 * (Math.Pow(place, 3) / Math.Pow(free, 3) + (1 - Math.Pow(place, 3)) / Math.Pow(held, 3));
        var stress = 1e-5 * 10 * 6 * Math.Max(place / (free * free), 1 / (held * held));
        Assert.InRange(bending, bend.BendingMm.Low!.Value, bend.BendingMm.High!.Value);
        Assert.InRange(stress, bend.StressMPa.Low!.Value, bend.StressMPa.High!.Value);
    }

    // The taper of STR-13 on the shortest bar has the largest slope of the range, 1 for 6. A wedge with this slope is softer than its
    // sum by the factor 2 t^3 / (3 (atan t - t / (1 + t^2))), with t = 1 / 12: the exact plane solution of a wedge with a force at its tip.
    [Fact]
    public void The_High_Side_Of_A_Taper_Holds_The_Exact_Wedge()
    {
        const double T = 1 / 12.0;
        var bend = Bar.Bend(Of(1e-5), Of(3), Of(12), Of(0), [.. Enumerable.Range(0, 401).Select(i => BarSection.Rectangle(One, Of(0.5 + i / 800.0)))]);
        var wedge = 1.09035488896 / 2 * 1e-5 * 27 * (2 * T * T * T / 3 / (Math.Atan(T) - T / (1 + T * T)));
        Assert.InRange(wedge, bend.BendingMm.Value!.Value * 1.008, bend.BendingMm.High!.Value);
    }

    // A thick part 3 times as thick, and one 3 times as wide. Plane elements of the review gave 0.00732 mm for the first one, and the sum
    // gives 0.00651 mm: the answer is no number.
    [Theory]
    [InlineData(1, 3)]
    [InlineData(3, 1)]
    public void A_Shoulder_Has_No_Number(double width, double thickness)
    {
        var sections = Enumerable.Range(0, 41).Select(i => i < 20 ? BarSection.Rectangle(One, One) : BarSection.Rectangle(Of(width), Of(thickness)));
        var bend = Bar.Bend(Of(0.01), Of(10), Of(1000), Of(0.35), [.. sections]);
        Assert.Equal((Verdict.NotVerified, Verdict.NotVerified), (Bar.Word(bend.BendingMm, Of(1e6)), Bar.Word(bend.StressMPa, Of(1e6))));
    }

    [Fact]
    public void A_Weak_Input_And_A_Bar_Outside_The_Range_Never_Give_Good()
    {
        LowHigh[] inputs = [Of(0.001), Of(10), Of(12), Of(0.35), One, One];
        EndBend Bend(LowHigh[] input) => Bar.Bend(input[0], input[1], input[2], input[3], [.. Enumerable.Repeat(BarSection.Rectangle(input[4], input[5]), 2)]);
        // The first word is that of the sum of the two moves, which is what the person sees. The second one is that of the stress.
        static (Verdict, Verdict) Words(EndBend bend) => (Bar.Word(bend.BendingMm.Plus(bend.ShearMm), Of(1e6)), Bar.Word(bend.StressMPa, Of(1e6)));
        var (good, notVerified) = ((Verdict.Good, Verdict.Good), (Verdict.NotVerified, Verdict.NotVerified));

        Assert.Equal(good, Words(Bend(inputs)));
        for (var i = 0; i < inputs.Length; i++)
        {
            (Verdict, Verdict) With(LowHigh weak) => Words(Bend([.. inputs[..i], weak, .. inputs[(i + 1)..]]));
            var number = inputs[i].Value;
            // The side contraction has no part in the stress.
            Assert.Equal((Verdict.NotVerified, i == 3 ? Verdict.Good : Verdict.NotVerified), With(NotKnown));
            Assert.Equal((Verdict.NotVerified, i == 3 ? Verdict.Good : Verdict.NotVerified), With(new(number, number, number, ValueState.Unconfirmed)));
            Assert.Equal((Verdict.Depends, i == 3 ? Verdict.Good : Verdict.Depends), With(new(number, number, number, ValueState.Supposed)));
        }

        // The length 2.99 times the thickness, the load 0.401, a force that can push the other way, a taper whose load is only too
        // large at its free end (0.8, and 0.1 at the held end), and a side contraction that no solid material has.
        Assert.Equal(notVerified, Words(WithLoad(0.1, 2.99)));
        Assert.Equal(good, Words(WithLoad(0.4)));
        Assert.Equal(notVerified, Words(WithLoad(0.401)));
        Assert.Equal(notVerified, Words(Bend([Range(-0.001, 0.001), .. inputs[1..]])));
        Assert.Equal(good, Words(Bar.Bend(Of(0.0004), Of(10), Of(12), Of(0.35), Sections(0.5))));
        Assert.Equal(notVerified, Words(Bar.Bend(Of(0.001), Of(10), Of(12), Of(0.35), Sections(0.5))));
        Assert.Equal((Verdict.NotVerified, Verdict.Good), Words(WithLoad(0.1, 10, 0.51)));
        // Three sections hide a shoulder in the middle.
        Assert.Equal(notVerified, Words(Bar.Bend(Of(0.001), Of(12), Of(1000), Of(0.35), [.. new[] { 1, 2, 2 }.Select(thickness => BarSection.Rectangle(One, Of(thickness)))])));
        Assert.Throws<ArgumentException>(() => Bar.Bend(One, One, One, One, Sections()[..1]));
        Assert.Equal(Verdict.NotVerified, Bar.Word(Bar.Lengthening(Of(-1000), Of(1000), Of(210000), Of(100)), Of(1e6)));
    }

    [Theory]
    [InlineData(2.0, ValueState.Sheet, 1.0, ValueState.Sheet, Verdict.Good, Verdict.Good)]
    [InlineData(1.99, ValueState.Sheet, 0.49, ValueState.Sheet, Verdict.NotVerified, Verdict.Depends)]
    [InlineData(2.0, ValueState.Supposed, 1.01, ValueState.Sheet, Verdict.Depends, Verdict.Depends)]
    [InlineData(2.0, ValueState.Unconfirmed, 0.5, ValueState.Supposed, Verdict.NotVerified, Verdict.Depends)]
    [InlineData(2.0, ValueState.Unknown, 0.5, ValueState.Unconfirmed, Verdict.NotVerified, Verdict.NotVerified)]
    public void The_Held_End_Needs_A_Thick_Body_And_A_Round_Corner_That_Are_Known(double body, ValueState bodyState, double radius, ValueState radiusState, Verdict length, Verdict corner)
    {
        Assert.Equal(length, Bar.Word(Bar.HeldLength(Of(10), One, new(body, body, body, bodyState)), Of(1e6)));
        Assert.Equal(corner, Bar.Word(Bar.CornerFactor(new(radius, radius, radius, radiusState), One), Of(1e6)));
    }

    [Theory]
    [InlineData(1.0, 2.0, 2.1, 3.0, ValueState.Sheet, Verdict.Good)]
    [InlineData(1.0, 2.0, 2.0, 3.0, ValueState.Sheet, Verdict.Depends)]
    [InlineData(3.0, 4.0, 2.0, 3.0, ValueState.Sheet, Verdict.Depends)]
    [InlineData(3.1, 4.0, 2.0, 3.0, ValueState.Sheet, Verdict.Refused)]
    [InlineData(3.1, null, 2.0, 3.0, ValueState.Sheet, Verdict.Refused)]
    [InlineData(null, 2.0, 2.1, null, ValueState.Chosen, Verdict.Good)]
    [InlineData(1.0, 2.0, null, 3.0, ValueState.Sheet, Verdict.Depends)]
    [InlineData(1.0, 2.0, null, null, ValueState.Sheet, Verdict.NotVerified)]
    [InlineData(1.0, 2.0, 2.1, 3.0, ValueState.Supposed, Verdict.Depends)]
    [InlineData(3.1, 4.0, 2.0, 3.0, ValueState.Supposed, Verdict.Depends)]
    [InlineData(1.0, 2.0, 2.1, 3.0, ValueState.Unconfirmed, Verdict.NotVerified)]
    [InlineData(1.0, 2.0, 2.1, 3.0, ValueState.Unknown, Verdict.NotVerified)]
    public void The_Word_Needs_The_Worse_Side_Of_Each_Number(double? low, double? high, double? limitLow, double? limitHigh, ValueState state, Verdict expected)
    {
        var (effect, limit) = (new LowHigh(low, null, high, state), new LowHigh(limitLow, null, limitHigh, ValueState.Standard));
        Assert.Equal(expected, Bar.Word(effect, limit));
        // The state of the limit counts as much as the state of the effect.
        Assert.Equal(expected, Bar.Word(new(low, null, high, ValueState.Standard), new(limitLow, null, limitHigh, state)));
    }

    // The same bits on each system: the pipeline runs this test on three of them (ADR-0801 item 1).
    [Fact]
    public void The_Results_Have_The_Same_Bits_On_Each_System()
    {
        var tapered = Bar.Bend(Range(0.05, 0.1), Bar.HeldLength(Range(29.6, 30.4), Range(1.9, 2.1), Of(5)), Range(893, 2910), Range(0.3, 0.4),
            [.. Enumerable.Range(0, 41).Select(i => BarSection.Rectangle(Range(9.8, 10.2), Range(1.4 + 0.0125 * i, 1.6 + 0.0125 * i)))]);
        LowHigh[] results =
        [
            tapered.BendingMm, tapered.ShearMm, tapered.StressMPa, tapered.StressMPa.Times(Bar.CornerFactor(Of(1.1), Range(1.9, 2.1))),
            Aluminium.BendingMm, Aluminium.StressMPa, Steel, WithLoad(0.4, 3, 0.35).ShearMm, TrueBend(0.4).Bend, TrueBend(2).Bend,
        ];
        Assert.DoesNotContain(results, result => result.Low is null || result.High is null);
        var bits = results.SelectMany(result => new[] { result.Low, result.Value ?? 0, result.High }).SelectMany(number => BitConverter.GetBytes(number!.Value)).ToArray();
        var hash = Convert.ToHexString(SHA256.HashData(bits));
        Assert.True(hash == "11B1E82AA66A66ECC7CE1DB97E91F55A3396DB27F3B88F174CD02989D86CC73E", $"The results changed: {hash}");
    }
}
