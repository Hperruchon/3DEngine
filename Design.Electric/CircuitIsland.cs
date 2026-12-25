namespace Design.Electric;

// The nets that hold together around one or more sources, and their voltages. One unknown for each group of nets that conductors and
// sources of 0 ohm join: inside a group, the differences are known.
internal sealed class CircuitIsland
{
    private const int MostTurns = 60;

    // The loop stops when no load moves by more than this part of the first voltage. Each turn squares the error, so the answer is much nearer.
    private const double SettledPart = 1e-10;

    // At the largest possible power, a load takes away the whole stiffness of its line, and the smallest error decides if it holds. An
    // answer needs at least this part of the stiffness that the circuit has with no load of constant power.
    private const double LeastStiffness = 1e-6;

    // The pivot of a group that no resistance holds is 0, less the rounding.
    private const double Rounding = 1e-12;

    private readonly Circuit circuit;
    private readonly int[] nets;
    private readonly int[] wires;
    private readonly int[] sources;
    private readonly int[] loads;

    // The voltage of a net is the voltage of its group plus its step. The group of the first minus pin has the number "unknowns" and 0 V.
    private readonly int[] group;
    private readonly double[] step;
    private readonly int unknowns;

    // Only a source and a motor that turns give energy, so no load gets more than the sum of their voltages.
    private readonly double highest;

    // The matrix after its elimination and the voltages, for a second question on the same circuit.
    private double[,] solved = new double[0, 0];
    private double[] solvedVolts = [];

    // False: conductors and sources of 0 ohm ask for two different voltages at one place, so the current has no limit.
    private readonly bool possible = true;

    public CircuitIsland(Circuit circuit, int name, int[] islands, bool[] inLoop)
    {
        this.circuit = circuit;
        nets = [.. Enumerable.Range(0, circuit.Nets).Where(net => islands[net] == name)];
        wires = [.. Enumerable.Range(0, circuit.Conductors.Count).Where(i => islands[circuit.Conductors[i].A] == name)];
        sources = [.. Enumerable.Range(0, circuit.Sources.Count).Where(i => islands[circuit.Sources[i].Plus] == name)];
        loads = [.. Enumerable.Range(0, circuit.Loads.Count).Where(i => inLoop[i] && islands[circuit.Loads[i].Plus] == name)];
        highest = sources.Sum(i => circuit.Sources[i].Volts) + loads.Sum(i => circuit.Loads[i].BackVolts);
        group = [.. Enumerable.Range(0, circuit.Nets)];
        step = new double[circuit.Nets];
        foreach (var i in wires)
            if (circuit.Conductors[i] is { Ohm: 0 } wire)
                possible &= Join(wire.A, wire.B, 0);
        foreach (var i in sources)
            if (circuit.Sources[i] is { Ohm: 0 } source)
                possible &= Join(source.Plus, source.Minus, source.Volts);

        var zero = circuit.Sources[sources[0]].Minus;
        var (known, shift) = (group[zero], step[zero]);
        var order = FromTheNearest(known);
        unknowns = order.Count - 1;
        var numbers = new int[circuit.Nets];
        for (var i = 0; i < order.Count; i++)
            numbers[order[i]] = unknowns - i;
        foreach (var net in nets)
        {
            if (group[net] == known)
                step[net] -= shift;
            group[net] = numbers[group[net]];
        }
    }

    // Writes the numbers of its nets, conductors and sources when it gives Solved, and nothing in the other states.
    public CircuitState Solve(double?[] volts, double?[] wireAmps, double?[] sourceAmps)
    {
        if (!possible)
            return CircuitState.Collapse;
        var matrix = new double[unknowns, unknowns];
        var right = new double[unknowns];
        foreach (var i in wires)
            if (circuit.Conductors[i] is { Ohm: > 0 } wire)
                Add(matrix, right, wire.A, wire.B, 1 / wire.Ohm, 0);
        foreach (var i in sources)
            if (circuit.Sources[i] is { Ohm: > 0 } source)
                Add(matrix, right, source.Plus, source.Minus, 1 / source.Ohm, -source.Volts / source.Ohm);
        foreach (var load in loads.Select(i => circuit.Loads[i]))
            if (load.Kind != LoadKind.Watts)
                Add(matrix, right, load.Plus, load.Minus, load.Kind == LoadKind.Ohm ? 1 / load.Amount : 0, load.Kind == LoadKind.Ohm ? -load.BackVolts / load.Amount : load.Amount);
        var stiffness = Eliminate((double[,])matrix.Clone(), (double[])right.Clone(), i => Rounding * matrix[i, i]);
        if (stiffness is null)
            return CircuitState.Collapse;

        var powers = loads.Select(i => circuit.Loads[i]).Where(load => load is { Kind: LoadKind.Watts, Amount: > 0 }).ToArray();
        var last = Enumerable.Repeat(highest, powers.Length).ToArray();
        for (var turn = 0; turn < MostTurns; turn++)
        {
            // The current P/V as a straight line at the last voltage.
            var (now, side) = ((double[,])matrix.Clone(), (double[])right.Clone());
            for (var i = 0; i < powers.Length; i++)
                Add(now, side, powers[i].Plus, powers[i].Minus, -powers[i].Amount / (last[i] * last[i]), 2 * powers[i].Amount / last[i]);
            if (Eliminate(now, side, i => LeastStiffness * stiffness[i]) is null)
                return CircuitState.Collapse;
            var groups = GroupVolts(now, side);
            double Of(Load load) => groups[group[load.Plus]] + step[load.Plus] - groups[group[load.Minus]] - step[load.Minus];
            if (powers.Any(load => !(Of(load) > 0)))
                return CircuitState.Collapse;
            var settled = true;
            for (var i = 0; i < powers.Length; i++)
            {
                settled &= Math.Abs(Of(powers[i]) - last[i]) <= SettledPart * highest;
                last[i] = Of(powers[i]);
            }
            if (!settled)
                continue;
            // A card cannot draw its current with no voltage, or with its two pins exchanged.
            if (loads.Select(i => circuit.Loads[i]).Any(load => load is { Kind: LoadKind.Amps, Amount: > 0 } && !(Of(load) > 0)))
                return CircuitState.Collapse;
            (solved, solvedVolts) = (now, new double[circuit.Nets]);
            foreach (var net in nets)
                volts[net] = solvedVolts[net] = groups[group[net]] + step[net];
            WriteAmps(solvedVolts, wireAmps, sourceAmps, new double[circuit.Nets], 1, load => load.Kind switch
            {
                LoadKind.Ohm => (Of(load) - load.BackVolts) / load.Amount,
                LoadKind.Amps => load.Amount,
                _ => load.Amount > 0 ? load.Amount / Of(load) : 0,
            });
            return CircuitState.Solved;
        }
        return CircuitState.NotSettled;
    }

    // How each voltage and each current changes when 1 A more goes from the plus net to the minus net of the load: the same matrix, with the
    // sources at 0. Use it after Solve gave Solved.
    public CircuitChange Change(Load place)
    {
        var right = new double[unknowns + 1];
        right[group[place.Plus]] -= 1;
        right[group[place.Minus]] += 1;
        for (var i = 0; i < unknowns; i++)
            if (right[i] != 0)
                for (var row = i + 1; row < unknowns; row++)
                    right[row] -= solved[i, row] / solved[i, i] * right[i];
        var groups = GroupVolts(solved, right[..unknowns]);
        CircuitChange change = new(new double[circuit.Nets], new double?[circuit.Conductors.Count], new double?[circuit.Sources.Count]);
        foreach (var net in nets)
            change.Volts[net] = groups[group[net]];
        var leaving = new double[circuit.Nets];
        leaving[place.Plus] += 1;
        leaving[place.Minus] -= 1;
        WriteAmps(change.Volts, change.ConductorAmps, change.SourceAmps, leaving, 0, load =>
        {
            var (moves, was) = (change.Volts[load.Plus] - change.Volts[load.Minus], solvedVolts[load.Plus] - solvedVolts[load.Minus]);
            return load.Kind switch { LoadKind.Ohm => moves / load.Amount, LoadKind.Amps => 0, _ => load.Amount > 0 ? -load.Amount / (was * was) * moves : 0 };
        });
        return change;
    }

    // The groups in the order of their distance from 0 V. The elimination goes from the farthest one: a machine is a tree with few loops, and
    // the end of a branch has one neighbour, so the matrix gets almost no new number.
    private List<int> FromTheNearest(int known)
    {
        var next = new List<int>[circuit.Nets];
        foreach (var (a, b) in wires.Select(i => (circuit.Conductors[i].A, circuit.Conductors[i].B))
            .Concat(sources.Select(i => (circuit.Sources[i].Plus, circuit.Sources[i].Minus))).Concat(loads.Select(i => (circuit.Loads[i].Plus, circuit.Loads[i].Minus))))
        {
            (next[group[a]] ??= []).Add(group[b]);
            (next[group[b]] ??= []).Add(group[a]);
        }
        List<int> order = [known];
        var seen = new bool[circuit.Nets];
        seen[known] = true;
        for (var i = 0; i < order.Count; i++)
            foreach (var other in next[order[i]] ?? [])
                if (!seen[other])
                {
                    seen[other] = true;
                    order.Add(other);
                }
        return order;
    }

    // The voltage of a becomes the voltage of b plus volts. False: the circuit already gives another number.
    private bool Join(int a, int b, double volts)
    {
        var shift = step[b] + volts - step[a];
        var (left, kept) = (group[a], group[b]);
        if (left == kept)
            return Math.Abs(shift) <= CircuitChecks.EqualPart * highest;
        for (var net = 0; net < group.Length; net++)
            if (group[net] == left)
            {
                group[net] = kept;
                step[net] += shift;
            }
        return true;
    }

    // An element whose current from a to b is siemens * (voltage of a - voltage of b) + amps. The sum of the currents that leave a group is 0.
    private void Add(double[,] matrix, double[] right, int a, int b, double siemens, double amps)
    {
        var (one, two) = (group[a], group[b]);
        if (one == two)
            return;
        amps += siemens * (step[a] - step[b]);
        if (one < unknowns)
        {
            matrix[one, one] += siemens;
            right[one] -= amps;
        }
        if (two < unknowns)
        {
            matrix[two, two] += siemens;
            right[two] += amps;
        }
        if (one < unknowns && two < unknowns)
        {
            matrix[one, two] -= siemens;
            matrix[two, one] -= siemens;
        }
    }

    // The elimination in the order of the nets. The matrix is symmetric, so no exchange of rows is necessary, and it has a stable voltage
    // only when each pivot is above 0. Gives the pivots, or null when one is not above its least value.
    private static double[]? Eliminate(double[,] matrix, double[] right, Func<int, double> least)
    {
        var size = right.Length;
        var pivots = new double[size];
        for (var i = 0; i < size; i++)
        {
            pivots[i] = matrix[i, i];
            if (!(pivots[i] > 0 && pivots[i] > least(i)))
                return null;
            for (var row = i + 1; row < size; row++)
            {
                // Only the upper half: the lower one is equal.
                var part = matrix[i, row] / pivots[i];
                if (part == 0)
                    continue;
                for (var column = row; column < size; column++)
                    matrix[row, column] -= part * matrix[i, column];
                right[row] -= part * right[i];
            }
        }
        return pivots;
    }

    // From the last group to the first one. The last number of the result is the known group.
    private static double[] GroupVolts(double[,] matrix, double[] right)
    {
        var volts = new double[right.Length + 1];
        for (var i = right.Length - 1; i >= 0; i--)
        {
            var sum = right[i];
            for (var column = i + 1; column < right.Length; column++)
                sum -= matrix[i, column] * volts[column];
            volts[i] = sum / matrix[i, i];
        }
        return volts;
    }

    // "Leaving" is what leaves each net through the elements whose current is known. The part of the sources is 1, or 0 for a change.
    private void WriteAmps(double[] volts, double?[] wireAmps, double?[] sourceAmps, double[] leaving, double part, Func<Load, double> ampsOf)
    {
        double Flow(int from, int to, double amps)
        {
            leaving[from] += amps;
            leaving[to] -= amps;
            return amps;
        }
        foreach (var load in loads.Select(i => circuit.Loads[i]))
            Flow(load.Plus, load.Minus, ampsOf(load));
        foreach (var i in wires)
            if (circuit.Conductors[i] is { Ohm: > 0 } wire)
                wireAmps[i] = Flow(wire.A, wire.B, (volts[wire.A] - volts[wire.B]) / wire.Ohm);
        foreach (var i in sources)
            if (circuit.Sources[i] is { Ohm: > 0 } source)
                sourceAmps[i] = Flow(source.Minus, source.Plus, (part * source.Volts - volts[source.Plus] + volts[source.Minus]) / source.Ohm);

        // An element of 0 ohm takes what its net still needs, when it is the last one of this net. A loop of such elements stays with no number.
        var open = wires.Where(i => circuit.Conductors[i].Ohm == 0).Select(i => (From: circuit.Conductors[i].A, To: circuit.Conductors[i].B, Amps: wireAmps, At: i))
            .Concat(sources.Where(i => circuit.Sources[i].Ohm == 0).Select(i => (From: circuit.Sources[i].Minus, To: circuit.Sources[i].Plus, Amps: sourceAmps, At: i)))
            .Where(element => element.From != element.To).ToList();
        bool IsLast(int net) => open.Count(element => element.From == net || element.To == net) == 1;
        while (open.FindIndex(element => IsLast(element.From) || IsLast(element.To)) is >= 0 and var next)
        {
            var (from, to, amps, at) = open[next];
            amps[at] = Flow(from, to, IsLast(from) ? -leaving[from] : leaving[to]);
            open.RemoveAt(next);
        }
    }
}
