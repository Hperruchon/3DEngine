using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Design.Mechanics.Bars;
using Design.Tests.Governance;
using Design.Values;
using static System.FormattableString;

namespace Design.Tests.Mechanics;

// The laws of a catch against the cases STR-01 to STR-12, STR-14 to STR-16 and STR-ARM. Another agent wrote the answers before the code
// (row S1.0). DAT-106 to DAT-110 are the same laws for the good box 1 (row B5.0). A case gives its inputs as a text for a person, so this file repeats them.
public class CatchTests
{
    private const double FillingNotKnown = 893.24;
    private const double Full = 2360;

    private static readonly LowHigh NotKnown = new(null, null, null, ValueState.Unknown);
    private static readonly LowHigh Zero = Of(0);
    private static readonly LowHigh Hand = Of(22.2);
    private static readonly LowHigh Friction = Range(0.12, 0.38);

    // The stretch that bends with no damage, and the stretch at break.
    private static readonly LowHigh StretchLimit = Range(0.00465, 0.03127);

    // The catch has 15089.51 mm3 (docs/design/objects.md, section 3.2). ObjectFileTests measures it on the shape of row B5.5.
    private const double LidMm3 = 15089.510387;
    private static readonly LowHigh Weight = WeightOf(LidMm3, 1.24);

    private static LowHigh Of(double number) => LowHigh.Exact(number);

    private static LowHigh Range(double low, double high) => new(low, null, high, ValueState.Published);

    private static LowHigh Size(double drawn, double error) => new(drawn - error, drawn, drawn + error, ValueState.Typed);

    // The reader of Design.Core changes g/cm3 into kg/m3 (Units.cs).
    private static LowHigh MassOf(double volumeMm3, double densityGPerCm3) => Catch.MassKg(Of(volumeMm3), Of(densityGPerCm3 * 1000));

    private static LowHigh WeightOf(double volumeMm3, double densityGPerCm3) => Catch.WeightN(MassOf(volumeMm3, densityGPerCm3));

    // The catch of box 1.
    private static SideArms Arms(double stiffness = FillingNotKnown, double length = 55, double lengthError = 0.37, double along = 5.6, double bump = 1) => new()
    {
        LengthMm = Size(length, lengthError),
        AlongBendMm = Size(along, 0.15),
        AcrossBendMm = Size(2.4, 0.125),
        RootRadiusMm = Of(along / 2),
        BumpMm = Size(bump, 0.125),
        SidePlayMm = Range(0.14, 0.52),
        PrintedCornersMm = Range(0, 0.12),
        StiffnessMPa = Range(stiffness, 2910),
        SideContraction = Of(0.43),
        Friction = Friction,
    };

    private static SideArms Made(double stiffness, double along, double other, double length, double playLow, double playHigh, double across = 2.4) => Arms(stiffness) with
    {
        LengthMm = Size(55, length),
        AlongBendMm = Size(5.6, along),
        AcrossBendMm = Size(across, other),
        BumpMm = Size(1, other),
        SidePlayMm = Range(playLow, playHigh),
    };

    private static Clip ClipOf(double length = 34, double lengthError = 0.31, double stiffness = FillingNotKnown, double along = 2, double undercut = 0.8) => new()
    {
        LengthMm = Size(length, lengthError),
        AlongBendMm = Size(along, 0.125),
        AcrossBendMm = Size(10, 0.18),
        RootRadiusMm = Of(along / 2),
        BodyMm = Of(2 * along),
        UndercutMm = Size(undercut, 0.25),
        // The cases of the clip count no play and no rounded corner, and they need a slope on the other part.
        PlayMm = Zero,
        PrintedCornersMm = Zero,
        SlopeIsOnTheOtherPart = true,
        FaceDegrees = Of(45),
        StiffnessMPa = Range(stiffness, 2910),
        SideContraction = Of(0.43),
        Friction = Friction,
    };

    private static Verdict Falls(Catch part, LowHigh? weight = null) => Catch.WordOfHold(weight ?? Weight, part.HoldN);

    private static Verdict Opens(Catch part, LowHigh? weight = null) => Bar.Word(part.OpeningN(weight ?? Weight), Hand);

    private static Verdict Breaks(Catch part) => Bar.Word(part.Stretch, StretchLimit);

    private static double Low(LowHigh number) => number.Low!.Value;

    private static double High(LowHigh number) => number.High!.Value;

    private static double Ratio(Catch part, LowHigh weight) => Low(part.HoldN.DividedBy(weight));

    [Theory]
    [InlineData("DAT-106")]
    [InlineData("DAT-107")]
    [InlineData("DAT-108")]
    [InlineData("DAT-109")]
    [InlineData("DAT-110")]
    [InlineData("STR-01")]
    [InlineData("STR-02")]
    [InlineData("STR-03")]
    [InlineData("STR-04")]
    [InlineData("STR-05")]
    [InlineData("STR-06")]
    [InlineData("STR-07")]
    [InlineData("STR-08")]
    [InlineData("STR-09")]
    [InlineData("STR-10")]
    [InlineData("STR-11")]
    [InlineData("STR-12")]
    [InlineData("STR-14")]
    [InlineData("STR-15")]
    [InlineData("STR-16")]
    [InlineData("STR-ARM-ERRORS")]
    [InlineData("STR-ARM-LIMITS")]
    [InlineData("STR-ARM-SIZES")]
    [InlineData("Ground/GND-44")]
    public void Each_Answer_Of_The_Case_Holds_And_Each_Planted_Error_Fails(string name)
    {
        var file = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", name + ".json")).RootElement;
        var answers = file.GetProperty("answers").EnumerateArray().ToDictionary(answer => answer.GetProperty("name").GetString()!);
        var results = Results(name);
        Assert.Equal(answers.Keys.Order(), results.Keys.Order());
        Assert.All(results, result => Assert.True(Passes(answers[result.Key], result.Value), $"{result.Key}: {result.Value}"));

        // The answer of a program with the planted error is wrong for the file, so this test sees such a program. The task planted the errors in
        // the code too.
        foreach (var planted in file.GetProperty("plantedErrors").EnumerateArray())
        {
            object wrong = planted.TryGetProperty("value", out var value) ? value.GetDouble()
                : planted.TryGetProperty("verdict", out var verdict) ? Word(verdict.GetString()!) : planted.GetProperty("property").GetString()!;
            Assert.False(Passes(answers[planted.GetProperty("name").GetString()!], wrong), planted.GetProperty("error").GetString());
        }
    }

    // A result is a number, a word, a word with its sentence, or a text.
    private static bool Passes(JsonElement answer, object result) => result switch
    {
        double number => Math.Abs(number - answer.GetProperty("value").GetDouble()) <= answer.GetProperty("tolerance").GetDouble(),
        Verdict word => word == Word(answer.GetProperty("verdict").GetString()!) && !answer.TryGetProperty("sentence", out _),
        (Verdict word, string sentence) => word == Word(answer.GetProperty("verdict").GetString()!) && sentence == answer.GetProperty("sentence").GetString(),
        _ => (string)result == answer.GetProperty("property").GetString(),
    };

    private static Verdict Word(string word) => Enum.Parse<Verdict>(word.Replace("-", ""), true);

    private static Dictionary<string, object> Results(string name) => name switch
    {
        "DAT-106" => new()
        {
            ["hold"] = Low(Arms().HoldN),
            ["hold / weight"] = Ratio(Arms(), Weight),
            ["word"] = Falls(Arms()),
            ["what decides"] = Decides(Arms()) == "stiffness" ? "Dis comment tu imprimes" : "",
            ["formula only, stiffness 1245: hold"] = Low(Arms(1245).HoldN),
        },
        "DAT-107" => new()
        {
            ["hold"] = Low(Arms(Full).HoldN),
            ["hold / weight"] = Ratio(Arms(Full), Weight),
            ["shown"] = Catch.RoundedDown(Ratio(Arms(Full), Weight), 1).ToString(CultureInfo.GetCultureInfo("fr-FR")) + " fois",
            ["word"] = Falls(Arms(Full)),
            ["sure contents"] = Low(Arms(Full).SureMassKg(Weight)) * 1000,
            ["sure contents, shown"] = Catch.RoundedDown(Low(Arms(Full).SureMassKg(Weight)) * 1000, 0),
            ["friction 0: hold"] = Low((Arms(Full) with { Friction = Range(0, 0.38) }).HoldN),
        },
        "DAT-108" => new()
        {
            ["stiffness where hold = weight"] = Change(800, 2000, stiffness => Arms(stiffness).HoldN.Low > Weight.High),
            ["stiffness where hold = 1.2 x weight"] = Change(800, 2000, stiffness => Falls(Arms(stiffness)) == Verdict.Good),
            ["word at 1041 MPa"] = Falls(Arms(1041)),
            ["word at 1046 MPa"] = Falls(Arms(1046)),
        },
        "DAT-109" => MadeSizes(),
        "DAT-110" => new()
        {
            ["friction 0.38: opening"] = High(Arms().OpeningN(Weight)),
            ["friction 0.38: word"] = Opens(Arms()),
            ["friction 0.45: opening"] = High(WithFriction(0.45).OpeningN(Weight)),
            ["friction 0.45: word"] = Opens(WithFriction(0.45)),
            ["friction 0.65: opening"] = High(WithFriction(0.65).OpeningN(Weight)),
            ["friction 0.12 to 0.65: word"] = Opens(WithFriction(0.65)),
            ["friction 0.12 to 0.65: what decides"] = Opens(WithFriction(0.65)) != Verdict.Good && Opens(WithFriction(0.38)) == Verdict.Good ? "friction" : "",
            ["friction where the opening is 22.2 N"] = Change(0.38, 0.8, friction => WithFriction(friction).OpeningN(Weight).High > 22.2),
        },
        "STR-01" => LidOfBoxOne(),
        "STR-02" => new()
        {
            ["first slide, friction 0.12"] = Low(Catch.SlideDegrees(Friction)),
            ["first slide, friction 0.38"] = High(Catch.SlideDegrees(Friction)),
            ["word"] = Catch.WordOfHold(Weight, Zero),
        },
        "STR-03" => new()
        {
            ["softness factor"] = Low(Arms().RootFactor),
            ["low stiffness"] = Low(Arms().ArmNPerMm),
            ["low overlap"] = Low(Arms().OverlapMm),
            ["force on one arm"] = Low(Arms().ArmForceN),
            ["hold of one arm"] = Low(Arms().HoldN),
            ["hold / weight"] = Ratio(Arms(), Weight),
            ["word"] = (Falls(Arms()), Decides(Arms()) == "stiffness" ? "Dis comment tu imprimes" : ""),
            ["stiffness where the word becomes good"] = Change(800, 2000, stiffness => Falls(Arms(stiffness)) == Verdict.Good),
        },
        "STR-04" => new()
        {
            ["high stiffness"] = High(Arms().ArmNPerMm),
            ["mean overlap"] = High(Arms().OverlapMm),
            ["force on one arm"] = High(Arms().ArmForceN),
            ["opening"] = High(Arms().OpeningN(Weight)),
            ["closing"] = High(Arms().ClosingN(Weight)),
            ["stretch"] = High(Arms().Stretch) * 100,
            ["opens: word"] = Opens(Arms()),
            ["breaks: word"] = Breaks(Arms()),
        },
        "STR-05" => new[] { ("full", Full), ("filling not known", FillingNotKnown) }.SelectMany(filling =>
        {
            var arms = Arms(filling.Item2) with { Friction = Range(0, 0.38) };
            return new KeyValuePair<string, object>[]
            {
                new(filling.Item1 + ": hold", Low(arms.HoldN)), new(filling.Item1 + ": hold / weight", Ratio(arms, Weight)), new(filling.Item1 + ": word", Falls(arms)),
            };
        }).ToDictionary(),
        "STR-06" => new()
        {
            ["full: sure mass"] = Low(Arms(Full).SureMassKg(Weight)) * 1000,
            ["full: shown"] = Catch.RoundedDown(Low(Arms(Full).SureMassKg(Weight)) * 1000, 0),
            ["filling not known: sure mass"] = OrNone(Arms().SureMassKg(Weight)),
        },
        "STR-07" => new[] { "0.1", "0.5", "1" }.SelectMany(things =>
        {
            var tilt = Catch.WorstTiltDegrees(Of(0.019604), Of(double.Parse(things, CultureInfo.InvariantCulture)), Of(0.38), Of(0.12))!.Value;
            return new KeyValuePair<string, object>[] { new($"{things} kg: pull", High(PullOf(things, tilt))), new($"{things} kg: tilt", tilt) };
        }).ToDictionary(),
        "STR-08" => new()
        {
            ["low stiffness"] = Low(Arms(Full).ArmNPerMm),
            ["hold"] = Low(Arms(Full).HoldN),
            ["hold / weight"] = Ratio(Arms(Full), Weight),
            ["shown"] = Catch.RoundedDown(Ratio(Arms(Full), Weight), 1).ToString(CultureInfo.GetCultureInfo("fr-FR")) + " fois",
            ["word"] = Falls(Arms(Full)),
            ["opening"] = High(Arms(Full).OpeningN(Weight)),
            ["stretch"] = High(Arms(Full).Stretch) * 100,
        },
        "STR-09" => new[] { ("full", Full), ("not known", FillingNotKnown) }.SelectMany(filling =>
        {
            SideArms WithPlay(double play) => Arms(filling.Item2) with { SidePlayMm = Range(0.14, play) };
            return new KeyValuePair<string, object>[]
            {
                new(filling.Item1 + ": play where the word changes", Change(0.14, 1.5, play => Falls(WithPlay(play)) != Verdict.Good)),
                new(filling.Item1 + ": play where hold = weight", Change(0.14, 1.5, play => WithPlay(play).HoldN.Low < Weight.High)),
            };
        }).ToDictionary(),
        "STR-10" => new()
        {
            ["weight"] = High(WeightOf(LidMm3, 7.85)),
            ["low hold, 893.24 MPa"] = Low(Arms().HoldN),
            ["low hold, 2360 MPa"] = Low(Arms(Full).HoldN),
            ["word"] = Falls(Arms(Full), WeightOf(LidMm3, 7.85)),
        },
        "STR-11" => new()
        {
            ["friction 0.12: angle"] = High(Catch.LockDegrees(Friction)),
            ["friction 0.38: angle"] = Low(Catch.LockDegrees(Friction)),
            ["face at 90 degrees"] = Catch.LockDegrees(Friction).High <= 90 && Catch.AlongFactor(Friction, Of(90)) is { Low: null, Value: null, High: null }
                ? "Ne s'ouvre pas en tirant" : "a force",
        },
        "STR-12" => new()
        {
            ["force across"] = PublishedForce,
            ["factor"] = High(Catch.AlongFactor(Of(0.6), Of(30))),
            ["push"] = PublishedForce * High(Catch.AlongFactor(Of(0.6), Of(30))),
        },
        "STR-14" => ClipsOnAThickWall(),
        "STR-15" => PlantedFaults(),
        "STR-16" => new()
        {
            ["full: hold"] = Low(Arms(Full, along: 3.2).HoldN),
            ["full: hold / weight"] = Ratio(Arms(Full, along: 3.2), Weight),
            ["filling not known: hold"] = Low(Arms(along: 3.2).HoldN),
            ["filling not known: hold / weight"] = Ratio(Arms(along: 3.2), Weight),
            ["word"] = Falls(Arms(Full, along: 3.2)),
        },
        "STR-ARM-ERRORS" => ShakesAndStops(),
        "Ground/GND-44" => StopsAtOnce(),
        "STR-ARM-LIMITS" => new()
        {
            ["stiffness where hold = weight"] = Change(800, 2000, stiffness => Arms(stiffness).HoldN.Low > Weight.High),
            ["stiffness where hold = 1.2 x weight"] = Change(800, 2000, stiffness => Falls(Arms(stiffness)) == Verdict.Good),
            ["friction where the opening reaches 5 lbf"] = Change(0.38, 0.8, friction => WithFriction(friction).OpeningN(Weight).High > 22.241),
            ["friction where the stretch reaches 0.465 %"] = Change(0.38, 0.8, friction => Breaks(WithFriction(friction)) != Verdict.Good),
            ["peak factor where the stretch reaches 0.465 %"] = High(Bar.CornerFactor(Of(0.5), Of(1))) * Low(StretchLimit) / High(Arms().Stretch),
            ["friction 0.50, breaks: word"] = Breaks(WithFriction(0.5)),
            // Only the range can take away the number, because the good arms have the same other values.
            ["K-F, arms 10 long: word"] = (Falls(Arms(length: 10)), Arms(length: 10).RootFactor.High is null ? "Cette forme sort du calcul simple" : ""),
            ["softness factor of the law"] = 1 / Low(Arms().RootFactor),
        },
        "STR-ARM-SIZES" => new[]
        {
            ("IT9", (Func<double, SideArms>)(stiffness => Made(stiffness, 0.015, 0.0125, 0.037, 0.256, 0.404)), Weight),
            ("IT11", stiffness => Made(stiffness, 0.0375, 0.03, 0.095, 0.14, 0.52), Weight),
            ("IT11, layers 0.16", stiffness => Made(stiffness, 0.0375, 0.03, 0.095, 0.14, 0.52, 2.44), Of(0.186647)),
            ("IT14", stiffness => Made(stiffness, 0.15, 0.125, 0.37, -0.41, 1.07), Weight),
        }.SelectMany(making => new KeyValuePair<string, object>[]
        {
            new(making.Item1 + ": hold, filling not known", Low(making.Item2(FillingNotKnown).HoldN)),
            new(making.Item1 + ": hold, full", Low(making.Item2(Full).HoldN)),
            new(making.Item1 + ": opening", High(making.Item2(Full).OpeningN(making.Item3))),
            new(making.Item1 + ": stretch", High(making.Item2(Full).Stretch) * 100),
            new(making.Item1 + ", filling not known: word", Falls(making.Item2(FillingNotKnown), making.Item3)),
            new(making.Item1 + ", full: word", Falls(making.Item2(Full), making.Item3)),
        }).ToDictionary(),
        _ => throw new ArgumentException(name),
    };

    // The good box with the errors of the two classes of docs/design/objects.md, section 3.4.
    private static Dictionary<string, object> MadeSizes()
    {
        SideArms Fine(double stiffness) => Made(stiffness, 0.0375, 0.03, 0.095, 0.14, 0.52);
        SideArms Coarse(double stiffness) => Made(stiffness, 0.15, 0.125, 0.37, -0.41, 1.07);
        return new()
        {
            ["IT11, filling not named: hold"] = Low(Fine(FillingNotKnown).HoldN),
            ["IT11, filling not named: hold / weight"] = Ratio(Fine(FillingNotKnown), Weight),
            ["IT11, filling not named: word"] = Falls(Fine(FillingNotKnown)),
            ["IT11, full: hold"] = Low(Fine(Full).HoldN),
            ["IT11, full: word"] = Falls(Fine(Full)),
            ["IT14, filling not named: hold"] = Low(Coarse(FillingNotKnown).HoldN),
            ["IT14, filling not named: word"] = Falls(Coarse(FillingNotKnown)),
            ["IT14, full: hold"] = Low(Coarse(Full).HoldN),
            ["IT14, full: hold / weight"] = Ratio(Coarse(Full), Weight),
            ["IT14, full: word"] = Falls(Coarse(Full)),
        };
    }

    private static Dictionary<string, object> LidOfBoxOne()
    {
        // The volumes are the ones of the drawing. The two slits, the two notches and the finger notch leave the lid.
        var plain = 104.8 * 62.87 * 2.4;
        var cut = plain - 2 * 2.4 * 112.92667 - 2 * 3.2 * 1.4 * 2.4 - 10 * 20 * 0.8;
        return new()
        {
            ["volume, no catch"] = plain,
            ["mass, no catch"] = Low(MassOf(plain, 1.24)) * 1000,
            ["weight, no catch"] = Low(WeightOf(plain, 1.24)),
            ["volume with catch"] = cut,
            ["mass with catch"] = High(MassOf(cut, 1.24)) * 1000,
            ["weight with catch"] = High(WeightOf(cut, 1.24)),
            ["density 1240 typed as g/cm3"] = MassOf(plain, 1240).High is null ? "refused by the check of the unit" : "accepted",
        };
    }

    // The guide gives the force for a stretch, with the simple formula. The laws of a bar give the stretch of a small force.
    private static double PublishedForce
    {
        get
        {
            var sections = Enumerable.Range(0, 41).Select(i => BarSection.Rectangle(Of(9.5), Of(3.28 * (0.5 + i / 80.0))));
            return 0.02 * 1815 * 0.1 / Bar.Bend(Of(0.1), Of(19), Of(1815), Of(0.4), [.. sections]).StressMPa.Value!.Value;
        }
    }

    private static LowHigh PullOf(string things, double tilt)
        => Catch.PullN(Of(0.019604), Of(double.Parse(things, CultureInfo.InvariantCulture)), Of(0.38), Of(0.12), Of(tilt));

    private static Dictionary<string, object> ClipsOnAThickWall()
    {
        var weight = Of(0.19236);
        var (clip, full, sharp) = (ClipOf(), ClipOf(stiffness: Full), ClipOf() with { RootRadiusMm = Zero });
        return new()
        {
            ["(a) full: hold"] = Low(full.HoldN),
            ["(a) full: hold / weight"] = Ratio(full, weight),
            ["(a) full: word"] = Falls(full, weight),
            ["(a) filling not known: hold"] = Low(clip.HoldN),
            ["(a) filling not known: hold / weight"] = Ratio(clip, weight),
            ["(a) filling not known: word"] = Falls(clip, weight),
            // The weight does not rub on the way of the clip.
            ["(a) opening"] = High(clip.OpeningN(Zero)),
            ["(a) closing"] = High(clip.ClosingN(Zero)),
            ["(a) opens: word"] = Opens(clip, Zero),
            ["(a) stretch"] = High(clip.Stretch) * 100,
            ["(a) breaks: word"] = Breaks(clip),
            ["(a) sharp corner at the root, breaks: word"] = (Breaks(sharp), sharp.Stretch.High is null && clip.Stretch.High is not null ? "Arrondis ce coin" : ""),
            ["(b) length 30: stretch"] = High(ClipOf(30, 0.26).Stretch) * 100,
            ["(b) breaks: word"] = Breaks(ClipOf(30, 0.26)),
            ["(c) length 31: stretch"] = High(ClipOf(31).Stretch) * 100,
            ["(c) breaks: word"] = Breaks(ClipOf(31)),
        };
    }

    private static Dictionary<string, object> PlantedFaults()
    {
        var stuck = SideArms.StuckMm(Size(1, 0.125), new(0.14, 0.33, 0.52, ValueState.Typed));
        var (flat, shorter) = (Arms(Full, bump: 0.05), Arms(Full, 36, 0.31));
        var (deep, less) = (ClipOf(10, 0.18, along: 2.4, undercut: 2), ClipOf(10, 0.18, along: 2.4, undercut: 1.5));
        return new()
        {
            ["K-A, no catch: first slide"] = Low(Catch.SlideDegrees(Friction)),
            ["K-A: word"] = Catch.WordOfHold(Weight, Zero),
            ["K-B, slits forgotten: overlap that cannot give way"] = stuck.Value!,
            ["K-B: word"] = Bar.Word(stuck, Zero),
            ["K-C, bump 0.05: high overlap"] = High(flat.OverlapMm),
            ["K-C: highest opening"] = High(flat.OpeningN(Weight)),
            ["K-C: word"] = Falls(flat),
            ["K-D, arms 36 long: hold, filling not known"] = Low(Arms(length: 36, lengthError: 0.31).HoldN),
            ["K-D: hold, full"] = Low(shorter.HoldN),
            ["K-D: highest opening"] = High(shorter.OpeningN(Weight)),
            ["K-D: highest stretch"] = High(shorter.Stretch) * 100,
            ["K-D, falls: word"] = Falls(shorter),
            ["K-D, opens: word"] = Opens(shorter),
            ["K-D, breaks: word"] = Breaks(shorter),
            ["K-E, arms 3.2 wide, full: word"] = Falls(Arms(Full, along: 3.2)),
            ["clip, undercut 2.0: lowest stretch"] = Low(deep.Stretch) * 100,
            ["clip, undercut 2.0: word"] = Breaks(deep),
            ["clip, undercut 1.5: lowest stretch"] = Low(less.Stretch) * 100,
            ["clip, undercut 1.5, breaks: word"] = Breaks(less),
            ["clip, undercut 1.5: lowest opening"] = Low(less.OpeningN(Zero)),
            ["clip, undercut 1.5: word"] = Opens(less, Zero),
        };
    }

    // The box moves in the opening direction and stops at once (row S7.9).
    private static Dictionary<string, object> StopsAtOnce()
    {
        var (arms, full) = (Arms(), Arms(Full));
        LowHigh Work(SideArms part) => part.WorkMJ(Weight, Of(2), Of(0.4), Of(4.8));
        LowHigh Speed(SideArms part, bool down) => part.SpeedThatOpens(Weight, Work(part), down);
        double Card(SideArms part, bool down) => Catch.RoundedDown(Low(Speed(part, down)), 2);
        return new()
        {
            ["low overlap"] = Low(full.OverlapMm),
            ["high overlap"] = High(full.OverlapMm),
            ["filled: low work of the catch"] = Low(Work(full)),
            ["high work of the catch"] = High(Work(full)),
            ["filled: stays shut below"] = Low(Speed(full, false)),
            ["filled: number on the card"] = Card(full, false),
            ["opens above"] = High(Speed(full, false)),
            ["filling not known: low work of the catch"] = Low(Work(arms)),
            ["filling not known: stays shut below"] = Low(Speed(arms, false)),
            ["filling not known: number on the card"] = Card(arms, false),
            ["filled, opening down: stays shut below"] = Low(Speed(full, true)),
            ["filled, opening down: number on the card"] = Card(full, true),
            ["filling not known, opening down"] = Speed(arms, true).Low is null ? "no speed is sure" : "",
            ["filled, 0.05 m/s: word"] = Bar.Word(Of(0.05), Speed(full, false)),
            ["filled, 0.08 m/s: word"] = Bar.Word(Of(0.08), Speed(full, false)),
            ["filled, 1.2 m/s: word"] = Bar.Word(Of(1.2), Speed(full, false)),
        };
    }

    private static Dictionary<string, object> ShakesAndStops()
    {
        var (arms, full) = (Arms(), Arms(Full));
        LowHigh Work(SideArms part) => part.WorkMJ(Weight, Of(2), Of(0.4), Of(4.8));
        return new()
        {
            ["hold, filling not known"] = Low(arms.HoldN),
            ["hold, full"] = Low(full.HoldN),
            ["full: acceleration that grows slowly"] = Low(full.SureAcceleration(Weight, false)),
            ["full: acceleration that starts at once"] = Low(full.SureAcceleration(Weight, true)),
            ["filling not known: acceleration"] = OrNone(arms.SureAcceleration(Weight, false)),
            ["work of one arm, filling not known"] = Low(Work(arms)),
            ["work of one arm, full"] = Low(Work(full)),
            ["highest work of both arms"] = High(Work(full)),
            ["sudden stop, lying flat, stays below, filling not known"] = Low(arms.SpeedThatOpens(Weight, Work(arms), false)),
            ["sudden stop, lying flat, stays below, full"] = Low(full.SpeedThatOpens(Weight, Work(full), false)),
            ["sudden stop, opening down, stays below, full"] = Low(full.SpeedThatOpens(Weight, Work(full), true)),
            ["sudden stop, opens above"] = High(full.SpeedThatOpens(Weight, Work(full), false)),
            ["repeated shake: word"] = (SideArms.WordOfRepeatedShake, "Pas vérifié : secousse répétée"),
        };
    }

    private static SideArms WithFriction(double high) => Arms() with { Friction = Range(0.12, high) };

    private static string OrNone(LowHigh number) => number.Low is { } low ? Invariant($"{low}") : "none";

    // The number where the answer changes from false to true.
    private static double Change(double low, double high, Func<double, bool> answer)
    {
        Assert.False(answer(low));
        Assert.True(answer(high));
        for (var i = 0; i < 40; i++)
        {
            var middle = (low + high) / 2;
            (low, high) = answer(middle) ? (low, middle) : (middle, high);
        }
        return low;
    }

    // The value that changes the hold most when it goes to its middle (docs/design/sheets/resistance.md, A4). Row B5.6 makes the one of the card.
    private static string Decides(SideArms arms)
    {
        LowHigh Middle(LowHigh number) => Of((Low(number) + High(number)) / 2);
        return new (string Name, SideArms Arms)[]
        {
            ("stiffness", arms with { StiffnessMPa = Middle(arms.StiffnessMPa) }),
            ("friction", arms with { Friction = Middle(arms.Friction) }),
            ("bump", arms with { BumpMm = Middle(arms.BumpMm) }),
            ("side play", arms with { SidePlayMm = Middle(arms.SidePlayMm) }),
            ("printed corners", arms with { PrintedCornersMm = Middle(arms.PrintedCornersMm) }),
            ("length", arms with { LengthMm = Middle(arms.LengthMm) }),
            ("size along the bend", arms with { AlongBendMm = Middle(arms.AlongBendMm) }),
            ("size across the bend", arms with { AcrossBendMm = Middle(arms.AcrossBendMm) }),
        }.MaxBy(changed => Low(changed.Arms.HoldN)).Name;
    }

    private static Verdict[] Words(Catch part) => [Falls(part), Opens(part), Breaks(part)];

    // Each value of a catch in turn, with the words that need it. The radius changes the stretch only.
    private static IEnumerable<Verdict> WordsWith(SideArms arms, Func<LowHigh, LowHigh> weak) =>
    [
        .. Words(arms with { LengthMm = weak(arms.LengthMm) }), .. Words(arms with { AlongBendMm = weak(arms.AlongBendMm) }),
        .. Words(arms with { AcrossBendMm = weak(arms.AcrossBendMm) }), .. Words(arms with { BumpMm = weak(arms.BumpMm) }),
        .. Words(arms with { SidePlayMm = weak(arms.SidePlayMm) }), .. Words(arms with { PrintedCornersMm = weak(arms.PrintedCornersMm) }),
        .. Words(arms with { StiffnessMPa = weak(arms.StiffnessMPa) }), .. Words(arms with { SideContraction = weak(arms.SideContraction) }),
        .. Words(arms with { Friction = weak(arms.Friction) }), Breaks(arms with { RootRadiusMm = weak(arms.RootRadiusMm) }),
        Falls(arms, weak(Weight)), Opens(arms, weak(Weight)),
        Bar.Word(Of(0.001), arms.SureMassKg(weak(Weight))), Bar.Word(Of(0.1), arms.SureAcceleration(weak(Weight), true)),
        Bar.Word(Of(0.001), (arms with { Friction = weak(arms.Friction) }).SureMassKg(Weight)),
        Bar.Word(Of(0.001), arms.SpeedThatOpens(weak(Weight), arms.WorkMJ(Weight, Of(2), Of(0.4), Of(4.8)), true)),
        Bar.Word(Of(0.001), arms.SpeedThatOpens(Weight, arms.WorkMJ(Weight, Of(2), weak(Of(0.4)), Of(4.8)), false)),
    ];

    private static IEnumerable<Verdict> WordsWith(Clip clip, Func<LowHigh, LowHigh> weak) =>
    [
        .. Words(clip with { LengthMm = weak(clip.LengthMm) }), .. Words(clip with { AlongBendMm = weak(clip.AlongBendMm) }),
        .. Words(clip with { AcrossBendMm = weak(clip.AcrossBendMm) }), .. Words(clip with { UndercutMm = weak(clip.UndercutMm) }),
        .. Words(clip with { PlayMm = weak(clip.PlayMm) }), .. Words(clip with { PrintedCornersMm = weak(clip.PrintedCornersMm) }),
        .. Words(clip with { BodyMm = weak(clip.BodyMm) }), .. Words(clip with { FaceDegrees = weak(clip.FaceDegrees) }),
        .. Words(clip with { StiffnessMPa = weak(clip.StiffnessMPa) }), .. Words(clip with { SideContraction = weak(clip.SideContraction) }),
        .. Words(clip with { Friction = weak(clip.Friction) }), Breaks(clip with { RootRadiusMm = weak(clip.RootRadiusMm) }),
    ];

    [Fact]
    public void A_Weak_Value_Never_Gives_Good()
    {
        var (arms, clip) = (Arms(Full), ClipOf(stiffness: Full));
        LowHigh Same(LowHigh number) => number;
        Assert.All(WordsWith(arms, Same).Concat(WordsWith(clip, Same)), word => Assert.Equal(Verdict.Good, word));
        foreach (var weak in new Func<LowHigh, LowHigh>[]
        {
            _ => NotKnown,
            number => new(number.Low, number.Value, number.High, ValueState.Unconfirmed),
            number => new(number.Low, number.Value, number.High, ValueState.Supposed),
        })
            Assert.All(WordsWith(arms, weak).Concat(WordsWith(clip, weak)), word => Assert.NotEqual(Verdict.Good, word));

        // A number below 0 where the matter cannot have one.
        var below = Range(-0.2, -0.1);
        Assert.All(Words(arms with { Friction = below }).Concat(Words(arms with { AcrossBendMm = below })).Concat(Words(arms with { PrintedCornersMm = below }))
            .Append(Opens(arms, below)), word => Assert.Equal(Verdict.NotVerified, word));
        Assert.Null(Catch.AlongFactor(below, Of(45)).High);
    }

    // The words are: falls, opens, breaks. The hand limit is very high here, so only a missing number holds back the word.
    [Fact]
    public void A_Shape_Outside_The_Range_Never_Gives_Good()
    {
        static Verdict[] Of3(Catch part) => [Catch.WordOfHold(Of(1e-6), part.HoldN), Bar.Word(part.OpeningN(Zero), Of(1e6)), Bar.Word(part.Stretch, Of(1e6))];
        var (yes, no, unsure) = (Verdict.Good, Verdict.NotVerified, Verdict.Depends);

        // The arms: the length over the size along the bend from 6.25 to 17.2, this size from 3.2 to 6.4, and a friction checked up to 0.38.
        Assert.Equal([yes, yes, yes], Of3(Arms(length: 35, along: 5.6)));
        Assert.Equal([no, no, no], Of3(Arms(length: 34.9, along: 5.6)));
        Assert.Equal([yes, yes, yes], Of3(Arms(length: 96.3, along: 5.6)));
        Assert.Equal([no, no, no], Of3(Arms(length: 96.4, along: 5.6)));
        Assert.Equal([no, no, no], Of3(Arms(length: 50, along: 3.19)));
        Assert.Equal([yes, yes, yes], Of3(Arms(along: 6.4)));
        Assert.Equal([no, no, no], Of3(Arms(along: 6.41)));
        Assert.Equal([unsure, yes, yes], Of3(Arms() with { Friction = Range(0.39, 0.4) }));

        // The clip: a thick body, a length of 3 times the size along the bend for the low side and from 5 to 40 times for the high side.
        Assert.Equal([yes, yes, yes], Of3(ClipOf()));
        Assert.Equal([no, no, no], Of3(ClipOf() with { BodyMm = Of(3.99) }));
        Assert.Equal([yes, unsure, unsure], Of3(ClipOf(9.9) with { UndercutMm = Of(1.1) }));
        Assert.Equal([no, no, no], Of3(ClipOf(5.9) with { UndercutMm = Of(1.1) }));
        Assert.Equal([yes, unsure, unsure], Of3(ClipOf(80.1)));
        Assert.Equal([no, no, no], Of3(ClipOf() with { SlopeIsOnTheOtherPart = false }));
        // The play and the rounded corners take away the hold of STR-14: 0.88 of the weight.
        Assert.Equal(Verdict.Depends, Falls(ClipOf(stiffness: Full) with { PlayMm = Range(0, 0.26), PrintedCornersMm = Range(0, 0.12) }, Of(0.19236)));
        // The lid can lie against the side of the clip, so a play never makes the stretch smaller.
        Assert.Equal(High(ClipOf(31).Stretch), High((ClipOf(31) with { PlayMm = Range(0.14, 0.52) }).Stretch));
        Assert.Equal([unsure, yes, yes], Of3(ClipOf(undercut: 0.2)));
        // The made radius counts, and not the drawn one.
        Assert.Equal([yes, yes, unsure], Of3(ClipOf() with { RootRadiusMm = Size(1, 0.1) }));
        // A deep undercut on a thin clip, a short clip with a small undercut, and a face that can lock itself.
        Assert.Equal([yes, unsure, unsure], Of3(ClipOf(undercut: 0.9)));
        Assert.Equal([unsure, yes, yes], Of3(ClipOf(12, undercut: 0.3)));
        Assert.Equal([no, no, no], Of3(ClipOf() with { FaceDegrees = Of(70) }));
        // The push of the closing is so far from the held end that the largest stretch leaves it: a steep face on a short clip.
        Assert.Equal([unsure, yes, unsure], Of3(ClipOf(12, undercut: 0.8) with { FaceDegrees = Of(60) }));

        // A sudden stop and a shake with no catch that holds: no speed is sure.
        var flat = Arms(bump: 0.05);
        Assert.Null(flat.SpeedThatOpens(Weight, flat.WorkMJ(Weight, Of(2), Of(0.4), Of(4.8)), false).Low);
        Assert.Null(Arms().SpeedThatOpens(Weight, Arms().WorkMJ(Weight, Of(2), Of(0.4), Of(4.8)), true).Low);
        Assert.Null(flat.SureMassKg(Weight).Low);
    }

    // A straight bar with a perfect clamp, bent by the overlap, with a force along it at its edge. A pull has the sign 1 and a push has the
    // sign -1. The equation of the bar has an exact solution, and x is the length times the root of (force along the bar) / (E I). It gives the
    // force across the bar over the one of the simple formula, and the same for the moment at the held end.
    private static (double Force, double Moment) ExactBar(double length, double along, double overlap, double factor, int sign)
    {
        var (edge, f) = (along / 2 / length, factor * sign);
        // A pull that straightens the arm more than the force across bends it: no force opens the catch.
        if (sign > 0 && 1 / f + edge <= overlap / length)
            return (double.PositiveInfinity, double.PositiveInfinity);
        double Rest(double x) => (1 / f + edge - overlap / length) * (sign > 0 ? Math.Cosh(x) : Math.Cos(x)) - (sign > 0 ? Math.Sinh(x) : Math.Sin(x)) / (f * x) - edge;
        var x = Change(1e-3, sign > 0 ? 30 : Math.PI / 2, x => Rest(x) > 0);
        var force = x * x / factor;
        var simple = 3 * overlap / length;
        return (force / simple, force * (1 + f * (edge - overlap / length)) / simple);
    }

    // The plane calculation of STR-15 gives an extra length of at most 0.433 of the size along the bend, with the shear in it.
    [Fact]
    public void The_Exact_Bar_With_Its_Pull_Is_Between_The_Two_Sides()
    {
        var (lows, highs) = (0, 0);
        foreach (var along in new[] { 0.8, 1.5, 3 })
        foreach (var slender in new[] { 3, 4, 5, 7, 12, 25, 40 })
        foreach (var overlap in new[] { 0.05, 0.2, 0.4, 0.59, 0.8 })
        foreach (var face in new[] { 30, 45, 60, 68 })
        foreach (var friction in new[] { 0.12, 0.38 })
        {
            var length = along * slender;
            var clip = ClipOf(length, 0, along: along) with
            {
                AlongBendMm = Of(along), AcrossBendMm = Of(10), UndercutMm = Of(along * overlap), FaceDegrees = Of(face), StiffnessMPa = Of(2000), Friction = Of(friction),
            };
            var factor = Low(Catch.AlongFactor(Of(friction), Of(face)));
            double Simple(double held) => 2000 * 10 * Math.Pow(along / held, 3) / 4 * along * overlap * factor;
            if (clip.HoldN.Low is > 0 and var low)
            {
                lows++;
                var soft = length + 0.433 * along;
                Assert.True(low <= Simple(soft) * ExactBar(soft, along, along * overlap, factor, 1).Force, $"{clip}: {low} is too much");
            }
            if (clip.HoldN.High is { } high)
            {
                highs++;
                var (stiff, bend) = (Simple(length) / (1 - 0.43 * 0.43), 1.5 * along * along * overlap / length / length);
                var pull = ExactBar(length, along, along * overlap, factor, 1);
                Assert.True(stiff * pull.Force <= high, $"{clip}: {high} is not enough");
                if (clip.Stretch.High is { } stretch)
                {
                    var push = ExactBar(length, along, along * overlap, factor, -1);
                    Assert.True(stiff * push.Force <= clip.ClosingN(Zero).High, $"{clip}: {clip.ClosingN(Zero).High} is not enough to close");
                    Assert.True(1.3 * bend * Math.Max(pull.Moment, push.Moment) <= stretch, $"{clip}: {stretch} is not enough");
                }
            }
        }
        Assert.InRange(lows, 100, 600);
        Assert.InRange(highs, 100, 600);

        // The reason of the two conditions: a deep overlap makes the bar stiffer than the simple formula, and a short bar is softer than 0.9 of it.
        Assert.True(ExactBar(20, 1, 2, 2.2, 1).Force > 1.1);
        Assert.True(ExactBar(4, 1, 0.05, 2, 1).Force < 0.9);
    }

    // The answer at each corner of the ranges is inside the answer of the ranges.
    [Fact]
    public void A_Range_Holds_Each_Catch_Inside_It()
    {
        var whole = Arms() with { RootRadiusMm = Of(3) };
        static LowHigh[] Answers(SideArms arms)
        {
            var work = arms.WorkMJ(Weight, Of(2), Of(0.4), Of(4.8));
            return [arms.HoldN, arms.OpeningN(Weight), arms.ClosingN(Weight), arms.Stretch, work, arms.SpeedThatOpens(Weight, work, false)];
        }
        var sides = Answers(whole);
        for (var corner = 0; corner < 256; corner++)
        {
            LowHigh At(int place, LowHigh number) => Of(((corner >> place) & 1) == 0 ? Low(number) : High(number));
            var one = Answers(whole with
            {
                LengthMm = At(0, whole.LengthMm), AlongBendMm = At(1, whole.AlongBendMm), AcrossBendMm = At(2, whole.AcrossBendMm), BumpMm = At(3, whole.BumpMm),
                SidePlayMm = At(4, whole.SidePlayMm), PrintedCornersMm = At(5, whole.PrintedCornersMm), StiffnessMPa = At(6, whole.StiffnessMPa), Friction = At(7, whole.Friction),
            });
            Assert.All(one.Zip(sides), pair => Assert.True(pair.Second.Low <= pair.First.Low && pair.First.High <= pair.Second.High, $"corner {corner}"));
        }
    }

    [Theory]
    [InlineData(0, 0.38, 0.12)]
    [InlineData(0.1, 0.38, 0.12)]
    [InlineData(1, 0.38, 0.12)]
    [InlineData(1, 0.1, 0.2)]
    public void No_Tilt_Pulls_More_Than_The_Worst_One(double things, double thingsFriction, double lidFriction)
    {
        LowHigh Pull(double tilt) => Catch.PullN(Of(0.019604), Of(things), Of(thingsFriction), Of(lidFriction), Of(tilt));
        var worst = High(Pull(Catch.WorstTiltDegrees(Of(0.019604), Of(things), Of(thingsFriction), Of(lidFriction))!.Value));
        Assert.All(Enumerable.Range(0, 901), i => Assert.True(Pull(i / 10.0).High <= worst + 1e-9, $"tilt {i / 10.0}"));
        Assert.Null(Pull(90.1).High);
        Assert.Null(Catch.WorstTiltDegrees(Of(0.019604), NotKnown, Of(thingsFriction), Of(lidFriction)));
    }

    [Fact]
    public void A_Density_Of_No_Solid_Gives_No_Mass()
    {
        Assert.Equal([true, true, false, false], new[] { 0.1, 23, 0.099, 23.1 }.Select(density => MassOf(1000, density).High is not null));
        Assert.Null(MassOf(0, 1.24).High);
    }

    // The same bits on each system: the pipeline runs this test on three of them (ADR-0801 item 1).
    [Fact]
    public void The_Results_Have_The_Same_Bits_On_Each_System()
    {
        var work = Arms(Full).WorkMJ(Weight, Of(2), Of(0.4), Of(4.8));
        LowHigh[] results =
        [
            .. new Catch[] { Arms(), Arms(Full), ClipOf(), ClipOf() with { FaceDegrees = Of(30) } }.SelectMany(part => new[] { part.RootFactor, part.HoldN, part.OpeningN(Weight), part.ClosingN(Weight), part.Stretch }),
            work, Arms(Full).SpeedThatOpens(Weight, work, true), Catch.SlideDegrees(Friction), Catch.LockDegrees(Friction), PullOf("0.1", 39.6), PullOf("1", 10),
        ];
        var numbers = results.SelectMany(result => new[] { Low(result), High(result) }).Append(Catch.WorstTiltDegrees(Of(0.019604), Of(0.1), Of(0.38), Of(0.12))!.Value);
        var hash = Convert.ToHexString(SHA256.HashData([.. numbers.SelectMany(BitConverter.GetBytes)]));
        Assert.True(hash == "101A0A0AD4CA2D44DBF56F4740D4B97AED9DE476B3800C260A52E0A602E3CEC5", $"The results changed: {hash}");
    }
}
