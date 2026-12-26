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

    // The same circuit with its connections in another order.
    private static CircuitRange Turned(CircuitRange range, int turn) => range with { Conductors = [.. range.Conductors.Skip(turn), .. range.Conductors.Take(turn)] };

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

    internal static Dictionary<string, object> Results(string name, int turn = 0)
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
                // The driver switches the voltage on for 0.8 of the time, and the motor turns at 3 rad/s.
                Circuit turning = new(3, [new(1, 2, 0.3)], [new(1, 0, 7.4, 0)], [new(2, 0, LoadKind.Ohm, Servo.Ohm / (0.8 * 0.8), Servo.VoltsPerSpeed * 3 / 0.8)]);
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
                var own = Turned(MachineB(false, 6, 0.125, BlockedServo), turn);
                return new()
                {
                    ["one blocked: voltage at the main point"] = Volts(own, 1, 0), ["one blocked: voltage at the servo"] = Volts(own, 1, 1),
                    ["four blocked: voltage at the main point"] = Volts(own, 4, 0), ["four blocked: voltage at each servo"] = Volts(own, 4, 1),
                    ["four blocked: current of each servo"] = Volts(own, 4, 1) / Blocked, ["four blocked: current of the battery"] = Solved(own, 4).Solution.SourceAmps[0]!.Value,
                };
            case "ELE-13":
                var chain = Turned(MachineB(true, 6, 0.125, BlockedServo), turn);
                return new()
                {
                    ["current of the battery"] = Solved(chain, 4).Solution.SourceAmps[0]!.Value, ["voltage at servo 1"] = Volts(chain, 4, 1), ["voltage at servo 2"] = Volts(chain, 4, 2),
                    ["voltage at servo 3"] = Volts(chain, 4, 3), ["voltage at servo 4, the last one"] = Volts(chain, 4, 4),
                    ["current in the first plug"] = new CircuitLines(chain).Current((2 + chain.Conductors.Count - turn) % chain.Conductors.Count, 3).Together!.Value, ["word of the first plug"] = new CircuitLines(chain).Current((2 + chain.Conductors.Count - turn) % chain.Conductors.Count, 3).Word,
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
                (Verdict Word, double? Limit) Battery(double needed) => MissingNumber.Limit(ohm => new CircuitLines(new(2, [], [new(1, 0, 3.7, 3.7, ohm, ohm, true)], [new(new Load(1, 0, LoadKind.Amps, 2))])).Voltage(0, needed, 30).Together.Volts, needed);
                // The torque at the end of speeding up comes from the motion of ELE-41.
                var (draws, needs) = (Servo.AmpsFor(0.303706372036), Servo.VoltsFor(0.303706372036, Math.PI * 3 / 4));
                (Verdict Word, double? Limit) Moving(bool inChain) => MissingNumber.Limit(ohm =>
                {
                    var machine = MachineB(inChain, 6, ohm, (plus, minus) => new(plus, minus, LoadKind.Amps, draws), motors: false);
                    return Enumerable.Range(1, 4).Min(servo => new CircuitLines(machine).Voltage(servo, needs, 30).Together.Volts ?? double.MinValue);
                }, needs);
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
        row = name == "weak motor" ? row.Weak() : name == "strong motor" ? row.Strong() : row;
        Assert.Equal(answer.GetProperty("value").GetDouble(), row.FreeAmpsLimit, answer.GetProperty("tolerance").GetDouble());
    }

    // The work of a motor is the same in its two directions. A record must also be printable: a property of its own type prints itself without end.
    [Fact]
    public void A_Motor_That_Turns_The_Other_Way_Needs_The_Same_Voltage()
    {
        Assert.Equal(Servo.VoltsFor(1, 3), Servo.VoltsFor(-1, -3));
        Assert.Equal(Servo.VoltsFor(0, 3), Servo.VoltsFor(0, -3));
        // The friction of the motor helps it to brake: the case ELE-41 has this need.
        Assert.Equal(3 * Servo.VoltsPerSpeed - (1 / Servo.TorquePerAmp - Servo.FreeAmps) * Servo.Ohm, Servo.VoltsFor(1, -3), 1e-9);
        Assert.Contains("StallAmps", Servo.ToString());
        Assert.Equal(Verdict.Refused, CircuitChecks.SourceVoltage(-48));
    }

    // Exchanged sides gave "good" to a motor that gets 3.93 V and needs 5 V.
    [Fact]
    public void Exchanged_Sides_Are_An_Error()
    {
        CircuitRange right = new(3, [new(1, 2, 0.05, 0.5)], [new(1, 0, 6, 8.4, 0.1, 1, true)], [new(new(2, 0, LoadKind.Ohm, 3), new(2, 0, LoadKind.Ohm, 2.5), true)]);
        Assert.NotEqual(Verdict.Good, new CircuitLines(right).Voltage(0, 5, 9).Word);
        Assert.All(new[] { right with { Conductors = [new(1, 2, 0.5, 0.05)] }, right with { Sources = [new(1, 0, 8.4, 6, 0.1, 1, true)] }, right with { Sources = [new(1, 0, 6, 8.4, 1, 0.1, true)] },
            right with { Sources = [new(1, 0, 6, 8.4, 0.1, 1, false, 5, 4)] }, right with { Loads = [new(new(2, 0, LoadKind.Ohm, 2.5), new(2, 0, LoadKind.Ohm, 3), true)] },
            right with { Loads = [new(new(2, 0, LoadKind.Amps, 2), new(2, 0, LoadKind.Amps, 1), true)] }, right with { Conductors = [new(1, 2, double.NaN, 0.5)] } },
            range => Assert.Throws<ArgumentException>(() => new CircuitLines(range)));
    }

    // A battery is full, then empty: a line that fails at one end is refused. A contact or a supply has one true number that nobody knows:
    // a line that fails at one side only depends on it.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Only_A_Fault_That_Happens_For_Certain_Refuses_A_Line(bool hasLoop)
    {
        // With a second minus wire, no order gives the side of each number, and the answer comes from all choices.
        ConductorRange[] minus = hasLoop ? [Exact(3, 0, 1e-6), Exact(3, 0, 1e-6)] : [Exact(3, 0, 0)];
        CircuitLines Machine(double lowVolts, double highVolts, bool isBattery, double contact) => new(
            new(4, [new(1, 2, 0, contact), .. minus], [new(1, 0, lowVolts, highVolts, 0, 0, isBattery)], [new(new Load(2, 3, LoadKind.Ohm, 2), true)]));
        Verdict Line(double lowVolts, double highVolts, bool isBattery, double contact, double needed, double accepted) => Machine(lowVolts, highVolts, isBattery, contact).Voltage(0, needed, accepted).Word;
        Assert.Equal(Verdict.Good, Line(5, 6, true, 0.2, 4.5, 6));
        Assert.Equal(Verdict.Depends, Line(5, 6, true, 0.3, 4.5, 6));
        Assert.Equal(Verdict.Refused, Line(4.4, 6, true, 0.2, 4.5, 6));
        Assert.Equal(Verdict.Depends, Line(4.4, 6, false, 0.2, 4.5, 6));
        Assert.Equal(Verdict.Refused, Line(5, 6, true, 0.2, 4.5, 5.5));
        Assert.Equal(Verdict.Depends, Line(5, 6, false, 0.2, 4.5, 5.5));
        Assert.Equal(Verdict.Refused, Line(5, 6, false, 0.2, 4.5, 4.9));
        // The blocked motor takes 4 A from the full battery and 2 A from the empty one. A supply gives one of the two, and nobody knows which one.
        Assert.Equal(Verdict.Refused, Machine(4, 8, true, 0).Current(0, 3).Word);
        Assert.Equal(Verdict.Depends, Machine(4, 8, false, 0).Current(0, 3).Word);
    }

    // The first motor leaves 5.45 V for the card and the second one 4.29 V. One motor that fails is sufficient.
    [Fact]
    public void Each_Single_Motor_Counts()
    {
        CircuitLines machine = new(new(3, [Exact(1, 2, 0.8)], [new(1, 0, 6, 6, 0, 0, true)],
            [new(new Load(2, 0, LoadKind.Amps, 0.001)), new(new Load(2, 0, LoadKind.Ohm, 8), true), new(new Load(2, 0, LoadKind.Ohm, 2), true)]));
        Assert.Equal(Verdict.Refused, machine.Voltage(0, 5, 7).Word);
        Assert.Equal(6 * 2 / 2.8 - 0.001 * 0.8 * 2 / 2.8, machine.Voltage(0, 5, 7).Alone!.Value.Volts!.Value, 1e-9);
    }

    // Load 0 and load 1 share a plus wire, and load 1 and load 2 share a minus wire. When load 0 stands still, load 1 takes more current, and the
    // voltage of load 2 falls. So its lowest voltage is not with all loads on.
    [Fact]
    public void A_Load_Can_Lift_The_Voltage_Of_Another_One()
    {
        Conductor[] wires = [new(1, 2, 1), new(3, 0, 1)];
        Load[] loads = [new(2, 0, LoadKind.Ohm, 1), new(2, 3, LoadKind.Ohm, 2), new(1, 3, LoadKind.Ohm, 4)];
        CircuitLines machine = new(new(4, [.. wires.Select(wire => Exact(wire.A, wire.B, wire.Ohm))], [new(1, 0, 6, 6, 0, 0, true)], [new(loads[0], true), new(loads[1]), new(loads[2])]));
        var without = CircuitSolver.Solve(new(4, wires, [new(1, 0, 6, 0)], loads[1..])).LoadVolts[1]!.Value;
        Assert.True(CircuitSolver.Solve(new(4, wires, [new(1, 0, 6, 0)], loads)).LoadVolts[2] > without + 0.1);
        Assert.Equal(without, machine.Voltage(2, 0, 7).Together.Volts!.Value, 1e-9);
    }

    // Each of these machines looks ordered, and one load sends its current the wrong way: a strong pack that lifts the shared minus, a motor that turns
    // too fast, and a load with exchanged pins. The answer must still be the lowest one of all choices.
    [Fact]
    public void A_Current_That_Goes_Backwards_Has_No_Order()
    {
        void Same(int load, CircuitRange range)
        {
            var lowest = double.MaxValue;
            for (var choice = 0; choice < 1 << range.Conductors.Count + range.Loads.Count; choice++)
            {
                bool Side(int bit) => (choice >> bit & 1) == 1;
                Load[] loads = [.. range.Loads.Index().OrderBy(one => one.Index != load).Where(one => one.Index == load || !one.Item.CanBlock || Side(range.Conductors.Count + one.Index)).Select(one => one.Item.Most)];
                var solution = CircuitSolver.Solve(new(range.Nets, [.. range.Conductors.Select((wire, i) => new Conductor(wire.A, wire.B, Side(i) ? wire.HighOhm : wire.LowOhm))],
                    [.. range.Sources.Select(source => new Source(source.Plus, source.Minus, source.LowVolts, source.LowOhm))], loads));
                lowest = Math.Min(lowest, solution.LoadVolts[0]!.Value);
            }
            Assert.Equal(lowest, new CircuitLines(range).Voltage(load, 0, 100).Together.Volts!.Value, 1e-9);
        }
        SourceRange Pack(int plus, double volts) => new(plus, 0, volts, volts, 0, 0, true);
        CircuitRange packs = new(4, [Exact(3, 0, 1)], [Pack(1, 3), Pack(2, 12)], [new(new Load(1, 3, LoadKind.Ohm, 1), true), new(new Load(2, 3, LoadKind.Ohm, 1))]);
        Same(1, packs);
        Assert.Equal(6, new CircuitLines(packs).Voltage(1, 6.5, 20).Together.Volts!.Value, 1e-9);
        ConductorRange[] wire = [new(1, 2, 0.1, 1)];
        Same(0, new(3, wire, [Pack(1, 6)], [new(new Load(2, 0, LoadKind.Ohm, 4)), new(new Load(2, 0, LoadKind.Ohm, 2, 12))]));
        Same(0, new(3, wire, [Pack(1, 6)], [new(new Load(0, 2, LoadKind.Ohm, 4)), new(new Load(2, 0, LoadKind.Ohm, 2))]));
        Same(0, new(3, wire, [Pack(1, 6)], [new(new Load(0, 2, LoadKind.Ohm, 4))]));
        // Beside a card of constant power of 12 W, with the 3 V motor still: V = 12 - V - 12 / V, so V is 3 + the root of 3.
        CircuitRange card = packs with { Loads = [.. packs.Loads, new(new Load(2, 3, LoadKind.Watts, 12))] };
        Assert.Equal(3 + Math.Sqrt(3), new CircuitLines(card).Voltage(1, 0, 20).Together.Volts!.Value, 1e-9);
        // A motor with exchanged pins that turns: (6 + 5) / 2.1 A. Two packs in a line give their two voltages.
        CurrentLine turned = new CircuitLines(new(3, [Exact(1, 2, 0.1)], [Pack(1, 6)], [new(new Load(0, 2, LoadKind.Ohm, 2, 5))])).Current(0, 4);
        Assert.Equal(11 / 2.1, turned.Together!.Value, 1e-9);
        Assert.Equal((Verdict.Refused, 5.5), (turned.Word, turned.Careful!.Value));
        Assert.Equal(11, new CircuitLines(new(4, [Exact(2, 3, 0)], [Pack(1, 6), new(2, 1, 5, 5, 0, 0, true)], [new(new Load(3, 0, LoadKind.Ohm, 1))])).Current(0, 4).Careful!.Value, 1e-9);
        Assert.Throws<ArgumentException>(() => new CircuitLines(new(2, [], [Pack(1, 6)], [new(new Load(1, 0, LoadKind.Ohm, 2, 9), new Load(1, 0, LoadKind.Ohm, 2), false)])));
    }

    // The card sends 0.5 A through the shared minus wire, and the motor of the other pack sends 0.2 to 3 A the other way. The current can be 0.
    [Fact]
    public void Two_Currents_That_Go_Against_Each_Other_Prove_No_Current()
    {
        CircuitLines two = new(new(4, [Exact(3, 0, 0.1)], [new(1, 0, 5, 5, 0, 0, true), new(2, 3, 7.4, 7.4, 0, 0, true)],
            [new(new Load(1, 3, LoadKind.Amps, 0.5)), new(new(2, 0, LoadKind.Amps, 0.2), new(2, 0, LoadKind.Amps, 3), true)]));
        // With the motor still, the wire has 0.5 A for certain.
        Assert.Equal([Verdict.Refused, Verdict.Depends], [two.Current(0, 0.4).Word, two.Current(0, 0.6).Word]);
        CircuitLines always = new(new(4, [Exact(3, 0, 0.1)], [new(1, 0, 5, 5, 0, 0, true), new(2, 3, 7.4, 7.4, 0, 0, true)],
            [new(new Load(1, 3, LoadKind.Amps, 0.5)), new(new(2, 0, LoadKind.Amps, 0.2), new(2, 0, LoadKind.Amps, 3), false)]));
        Assert.Equal(Verdict.Depends, always.Current(0, 0.2).Word);
    }

    // Two packs with no common minus. Each motor has a loop only when the other one is on, so a motor that stands still has no voltage.
    [Fact]
    public void A_Motor_That_Stands_Still_Brings_No_Way_Back()
    {
        CircuitLines packs = new(new(4, [], [new(1, 0, 6, 6, 0.1, 0.1, true), new(3, 2, 6, 6, 0.1, 0.1, true)], [new(new Load(1, 2, LoadKind.Ohm, 3), true), new(new Load(3, 0, LoadKind.Ohm, 3), true)]));
        Assert.Null(packs.Voltage(0, 1, 7).Highest.Volts);
        Assert.NotEqual(Verdict.Good, packs.Voltage(0, 1, 7).Word);
    }

    // A second card at the end of a bad contact can fall. This is no proof against the first card, whose own contact decides.
    [Fact]
    public void The_Fall_Of_Another_Load_Is_No_Proof()
    {
        CircuitLines cards = new(new(4, [new(1, 2, 0, 0.5), new(1, 3, 0, 4)], [new(1, 0, 6, 6, 0.1, 0.1, true)], [new(new Load(2, 0, LoadKind.Ohm, 5)), new(new Load(3, 0, LoadKind.Amps, 2))]));
        Assert.Equal(Verdict.Depends, cards.Voltage(0, 5.4, 7).Word);
        // The voltage is 6.3 V with a good contact, and the two loads fall with the bad one. A fall is no proof of too much voltage.
        CircuitLines contact = new(new(3, [new(1, 2, 0.1, 2.1)], [new(1, 0, 5.7, 6.6, 0, 0, true)], [new(new Load(2, 0, LoadKind.Amps, 1.42), true), new(new Load(2, 0, LoadKind.Amps, 1.94))]));
        Assert.Equal(Verdict.Depends, contact.Voltage(1, 0, 6.35).Word);
    }

    // A number that no value makes too bad is no question to the person.
    [Fact]
    public void A_Missing_Number_That_Changes_Nothing_Is_Good()
    {
        // In binary, 3 x 4.2 is a little more than 12.6. Equal is permitted.
        Assert.Equal((Verdict.Good, null), MissingNumber.Limit(_ => 12.6, 3 * 4.2));
        Assert.Equal((Verdict.Refused, null), MissingNumber.Limit(_ => null, 1));
        Assert.Equal((Verdict.Refused, null), MissingNumber.Limit(_ => 12.5, 12.6));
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

    // Two loads in series have a current together and none alone. Two joined sources have a current with no load. The careful sum does not see these
    // currents, so the conductor never gets "good".
    [Fact]
    public void A_Current_That_The_Careful_Sum_Does_Not_See_Is_Not_Good()
    {
        ConductorRange[] wires = [new(1, 2, 0.05, 0.05), new(3, 4, 0.05, 0.05)];
        CircuitLines series = new(new(5, wires, [new(1, 0, 6, 6, 0.1, 0.1, true)], [new(new Load(2, 3, LoadKind.Ohm, 1)), new(new Load(4, 0, LoadKind.Ohm, 1))]));
        Assert.Equal(6 / 2.2, series.Current(1, 1).Together!.Value, 1e-9);
        Assert.Equal([Verdict.NotVerified, Verdict.Refused], [series.Current(1, 3).Word, series.Current(1, 1).Word]);
        CircuitLines joined = new(new(3, [new(1, 2, 0.05, 0.05)], [new(1, 0, 6, 6, 0.1, 0.1, true), new(2, 0, 5, 5, 0.1, 0.1, true)], []));
        Assert.Equal(4, joined.Current(0, 1).Together!.Value, 1e-9);
        Assert.Equal([Verdict.NotVerified, Verdict.Refused], [joined.Current(0, 5).Word, joined.Current(0, 1).Word]);
        // A load with its two pins exchanged still has a current.
        Assert.Equal(6, new CircuitLines(new(3, [new(1, 2, 0.05, 0.05)], [new(1, 0, 6, 6, 0.1, 0.1, true)], [new(new Load(0, 2, LoadKind.Ohm, 1))])).Current(0, 1).Careful!.Value, 1e-9);
        // A motor that turns too fast sends its current back.
        CircuitLines pushed = new(new(3, [new(1, 2, 0.05, 0.05)], [new(1, 0, 6, 6, 0.1, 0.1, true)], [new(new Load(2, 0, LoadKind.Ohm, 1, 20))]));
        Assert.True(pushed.Current(0, 1).Careful >= pushed.Current(0, 1).Together);
    }

    // Ten servos on a battery, whose minus side also has a second way through the signal cable of a card. The loop gives too many choices to try, and
    // the careful limit gives the word of a machine with a margin.
    [Theory]
    [InlineData(4, Verdict.Good)]
    [InlineData(6.4, Verdict.NotVerified)]
    [InlineData(6.598, Verdict.Refused)]
    public void A_Large_Machine_With_A_Loop_Has_A_Word_When_It_Has_A_Margin(double needed, Verdict word)
    {
        List<ConductorRange> wires = [new(2, 0, 0, 0.02), new(3, 1, 0, 0.02), new(3, 1, 0.01, 0.05)];
        List<LoadRange> loads = [new(new Load(2, 3, LoadKind.Watts, 2))];
        for (var i = 0; i < 10; i++)
        {
            wires.AddRange([new(2, 4 + 2 * i, 0.01, 0.03), new(5 + 2 * i, 3, 0.01, 0.03)]);
            loads.Add(new(new Load(4 + 2 * i, 5 + 2 * i, LoadKind.Ohm, 12), true));
        }
        SourceRange pack = new(0, 1, 6.6, 8.4, 0.02, 0.04, true);
        CircuitLines machine = new(new(24, wires, [pack], loads));
        for (var i = 0; i < loads.Count; i++)
            Assert.Equal(word, machine.Voltage(i, needed, 8.4).Word);
        Assert.Equal(Verdict.Good, machine.Current(0, 8).Word);
        Assert.Equal(Verdict.NotVerified, new CircuitLines(new(24, wires, [pack, pack], loads)).Voltage(0, 4, 8.4).Word);
        // A load with its two pins on one side is outside of the careful limit.
        foreach (var pins in new[] { (4, 6), (5, 7) })
            Assert.Equal(Verdict.NotVerified, new CircuitLines(new(24, wires, [pack], [.. loads, new(new Load(pins.Item1, pins.Item2, LoadKind.Ohm, 12))])).Voltage(0, 4, 8.4).Word);
        Assert.Equal(8.4, machine.Voltage(1, 4, 8.3).Highest.Volts);
        Assert.NotEqual(Verdict.Good, machine.Voltage(1, 4, 8.3).Word);
        // The solved voltage with the worst sides is above the limit.
        Circuit worst = new(24, [.. wires.Select(wire => new Conductor(wire.A, wire.B, wire.HighOhm))], [new(0, 1, 6.6, 0.04)], [.. loads.Select(load => load.Most)]);
        Assert.True(CircuitSolver.Solve(worst).LoadVolts[1] > machine.Voltage(1, 4, 8.4).Together.Volts);
    }

    // The 24 networks of ELE-16. Its answers come from a search of all choices.
    [Fact]
    public void The_Lowest_And_The_Highest_Voltage_Of_ELE_16_Are_Found()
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
            // Each other load is on or idle, as a motor. The checked load is always on.
            var loads = items.Select(item => new LoadRange(item.TryGetProperty("amps", out var amps)
                ? new(Net(item, "plus"), Net(item, "minus"), LoadKind.Amps, amps.GetDouble())
                : new(Net(item, "plus"), Net(item, "minus"), LoadKind.Ohm, Number(item, "blockedOhm")),
                item.GetProperty("id").GetString() != network.GetProperty("checked").GetString())).ToArray();
            var load = Array.FindIndex(items, item => item.GetProperty("id").GetString() == network.GetProperty("checked").GetString());
            var line = new CircuitLines(new(nets.Count, wires, sources, loads)).Voltage(load, 0, 30);
            Assert.Equal(network.GetProperty("lowest").GetProperty("volts").GetDouble(), line.Together.Volts!.Value, 1e-9);
            Assert.Equal(network.GetProperty("highest").GetProperty("volts").GetDouble(), line.Highest.Volts!.Value, 1e-9);
        }
    }

    // Small random machines, with each choice of the sides of their numbers: this gives the truth. "Good" never stands beside a choice that fails, and
    // "refused" stands only where one motor, or none, and one end of the batteries fail with each other choice. Two of three machines have a battery
    // and pairs of wires, as usual. The others have loops, two sources with one minus or two, and supplies.
    [Fact]
    public void No_Word_Disagrees_With_All_Choices_Of_A_Small_Machine()
    {
        var random = new Random(53);
        double Between(double low, double high) => low + random.NextDouble() * (high - low);
        var words = new Dictionary<Verdict, int> { [Verdict.Good] = 0, [Verdict.Refused] = 0, [Verdict.Depends] = 0, [Verdict.NotVerified] = 0 };
        for (var turn = 0; turn < 250; turn++)
        {
            var isUsual = turn % 3 != 0;
            ConductorRange Wire(int a, int b) => Between(0, 0.2) is var low && random.Next(2) == 0 ? new(a, b, low, low + Between(0, 0.3)) : random.Next(3) == 0 ? new(a, b, 0, low) : new(a, b, low, low);
            LoadRange Load(int plus, int minus)
            {
                var kind = (LoadKind)random.Next(3);
                Load most = new(plus, minus, kind, kind == LoadKind.Ohm ? Between(1.5, 9) : kind == LoadKind.Amps ? Between(0.1, 3) : Between(0.3, 12));
                return new(random.Next(3) > 0 ? most : most with { Amount = most.Amount * (kind == LoadKind.Ohm ? 1.25 : 0.7) }, most, random.Next(2) == 0);
            }
            SourceRange Source(int plus, int minus) => Between(6, 8.5) is var high && random.Next(4) == 0 ? new(plus, minus, high, high, 0.1, 0.1, true)
                : new(plus, minus, Between(4, 6), high, 0.05, random.Next(2) == 0 ? 0.05 : 0.2, random.Next(3) > 0);

            // Net 0 is a minus. In a usual machine each odd net is a plus, and the net after it is its minus.
            List<int> side = [0, 1];
            List<ConductorRange> wires = [];
            SourceRange[] sources = [Source(1, 0)];
            if (isUsual)
                for (var point = random.Next(1, 3); point > 0; point--)
                {
                    var from = random.Next(side.Count / 2) * 2;
                    wires.AddRange([Wire(from, side.Count), Wire(from + 1, side.Count + 1)]);
                    side.AddRange([0, 1]);
                }
            else
            {
                if (random.Next(2) == 0)
                {
                    var hasOwnMinus = random.Next(2) == 0;
                    sources = [.. sources, Source(2, hasOwnMinus ? 3 : 0)];
                    side = hasOwnMinus ? [0, 1, 2, 0] : [0, 1, 2];
                }
                for (var i = random.Next(1, 4); i > 0; i--)
                {
                    var from = random.Next(side.Count);
                    wires.Add(Wire(from, side.Count));
                    side.Add(side[from]);
                }
                if (sources is [_, { Minus: 3 }])
                    wires.Add(Wire(3, side.FindLastIndex(one => one == 0) is var last and not 3 ? last : 0));
                if (random.Next(2) == 0 && (random.Next(side.Count), random.Next(side.Count)) is var (a, b) && a != b && side[a] == side[b])
                    wires.Add(Wire(a, b));
            }
            int Any(int of) => side.Index().Where(net => net.Item == of).OrderBy(_ => random.Next()).First().Index;
            LoadRange[] loads = [.. Enumerable.Range(0, random.Next(1, 4)).Select(_ => isUsual && Any(0) is var minus ? Load(minus + 1, minus) : Load(Any(random.Next(1, sources.Length + 1)), Any(0)))];
            var choices = 1 << (wires.Count(wire => wire.LowOhm < wire.HighOhm) + sources.Sum(source => (source.LowVolts < source.HighVolts ? 1 : 0) + (source.LowOhm < source.HighOhm ? 1 : 0))
                + loads.Sum(load => (load.CanBlock ? 1 : 0) + (load.Least != load.Most ? 1 : 0)));
            if (choices > 256)
                continue;

            // One row for each choice: the state (which motors are blocked, which batteries are full), the voltage of each load and the current of each wire.
            List<((int Blocked, int Full) State, double?[] Volts, double?[] Amps)> rows = [];
            for (var choice = 0; choice < choices; choice++)
            {
                var rest = choice;
                bool Side(bool isOpen) => isOpen && (rest & 1) == 1 | (rest >>= 1) < 0;
                var (blocked, full) = (0, 0);
                List<int> on = [];
                List<Load> now = [];
                foreach (var (i, load) in loads.Index())
                {
                    var (takes, isMost) = (!load.CanBlock || Side(true), Side(load.Least != load.Most) || load.Least == load.Most);
                    if (!takes)
                        continue;
                    blocked |= load.CanBlock ? 1 << i : 0;
                    on.Add(i);
                    now.Add(isMost ? load.Most : load.Least);
                }
                Conductor[] ohms = [.. wires.Select(wire => new Conductor(wire.A, wire.B, Side(wire.LowOhm < wire.HighOhm) ? wire.HighOhm : wire.LowOhm))];
                Source[] ends = [.. sources.Select((source, i) =>
                {
                    var isFull = Side(source.LowVolts < source.HighVolts);
                    full |= isFull && source.IsBattery ? 1 << i : 0;
                    return new Source(source.Plus, source.Minus, isFull ? source.HighVolts : source.LowVolts, Side(source.LowOhm < source.HighOhm) ? source.HighOhm : source.LowOhm);
                })];
                var solution = CircuitSolver.Solve(new(side.Count, ohms, ends, now));
                // A motor that stands still gets the voltage of its pins. All nets hold together, because each source has the net 0 at its minus side.
                rows.Add(((blocked, full), [.. loads.Select((load, i) => on.IndexOf(i) is >= 0 and var at ? solution.LoadVolts[at] : solution.Volts[load.Most.Plus] - solution.Volts[load.Most.Minus])], [.. solution.ConductorAmps]));
            }

            CircuitLines lines = new(new(side.Count, wires, sources, loads));
            // A load that falls in one choice takes the others of its island with it, and its own word already says it.
            var stands = loads.Index().All(load => lines.Voltage(load.Index, 1e-3, 100).Word == Verdict.Good);
            bool Fails(Func<(int Blocked, int Full), bool> state, Func<double?[], double?[], bool> row)
                => rows.Where(one => state(one.State)).GroupBy(one => one.State).Any(group => group.All(one => row(one.Volts, one.Amps)));
            void Judge(Verdict word, bool isGood, bool isRefused, string line)
            {
                words[word]++;
                Assert.True(word != Verdict.Good || isGood, $"machine {turn}, {line}: good, and a choice fails");
                Assert.True(word != Verdict.Refused || isRefused || !stands, $"machine {turn}, {line}: refused, and no state fails with each choice");
            }
            bool IsAlone(int blocked) => (blocked & blocked - 1) == 0;
            foreach (var (i, load) in loads.Index())
                for (var trial = 0; trial < 3; trial++)
                {
                    var bit = load.CanBlock ? 1 << i : 0;
                    var seen = rows.Where(one => (one.State.Blocked & bit) == bit).Select(one => one.Volts[i]).ToArray();
                    var needed = trial == 0 ? (seen.Min() ?? 3) - 0.01 : trial == 1 ? (seen[random.Next(seen.Length)] ?? 3) + Between(-0.3, 0.3) : 0;
                    var accepted = trial == 2 ? (rows.Max(one => one.Volts[i]) ?? 8) + Between(-1, 0.3) : 20;
                    Judge(lines.Voltage(i, needed, accepted).Word,
                        seen.All(volts => volts >= needed - 1e-8 || volts is null && !stands) && rows.All(one => bit != 0 && (one.State.Blocked & bit) != 0 || one.Volts[i] is null || one.Volts[i] <= accepted + 1e-8),
                        Fails(state => IsAlone(state.Blocked) && (state.Blocked & bit) == bit, (volts, _) => volts[i] is null || volts[i] < needed + 1e-8)
                        || Fails(state => IsAlone(state.Blocked) && (state.Blocked & bit) == 0, (volts, _) => volts[i] > accepted - 1e-8), $"load {i}, {needed} to {accepted} V");
                }
            for (var i = 0; i < wires.Count; i++)
                for (var trial = 0; trial < 2; trial++)
                {
                    var most = rows.Max(one => one.Amps[i] is { } amps ? Math.Abs(amps) : 0);
                    var limit = trial == 0 ? most - 0.01 : Math.Abs(rows[random.Next(rows.Count)].Amps[i] ?? 1) + Between(-0.2, 0.2);
                    Judge(lines.Current(i, limit).Word, most <= limit + 1e-7, Fails(state => IsAlone(state.Blocked), (_, amps) => amps[i] is null || Math.Abs(amps[i]!.Value) > limit - 1e-7), $"wire {i}, {limit} A");
                }
        }
        Assert.All(words, one => Assert.True(one.Value > 20, $"{one.Key}: {one.Value}"));
    }
}
