namespace Design.Electric;

// What is joined to what in a circuit, with no number.
internal static class CircuitGraph
{
    // The nets that the pairs join. The name of a group is its lowest net.
    public static int[] Groups(int nets, IEnumerable<(int A, int B)> pairs)
    {
        var parent = Enumerable.Range(0, nets).ToArray();
        int Root(int net)
        {
            while (parent[net] != net)
                net = parent[net] = parent[parent[net]];
            return net;
        }
        foreach (var (a, b) in pairs)
        {
            var (one, two) = (Root(a), Root(b));
            parent[Math.Max(one, two)] = Math.Min(one, two);
        }
        return [.. Enumerable.Range(0, nets).Select(Root)];
    }

    // True for a load that is in a loop with a source. Only such a load can have a current: two motors whose common minus wire is absent
    // are in a loop, but this loop has no source. The method cuts the circuit at each net that alone holds two parts together
    // (Hopcroft and Tarjan). Each part then has a loop through any two of its elements.
    public static bool[] LoadsInALoopWithASource(Circuit circuit)
    {
        var elements = circuit.Loads.Select(load => (A: load.Plus, B: load.Minus))
            .Concat(circuit.Sources.Select(source => (A: source.Plus, B: source.Minus)))
            .Concat(circuit.Conductors.Select(wire => (A: wire.A, B: wire.B))).ToArray();
        var loads = circuit.Loads.Count;
        bool IsSource(int element) => element >= loads && element < loads + circuit.Sources.Count;
        var at = Enumerable.Range(0, circuit.Nets).Select(_ => new List<int>()).ToArray();
        for (var i = 0; i < elements.Length; i++)
        {
            at[elements[i].A].Add(i);
            at[elements[i].B].Add(i);
        }

        var found = new bool[loads];
        var order = new int[circuit.Nets];
        var lowest = new int[circuit.Nets];
        var path = new Stack<int>();
        var count = 0;
        void Visit(int net, int through)
        {
            order[net] = lowest[net] = ++count;
            foreach (var element in at[net])
            {
                var other = elements[element].A == net ? elements[element].B : elements[element].A;
                if (element == through || other == net || order[other] > order[net])
                    continue;
                path.Push(element);
                if (order[other] > 0)
                {
                    lowest[net] = Math.Min(lowest[net], order[other]);
                    continue;
                }
                Visit(other, element);
                lowest[net] = Math.Min(lowest[net], lowest[other]);
                if (lowest[other] < order[net])
                    continue;
                var part = new List<int>();
                do
                    part.Add(path.Pop());
                while (part[^1] != element);
                if (part.Any(IsSource))
                    foreach (var load in part.Where(one => one < loads))
                        found[load] = true;
            }
        }
        for (var net = 0; net < circuit.Nets; net++)
            if (order[net] == 0)
                Visit(net, -1);
        return found;
    }
}
