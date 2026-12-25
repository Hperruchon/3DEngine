using System.Numerics;

namespace Design.Electric;

// Which conductors and sources the current of each load uses. An element is a conductor, or a source after the last conductor.
//
// An island is "ordered" when three things are true. Its conductors and sources have no loop. Each one is used in one direction only. For two of
// them, the loads of one hold the loads of the other, or they have no load in common. The plus wire and the minus wire of a branch are then
// one branch of a tree, and each load is between its branch and the root. While no current goes backwards, each number has one direction:
// - more resistance or less voltage on the way of a load lowers its voltage, and raises the voltage of each load beside this way;
// - more current of a load lowers the voltage of each load that shares a part of its way, and changes no other one.
internal sealed class CircuitPaths
{
    private readonly int[] islands;
    private readonly BigInteger[] forward;
    private readonly BigInteger[] backward;
    private readonly HashSet<int> withLoop = [];
    private readonly HashSet<int> withoutOrder = [];

    // Fed: the loads that can have a current, with all loads in the circuit.
    public CircuitPaths(Circuit circuit, bool[] fed)
    {
        (int A, int B)[] elements = [.. circuit.Conductors.Select(wire => (wire.A, wire.B)), .. circuit.Sources.Select(source => (source.Minus, source.Plus))];
        islands = CircuitGraph.Groups(circuit.Nets, elements.Concat(circuit.Loads.Where((_, i) => fed[i]).Select(load => (load.Plus, load.Minus))));
        (forward, backward) = (new BigInteger[elements.Length], new BigInteger[elements.Length]);
        var at = Enumerable.Range(0, circuit.Nets).Select(_ => new List<int>()).ToArray();
        for (var i = 0; i < elements.Length; i++)
        {
            at[elements[i].A].Add(i);
            at[elements[i].B].Add(i);
        }

        // A tree over the elements: the element that leads to each net, and the number of steps from its root.
        var (through, steps) = (Enumerable.Repeat(-1, circuit.Nets).ToArray(), Enumerable.Repeat(-1, circuit.Nets).ToArray());
        int Other(int element, int net) => elements[element].A == net ? elements[element].B : elements[element].A;
        foreach (var root in Enumerable.Range(0, circuit.Nets))
        {
            if (steps[root] >= 0)
                continue;
            steps[root] = 0;
            Queue<int> next = new([root]);
            while (next.TryDequeue(out var net))
                foreach (var element in at[net].Where(element => element != through[net]))
                {
                    var other = Other(element, net);
                    if (steps[other] >= 0)
                    {
                        withLoop.Add(islands[net]);
                        continue;
                    }
                    (through[other], steps[other]) = (element, steps[net] + 1);
                    next.Enqueue(other);
                }
        }

        for (var i = 0; i < circuit.Loads.Count; i++)
        {
            if (!fed[i])
                continue;
            // The current goes from the minus pin of the load through the circuit to its plus pin. The two pins climb until they meet.
            var (load, from, to) = (circuit.Loads[i], circuit.Loads[i].Minus, circuit.Loads[i].Plus);
            var sources = 0;
            while (from != to)
            {
                var climbs = steps[from] >= steps[to];
                var element = climbs ? through[from] : through[to];
                if (element < 0)
                    break;
                var start = climbs ? from : Other(element, to);
                var isForward = elements[element].A == start;
                (isForward ? forward : backward)[element] |= BigInteger.One << i;
                if (element >= circuit.Conductors.Count)
                    sources += isForward ? 1 : 1 << 16;
                (from, to) = climbs ? (Other(element, from), to) : (from, Other(element, to));
            }
            if (from != to || sources is 0 or >= 1 << 16 || load.BackVolts > 0)
                withoutOrder.Add(islands[load.Plus]);
        }
        foreach (var island in Enumerable.Range(0, elements.Length).GroupBy(i => islands[elements[i].A]))
        {
            var users = island.Select(i => forward[i] | backward[i]).Distinct().ToArray();
            if (island.Any(i => !forward[i].IsZero && !backward[i].IsZero) || users.Any(a => users.Any(b => (a & b) is { IsZero: false } both && both != a && both != b)))
                withoutOrder.Add(island.Key);
        }
        IslandOfElement = [.. elements.Select(element => islands[element.A])];
        IslandOfLoad = [.. circuit.Loads.Select(load => islands[load.Plus])];
    }

    public int[] IslandOfElement { get; }

    public int[] IslandOfLoad { get; }

    public bool IsOrdered(int island) => !withLoop.Contains(island) && !withoutOrder.Contains(island);

    public bool Uses(int load, int element) => !((forward[element] | backward[element]) >> load).IsEven;

    // If the loads send their current from the first net of the element to the second one.
    public bool IsForward(int element) => backward[element].IsZero;

    // If one of the two elements has all loads of the other one, so that they are on one way.
    public bool OnOneWay(int a, int b) => !((forward[a] | backward[a]) & (forward[b] | backward[b])).IsZero;

    // Elements with one key act as one element: the same loads use them in the same directions, so only their sum counts. In a loop, each element
    // is alone. Null: no load uses it, so it has no current.
    public (BigInteger, BigInteger, int)? Key(int element)
        => withLoop.Contains(IslandOfElement[element]) ? (0, 0, element)
            : (forward[element] | backward[element]).IsZero ? null
            : forward[element] >= backward[element] ? (forward[element], backward[element], -1) : (backward[element], forward[element], -1);
}
