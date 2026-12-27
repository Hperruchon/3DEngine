using Design.Mechanics.Motors;
using Design.Values;

namespace Design.Mechanics.Motion;

// What the orders ask from the joints at the instants that a calculation read, for the next calculation of the same machine with other motors (TASK-0835). The motors change neither the
// motion that the orders want nor the efforts of the parts, so a kept effort has the same bits as a new one.
// It belongs to the first machine that reads it: for another list of parts, springs, forces or orders it keeps nothing and gives nothing. One calculation at a time uses it.
public sealed class KeptEfforts
{
    // About 20 MB for a machine of 28 bodies.
    private const int Most = 20_000;

    private readonly Dictionary<(double Time, double Inside), One> all = [];
    private (LinkedParts Linked, JointSpring[] Springs, IForceSource[] Sources, IMedium Medium, JointOrder?[] Orders)? owner;

    // Loads are the efforts of the joints with no springs and no dampers in them. Status is the weakest state of the parts and of the forces.
    internal sealed record One(JointMotion[] Motions, double[] Loads, ValueState Status);

    internal bool IsOf(LinkedParts linked, JointSpring[] springs, IForceSource[] sources, IMedium medium, JointOrder?[] orders)
    {
        owner ??= (linked, springs, sources, medium, orders);
        return ReferenceEquals(owner.Value.Linked, linked) && owner.Value.Springs.SequenceEqual(springs) && Same(owner.Value.Sources, sources) && Equals(owner.Value.Medium, medium)
            && Same(owner.Value.Orders, orders);

        static bool Same(object?[] one, object?[] other) => one.Length == other.Length && one.Zip(other).All(pair => ReferenceEquals(pair.First, pair.Second));
    }

    internal One? At(double time, double inside) => all.GetValueOrDefault((time, inside));

    internal void Keep(double time, double inside, One one)
    {
        if (all.Count < Most)
            all[(time, inside)] = one;
    }
}
