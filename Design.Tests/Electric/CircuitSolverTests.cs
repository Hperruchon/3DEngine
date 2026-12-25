using System.Text.Json;
using Design.Electric;
using Design.Tests.Governance;
using Design.Values;

namespace Design.Tests.Electric;

// The solver against the cases ELE-01 to ELE-05, ELE-08, ELE-10 and ELE-17. Another agent wrote the answers before the code (row S5.0).
public class CircuitSolverTests
{
    [Theory]
    [InlineData("ELE-01")]
    [InlineData("ELE-02")]
    [InlineData("ELE-03")]
    [InlineData("ELE-04")]
    [InlineData("ELE-05")]
    [InlineData("ELE-08")]
    [InlineData("ELE-10")]
    [InlineData("ELE-17")]
    public void Each_Answer_Of_The_Case_Holds_And_Each_Planted_Error_Fails(string name)
    {
        var file = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Electric", "Cases", name + ".json")).RootElement;
        // The number under the root is a step of the formula by hand. The solver has no such number.
        var answers = file.GetProperty("answers").EnumerateArray().Where(answer => answer.GetProperty("name").GetString() != "number under the root").ToDictionary(answer => answer.GetProperty("name").GetString()!);
        var results = Results(name);
        Assert.Equal(answers.Keys.Order(), results.Keys.Order());
        Assert.All(results, result => Assert.True(Passes(answers[result.Key], result.Value), $"{result.Key}: {result.Value}"));

        // A planted error is the result of a program with this error. It must not pass.
        foreach (var planted in file.GetProperty("plantedErrors").EnumerateArray())
        {
            object wrong = planted.TryGetProperty("value", out var value) ? value.GetDouble() : Word(planted.GetProperty("verdict"));
            Assert.False(Passes(answers[planted.GetProperty("name").GetString()!], wrong), planted.GetProperty("error").GetString());
        }
    }

    private static Verdict Word(JsonElement word) => Enum.Parse<Verdict>(word.GetString()!, ignoreCase: true);

    private static bool Passes(JsonElement answer, object result) => result switch
    {
        double number => Math.Abs(number - answer.GetProperty("value").GetDouble()) <= answer.GetProperty("tolerance").GetDouble(),
        Verdict word => answer.TryGetProperty("notVerdict", out var not) ? word != Word(not) : word == Word(answer.GetProperty("verdict")),
        _ => false,
    };

    // A battery between net 0 (minus) and net 1 (plus), one wire on each side, and the load between net 3 (minus) and net 2 (plus).
    private static Circuit Line(double volts, double battery, double plusWire, double minusWire, params Load[] loads)
        => new(4, [new(1, 2, plusWire), new(3, 0, minusWire)], [new(1, 0, volts, battery)], loads);

    private static double At(Circuit circuit) => CircuitSolver.Solve(circuit).LoadVolts[0]!.Value;

    private static Dictionary<string, object> Results(string name)
    {
        Load Of(LoadKind kind, double amount) => new(2, 3, kind, amount);
        Verdict Accepts(Circuit circuit, double lowest, double highest)
        {
            var solution = CircuitSolver.Solve(circuit);
            return CircuitChecks.Voltage(solution.Loads[0], solution.LoadVolts[0], lowest, highest);
        }
        switch (name)
        {
            case "ELE-01":
                return new() { ["voltage at the load"] = At(Line(3.7, 0.1, 0, 0, Of(LoadKind.Amps, 2))) };
            case "ELE-02":
                double Lost(double celsius) => 7.4 - At(Line(7.4, 0, Wire.Ohm(0.05315, 0.5, celsius), Wire.Ohm(0.05315, 0.5, celsius), Of(LoadKind.Amps, 2)));
                return new() { ["resistance of both wires at 20 C"] = Lost(20) / 2, ["voltage lost at 20 C"] = Lost(20), ["voltage lost at 60 C"] = Lost(60) };
            case "ELE-03":
                var motors = Line(5, 0, 0.05296 / 2, 0.05296 / 2, [.. Enumerable.Repeat(Of(LoadKind.Ohm, 3.4014), 12)]);
                var amps = CircuitSolver.Solve(motors).SourceAmps[0]!.Value;
                // The careful sum: each motor at the full voltage, so with no wire.
                var most = CircuitSolver.Solve(Line(5, 0, 0, 0, [.. motors.Loads])).SourceAmps[0]!.Value;
                var careful = At(Line(5, 0, 0.05296 / 2, 0.05296 / 2, Of(LoadKind.Amps, most)));
                return new()
                {
                    ["current of the source"] = amps, ["voltage at the motors"] = At(motors), ["heat in the wires"] = (5 - At(motors)) * amps,
                    ["careful sum of the currents"] = most, ["loss in the wires with the careful sum"] = 5 - careful, ["voltage at the motors with the careful sum"] = careful,
                };
            case "ELE-04":
                return new()
                {
                    ["voltage at the load, 10 W"] = At(Line(7.4, 0, 0.5, 0, Of(LoadKind.Watts, 10))), ["voltage at the load, 27 W"] = At(Line(7.4, 0, 0.5, 0, Of(LoadKind.Watts, 27))),
                    ["largest possible power"] = LargestPower(7.4, 0.5), ["word at 27.38 W"] = Accepts(Line(7.4, 0, 0.5, 0, Of(LoadKind.Watts, 27.38)), 0, 7.4),
                };
            case "ELE-05":
                return new() { ["word of the line"] = Accepts(Line(7.4, 0, 0.5, 0, Of(LoadKind.Watts, 30)), 0, 7.4) };
            case "ELE-08":
                return new() { ["word of the circuit"] = Accepts(new(4, [new(1, 2, 0)], [new(1, 0, 7.4, 0)], [Of(LoadKind.Ohm, 2.96)]), 0, 7.4) };
            case "ELE-10":
                return new()
                {
                    ["word at 3 * 4.2 V"] = Accepts(Line(3 * 4.2, 0, 0, 0, Of(LoadKind.Ohm, 1)), 0, 12.6), ["word at 12.6000000063 V"] = Accepts(Line(12.6000000063, 0, 0, 0, Of(LoadKind.Ohm, 1)), 0, 12.6),
                    ["word at 12.6000000252 V"] = Accepts(Line(12.6000000252, 0, 0, 0, Of(LoadKind.Ohm, 1)), 0, 12.6),
                };
            default:
                Circuit Two(double volts) => new(2, [], [new(1, 0, 5.1, 0.1), new(1, 0, volts, 0.1)], []);
                return new()
                {
                    ["current from source 1 into source 2, first variant"] = CircuitSolver.Solve(Two(5)).SourceAmps[0]!.Value, ["word, first variant"] = Verdicts.Worst(CircuitChecks.PlusNets(Two(5))),
                    ["current from source 1 into source 2, second variant"] = CircuitSolver.Solve(Two(4)).SourceAmps[0]!.Value, ["word, second variant"] = Verdicts.Worst(CircuitChecks.PlusNets(Two(4))),
                };
        }
    }

    // The largest power that still has a voltage, by halving.
    private static double LargestPower(double volts, double ohm)
    {
        var (holds, falls) = (0.0, 1000.0);
        for (var i = 0; i < 60; i++)
        {
            var middle = (holds + falls) / 2;
            if (CircuitSolver.Solve(Line(volts, 0, ohm, 0, new Load(2, 3, LoadKind.Watts, middle))).Loads[0] == CircuitState.Solved)
                holds = middle;
            else
                falls = middle;
        }
        return holds;
    }

    // Four servos on one pair of wires, and nobody connected their common minus. They are in a loop with each other, but not with the battery.
    [Fact]
    public void A_Load_With_No_Way_Back_To_A_Source_Has_No_Current()
    {
        Circuit servos = new(4, [new(1, 2, 0.1)], [new(1, 0, 6, 0.125)], [.. Enumerable.Repeat(new Load(2, 3, LoadKind.Ohm, 2.96), 4)]);
        Assert.All(CircuitSolver.Solve(servos).Loads, state => Assert.Equal(CircuitState.NoReturn, state));
        // The plus wire is absent, and the minus wire is there.
        Circuit noPlus = servos with { Conductors = [new(3, 0, 0.1)] };
        Assert.All(CircuitSolver.Solve(noPlus).Loads, state => Assert.Equal(CircuitState.NoSource, state));
        // A load between the plus of one battery and the minus of another one, with no common minus.
        Circuit twoPacks = new(4, [], [new(1, 0, 6, 0.1), new(3, 2, 6, 0.1)], [new(1, 2, LoadKind.Amps, 1), new(3, 2, LoadKind.Amps, 1)]);
        Assert.Equal([CircuitState.NoReturn, CircuitState.Solved], CircuitSolver.Solve(twoPacks).Loads);
        Assert.Equal([null, 5.9], CircuitSolver.Solve(twoPacks).LoadVolts);
    }

    // The words that no case gives: a voltage below the lowest one, a loop that did not settle, a card with its pins exchanged, and two sources
    // that a wire joins.
    [Fact]
    public void Each_State_And_Each_Side_Has_Its_Word()
    {
        Assert.Equal(Verdict.Good, CircuitChecks.Voltage(CircuitState.Solved, 4, 4, 6));
        Assert.Equal(Verdict.Refused, CircuitChecks.Voltage(CircuitState.Solved, 3.9, 4, 6));
        Assert.Equal(Verdict.NotVerified, CircuitChecks.Voltage(CircuitState.NotSettled, null, 4, 6));
        Assert.Equal(CircuitState.Collapse, CircuitSolver.Solve(new(2, [], [new(1, 0, 6, 0.1)], [new(0, 1, LoadKind.Amps, 1)])).Loads[0]);
        Circuit joined = new(3, [new(1, 2, 0.1)], [new(1, 0, 5, 0.1), new(2, 0, 5, 0.1)], []);
        Assert.Equal([Verdict.Refused, Verdict.Refused], CircuitChecks.PlusNets(joined));
        Assert.Equal([Verdict.Good, Verdict.Good], CircuitChecks.PlusNets(joined with { Conductors = [] }));
        Assert.Throws<ArgumentException>(() => CircuitSolver.Solve(joined with { Conductors = [new(1, 3, 0.1)] }));
        Assert.Throws<ArgumentException>(() => CircuitSolver.Solve(joined with { Conductors = [new(1, 2, -0.1)] }));
        Assert.Throws<ArgumentException>(() => CircuitSolver.Solve(joined with { Loads = [new(1, 0, LoadKind.Ohm, 0)] }));
        Assert.Throws<ArgumentException>(() => CircuitSolver.Solve(joined with { Sources = [new(1, 0, double.NaN, 0)] }));
    }

    // Found by the review: the loop of a good circuit must settle when a contact has 1E-5 ohm.
    [Fact]
    public void A_Very_Small_Resistance_Does_Not_Stop_The_Loop()
    {
        Circuit circuit = new(5, [new(1, 2, 1e-6), new(2, 3, 0.05), new(4, 0, 1.4e-5)], [new(1, 0, 7.4, 0.1)],
            [new(2, 4, LoadKind.Watts, 3), new(3, 4, LoadKind.Watts, 5), new(3, 0, LoadKind.Ohm, 3)]);
        Assert.All(CircuitSolver.Solve(circuit).Loads, state => Assert.Equal(CircuitState.Solved, state));
    }

    // The card on the pack of 0.1 V gets its voltage from the current of the other load, which comes back through the same wire. At the first turn
    // of the loop this current is too small, and the card has -0.1 V. The answer is 0.3 V.
    [Fact]
    public void A_Voltage_Below_0_Before_The_Loop_Settles_Is_No_Fault()
    {
        Circuit circuit = new(5, [new(3, 0, 1.2), new(2, 4, 1.5)], [new(1, 0, 0.1, 0), new(2, 3, 10, 0)], [new(1, 3, LoadKind.Amps, 1.85), new(4, 0, LoadKind.Watts, 13.7)]);
        var solution = CircuitSolver.Solve(circuit);
        Assert.Equal([CircuitState.Solved, CircuitState.Solved], solution.Loads);
        // By hand: V*V - 12.22*V + 2.7*13.7 = 0 for the other load, then 0.1 - 1.2*(1.85 - 13.7/V).
        var volts = (12.22 + Math.Sqrt(12.22 * 12.22 - 4 * 2.7 * 13.7)) / 2;
        Assert.Equal(volts, solution.LoadVolts[1]!.Value, 1e-9);
        Assert.Equal(0.1 - 1.2 * (1.85 - 13.7 / volts), solution.LoadVolts[0]!.Value, 1e-9);
    }

    // At the largest power, only the rounding decides if the loop settles. So the answer must not depend on it, for each line.
    [Fact]
    public void The_Largest_Power_Of_A_Line_Has_No_Answer()
    {
        for (var i = 1; i <= 200; i++)
        {
            var (volts, ohm) = (3 + i * 0.1, 0.05 + i * 0.013);
            var most = Line(volts, 0, ohm, 0, new Load(2, 3, LoadKind.Watts, volts * volts / (4 * ohm)));
            Assert.Equal(CircuitState.Collapse, CircuitSolver.Solve(most).Loads[0]);
        }
    }

    // What has no resistance: a fuse and a contact in line, two wires side by side, and a short circuit.
    [Fact]
    public void Conductors_Of_0_Ohm_Get_Their_Current_When_It_Is_Known()
    {
        var inLine = CircuitSolver.Solve(new(4, [new(1, 2, 0), new(3, 2, 0)], [new(1, 0, 6, 0)], [new(3, 0, LoadKind.Amps, 2)]));
        Assert.Equal([2, -2], inLine.ConductorAmps);
        Assert.Equal([2], inLine.SourceAmps);
        var sideBySide = CircuitSolver.Solve(new(3, [new(1, 2, 0), new(1, 2, 0)], [new(1, 0, 6, 0)], [new(2, 0, LoadKind.Amps, 2)]));
        Assert.Equal([null, null], sideBySide.ConductorAmps);
        Assert.Equal([2], sideBySide.SourceAmps);
        Assert.Equal([6], sideBySide.LoadVolts);
        var shortCircuit = CircuitSolver.Solve(new(2, [new(1, 0, 0)], [new(1, 0, 6, 0)], [new(1, 0, LoadKind.Ohm, 3)]));
        Assert.Equal([CircuitState.Collapse], shortCircuit.Loads);
        Assert.Equal([null, null], shortCircuit.Volts);
        Assert.Equal([CircuitState.Collapse], shortCircuit.Sources);
        // A second pack that is not joined to the short circuit keeps its own state.
        Assert.Equal([CircuitState.Collapse, CircuitState.Solved], CircuitSolver.Solve(new(4, [new(1, 0, 0)], [new(1, 0, 6, 0), new(3, 2, 6, 0)], [])).Sources);
    }

    // Each solved circuit keeps its currents: what goes to a net leaves it. A load of constant power takes P/V. And with a little more
    // power, each voltage of a circuit with one source falls: the solution is the one that a real circuit has, not the low one.
    [Fact]
    public void Random_Circuits_Keep_Their_Currents()
    {
        var random = new Random(5);
        var solved = 0;
        for (var turn = 0; turn < 300; turn++)
        {
            var nets = random.Next(4, 12);
            double Ohm() => 0.01 + random.NextDouble() * 0.3;
            var conductors = Enumerable.Range(2, nets - 2).Select(net => new Conductor(random.Next(net), net, Ohm()))
                .Concat(Enumerable.Range(0, random.Next(4)).Select(_ => new Conductor(random.Next(nets), random.Next(nets), Ohm()))).ToArray();
            var side = Enumerable.Range(0, nets).ToArray();
            foreach (var wire in conductors.Take(nets - 2))
                side[wire.B] = side[wire.A];
            conductors = [.. conductors.Where(wire => side[wire.A] == side[wire.B])];
            var loads = Enumerable.Range(0, random.Next(1, 5)).Select(_ => new Load(random.Next(nets), random.Next(nets), (LoadKind)random.Next(3), 0.5 + random.NextDouble() * 4))
                .Where(load => side[load.Plus] == 1 && side[load.Minus] == 0).ToArray();
            Circuit circuit = new(nets, conductors, [new(1, 0, 7.4, 0.14)], loads);
            var solution = CircuitSolver.Solve(circuit);
            if (loads.Length == 0 || solution.Loads.Any(state => state != CircuitState.Solved))
                continue;
            solved++;
            var leaving = new double[nets];
            void Flow(int from, int to, double amps) => (leaving[from], leaving[to]) = (leaving[from] + amps, leaving[to] - amps);
            for (var i = 0; i < conductors.Length; i++)
                Flow(conductors[i].A, conductors[i].B, solution.ConductorAmps[i]!.Value);
            Flow(0, 1, solution.SourceAmps[0]!.Value);
            foreach (var (i, load) in loads.Index())
            {
                var volts = solution.LoadVolts[i]!.Value;
                Flow(load.Plus, load.Minus, load.Kind switch { LoadKind.Ohm => volts / load.Amount, LoadKind.Amps => load.Amount, _ => load.Amount / volts });
            }
            Assert.All(leaving, rest => Assert.Equal(0, rest, 1e-9));

            var more = CircuitSolver.Solve(circuit with { Loads = [.. loads.Select(load => load.Kind == LoadKind.Watts ? load with { Amount = load.Amount * 1.0001 } : load)] });
            foreach (var (i, _) in loads.Index().Where(one => one.Item.Kind == LoadKind.Watts && more.LoadVolts[one.Index] is not null))
                Assert.True(more.LoadVolts[i] < solution.LoadVolts[i]);
        }
        Assert.InRange(solved, 100, 300);
    }
}
