using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Mechanics.Ground;

// Machines on the ground that a run moves one step at a time (GroundRun). GroundStep has a list of points that does not change. SolidStep looks for the points on
// the real shapes.
public abstract class GroundMotion
{
    // The weakest state of the numbers of the machine.
    public abstract ValueState Status { get; }

    // The count of the points that never change. 0: they change.
    public abstract int PointCount { get; }

    // The sum of the weights, in N.
    public abstract double WeightSize { get; }

    // The energy of the motion, in J.
    public abstract double Kinetic(GroundState state);

    // The same without the speed of the whole machine: the energy that a person who moves with its mass centre sees.
    internal abstract double OwnKinetic(GroundState state);

    // The pieces of the step that ends at the given time, in their order. Null with the reason: the step has no answer, and the word is "not verified".
    public abstract List<GroundPiece>? Next(GroundState state, double end, out MotionFault? fault);

    // The same machine, with another order of the shocks of one instant.
    public abstract GroundMotion InOrder(ShockOrder other);

    // The same machine, with a bounce in slower shocks too.
    internal abstract GroundMotion WithSlowBounces();
}
