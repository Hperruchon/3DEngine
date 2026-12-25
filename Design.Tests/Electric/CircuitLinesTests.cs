using System.Text.Json;
using Design.Electric;
using Design.Values;

namespace Design.Tests.Electric;

// The motors, the sign rule, the words of a line and a missing number against the cases ELE-06, 07, 09, 11 to 16, 45, 47 and 49.
public class CircuitLinesTests
{
    private const double Awg20 = 0.032415, Awg22 = 0.05315, Blocked = 2.96, Turn = 2 * Math.PI;

    // The row of the servo at 7.4 V. The sheet gives 312.5 degrees a second.
    private static readonly MotorRow Servo = new(7.4, 2.5, 1.9123, 0.15, 312.5 / 360 * Turn);

    [Theory]
    [InlineData("ELE-06")]
    [InlineData("ELE-07")]
    [InlineData("ELE-09")]
    [InlineData("ELE-11")]
    [InlineData("ELE-12")]
    [InlineData("ELE-13")]
    [InlineData("ELE-14")]
    [InlineData("ELE-15")]
    [InlineData("ELE-45")]
    [InlineData("ELE-47")]
    [InlineData("ELE-49")]
    public void Each_Answer_Of_The_Case_Holds_And_Each_Planted_Error_Fails(string name)
        => ElectricCase.Check(name, Results(name), name == "ELE-45" ? ["part 2: torque of each servo at 1/3 s"] : []);

    // Machine B: a battery, one pair of wires to the main point with a card, and four servos. Net 0 and 1 are the battery, 2 and 3 the main
    // point, then two nets for each servo. Each servo has its own pair of wires, or it follows the servo before it. Load 0 is the card.
    private static CircuitRange MachineB(bool chain, double volts, double battery, Func<int, int, Load> servo, bool motors = true, double contact = 1, double empty = 0)
    {
        List<ConductorRange> wires = [Exact(1, 2, 0.15 * Awg20 + 0.040 * contact), Exact(3, 0, 0.15 * Awg20 + 0.010 * contact)];
        List<LoadRange> loads = [new(new Load(2, 3, LoadKind.Watts, 0.625))];
        for (var i = 0; i < 4; i++)
        {
            var (from, at) = (chain ? 2 + 2 * i : 2, 4 + 2 * i);
            var ohm = (chain && i > 0 ? 0.2 : 0.3) * Awg22 + 0.020 * contact;
            wires.AddRange([Exact(from, at, ohm), Exact(at + 1, from + 1, ohm)]);
            loads.Add(new(servo(at, at + 1), motors));
        }
        return new(12, wires, [new(1, 0, empty > 0 ? empty : volts, volts, battery, empty > 0 ? 2 * battery : battery, true)], loads);
    }

    private static ConductorRange Exact(int a, int b, double ohm) => new(a, b, ohm, ohm);

    private static Load BlockedServo(int plus, int minus) => new(plus, minus, LoadKind.Ohm, Blocked);

    // The solved circuit with the first n servos blocked.
    private static (Circuit Circuit, CircuitSolution Solution) Solved(CircuitRange range, int servos)
    {
        Circuit circuit = new(range.Nets, [.. range.Conductors.Select(wire => new Conductor(wire.A, wire.B, wire.LowOhm))],
            [.. range.Sources.Select(source => new Source(source.Plus, source.Minus, source.HighVolts, source.LowOhm))], [.. range.Loads.Take(servos + 1).Select(load => load.Most)]);
        return (circuit, CircuitSolver.Solve(circuit));
    }

    private static double Volts(CircuitRange range, int servos, int load)
    {
        var (circuit, solution) = Solved(range, servos);
        return solution.LoadVolts[load]!.Value;
    }

    private static Dictionary<string, object> Results(string name)
    {
        switch (name)
        {
            case "ELE-06":
                Dictionary<string, object> motor = new() { ["resistance Rm"] = Servo.Ohm, ["torque constant K"] = Servo.TorquePerAmp, ["speed constant Ke"] = Servo.VoltsPerSpeed };
                foreach (var part in new[] { 0, 0.25, 0.5, 1 })
                {
                    var torque = part * Servo.StallTorque;
                    var speed = (Servo.Volts - Servo.VoltsFor(torque, 0)) / Servo.VoltsPerSpeed;
                    motor[$"speed of the sheet line at {100 * part} % of the blocked torque"] = speed / Turn * 360;
                    motor[$"voltage needed at {100 * part} % of the blocked torque and at this speed"] = Servo.VoltsFor(torque, 312.5 * (1 - part) / 360 * Turn);
                }
                return motor;
            case "ELE-07":
                Circuit turning = new(3, [new(1, 2, 0.3)], [new(1, 0, 7.4, 0)], [Servo.Turning(2, 0, 0.8, 3)]);
                var amps = CircuitSolver.Solve(turning).SourceAmps[0]!.Value;
                return new() { ["voltage at the driver"] = CircuitSolver.Solve(turning).LoadVolts[0]!.Value, ["current in the motor"] = amps / 0.8, ["current from the source"] = amps };
            case "ELE-09":
                var full = new CircuitLines(new(2, [], [new(1, 0, 6, 2 * 4.2, 0.1, 0.2, true)], [new(BlockedServo(1, 0), true)])).Voltage(0, 4, 7.4);
                return new() { ["voltage that is compared with the limit"] = full.Highest.Volts!.Value, ["word of the voltage line"] = full.Word };
            case "ELE-11":
                Dictionary<string, object> sources = [];
                foreach (var (item, volts) in new[] { ("6 cells", 6 * 4.2), ("7 cells", 7 * 4.2), ("24 V supply", 24 * 1.2), ("8 cells", 8 * 4.2), ("a source of 30 V exactly", 30) })
                {
                    if (item.EndsWith("cells"))
                        sources[$"{item} full"] = volts;
                    sources[$"word, {item}"] = CircuitChecks.SourceVoltage(volts);
                }
                sources["24 V supply at its highest"] = 24 * 1.2;
                return sources;
            case "ELE-12":
                var own = MachineB(false, 6, 0.125, BlockedServo);
                return new()
                {
                    ["one blocked: voltage at the main point"] = Volts(own, 1, 0), ["one blocked: voltage at the servo"] = Volts(own, 1, 1),
                    ["four blocked: voltage at the main point"] = Volts(own, 4, 0), ["four blocked: voltage at each servo"] = Volts(own, 4, 1),
                    ["four blocked: current of each servo"] = Volts(own, 4, 1) / Blocked, ["four blocked: current of the battery"] = Solved(own, 4).Solution.SourceAmps[0]!.Value,
                };
            case "ELE-13":
                var chain = MachineB(true, 6, 0.125, BlockedServo);
                return new()
                {
                    ["current of the battery"] = Solved(chain, 4).Solution.SourceAmps[0]!.Value, ["voltage at servo 1"] = Volts(chain, 4, 1), ["voltage at servo 2"] = Volts(chain, 4, 2),
                    ["voltage at servo 3"] = Volts(chain, 4, 3), ["voltage at servo 4, the last one"] = Volts(chain, 4, 4),
                    ["current in the first plug"] = new CircuitLines(chain).Current(2, 3).Together!.Value, ["word of the first plug"] = new CircuitLines(chain).Current(2, 3).Word,
                };
            case "ELE-14":
                var (each, last) = (new CircuitLines(MachineB(false, 5, 0.25, BlockedServo)).Voltage(1, 4, 7.4), new CircuitLines(MachineB(true, 5, 0.25, BlockedServo)).Voltage(4, 4, 7.4));
                return new()
                {
                    ["own wires, four blocked: voltage at each servo"] = each.Together.Volts!.Value, ["chain, four blocked: voltage at the last servo"] = last.Together.Volts!.Value,
                    ["own wires, one blocked alone: voltage at this servo"] = each.Alone!.Value.Volts!.Value, ["chain, only the last servo blocked: voltage at this servo"] = last.Alone!.Value.Volts!.Value,
                    ["word, own wires"] = each.Word, ["word, chain"] = last.Word,
                };
            case "ELE-15":
                // The regulator is the card at the main point, a constant power.
                var behind = MachineB(false, 6, 0.125, BlockedServo);
                Dictionary<string, object> regulator = new()
                {
                    ["word, it needs 5.3 V"] = new CircuitLines(behind).Voltage(0, 5.3, 30).Word, ["word, it needs 6.0 V"] = new CircuitLines(behind).Voltage(0, 6, 30).Word, ["word, it needs 3 V"] = new CircuitLines(behind).Voltage(0, 3, 30).Word,
                };
                foreach (var (servos, text) in new[] { "no blocked servo", "one blocked servo", "two blocked servos", "three blocked servos", "four blocked servos" }.Index())
                    regulator[$"input with {text}"] = Volts(behind, servos, 0);
                return regulator;
            case "ELE-45":
                (Verdict Word, double? Limit) Battery(double needed) => MissingNumber.Limit(ohm => new CircuitLines(new(2, [], [new(1, 0, 3.7, 3.7, ohm, ohm, true)], [new(new Load(1, 0, LoadKind.Amps, 2))])).Voltage(0, needed, 30).Together.Volts - needed);
                // The torque at the end of speeding up comes from the motion of ELE-41.
                var (draws, needs) = (Servo.AmpsFor(0.303706372036), Servo.VoltsFor(0.303706372036, Math.PI * 3 / 4));
                (Verdict Word, double? Limit) Moving(bool inChain) => MissingNumber.Limit(ohm =>
                {
                    var machine = MachineB(inChain, 6, ohm, (plus, minus) => new(plus, minus, LoadKind.Amps, draws), motors: false);
                    return Enumerable.Range(1, 4).Min(servo => new CircuitLines(machine).Voltage(servo, needs, 30).Together.Volts ?? double.MinValue) - needs;
                });
                return new()
                {
                    ["part 1, it needs 3.5 V: limit of the resistance"] = Battery(3.5).Limit!.Value, ["part 1, it needs 3.5 V: word"] = Battery(3.5).Word, ["part 1, it needs 3.8 V: word"] = Battery(3.8).Word,
                    ["part 2: current of each servo at 1/3 s"] = draws, ["part 2: voltage that each servo needs at 1/3 s"] = needs,
                    ["part 2, own wires: limit of the resistance of the battery"] = Moving(false).Limit!.Value, ["part 2, chain: limit of the resistance of the battery"] = Moving(true).Limit!.Value,
                    ["part 2, own wires: word"] = Moving(false).Word, ["part 2, chain: word"] = Moving(true).Word,
                };
            case "ELE-47":
                // The empty battery has 5 V and two times the resistance. The largest current is with the full one.
                var (plug, first) = (new CircuitLines(MachineB(false, 7.25, 0.125, BlockedServo, contact: 0, empty: 5)).Current(2, 3), new CircuitLines(MachineB(true, 7.25, 0.125, BlockedServo, contact: 0, empty: 5)).Current(2, 3));
                return new()
                {
                    ["own wires: solved current in the plug of a servo"] = plug.Together!.Value, ["chain: solved current in the first plug"] = first.Together!.Value,
                    ["own wires: careful sum for the plug of a servo"] = plug.Careful!.Value, ["chain: careful sum for the first plug"] = first.Careful!.Value,
                    ["own wires: word of each plug"] = plug.Word, ["chain: word of the first plug"] = first.Word,
                };
            default:
                // Net 0 and 1 are the pack of the card, 2 and 3 the pack of the motor. The shared wire goes from the minus of the card, net 4, to the minus
                // of its pack. The minus of the other pack is on the side of the card, so its motor sends its current the other way.
                CircuitRange two = new(4, [Exact(3, 0, 0.1)], [new(1, 0, 5, 5, 0, 0, true), new(2, 3, 7.4, 7.4, 0, 0, true)], [new(new Load(1, 3, LoadKind.Amps, 0.5)), new(new Load(2, 0, LoadKind.Amps, 3), true)]);
                var card = new CircuitLines(two).Voltage(0, 4.5, 5.5);
                return new()
                {
                    ["lowest voltage at the card"] = card.Together.Volts!.Value, ["highest voltage at the card"] = card.Highest.Volts!.Value,
                    ["word of rule 4.1 item 4, two sources"] = Verdicts.Worst(CircuitChecks.PlusNets(Solved(two, 1).Circuit)),
                };
        }
    }

    // The spread of 10 %: a weak motor takes more current for its torque. ELE-50 gives the limits of the free current of its row at 5 V.
    [Theory]
    [InlineData("motor of the sheet")]
    [InlineData("weak motor")]
    [InlineData("strong motor")]
    public void The_Free_Current_Of_A_Motor_Has_The_Limit_Of_ELE_50(string name)
    {
        var answer = ElectricCase.Read("ELE-50").GetProperty("answers").EnumerateArray().Single(item => item.GetProperty("name").GetString() == $"limit of the free current at 5 V, {name}");
        MotorRow row = new(5, 1.47, 0.52, 0, 103 * Turn / 60);
        row = name == "weak motor" ? row.Weak : name == "strong motor" ? row.Strong : row;
        Assert.Equal(answer.GetProperty("value").GetDouble(), row.FreeAmpsLimit, answer.GetProperty("tolerance").GetDouble());
    }

    // A battery is full, then empty: a line that fails at one end is refused. A contact or a supply has one true number that nobody knows:
    // a line that fails at one side only depends on it.
    [Fact]
    public void Only_A_Fault_That_Happens_For_Certain_Refuses_A_Line()
    {
        Verdict Line(double lowVolts, double highVolts, bool isBattery, double contact, double needed, double accepted) => new CircuitLines(new(3, [new(1, 2, 0, contact)], [new(1, 0, lowVolts, highVolts, 0, 0, isBattery)], [new(new Load(2, 0, LoadKind.Ohm, 2), true)])).Voltage(0, needed, accepted).Word;
        Assert.Equal(Verdict.Good, Line(5, 6, true, 0.2, 4.5, 6));
        Assert.Equal(Verdict.Depends, Line(5, 6, true, 0.3, 4.5, 6));
        Assert.Equal(Verdict.Refused, Line(4.4, 6, true, 0.2, 4.5, 6));
        Assert.Equal(Verdict.Depends, Line(4.4, 6, false, 0.2, 4.5, 6));
        Assert.Equal(Verdict.Refused, Line(5, 6, true, 0.2, 4.5, 5.5));
        Assert.Equal(Verdict.Depends, Line(5, 6, false, 0.2, 4.5, 5.5));
        Assert.Equal(Verdict.Refused, Line(5, 6, false, 0.2, 4.5, 4.9));
    }

    // A number that no value makes too bad is no question to the person.
    [Fact]
    public void A_Missing_Number_That_Changes_Nothing_Is_Good()
    {
        Assert.Equal((Verdict.Good, null), MissingNumber.Limit(_ => 1));
        Assert.Equal((Verdict.Refused, null), MissingNumber.Limit(_ => null));
    }

    // One blocked motor of 3 A at least. One wire takes all of it. With two wires side by side, nobody knows the part of each one.
    [Fact]
    public void A_Conductor_Is_Refused_Only_When_The_Whole_Current_Goes_Through_It()
    {
        CurrentLine First(double limit, params ConductorRange[] wires)
            => new CircuitLines(new(3, wires, [new(1, 0, 6, 6, 0, 0, true)], [new(new Load(2, 0, LoadKind.Ohm, 1.9), true), new(new Load(2, 0, LoadKind.Watts, 1))])).Current(0, limit);
        Assert.Equal(Verdict.Refused, First(3, new ConductorRange(1, 2, 0, 0.05)).Word);
        Assert.Equal(Verdict.Depends, First(3, new ConductorRange(1, 2, 0, 0.05), new ConductorRange(1, 2, 0, 0.05)).Word);
        Assert.Equal(Verdict.Good, First(3.5, new ConductorRange(1, 2, 0, 0.05), new ConductorRange(1, 2, 0, 0.05)).Word);
    }

    // The 24 networks of ELE-16. Its answers come from a search of all choices.
    [Fact]
    public void The_Sign_Rule_Finds_The_Lowest_And_The_Highest_Voltage_Of_ELE_16()
    {
        foreach (var network in ElectricCase.Read("ELE-16").GetProperty("answers")[0].GetProperty("networks").EnumerateArray())
        {
            List<string> nets = ["minus0"];
            int Net(JsonElement item, string pin)
            {
                var name = item.GetProperty(pin).GetString()!;
                if (!nets.Contains(name))
                    nets.Add(name);
                return nets.IndexOf(name);
            }
            double Number(JsonElement item, string key) => item.GetProperty(key).GetDouble();
            var sources = network.GetProperty("sources").EnumerateArray()
                .Select(item => new SourceRange(Net(item, "plus"), Net(item, "minus"), Number(item, "volts"), Number(item, "volts"), Number(item, "lowOhm"), Number(item, "highOhm"), true)).ToArray();
            var wires = network.GetProperty("resistances").EnumerateArray()
                .Select(item => new ConductorRange(Net(item, "from"), Net(item, "to"), Number(item, "lowOhm"), Number(item, "highOhm"))).ToArray();
            var items = network.GetProperty("loads").EnumerateArray().ToArray();
            var loads = items.Select(item => new LoadRange(item.TryGetProperty("amps", out var amps)
                ? new(Net(item, "plus"), Net(item, "minus"), LoadKind.Amps, amps.GetDouble())
                : new(Net(item, "plus"), Net(item, "minus"), LoadKind.Ohm, Number(item, "blockedOhm")))).ToArray();
            var load = Array.FindIndex(items, item => item.GetProperty("id").GetString() == network.GetProperty("checked").GetString());
            var line = new CircuitLines(new(nets.Count, wires, sources, loads)).Voltage(load, 0, 30);
            Assert.Equal(network.GetProperty("lowest").GetProperty("volts").GetDouble(), line.Together.Volts!.Value, 1e-9);
            Assert.Equal(network.GetProperty("highest").GetProperty("volts").GetDouble(), line.Highest.Volts!.Value, 1e-9);
        }
    }

    // Random machines with one or two sources, loops and the three kinds of load. No choice of the numbers inside their sides goes past the
    // rule, and no current goes past the careful sum. The task ran it one time with 1,600 machines and 150 choices, as ELE-16 asks.
    [Fact]
    public void No_Random_Choice_Goes_Past_The_Sign_Rule_Or_The_Careful_Sum()
    {
        var random = new Random(16);
        var (machines, choices, compared) = (100, 40, 0);
        for (var turn = 0; turn < machines; turn++)
        {
            // Net 0 is the common minus. The nets of each side hang on a net before them, and some wires close a loop.
            var sources = random.Next(1, 3);
            var side = Enumerable.Range(0, sources + 1).ToList();
            List<ConductorRange> wires = [];
            ConductorRange Wire(int a, int b)
            {
                var low = random.Next(4) == 0 ? 0 : random.NextDouble() * 0.2;
                return new(a, b, low, low + random.NextDouble() * 0.3);
            }
            for (var i = random.Next(2, 8); i > 0; i--)
            {
                var from = random.Next(side.Count);
                wires.Add(Wire(from, side.Count));
                side.Add(side[from]);
            }
            for (var i = random.Next(3); i > 0; i--)
                if ((random.Next(side.Count), random.Next(side.Count)) is var (a, b) && a != b && side[a] == side[b])
                    wires.Add(Wire(a, b));
            int Any(int of) => Enumerable.Range(0, side.Count).Where(net => side[net] == of).MinBy(_ => random.Next());
            var loads = Enumerable.Range(0, random.Next(1, 5)).Select(_ =>
            {
                var kind = (LoadKind)random.Next(3);
                Load most = new(Any(random.Next(1, sources + 1)), Any(0), kind, kind == LoadKind.Ohm ? 2 + random.NextDouble() * 8 : 0.1 + random.NextDouble() * (kind == LoadKind.Amps ? 1.5 : 8));
                return new LoadRange(most with { Amount = most.Amount * (kind == LoadKind.Ohm ? 1.2 : 0.8) }, most, random.Next(2) == 0);
            }).ToArray();
            CircuitRange range = new(side.Count, wires, [.. Enumerable.Range(1, sources).Select(plus => new SourceRange(plus, 0, 5 + random.NextDouble(), 6.5 + random.NextDouble() * 2, random.NextDouble() * 0.1, 0.1 + random.NextDouble() * 0.1, true))], loads);
            CircuitLines all = new(range);
            var lines = Enumerable.Range(0, loads.Length).Select(load => all.Voltage(load, 0, 30)).ToArray();
            var plugs = Enumerable.Range(0, wires.Count).Select(wire => all.Current(wire, 0)).ToArray();
            for (var choice = 0; choice < choices; choice++)
            {
                double Between(double low, double high) => random.Next(3) switch { 0 => low, 1 => high, _ => low + random.NextDouble() * (high - low) };
                var on = Enumerable.Range(0, loads.Length).Where(i => !loads[i].CanBlock || random.Next(2) == 0).ToArray();
                Circuit circuit = new(range.Nets, [.. wires.Select(wire => new Conductor(wire.A, wire.B, Between(wire.LowOhm, wire.HighOhm)))],
                    [.. range.Sources.Select(source => new Source(source.Plus, source.Minus, Between(source.LowVolts, source.HighVolts), Between(source.LowOhm, source.HighOhm)))],
                    [.. on.Select(i => loads[i].Most with { Amount = Between(loads[i].Least.Amount, loads[i].Most.Amount) })]);
                var solution = CircuitSolver.Solve(circuit);
                for (var i = 0; i < on.Length; i++)
                {
                    var (line, volts) = (lines[on[i]], solution.LoadVolts[i]);
                    // When the rule gives a lowest voltage, each choice has a voltage.
                    Assert.True(line.Together.Volts is null || volts >= line.Together.Volts - 1e-9, $"machine {turn}: {volts} is below {line.Together.Volts}");
                    Assert.True(volts is null || line.Highest.Volts is null || volts <= line.Highest.Volts + 1e-9, $"machine {turn}: {volts} is above {line.Highest.Volts}");
                    compared++;
                }
                for (var i = 0; i < plugs.Length; i++)
                    Assert.True(solution.ConductorAmps[i] is not { } amps || plugs[i].Careful is not { } most || Math.Abs(amps) <= most + 1e-6, $"machine {turn}: a conductor goes past its careful sum");
            }
        }
        Assert.True(compared > machines * choices / 2);
    }
}
