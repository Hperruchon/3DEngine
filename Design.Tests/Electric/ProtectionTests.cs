using Design.Electric;
using Design.Values;

namespace Design.Tests.Electric;

// The fuse, the short circuit, the heat of a wire, the battery and the signals against the cases ELE-18 to ELE-28, ELE-48, DAT-114, DAT-115
// and DAT-119.
public class ProtectionTests
{
    private const double Copper = 0.05315;

    private static readonly WireKind Awg18 = new(0.02044, 0.823, 1.21, 2.3), Awg20 = new(0.032415, 0.5176, 0.96, 1.9),
        Awg22 = new(Copper, 0.3255, 0.76, 1.7), Awg28 = new(0.2129, 0.0810, 0.38, 1.2);

    // PLA is good up to 54 °C and refused from 57 °C.
    private const double PlaGood = 54, PlaRefused = 57;

    [Theory]
    [InlineData("ELE-18")]
    [InlineData("ELE-19")]
    [InlineData("ELE-20")]
    [InlineData("ELE-21")]
    [InlineData("ELE-22")]
    [InlineData("ELE-23")]
    [InlineData("ELE-24")]
    [InlineData("ELE-25")]
    [InlineData("ELE-26")]
    [InlineData("ELE-27")]
    [InlineData("ELE-28")]
    [InlineData("ELE-48")]
    [InlineData("DAT-114")]
    [InlineData("DAT-115")]
    [InlineData("DAT-119")]
    public void Each_Answer_Of_The_Case_Holds_And_Each_Planted_Error_Fails(string name)
    {
        // The wiring picture is of row S5.16. The published law is a judge from outside: no code has it, and the range must hold its number.
        ElectricCase.Check(name, Results(name), [.. ElectricCase.Names(name).Where(answer => answer.StartsWith("picture") || answer.Contains("published correlation"))]);
    }

    private static FuseModel Atof(double amps, double at135 = 600, params FuseInAir[] air)
        => new(amps, 32, 1000, [new(110, 360000), new(135, at135), new(160, 50), new(200, 5), new(350, 0.5), new(600, 0.1)], air);

    // The rules of the sheet that no case holds.
    [Fact]
    public void A_Fuse_Has_Its_Place_And_Its_Limits()
    {
        // Section 1.2: a pack of 8.4 V and 0.14 ohm gives 60 A, and with 1.2 ohm 7 A. A supply of 24 V and 5 A gives 120 VA, and one of 12 V and
        // 2 A gives 24 VA.
        Assert.Equal([true, false, true, false, true, true], [FuseCheck.IsNeeded(8.4, 0.14, null), FuseCheck.IsNeeded(8.4, 1.2, null), FuseCheck.IsNeeded(24, null, 5),
            FuseCheck.IsNeeded(12, null, 2), FuseCheck.IsNeeded(5, null, 9), FuseCheck.IsNeeded(8.4, null, null)]);
        // A battery of 24 V and 4 ohm gives 6 A in a short circuit, and at most 36 VA.
        Assert.False(FuseCheck.IsNeeded(24, 4, null));
        Assert.Equal([Verdict.Good, Verdict.Refused, Verdict.Depends, Verdict.Refused],
            [FuseCheck.DistanceToSource(175, false), FuseCheck.DistanceToSource(176, false), FuseCheck.DistanceToSource(1000, true), FuseCheck.DistanceToSource(1001, true)]);
        FuseModel[] fuse = [Atof(5, 600, new(65, 4), new(85, 3))];
        Assert.Equal([Verdict.Good, Verdict.Refused, Verdict.Refused], [FuseCheck.Opens(fuse, 32, 1000), FuseCheck.Opens(fuse, 33, 60), FuseCheck.Opens(fuse, 25, 1001)]);
        // At 45 °C the limit is between 5 A and 4 A. Above 85 °C, the sheet says nothing.
        Assert.Equal([Verdict.Good, Verdict.Depends, Verdict.Depends, Verdict.Refused, Verdict.NotVerified],
            [FuseCheck.NormalCurrent(fuse, 3, 45), FuseCheck.NormalCurrent(fuse, 3.7, 45), FuseCheck.NormalCurrent(fuse, 5.4, 45), FuseCheck.NormalCurrent(fuse, 5.6, 45), FuseCheck.NormalCurrent(fuse, 1, 86)]);
        Assert.Equal(Verdict.NotVerified, FuseCheck.Opens([], 5, 5));
    }

    // Below 110 % of its rating, the fuse never opens. Only a wire that supports the current for a long time is then protected.
    [Fact]
    public void A_Wire_Below_The_First_Row_Of_The_Fuse_Must_Support_The_Current_For_A_Long_Time()
    {
        Verdict At5(Verdict longWord) => FuseCheck.ShortCircuit([Atof(5)], 5, 5, amps => WireHeat.SecondsOfShortCircuit(Awg22.CoreMm2, amps), _ => longWord);
        Assert.Equal([Verdict.Good, Verdict.Depends, Verdict.Refused], [At5(Verdict.Good), At5(Verdict.Depends), At5(Verdict.Refused)]);
    }

    [Fact]
    public void A_Wire_Outside_The_Law_Of_The_Heat_Has_No_Number()
    {
        Assert.Equal(default, WireHeat.Temperature(Awg22, 1, 20, 25, 25));
        Assert.Equal(default, WireHeat.Temperature(Awg22, 1, 1, 25, 71));
        Assert.Equal(default, WireHeat.Temperature(Awg22, 1, 1, -1, 25));
        Assert.Equal(default, WireHeat.Temperature(Awg22 with { OuterDiameterMm = 0.9 }, 1, 1, 25, 25));
        Assert.Equal(default, WireHeat.Temperature(Awg22 with { OuterDiameterMm = 3.1 }, 1, 19, 25, 25));
        Assert.Equal(Verdict.NotVerified, WireHeat.Word(default, PlaGood, PlaRefused));
        Assert.Equal(Verdict.Depends, WireHeat.Word(new(50, null), PlaGood, PlaRefused));
        // In a closed box, the air has two sides, and the warm one is on the high side only.
        var room = WireHeat.Temperature(Awg22, 3, 2, 25, 25);
        var box = WireHeat.Temperature(Awg22, 3, 2, 25, 45);
        Assert.Equal(room.Low, box.Low);
        Assert.True(box.High > room.High + 20);
    }

    [Fact]
    public void A_Battery_And_A_Signal_Have_Each_Word()
    {
        // The sheet gives 2 Ah at this current: an old pack holds 2 * 0.8 / 0.6 hours = 160 min.
        var pack = Battery.Minutes(2.2, 2, 0.6);
        Assert.Equal(160, pack.Low, 1e-9);
        Assert.Equal([Verdict.Good, Verdict.Depends, Verdict.Refused], [pack.Word(160), pack.Word(161), pack.Word(221)]);
        Assert.Equal([Verdict.Good, Verdict.Refused, Verdict.NotVerified], [Signals.HighLevel(3, 2.5, 0.5), Signals.HighLevel(3, 2.5, -0.6), Signals.HighLevel(null, 2.5, 0)]);
        Assert.Equal([Verdict.Good, Verdict.Good, Verdict.Good, Verdict.Refused], [Signals.Addresses([1, 2]), Signals.PullUp(1), Signals.PinCurrents([], null, null), Signals.PinCurrents([13], 12, 50)]);
    }

    // A battery gives two currents: empty with the high resistances, and full with the low ones and with the other loads on.
    [Fact]
    public void A_Short_Circuit_Has_Two_Currents()
    {
        SourceRange battery = new(1, 0, 6, 8.4, 0.1, 0.2, true);
        ConductorRange wire = new(1, 2, 0.1, 0.3);
        ShortCircuitAmps Of(SourceRange[] sources, ConductorRange[] wires, params LoadRange[] loads) => new CircuitLines(new(3, wires, sources, loads)).ShortCircuit(0, 2, 0);
        void Between(double lowest, double highest, ShortCircuitAmps amps)
        {
            Assert.Equal(lowest, amps.Lowest, 1e-3);
            Assert.Equal(highest, amps.Highest!.Value, 1e-9);
        }
        Between(12, 42, Of([battery], [wire]));
        // A load at the battery takes 2 A of the empty battery: (6 - 2 * 0.2) / 0.5.
        Between(11.2, 42, Of([battery], [wire], new LoadRange(new Load(1, 0, LoadKind.Amps, 2))));
        // A constant power of 2 W at the battery takes its largest current at its lowest voltage, with the low resistance of the wire:
        // V = 6 - 0.2 * (V / 0.1 + 2 / V), so 3 V * V - 6 V + 0.4 = 0. The wire then has (6 - 0.2 * 2 / V) / 0.5.
        var volts = (6 + Math.Sqrt(36 - 4.8)) / 6;
        Between((6 - 0.4 / volts) / 0.5, 42, Of([battery], [wire], new LoadRange(new Load(1, 0, LoadKind.Watts, 2))));
        // The same with a second card at the place of the fault: it has no voltage, so it changes nothing.
        Between((6 - 0.4 / volts) / 0.5, 42, Of([battery], [wire], new LoadRange(new Load(1, 0, LoadKind.Watts, 2)), new LoadRange(new Load(2, 0, LoadKind.Watts, 5))));
        // A power that falls while the wires touch proves nothing. A load at the place of the fault has no voltage, so it takes nothing away.
        Between(0, 42, Of([battery], [wire], new LoadRange(new Load(1, 0, LoadKind.Watts, 40))));
        Between(12, 42, Of([battery], [wire], new LoadRange(new Load(2, 0, LoadKind.Watts, 40))));
        // Two wires side by side: one of the two contacts can be bad, so the other one can have all of the current, 8.4 / 0.15. The least part of one wire
        // is a quarter of 6 / 0.275, with 0.3 ohm beside 0.1 ohm.
        Between(6 / 0.275 / 4, 56, Of([battery], [wire, wire]));
        // Two sources: each one gives at most 8.4 / 0.1.
        Between(0, 168, Of([battery, battery], [wire]));
        Assert.Null(Of([battery with { LowOhm = 0 }], [new(1, 2, 0, 0.3)]).Highest);
        // The load before the fault uses the wire too: 2 A, and 8.4 / 0.3 = 28 A less the part that its loss takes. The sum of the two is a limit.
        ConductorRange[] line = [new(1, 2, 0.1, 0.1), new(2, 3, 0.1, 0.1)];
        ShortCircuitAmps OnTheWay(Load load) => new CircuitLines(new(4, line, [battery], [new(load)])).ShortCircuit(0, 3, 0);
        Assert.Equal(30, OnTheWay(new(2, 0, LoadKind.Amps, 2)).Highest!.Value, 1e-9);
        // A constant power can take more while its voltage falls. The limit is then a short circuit at the end of the wire: 8.4 / 0.2.
        Assert.Equal(42, OnTheWay(new(2, 0, LoadKind.Watts, 2)).Highest!.Value, 1e-9);
        // The same wire, turned around.
        Between(12, 42, Of([battery], [new(2, 1, 0.1, 0.3)]));
        // A load that can be still counts as still: two resistances of 1 ohm beside each other, and one of them behind the first wire. With both on, the
        // wire has more current.
        Assert.Equal(6 / 0.4, OnTheWay(new(2, 0, LoadKind.Ohm, 1)).Lowest, 1e-3);
        // A strong power before the fault can fall. Its current is then at most the one behind the wire, 8.4 / 1.1, and the card beside keeps its voltage.
        // So the wire has a current for certain. At the battery, the lowest voltage V of the card is with 8.4 / 1.1 A more: V = 6 - 0.2 * (V / 2 + 8.4 / 1.1 + 1 / V).
        ConductorRange[] thin = [new(1, 2, 1, 1), new(2, 3, 1, 1)];
        LoadRange[] powers = [new(new Load(2, 0, LoadKind.Watts, 40)), new(new Load(1, 0, LoadKind.Watts, 1))];
        Assert.InRange(new CircuitLines(new(4, thin, [battery], powers)).ShortCircuit(0, 3, 0).Lowest, 2.6, 6 / 2.2);
        // The nets of a load touch, and it shares the wire from net 1 to net 3 with another load. Its voltage is then a little below 0, and it sends a
        // current back. The answer is the lowest one of all choices.
        ConductorRange[] shared = [new(0, 2, 0.05, 0.05), new(1, 3, 0.1, 2)];
        Load[] both = [new(3, 2, LoadKind.Ohm, 0.5), new(3, 0, LoadKind.Ohm, 0.5)];
        var least = new[] { both, both[..1], both[1..], [] }.SelectMany(on => new[] { 0.1, 2 }.Select(ohm => Math.Abs(CircuitSolver.Solve(new(4, [new(0, 2, 0.05), new(1, 3, ohm), new(1, 2, 0)], [new(1, 0, 6, 0.2)], on)).ConductorAmps[0]!.Value))).Min();
        Assert.Equal(least, new CircuitLines(new(4, shared, [battery], [.. both.Select(load => new LoadRange(load))])).ShortCircuit(0, 1, 2).Lowest, 1e-6);
        // Net 4 touches the minus pin of the battery. One motor lifts the minus side, net 3, through its wire, and another motor then sends current from
        // net 3 back to net 2 and into the fault. So the fault has more than a short circuit at the end of its wire gives.
        CircuitRange lifted = new(5, [new(1, 2, 0.2, 0.2), new(3, 0, 0.3, 0.3), new(2, 4, 0, 0)], [battery with { LowOhm = 0.05 }], [new(new Load(1, 3, LoadKind.Ohm, 1), true), new(new Load(2, 3, LoadKind.Ohm, 0.2), true)]);
        var amps = CircuitSolver.Solve(new(5, [new(1, 2, 0.2), new(3, 0, 0.3), new(2, 4, 0), new(4, 0, 0)], [new(1, 0, 8.4, 0.05)], [new(1, 3, LoadKind.Ohm, 1), new(2, 3, LoadKind.Ohm, 0.2)])).ConductorAmps[2]!.Value;
        Assert.True(amps > 8.4 / 0.25);
        Assert.True(new CircuitLines(lifted).ShortCircuit(2, 4, 0).Highest >= amps);
        // The wire is outside of the fault, and it keeps its usual current.
        Assert.Equal(new(0, 2), new CircuitLines(new(4, [new(1, 2, 0.1, 0.1), new(1, 3, 0.1, 0.1)], [battery], [new(new Load(2, 0, LoadKind.Amps, 2))])).ShortCircuit(0, 3, 0));
    }

    // The words that a short circuit from one current to another one gives to the wire and the fuse. The wire of these cases supports no long
    // current: nobody says it in the case.
    private static Verdict Burns(IReadOnlyList<FuseModel> fuses, double lowest, double highest, Func<double, double> seconds) => FuseCheck.ShortCircuit(fuses, lowest, highest, seconds, _ => Verdict.Depends);

    private static Dictionary<string, object> Results(string name)
    {
        Dictionary<string, object> results = [];
        void Heat(string item, WireKind wire, double amps, int together = 1, double air = 25, bool hasWord = true)
        {
            var hot = WireHeat.Temperature(wire, amps, together, air, air);
            results[$"{item}: low temperature"] = hot.Low!.Value;
            results[$"{item}: high temperature"] = hot.High is { } high ? high : "no limit";
            if (hasWord)
                results[$"{item}: word"] = WireHeat.Word(hot, PlaGood, PlaRefused);
            if (ElectricCase.Names(name).Contains($"{item}: correlation inside the range"))
            {
                var law = ElectricCase.Number(name, $"{item}: published correlation, surface of the wire");
                results[$"{item}: correlation inside the range"] = hot.Low < law && law < hot.High ? "low temperature < correlation < high temperature" : "outside";
            }
        }
        switch (name)
        {
            case "ELE-18":
                // Net 0 is the minus of the source and net 1 its plus. The signal wire of the servo is net 2.
                Circuit Plug(int plus, int minus) => new(4, [], [new(1, 0, 6, 0)], [new(plus, minus, LoadKind.Ohm, 2.96)]);
                Verdict Word(Circuit circuit) => CircuitChecks.Voltage(CircuitSolver.Solve(circuit).Loads[0], CircuitSolver.Solve(circuit).LoadVolts[0], 4, 7.4);
                results["variant A, good cable: voltage from plus to minus of the component"] = CircuitSolver.Solve(Plug(1, 0)).LoadVolts[0]!.Value;
                results["variant A, crossed cable: voltage from plus to minus of the component"] = CircuitSolver.Solve(Plug(0, 1)).LoadVolts[0]!.Value;
                results["variant A, crossed cable: word"] = Word(Plug(0, 1));
                results["variant B, crossed cable: word"] = Word(Plug(1, 2));
                break;
            case "ELE-19":
                var near = ShortCircuitOf(0.3, Awg20);
                results["current of the short circuit"] = near;
                results["time that the wire supports"] = WireHeat.SecondsOfShortCircuit(Awg20.CoreMm2, near);
                results["current for the rating of the fuse"] = near / 5 * 100;
                results["longest time of the fuse"] = Atof(5).LongestSeconds(near);
                results["word of this test"] = Burns([Atof(5)], near, near, amps => WireHeat.SecondsOfShortCircuit(Awg20.CoreMm2, amps));
                break;
            case "ELE-20":
                var thin = ShortCircuitOf(1, Awg28);
                results["current of the short circuit"] = thin;
                results["time that the wire supports"] = WireHeat.SecondsOfShortCircuit(Awg28.CoreMm2, thin);
                foreach (var amps in new[] { 10, 5, 2 })
                {
                    results[$"{amps} A fuse: current for the rating"] = thin / amps * 100;
                    if (amps != 5)
                        results[amps == 10 ? "10 A fuse: longest time, row below" : "2 A fuse: longest time"] = Atof(amps).LongestSeconds(thin);
                    if (amps != 2)
                        results[$"{amps} A fuse: time of the straight line"] = Atof(amps).StraightLineSeconds(thin);
                    results[amps == 2 ? "2 A fuse: word of this test" : $"{amps} A fuse: word"] = Burns([Atof(amps)], thin, thin, one => WireHeat.SecondsOfShortCircuit(Awg28.CoreMm2, one));
                }
                break;
            case "ELE-21":
                foreach (var (fuse, wire, kind) in new[] { (3, "20", Awg20), (3, "22", Awg22), (3, "28", Awg28), (5, "20", Awg20), (5, "22", Awg22), (5, "28", Awg28), (10, "22", Awg22) })
                    Heat($"{fuse} A fuse, AWG {wire}", kind, FuseCheck.LongOverload * fuse, 2);
                break;
            case "ELE-22":
                Heat("3 A", Awg22, 3);
                Heat("5 A", Awg22, 5, hasWord: false);
                break;
            case "ELE-23":
                Heat("3 A", Awg28, 3);
                Heat("1 A", Awg28, 1);
                break;
            case "ELE-24":
                Heat("20 A", Awg18, 20, air: 30, hasWord: false);
                var (cold, hot) = ((double)results["20 A: low temperature"], (double)results["20 A: high temperature"]);
                results["20 A: the 105 C of the rule is inside the range"] = cold < 105 && 105 < hot ? "low temperature < 105 < high temperature" : "outside";
                break;
            case "ELE-25":
                Heat("seven wires", Awg22, 3, 7);
                Heat("one wire alone", Awg22, 3);
                break;
            case "ELE-26":
                // The motor sends 3 A from net 1 to net 2, and the shared wire takes it back to the pack, net 0. The output has its minus on net 2.
                foreach (var (variant, metres, wire) in new[] { ("variant A", 0.5, Awg22), ("variant B", 1, Awg28) })
                {
                    var rise = CircuitSolver.Solve(new(3, [new(2, 0, Wire.Ohm(wire.OhmPerMetre20, metres, 20) + 0.010)], [new(1, 0, 8, 0)], [new(1, 2, LoadKind.Amps, 3)])).Volts[2]!.Value;
                    results[$"{variant}: rise of the minus"] = rise;
                    results[$"{variant}: low level at the input"] = 0.5 + rise;
                    results[variant == "variant A" ? "variant A: word of the low-level test" : "variant B: word"] = Signals.LowLevel(0.5, 0.8, rise);
                }
                break;
            case "ELE-27":
                double[] outputs = [12, 12, 12, 12, 12];
                results["part 1: current of all pins"] = outputs.Sum();
                results["part 1: word"] = Signals.PinCurrents(outputs, 12, 50);
                results["part 2: word"] = Signals.PinVoltage(5, 3.6);
                results["part 3: word"] = Signals.Addresses([0x36, 0x36]);
                results["part 4: word"] = Signals.Addresses([1, 1, 1, 1]);
                results["part 5: word"] = Signals.PullUp(0);
                break;
            case "ELE-28":
                CurrentPart[] cycle = [new(1, 6), new(9, 1)];
                results["mean current, for the battery"] = Battery.Mean(cycle);
                results["root mean square, for the heat"] = Battery.RootMeanSquare(cycle);
                foreach (var amps in new[] { 0.6, 1.2 })
                {
                    results[FormattableString.Invariant($"{amps} A: shortest time")] = Battery.Minutes(2.2, null, amps).Low;
                    results[FormattableString.Invariant($"{amps} A: longest time")] = Battery.Minutes(2.2, null, amps).High;
                }
                var pack = Battery.Minutes(2.2, null, 0.6);
                results["30 min at 0.6 A: share of the full capacity"] = 30 / pack.High * 100;
                results["30 min at 0.6 A: share of the low capacity"] = 30 / pack.Low * 100;
                results["30 min at 0.6 A: word"] = pack.Word(30);
                break;
            case "ELE-48":
                double Seconds(double amps) => WireHeat.SecondsOfShortCircuit(Awg22.CoreMm2, amps);
                results["wire time at 10 A"] = Seconds(10);
                results["fuse time at 10 A, 200 %"] = Atof(5).LongestSeconds(10);
                results["wire time at 35 A"] = Seconds(35);
                results["fuse time at 35 A, 700 %"] = Atof(5).LongestSeconds(35);
                results["wire time at 17.5 A"] = Seconds(17.5);
                results["fuse time just below 17.5 A, row below"] = Atof(5).LongestSeconds(17.49);
                results["fuse time at 17.5 A, straight line"] = Atof(5).StraightLineSeconds(17.5);
                results["current above which the wire supports less than 5 s"] = Math.Sqrt(Seconds(1) / 5);
                results["word"] = Burns([Atof(5)], 10, 35, Seconds);
                break;
            case "DAT-114":
                // A fuse with no maker name can be the ATOF, or a model that needs 1,800 s.
                FuseModel[] noName = [Atof(5), Atof(5, 1800)];
                results["current for the rating"] = 6.75 / 5 * 100;
                results["longest time, ATOF"] = noName[0].LongestSeconds(6.75);
                results["longest time, no maker name"] = noName.Max(fuse => fuse.LongestSeconds(6.75));
                foreach (var (seconds, text) in new[] { (900, "900"), (0.5, "0.5") })
                {
                    results[$"wire of {text} s, ATOF: word"] = Burns(noName[..1], 6.75, 6.75, _ => seconds);
                    results[$"wire of {text} s, no maker name: word"] = Burns(noName, 6.75, 6.75, _ => seconds);
                }
                break;
            case "DAT-115":
                FuseModel[] warm = [Atof(5, 600, new(65, 4), new(85, 3))];
                results["current for the rating at 20 C"] = 4.5 / warm[0].Amps * 100;
                results["air of 65 C: word"] = FuseCheck.NormalCurrent(warm, 4.5, 65);
                results["air of 20 C: word"] = FuseCheck.NormalCurrent(warm, 4.5, 20);
                break;
            default:
                results["resistance of 1 m from the source"] = 16.2 / 304.8;
                results["resistance of both wires"] = 2 * Wire.Ohm(Awg22.OhmPerMetre20, 0.5, 20);
                results["voltage lost"] = 2 * 2 * Wire.Ohm(Awg22.OhmPerMetre20, 0.5, 20);
                break;
        }
        return results;
    }

    // A full pack of 8.4 V and 0.14 ohm, with a short circuit at the end of its two wires.
    private static double ShortCircuitOf(double metres, WireKind wire)
    {
        var ohm = Wire.Ohm(wire.OhmPerMetre20, metres, 20);
        return new CircuitLines(new(4, [new(1, 2, ohm, ohm), new(3, 0, ohm, ohm)], [new(1, 0, 6, 8.4, 0.14, 0.2, true)], [])).ShortCircuit(0, 2, 3).Highest!.Value;
    }
}
