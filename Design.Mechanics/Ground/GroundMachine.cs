using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Mechanics.Ground;

// Parts that joints link, on the ground (docs/design/sheets/sol-chocs-marche.md, section 3). A free group moves as a whole: its held part has six speeds
// more. A group that is not free keeps this part at its place.
public sealed record GroundGroup(LinkedParts Linked, bool IsFree);

// One part of one group. The two are numbers in their lists.
public readonly record struct GroundPart(int Group, int Part);

// The floor, or the flat face of a part. The normal goes out of the face. The plane has no edge: the caller gives only points that stay over the face.
//
// On      the part that carries the plane. Point and Normal are then in its frame. Null: the plane is in the world.
// Motion  how a floor moves in the world, at each time. Point and Normal are then in the frame of the floor. Null: it stands. It changes little by little: the
//         step does not look for a jump.
//
// Edge    not a face, but an edge of the part, through the point and along this unit vector. Length 0: a corner at the point. A ball touches it at its nearest
//         place, and Normal does not count. An edge of the other part touches it where the two cross: the real normal is across both, on the side of Normal.
public sealed record GroundPlane(GroundPart? On, Vector3D Point, Vector3D Normal, Func<double, BodyMotion>? Motion = null, Vector3D? Edge = null);

// A corner, a ball or a rim that can touch a plane. Centre is in the frame of the part. Radius 0: a corner. Friction is the one coefficient of this run (ADR-0402 item 7).
//
// Axis  null for a corner or a ball. For a rim: the unit vector, in the frame of the part, that the circle turns around. A wheel or a cylinder has two rims, one
//       at each end. A hole for an axle has none: it does not touch.
//
// Bounce  the part of the push that comes back in a shock, from 0 to 1, for this run (BounceRuns). Null: nobody gave it, and a shock of this point gives no number.
//
// Edge    the unit vector along an edge of the part, through the centre. It touches only an edge of the other part. Null: not an edge.
public sealed record GroundPoint(string Id, GroundPart Of, Vector3D Centre, double Radius, GroundPlane Plane, double Friction, ValueState Status, Vector3D? Axis = null,
    double? Bounce = null, Vector3D? Edge = null);

// Which shock of one instant comes first. Nobody knows it, so a run looks at three orders (section 6.5).
public enum ShockOrder
{
    Together,
    FirstToLast,
    LastToFirst,
}

// What acts in one joint: its dry friction, in N.m or in N, its motor, its stops and its spring. A joint where nothing acts needs no line.
public sealed record GroundJoint(int Group, int Joint, double Friction, GroundMotor? Motor, ValueState Status)
{
    // The places of its two stops, in rad or in m. A stop only pushes, it does not bend, and it gives no speed back.
    public double Low { get; init; } = double.NegativeInfinity;

    public double High { get; init; } = double.PositiveInfinity;

    // The rotor of the motor as the joint feels it, in kg.m2 or in kg. What it does to the part that carries the motor is not in it.
    public double Rotor { get; init; }

    // The spring of the joint: effort = Stiffness x (Rest - place) - Damping x speed.
    public double Stiffness { get; init; }

    public double Rest { get; init; }

    public double Damping { get; init; }
}

// A motor inside the step: effort = command - B x speed, with B = Stall / FreeSpeed. The command stays between -Stall and Stall (section 6.2, "Servo").
//
// Order    the place and the speed that the program wants at each time. The motor closes the gap as far as it can. Null: the command is always Command.
// Command  the command of a motor with no order.
// Forward  the part of the effort that the load gets when the motor drives it. The friction and the rotor of the joint are before these losses.
// Back     the part of the effort of the load that the motor gets when the load drives it. A transmission that holds its load alone (0 or less) is not here.
public sealed record GroundMotor(double Stall, double FreeSpeed, Func<double, JointMotion>? Order, double Command = 0, double Forward = 1, double Back = 1)
{
    public double Brake => Stall / FreeSpeed;

    public bool HasLosses => Forward < 1 || Back < 1;

    // The largest acceleration that the order wants. A motor that is late comes back only so fast that it can still stop at its place. 0: it comes back in one step.
    public double LargestAcceleration { get; init; }

    // The speed that closes a gap, as the driver of a motor in the air does it (JointOrder.Aim).
    internal double Closing(double gap, double time)
    {
        var brake = LargestAcceleration * time;
        var speed = Math.Abs(gap) / time;
        if (brake > 0)
            speed = Math.Min(speed, (Math.Sqrt(brake * brake + 8 * LargestAcceleration * Math.Abs(gap)) - brake) / 2);
        return gap > 0 ? speed : -speed;
    }
}

// A push from outside on a part of one group. It is the same at each time, and it acts at the same place of the part.
public readonly record struct GroundPush(int Group, ForceRecord Force);

// One group at one instant. Base is the place of the mass centre of its held part, and the turn of this part. Values has one number for each joint. Speeds has
// one for each joint, then the speed of this mass centre and the turn rate for a free group, in the world.
public sealed record GroupState(JointFrame Base, double[] Values, double[] Speeds);

// If a point touched its plane in the last step, and the mean force that it got there, in the world.
//
// Place   where this force acts at the end of the step, in the world. A rim that lies flat has a load all around: the place is then the middle of this load.
// IsFlat  a rim lay flat on its plane.
// IsLeaving  a shock threw the point away, and it is still at its plane.
public readonly record struct ContactState(bool IsClosed, Vector3D Force, Vector3D Place = default, bool IsFlat = false, bool IsLeaving = false);

// One instant, in s. The next step needs nothing else, so a program can save it, put it back and get the same bits (section 5). Efforts are what the frictions,
// then the orders of the joints, gave in the last step: the search of the next pushes starts there. Nobody changes its lists.
public sealed record GroundState(double Time, GroupState[] Groups, ContactState[] Contacts, double[] Efforts)
{
    // Which places of the real shapes touch, one for each contact (SolidStep). Null: the contacts are the points of a list that does not change.
    public ContactName[]? Names { get; init; }
}

// The name of a contact between two shapes. The number stays the same in the whole calculation. Pair: the pair of parts. IsOnFirst: the force is the one on the
// first part of the pair, and not on the second one. Patch: the two flat faces that lie one on the other (-1: none). They remember together that they touch.
public readonly record struct ContactName(int Id, int Pair, bool IsOnFirst, long Patch);

// The work in one piece of a step, in J. Pushes: the contacts, the frictions, the motors and the pushes from outside. Landings: what a point loses when it comes to its plane.
// Corrections: what the weight gives when the step puts a point back on its plane. It is an error, not a part of the motion.
public readonly record struct GroundWork(double Weight, double Pushes, double Landings, double Corrections);

// One piece of a step: the whole step, or what is between two instants when a point comes to its plane. A landing is a shock (GroundShock) and has no
// duration. Kinetic is the energy of the motion at its end, in J.
// HasUnknownTwist: the friction of a flat rim depends on how the load goes around it (MotionFault.Twist), so GroundRun gives no number.
// HasSlip: a contact slides, or lands. Without it, the same forces hold with a higher friction (FrictionRuns).
// Halved: the reason why the whole step had no answer. The piece is then the first part of a smaller step (null: it is not).
// LowestGaps: for each point, its lowest gap in the piece, in m. Infinity: it touches, or it does not come down. Null: nothing comes down.
public sealed record GroundPiece(
    GroundState Start, GroundState End, bool IsLanding, GroundWork Work, double Kinetic, bool HasUnknownTwist = false, bool HasSlip = false,
    double[]? LowestGaps = null, MotionFault? Halved = null)
{
    // Other orders of the shocks of this landing give other speeds, or no answer.
    public bool DependsOnOrder { get; init; }

    // Nobody proved that the shock of this landing has one answer only (GroundShock.HasOneAnswer).
    public bool HasOtherAnswer { get; init; }

    // A shock of this landing was not slow (GroundShock.Slow).
    public bool IsFast { get; init; }

    // A shock of this landing was too slow for a bounce, and one of its points has a bounce, or nobody knows it.
    public bool HasSlowShock { get; init; }

    // How near a place that came to a flat face was to the border of this face, in m, by name (SolidStep). On the other side of the border, the motion is another
    // one, so these distances must settle too.
    internal (int Name, double Distance)[]? Borders { get; init; }

    // The number of a point that stays the same when the list of the points changes.
    internal int Name(int point) => End.Names?[point].Id ?? point;

    // The point was open at the start and came to its plane, or a rim fell flat.
    internal bool HasTouched(int point)
    {
        var (before, after) = (Start.Contacts[point], End.Contacts[point]);
        return !before.IsClosed && (after.IsClosed || IsLanding && after.IsLeaving && !before.IsLeaving) || !before.IsFlat && after.IsFlat;
    }
}
