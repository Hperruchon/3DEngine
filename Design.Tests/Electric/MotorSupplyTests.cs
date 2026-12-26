using System.Buffers.Binary;
using System.Security.Cryptography;
using Design.Electric;
using Design.Values;

namespace Design.Tests.Electric;

// Motors that move together, against the cases ELE-41 to ELE-44, ELE-46 and ELE-50 (row S6.5, TASK-0826).
public class MotorSupplyTests
{
    private const double Awg20 = 0.032415, Awg22 = 0.05315, Degree = Math.PI / 180;

    private static readonly MotorRow At7 = new(7.4, 2.5, 1.9123, 0.15, 312.5 * Degree), At6 = new(6, 2, 1.618, 0.13, 252.1 * Degree);
    private static readonly MotorRow[] SmallServo = [new(3.7, 1.11, 0.42, 0, 76 * 6 * Degree), new(5, 1.47, 0.52, 0, 103 * 6 * Degree), new(6, 1.74, 0.60, 0, 123 * 6 * Degree)];

    // A quarter turn of a point from level to vertical: one third speeds up, one third is steady, one third slows down. Each corner has the acceleration of just before and of just after.
    private static List<(double Time, double Torque, double Speed)> Motion(double total, double mass, double radius, int parts = 60)
    {
        var (third, acceleration) = (total / 3, 4.5 * 90 * Degree / (total * total));
        List<(double, double, double)> all = [];
        for (var part = 0; part < 3; part++)
        {
            for (var i = 0; i <= parts; i++)
            {
                var (time, inside) = (third * (part + (double)i / parts), third * i / parts);
                var angle = part switch
                {
                    0 => acceleration * inside * inside / 2,
                    1 => acceleration * third * third / 2 + acceleration * third * inside,
                    _ => 90 * Degree - acceleration * (third - inside) * (third - inside) / 2,
                };
                var (speed, change) = part switch { 0 => (acceleration * inside, acceleration), 1 => (acceleration * third, 0), _ => (acceleration * (third - inside), -acceleration) };
                all.Add((time, mass * 9.81 * radius * Math.Cos(angle) + mass * radius * radius * change, speed));
            }
        }

        return all;
    }

    private static List<(double Time, double Torque, double Speed)> Lift(double total, int parts = 60) => Motion(total, 0.2, 0.15, parts);

    // The battery, the main point with a card, and four servos. A net is the place of its name in the order of the names, and turn moves each list of the circuit.
    private static Circuit Machine(double volts, double ohm, double plus, double minus, double watts, double first, double next, bool chain, int turn = 0)
    {
        List<Conductor> wires = [new(1, 2, plus), new(3, 0, minus)];
        List<Load> loads = [.. Enumerable.Range(0, 4).Select(i => new Load(4 + 2 * i, 5 + 2 * i, LoadKind.Amps, 0)), new(2, 3, LoadKind.Watts, watts)];
        for (var i = 0; i < 4; i++)
        {
            var (from, side) = (chain && i > 0 ? 2 + 2 * i : 2, chain && i > 0 ? next : first);
            wires.AddRange([new(from, 4 + 2 * i, side), new(5 + 2 * i, from + 1, side)]);
        }

        return new(12, [.. wires.Skip(turn), .. wires.Take(turn)], [new(1, 0, volts, ohm)], [.. loads.Skip(turn), .. loads.Take(turn)]);
    }

    private static Circuit MachineB(double volts, double ohm, bool chain, int turn = 0)
        => Machine(volts, ohm, 0.15 * Awg20 + 0.040, 0.15 * Awg20 + 0.010, 0.625, 0.3 * Awg22 + 0.020, 0.2 * Awg22 + 0.020, chain, turn);

    private static Circuit MachineA(double volts, int turn = 0) => Machine(volts, 0, 0.5 * Awg20 + 0.050, 0.5 * Awg20 + 0.020, 0.5, 0.3 * Awg22 + 0.020, 0, false, turn);

    // The four motors do the same thing. The answer is the instant of the lowest margin of the last one.
    private static (double Time, MotorVoltage Last) Lowest(Circuit circuit, MotorRows rows, List<(double Time, double Torque, double Speed)> motion, double freePart = 0, int turn = 0)
    {
        var supply = MotorSupply.Of(circuit, [.. Enumerable.Range(0, 4).Select(i => (i + circuit.Loads.Count - turn) % circuit.Loads.Count)])!;
        return motion.Select(at => (at.Time, supply.At([.. Enumerable.Repeat<TurningMotor?>(new(rows, at.Torque, at.Speed, freePart), 4)])!.Motors[3])).MinBy(one => one.Item2.Margin);
    }

    private static MotorRows Rows(string kind, params MotorRow[] rows)
        => MotorRows.Of(rows.Select(row => kind == "weak" ? row.Weak() : kind == "strong" ? row.Strong() : row), rows[0].FreeAmps > 0)!;

    // The files write a number with a point.
    private static string Text(FormattableString text) => FormattableString.Invariant(text);

    // The words of a program that knows the two motors of a sheet at a voltage.
    private static Verdict Word(bool isKnown, double weak, double strong) => !isKnown || weak < 0 && strong >= 0 ? Verdict.Depends : weak >= 0 ? Verdict.Good : Verdict.Refused;

    [Fact]
    public void Case_41_One_Servo_Lifts_200_G()
    {
        var motion = Lift(1, 3000);
        double Volts(double torque, double speed) => At7.SupplyAmps(torque, speed, 7.4);
        CurrentPart[] Cycle(Func<double, double, double> amps) => [.. motion.Zip(motion.Skip(1), (one, two) => new CurrentPart(two.Time - one.Time, (amps(one.Torque, one.Speed) + amps(two.Torque, two.Speed)) / 2)).Where(part => part.Seconds > 1e-9)];
        var (high, low) = (Cycle((torque, _) => At7.AmpsFor(torque)), Cycle(Volts));
        ElectricCase.Check("ELE-41", new()
        {
            ["largest torque"] = motion.Max(at => at.Torque),
            ["high current, peak"] = motion.Max(at => At7.AmpsFor(at.Torque)), ["low current, peak"] = motion.Max(at => Volts(at.Torque, at.Speed)),
            ["high current, mean"] = CurrentCycle.Mean(high), ["low current, mean"] = CurrentCycle.Mean(low),
            ["high current, root mean square"] = CurrentCycle.RootMeanSquare(high), ["low current, root mean square"] = CurrentCycle.RootMeanSquare(low),
        });
    }

    [Fact]
    public void Case_42_The_Voltage_That_The_Motion_Needs()
    {
        static double Need(double total, MotorRow row) => Lift(total).Max(at => row.VoltsFor(at.Torque, at.Speed));
        Dictionary<string, object> found = [];
        foreach (var total in new[] { 1, 0.8, 0.7, 0.6, 0.5 })
        {
            found[Text($"largest need in {total} s, line of the 7.4 V row")] = Need(total, At7);
            found[Text($"largest need in {total} s, line of the 6 V row")] = Need(total, At6);
        }

        foreach (var total in new[] { 0.6, 0.5 })
        {
            found[Text($"largest need in {total} s, weak motor, line of the 7.4 V row")] = Need(total, At7.Weak());
            found[Text($"largest need in {total} s, strong motor, line of the 7.4 V row")] = Need(total, At7.Strong());
            found[Text($"{total} s at 7.4 V, motor of the sheet with no spread")] = Word(true, 7.4 - Need(total, At7), 7.4 - Need(total, At7));
            found[Text($"{total} s at 7.4 V, with the spread")] = Word(true, 7.4 - Need(total, At7.Weak()), 7.4 - Need(total, At7.Strong()));
        }

        double Margin(string kind) => 6 - Need(0.6, Rows(kind, At6, At7).At(6, 0));
        found["0.6 s at 6.0 V, sheet with the two rows, with the spread"] = Word(Rows("", At6, At7).Knows(6), Margin("weak"), Margin("strong"));
        ElectricCase.Check("ELE-42", found);
    }

    // The margins of the case 43, with the name of each one.
    private static Dictionary<string, object> MachineBInMotion(int turn = 0)
    {
        Dictionary<string, object> found = [];
        foreach (var (pack, volts, ohm, total, kind) in new[]
        {
            ("6.0 V pack", 6, 0.125, 1, ""), ("6.0 V pack", 6, 0.125, 0.9, ""), ("6.0 V pack", 6, 0.125, 0.8, ""), ("6.0 V pack", 6, 0.125, 0.7, ""), ("pack of 5.0 V and 0.25 ohm", 5, 0.25, 1, ""),
            ("6.0 V pack", 6, 0.125, 0.9, "weak"), ("6.0 V pack", 6, 0.125, 0.9, "strong"), ("6.0 V pack", 6, 0.125, 0.7, "weak"), ("6.0 V pack", 6, 0.125, 0.7, "strong"),
        })
        {
            foreach (var chain in new[] { false, true })
            {
                foreach (var (line, rows) in new[] { ("7.4 V", new[] { At7 }), ("6 V", new[] { At7, At6 }) })
                {
                    found[Text($"margin at the last servo: {pack}, {total} s, {(kind == "" ? "" : kind + " motors, ")}{(chain ? "chain" : "one pair of wires for each")}, line of the {line} row")]
                        = Lowest(MachineB(volts, ohm, chain, turn), Rows(kind, rows), Lift(total), turn: turn).Last.Margin;
                }
            }
        }

        return found;
    }

    [Fact]
    public void Case_43_Four_Servos_Move_Together()
    {
        var found = MachineBInMotion();
        var last = Lowest(MachineB(6, 0.125, false), Rows("weak", At6, At7), Lift(1)).Last;
        found["word of the line \"mouvement\", with each of the two sheets"] = Word(last.IsKnown, last.Margin, last.Margin);
        ElectricCase.Check("ELE-43", found);
    }

    [Fact]
    public void Case_44_The_Fault_Is_At_A_Corner()
    {
        var (one, two) = (Rows("", At7), Rows("", At6, At7));
        var (time, last) = Lowest(MachineB(6, 0.125, true), one, Lift(0.8));
        var largest = Lift(0.8).MaxBy(at => At7.AmpsFor(at.Torque));
        ElectricCase.Check("ELE-44", new()
        {
            ["instant of the lowest margin"] = time, ["lowest margin"] = last.Margin, ["instant of the largest current"] = largest.Time, ["largest current of a servo"] = At7.AmpsFor(largest.Torque),
            ["margin at the largest current"] = Lowest(MachineB(6, 0.125, true), one, [largest]).Last.Margin,
            ["the two rows, 0.8 s: lowest margin"] = Lowest(MachineB(6, 0.125, true), two, Lift(0.8)).Last.Margin,
            ["the two rows, 0.7 s: lowest margin"] = Lowest(MachineB(6, 0.125, true), two, Lift(0.7)).Last.Margin,
        });
    }

    private static Dictionary<string, object> MachineAInMotion(int turn = 0)
    {
        Dictionary<string, object> found = [];
        foreach (var total in new[] { 0.5, 0.25, 0.2 })
        {
            double Margin(string kind, double freePart) => Lowest(MachineA(4.75, turn), Rows(kind, SmallServo), Motion(total, 0.05, 0.06), freePart, turn).Last.Margin;
            var (none, limit, strong) = (Margin("weak", 0), Margin("weak", 1), Margin("strong", 1));
            (found[Text($"{total} s, weak motors, no free current: margin")], found[Text($"{total} s, weak motors, free current at its limit: margin")], found[Text($"{total} s, strong motors: margin")]) = (none, limit, strong);
            // The sign of the margin is the same for each free current, so one of them gives the word.
            Assert.Equal(none < 0, limit < 0);
            found[Text($"{total} s")] = Word(true, limit, strong);
        }

        return found;
    }

    [Fact]
    public void Case_50_Machine_A_With_No_Free_Current_In_Its_Sheet()
    {
        var found = MachineAInMotion();
        var (blocked, row) = (3.7 / 1.11 / 1.1, SmallServo[1]);
        double Blocked(double metres) => CircuitSolver.Solve(MachineA(4.75) is var circuit ? circuit with
        {
            Conductors = [.. circuit.Conductors.Take(2), .. circuit.Conductors.Skip(2).Select(wire => wire with { Ohm = metres * Awg22 + 0.020 })],
            Loads = [.. circuit.Loads.Select(load => load.Kind == LoadKind.Amps ? load with { Kind = LoadKind.Ohm, Amount = blocked } : load)],
        } : null!).LoadVolts[0]!.Value;
        found["all blocked, blocked current 10 % higher: voltage at each servo"] = Blocked(0.3);
        found["largest current of a plug"] = 5.25 / blocked;
        found["longest branch on each side, the four branches equal"] = MissingNumber.Limit(metres => Blocked(metres), 3.7).Limit!.Value;
        found["limit of the free current at 5 V, motor of the sheet"] = row.FreeAmpsLimit;
        found["limit of the free current at 5 V, weak motor"] = row.Weak().FreeAmpsLimit;
        found["limit of the free current at 5 V, strong motor"] = row.Strong().FreeAmpsLimit;
        found["all blocked: voltage"] = CircuitChecks.Voltage(CircuitState.Solved, Blocked(0.3), 3.7, 6);
        found["all blocked: plug"] = CircuitChecks.AtMost(5.25 / blocked, 3) ? Verdict.Good : Verdict.Refused;
        ElectricCase.Check("ELE-50", found);
    }

    // The bits of each number, in the order of the answers of the four files. Each system runs this test in the continuous integration.
    [Fact]
    public void Case_46_The_Same_Bits_In_Each_Order_Of_Input_And_On_Each_System()
    {
        static string Hash(int turn)
        {
            var numbers = new[] { CircuitLinesTests.Results("ELE-12", turn), CircuitLinesTests.Results("ELE-13", turn), MachineBInMotion(turn), MachineAInMotion(turn) }.SelectMany(file => file.Values).OfType<double>().ToList();
            var bytes = new byte[8 * numbers.Count];
            foreach (var (i, number) in numbers.Index())
                BinaryPrimitives.WriteDoubleLittleEndian(bytes.AsSpan(8 * i), number);
            return Convert.ToHexString(SHA256.HashData(bytes))[..32];
        }

        Assert.All(new[] { 1, 3 }, turn => Assert.Equal(Hash(0), Hash(turn)));
        Assert.Equal("93060C858306842585E576ADEFF9F181", Hash(0));
    }

    // The claim of the word: the weak motors with their whole currents are the worst choice, and the strong one alone is the best one. Random choices between them, with drivers that take
    // only what the motion needs, must not say something else. A motor that brakes has its own worst choice: a motor with less friction.
    [Fact]
    public void No_Choice_Between_The_Two_Motors_Is_Worse_Or_Better()
    {
        // The review of S6.5: this servo cannot hold 0.5 N.m at 4 V when it has no friction, and its free current is not in its sheet.
        var small = MotorEnds.Of([.. SmallServo.Select(row => (row.Weak(), row.Strong()))], false)!;
        Assert.True(small.Weak.At(4, 1).VoltsFor(-0.5, 1) < 4 && small.Need(4, -0.5, 1) > 4);

        // The review of S6.10: a motor that stands still has its friction as a help, and a free current that is not in the sheet can be highest between two rows.
        Assert.InRange(MotorEnds.Of([(new(12, 10, 1, 0.5, 5), new(12, 10, 1, 0.5, 5))], true)!.LeastAmps(12, 12, 0.5, 0), 0, 1.8063);
        Assert.InRange(MotorRows.Of([new(1, 1, 0.25, 0, 2), new(4, 1, 0.5, 0, 4)], false)!.MostAmps(1, 4, 0, 1) * 1.01, 0.333, 0.36);

        // A motor between the two sends current back, when the weak one and the strong one do not. At the voltage of a full battery, a sheet with a flat torque can fail alone.
        Assert.True(small.CanGiveBack(4.904, 0.156, 0.156, 2.8));
        Assert.False(MotorEnds.Of([(At7.Weak(), At7.Strong())], true)!.CanGiveBack(7.4, 1, 1, 0.1));
        MotorRow[] flat = [new(5, 2, 1, 0, 5), new(6, 2.2, 1.05, 0, 6.5)];
        var ends6 = MotorEnds.Of([.. flat.Select(row => (row.Weak(), row.Strong()))], false)!;
        Assert.True(ends6.Need(5, -1.6, 4.4) < 5 && ends6.Need(6, -1.6, 4.4) > 6);

        var random = new Random(65);
        double Between(double low, double high) => low + random.NextDouble() * (high - low);
        var (goods, braking, refused) = (0, 0, 0);
        for (var round = 0; round < 400; round++)
        {
            var (volts, chain, total) = (Between(5, 8), round % 2 == 0, Between(0.3, 1.2));
            var circuit = MachineB(volts, 0.125, chain);
            // One half of the motions lowers a heavy load, so the motors brake.
            var isDown = round % 4 >= 2;
            var at = Motion(total, isDown ? Between(0.2, 1.2) : 0.2, 0.15, 4)[random.Next(15)];
            at.Torque *= isDown ? -1 : 1;
            var free = round % 3 == 0;
            MotorRow[] sheet = free ? [At6 with { FreeAmps = 0 }, At7 with { FreeAmps = 0 }] : [At6, At7];
            var supply = MotorSupply.Of(circuit, [0, 1, 2, 3])!;
            var ends = MotorEnds.Of([.. sheet.Select(row => (row.Weak(), row.Strong()))], !free)!;
            var worst = supply.At([.. Enumerable.Repeat<TurningMotor?>(new(ends.Weak, at.Torque, at.Speed, 1), 4)]);
            var best = at.Torque * at.Speed < 0 ? null : supply.At([null, null, null, new(ends.Strong, at.Torque, at.Speed)]);

            // Four real motors. Each driver takes its power, and the voltages come down to the highest solution.
            var rows = Enumerable.Range(0, 4).Select(_ => (Part: random.NextDouble(), Free: random.NextDouble())).ToArray();
            MotorRow Real(int motor, double now)
            {
                double Side(double weak, double strong) => weak + rows[motor].Part * (strong - weak);
                MotorRow[] own = [.. sheet.Select(row => row with { StallAmps = row.StallAmps * Side(1.1, 0.9), StallTorque = row.StallTorque * Side(0.9, 1.1), FreeSpeed = row.FreeSpeed * Side(0.9, 1.1) })];
                return MotorRows.Of(own, sheet[0].FreeAmps > 0)!.At(now, rows[motor].Free);
            }

            double[] here = [volts, volts, volts, volts];
            IReadOnlyList<double?> wires = [];
            for (var turn = 0; turn < 40 && here.All(one => one > 1); turn++)
            {
                double[] amps = [.. here.Select((now, motor) => Real(motor, now).SupplyAmps(at.Torque, at.Speed, now))];
                var solved = CircuitSolver.Solve(circuit with { Loads = [.. circuit.Loads.Select((load, i) => i < 4 ? load with { Amount = amps[i] } : load)] });
                (here, wires) = ([.. solved.LoadVolts.Take(4).Select(one => one ?? 0)], solved.ConductorAmps);
            }

            var works = here.Select((now, motor) => now > 1 && now >= Real(motor, now).VoltsFor(at.Torque, at.Speed)).ToArray();

            // Each wire of a machine that follows its order has a current between the two that the fuses, the heat and the battery use (ADR-0411).
            if (worst is not null && works.All(one => one))
            {
                var most = supply.ConductorAmps(worst, [.. worst.Motors.Select(motor => ends.Weak.MostAmps(motor.Volts, volts, at.Torque, 1))]);
                var least = supply.ConductorAmps(supply.At(new TurningMotor?[4])!, [.. worst.Motors.Select(motor => at.Torque * at.Speed < 0 ? 0 : ends.LeastAmps(motor.Volts, volts, at.Torque, at.Speed))]);
                Assert.All(wires, (amps, i) => Assert.InRange(Math.Abs(amps!.Value), least[i] / 1.01, most[i] * 1.01));
            }

            if (worst is not null && worst.Motors.All(motor => motor.Volts >= ends.Need(motor.Volts, at.Torque, at.Speed)))
            {
                (goods, braking) = (goods + 1, braking + (at.Torque * at.Speed < 0 ? 1 : 0));
                Assert.All(works, Assert.True);
            }

            if (best is { } alone && alone.Motors[3].Margin < 0)
            {
                refused++;
                Assert.False(works[3]);
            }
        }

        Assert.True(goods > 40 && braking > 20 && refused > 20, $"{goods} good, {braking} of them brake, {refused} refused");
    }
}
