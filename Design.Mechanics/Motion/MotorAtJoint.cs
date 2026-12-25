namespace Design.Mechanics.Motion;

// The side of the motor at a joint, with the numbers of one run (docs/design/sheets/pieces-reliees.md, sections 3.5, 3.8 and 3.9). The inertia and the
// friction are 0 or more, and 0 says that there is none. A number that nobody knows is never 0: the caller keeps the states, and its answer is then "not
// verified".
//
// RotorInertia  the inertia of the rotor, felt at the joint: divided by the square of the ratio. In kg.m2 for a pivot, in kg for a slider.
// Friction      the effort of the friction in motion, in N.m for a pivot, in N for a slider.
// Forward       the efficiency of the transmission when the motor drives the load, above 0 and at most 1.
// Back          its efficiency when the load drives the motor, at most 1. At 0 or below, the transmission holds the load alone.
public readonly record struct MotorAtJoint(double RotorInertia, double Friction, double Forward = 1, double Back = 1)
{
    internal bool IsPossible => RotorInertia >= 0 && Friction >= 0 && Forward > 0 && Forward <= 1 && Back <= 1 && double.IsFinite(RotorInertia + Friction + Back);

    // What the motor side feels of each unit of load. The motor drives the load when the load is against the motion.
    internal double PartOfLoad(bool drives) => drives ? 1 / Forward : Back;

    // The effort that the motor must give at the joint. effort is JointForce.Effort. The turning effect of the rotor on its support is not in it. The
    // friction is against the speed. At the speed 0 with an acceleration, the motion starts or ends, and this instant does not say which one. So the
    // answer is the larger of the two. A joint that stands still gets no help from its friction, but a transmission that holds alone holds it.
    public double NeededEffort(double effort, JointMotion motion)
    {
        if (!IsPossible)
            throw new InvalidOperationException("The inertia of a rotor and a friction are 0 or more, and an efficiency is at most 1.");
        if (motion.Speed == 0 && motion.Acceleration == 0)
            return Back > 0 ? effort : 0;
        var rotor = RotorInertia * motion.Acceleration;
        var up = PartOfLoad(effort > 0) * effort + rotor + Friction;
        var down = PartOfLoad(effort < 0) * effort + rotor - Friction;
        return motion.Speed > 0 || motion.Speed == 0 && up >= -down ? up : down;
    }
}
