namespace Design.Core.Wiring;

// Sets of pins that are joined.
internal sealed class PinSets(int count)
{
    private readonly int[] _parent = [.. Enumerable.Range(0, count)];

    public int Root(int pin)
    {
        while (_parent[pin] != pin)
            pin = _parent[pin] = _parent[_parent[pin]];
        return pin;
    }

    // False: the two were in one set before.
    public bool Join(int a, int b)
    {
        var (one, two) = (Root(a), Root(b));
        _parent[Math.Max(one, two)] = Math.Min(one, two);
        return one != two;
    }
}
