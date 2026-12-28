using Design.Contracts;
using Design.Mechanics;
using Design.Mechanics.Air;
using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Values;

namespace Design.Core.Mechanics;

// ADR-0809 (row S3.4, TASK-1629): the numbers of the machine of one motion, in kg, m, s, N and rad, as the calculation takes them.
//
// Part 0 is the ground: it has no body and no mass, and each held body has a fixed joint to it. The frame of each part is the frame of the project at the place where the
// project has its body now. So the values Now of the joints give each part the position 0 and no turn, and a mass needs no other frame.
//
// Findings names each thing that the numbers do not show, with the best word that it permits. Best is the best word that the whole reading permits: the
// answer of a calculation is never above it.
internal sealed record Machine(
    IReadOnlyList<Guid> Held,
    IReadOnlyList<MachinePart> Parts,
    IReadOnlyList<MachineJoint> Joints,
    Vector3D Gravity,
    IReadOnlyList<MachineMotor> Motors,
    IReadOnlyList<MachineSpring> Springs,
    IReadOnlyList<MachineTransmission> Transmissions,
    IReadOnlyList<MachineFinding> Findings)
{
    public Verdict Best => Findings.Count == 0 ? Verdict.Good : Verdicts.Worst([.. Findings.Select(finding => finding.Best)]);

    // The joined parts with one mass for each one: its low, its typical or its high mass. Null when no body is held or when a part does not have this mass.
    public LinkedParts? Linked(Func<MachinePart, BodyMass?> side)
    {
        var masses = Parts.Select(side).ToList();
        return Held.Count == 0 || masses.Contains(null) ? null
            : new([.. Parts.Select((part, index) => new LinkedPart(masses[index]!.Value, part.Status))], [.. Joints.Select(joint => joint.Link)], 0, new(default, new(1, 0, 0, 0)), Gravity);
    }

    // The parts on the far side of a joint: its child and all that it carries.
    public HashSet<int> Carried(int joint)
    {
        HashSet<int> found = [Joints[joint].Link.Child];
        // A joint can be in the list before the one that carries it.
        while (Joints.Count(item => found.Contains(item.Link.Parent) && found.Add(item.Link.Child)) > 0)
        {
        }

        return found;
    }
}

// A mass that is not known is null. The ground and a body that does not count in the mass have the mass 0. Low is also 0 when no low side is known. A finding names each such body, and each body
// that has no typical mass.
internal sealed record MachinePart(Guid? BodyId, BodyMass? Low, BodyMass? Value, BodyMass? High, ValueState Status, bool Moves)
{
    // The shape for the high estimate of the air. Null: the part does not move, or nobody knows its shape.
    public AirShape? Air { get; init; }
}

// The joint at the same place of the list that LinkedParts takes. JointId is null for the hold of a held body. Now, Low and High are in rad or in m, and Low and High are infinite
// with no stop. The record of a pivot keeps no full turn, so the reader chooses it: the stops hold 0 when a turn of them does, else Low is above -180 and at most 180 degrees. Now is between
// the stops. With no stop, Now is above -180 and at most 180 degrees.
internal sealed record MachineJoint(Guid? JointId, LinkedJoint Link, double Now, double Low, double High);

// The motor as its sheet gives it. Joint is the place in the list of joints. A stepper that is asked for too much loses its place, and it is not late.
internal sealed record MachineMotor(Guid Id, int Joint, bool Reverse, bool IsStepper, IReadOnlyList<MotorPoint> Points);

// The values at one voltage of the sheet, or for each voltage, in V, N.m, A, rad/s and kg.m2. A value that the sheet does not know is null, and a finding names it. Limits holds what
// can stop the motor or break it, by the key of the sheet, in N.m, A, s and rad: a key that is absent is a limit that the sheet does not give.
//
// Curve is the largest torque of a stepper at each speed (ADR-0412). StallTorque and FreeSpeed are then its first torque and its last speed, and there is no StallAmps and no FreeAmps:
// the driver gives the current.
internal sealed record MotorPoint(
    double Volts, LowHigh StallTorque, LowHigh? StallAmps, LowHigh FreeSpeed, LowHigh? FreeAmps, LowHigh? RatedTorque,
    LowHigh? RotorInertia, LowHigh? GearRatio, LowHigh? HoldFriction, LowHigh? SlideFriction, IReadOnlyDictionary<string, LowHigh> Limits,
    SpeedLine? Curve = null);

// Stiffness is in N/m or N.m/rad, Damping in N.s/m or N.m.s/rad, and FreePlace in m or rad with its full turns. Largest is the effort that the spring permits, in N or N.m.
internal sealed record MachineSpring(Guid Id, int Joint, double FreePlace, LowHigh? Stiffness, LowHigh? Damping, LowHigh? Largest);

// Ratio is what the driven joint moves for each rad of the driver, in rad or in m, with its sign. Play is in rad or in m.
internal sealed record MachineTransmission(Guid Id, int Driver, int Driven, double Ratio, LowHigh? Forward, LowHigh? Back, LowHigh? Play);

// Kind is a word of MachineWords. Ids holds the thing first and then the things that it acts on: joints, bodies, motors, springs, transmissions. Reasons holds the words of the
// query that knows the values, such as InertiaWords.
internal sealed record MachineFinding(string Kind, Verdict Best, IReadOnlyList<Guid> Ids, IReadOnlyList<string> Reasons);

internal static class MachineWords
{
    public const string NothingHeld = "no body is held";
    public const string OldContactShape = "the contact shape of a body was given for another shape";
    public const string Gone = "the motion names a thing that the project does not have any more";
    public const string Loop = "a joint closes a loop, or it does not agree with the others";
    public const string Loose = "a joint is loose";
    public const string Waiting = "a joint waits";
    public const string LostBody = "a joint lost a body";
    public const string OutOfStops = "the value of a joint is not between its stops";
    public const string CountedAsFixed = "a body can still slide on its face and counts as fixed";
    public const string FreeCountedAsFixed = "a ball joint or a turning slide counts as fixed";
    public const string StandsStill = "a body that no tight joint holds is too far away to be touched";
    public const string CanTouch = "a moving part can touch a body that no tight joint holds";
    public const string NotHeld = "joined bodies that can move are not held";
    public const string ShapeFault = "the shape of a body has a fault";
    public const string MorePieces = "the file of a body holds more than one piece";
    public const string UnknownFace = "a round face of a body has no known form for the touch";
    public const string NoMass = "the mass of a body is not known";
    public const string MassNotSure = "the mass of a body is not sure";
    public const string NotCounted = "a body does not count in the mass because of its role";
    public const string NotInTheMachine = "the motion, a motor, a spring or a transmission acts on a joint that is not calculated";
    public const string TurnNotKnown = "a spring can be one full turn away, because the project keeps no full turn of a joint";
    public const string ValuesMissing = "a motor, a spring or a transmission has a value that is not known or not sure";
}
