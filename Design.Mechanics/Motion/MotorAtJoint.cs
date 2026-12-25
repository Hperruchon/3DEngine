namespace Design.Mechanics.Motion;

// The side of the motor at a joint, with the numbers of one run (docs/design/sheets/pieces-reliees.md, sections 3.5 and 3.8). The two numbers are 0 or
// more.
//
// RotorInertia  the inertia of the rotor, felt at the joint: times the square of the ratio. In kg.m2 for a pivot, in kg for a slider. The turning
//               effect of the rotor on its support is not counted.
// Friction      the effort of the friction in motion, in N.m for a pivot, in N for a slider.
public readonly record struct MotorAtJoint(double RotorInertia, double Friction)
{
    // The effort that the motor must give at the joint. effort is JointForce.Effort. The friction is against the speed. At the speed 0, the joint starts
    // the way of its acceleration. A joint that stands still gets no help from its friction.
    public double NeededEffort(double effort, JointMotion motion)
    {
        if (!(RotorInertia >= 0 && Friction >= 0))
            throw new InvalidOperationException("The inertia of a rotor and a friction are 0 or more.");
        var way = motion.Speed != 0 ? motion.Speed : motion.Acceleration;
        return effort + RotorInertia * motion.Acceleration + (way > 0 ? Friction : way < 0 ? -Friction : 0);
    }
}
