namespace Design.Mechanics.Motion;

// The side of the motor at a joint, with the numbers of one run (docs/design/sheets/pieces-reliees.md, sections 3.5 and 3.8). The two numbers are 0 or
// more, and 0 says that there is none. A number that nobody knows is never 0: the caller keeps the states of the two, and its answer is then "not
// verified".
//
// RotorInertia  the inertia of the rotor, felt at the joint: times the square of the ratio. In kg.m2 for a pivot, in kg for a slider.
// Friction      the effort of the friction in motion, in N.m for a pivot, in N for a slider.
public readonly record struct MotorAtJoint(double RotorInertia, double Friction)
{
    // The effort that the motor must give at the joint. effort is JointForce.Effort. The loss of a gear is not in it, nor the turning effect of the
    // rotor on its support. The friction is against the speed. At the speed 0 with an acceleration, the motion starts or ends, and this instant
    // does not say which one. So the friction makes the effort larger. A joint that stands still gets no help from its friction.
    public double NeededEffort(double effort, JointMotion motion)
    {
        if (!(RotorInertia >= 0 && Friction >= 0))
            throw new InvalidOperationException("The inertia of a rotor and a friction are 0 or more.");
        var needed = effort + RotorInertia * motion.Acceleration;
        if (motion.Speed == 0 && motion.Acceleration == 0)
            return needed;
        var way = motion.Speed == 0 ? needed : motion.Speed;
        return way >= 0 ? needed + Friction : needed - Friction;
    }
}
