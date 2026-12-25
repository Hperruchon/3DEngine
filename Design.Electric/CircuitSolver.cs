namespace Design.Electric;

// The voltages and the currents of a circuit (docs/design/sheets/electronique.md, section 4.3). A load of constant power becomes a straight
// line at its last voltage. The loop starts above each voltage that is possible, so it goes down to the highest solution: the one that a
// real circuit has.
public static class CircuitSolver
{
    public static CircuitSolution Solve(Circuit circuit) => Solve(circuit, null).Solution;

    // The solution, and how it changes when 1 A more goes from the plus net to the minus net of one load. The change is null when this load is
    // not solved.
    internal static (CircuitSolution Solution, CircuitChange? Change) Solve(Circuit circuit, int? load)
    {
        Check(circuit);
        var inLoop = CircuitGraph.InALoopWithASource(circuit).Loads;
        var wires = circuit.Conductors.Select(wire => (wire.A, wire.B));
        var joined = CircuitGraph.Groups(circuit.Nets, wires);
        var plusNets = circuit.Sources.Select(source => joined[source.Plus]).ToHashSet();
        var states = circuit.Loads.Select((load, i) => inLoop[i] ? CircuitState.Solved
            : plusNets.Contains(joined[load.Plus]) ? CircuitState.NoReturn : CircuitState.NoSource).ToArray();

        // A load with no loop carries no current, so it joins no island.
        var islands = CircuitGraph.Groups(circuit.Nets, wires
            .Concat(circuit.Sources.Select(source => (source.Plus, source.Minus)))
            .Concat(circuit.Loads.Where((_, i) => inLoop[i]).Select(load => (load.Plus, load.Minus))));
        var (volts, wireAmps, sourceAmps) = (new double?[circuit.Nets], new double?[circuit.Conductors.Count], new double?[circuit.Sources.Count]);
        var sources = new CircuitState[circuit.Sources.Count];
        CircuitChange? change = null;
        foreach (var island in circuit.Sources.Select(source => islands[source.Plus]).Distinct())
        {
            var part = new CircuitIsland(circuit, island, islands, inLoop);
            var state = part.Solve(volts, wireAmps, sourceAmps);
            if (state == CircuitState.Solved && load is { } one && inLoop[one] && islands[circuit.Loads[one].Plus] == island)
                change = part.Change(circuit.Loads[one]);
            for (var i = 0; i < states.Length; i++)
                if (inLoop[i] && islands[circuit.Loads[i].Plus] == island)
                    states[i] = state;
            for (var i = 0; i < sources.Length; i++)
                if (islands[circuit.Sources[i].Plus] == island)
                    sources[i] = state;
        }
        double?[] loadVolts = [.. circuit.Loads.Select((one, i) => states[i] == CircuitState.Solved ? volts[one.Plus] - volts[one.Minus] : null)];
        return (new(volts, states, loadVolts, sources, wireAmps, sourceAmps), change);
    }

    // A number that is not possible is an error of the caller, not a fault of the circuit.
    private static void Check(Circuit circuit)
    {
        bool Net(int net) => net >= 0 && net < circuit.Nets;
        bool Number(double number) => double.IsFinite(number) && number >= 0;
        if (!circuit.Conductors.All(wire => Net(wire.A) && Net(wire.B) && Number(wire.Ohm))
            || !circuit.Sources.All(source => Net(source.Plus) && Net(source.Minus) && Number(source.Volts) && Number(source.Ohm))
            || !circuit.Loads.All(load => Net(load.Plus) && Net(load.Minus) && Number(load.Amount) && Number(load.BackVolts) && (load.Kind != LoadKind.Ohm || load.Amount > 0)))
            throw new ArgumentException("An element names a net that does not exist, or its number is negative, not finite, or a load of 0 ohm.");
    }
}

// How the voltage of each net and the current of each element change. Null: a loop of 0 ohm shares the current.
internal sealed record CircuitChange(double[] Volts, double?[] ConductorAmps, double?[] SourceAmps);
