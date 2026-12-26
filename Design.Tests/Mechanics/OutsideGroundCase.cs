using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Tests.Mechanics;

// One free body on the floor for the outside judge, in eng/judges/cases/ground/cases.json (row S7.11). The program eng/mujoco-judge and the tests read the same
// file. It holds the body and its start one time, so the two calculations have the same machine. The sizes are in m, kg, s and rad.
//
// Inertia    about the mass centre, along the axes of the body.
// Box, Rim, Balls  the shape: the three sizes, or the radius and the width of a cylinder about the axis z, or the place and the radius of each ball.
// Slope      the floor goes down along +X, in degrees.
// Turn       the turn of the body at the start: an axis, and degrees about it.
// Gap        between the floor and the lowest point of the body at the start. The program finds the place of the centre.
// Speeds     of the mass centre, then the turn rate, in the world.
// Reach      the comparison looks at the centre and at two points of the body at this distance from it, so a turn is a length too.
// Rows       the count of instants, at equal times. The last one is Seconds.
// Step, Softness, Grip  the step of the judge, and the times of its soft contact and of its soft friction. Its second run has half of the three.
internal sealed record OutsideGroundCase(
    string Case, double Mass, double[] Inertia, double[]? Box, double[]? Rim, double[][]? Balls, double Slope, double Friction, double Bounce, double[]? Turn, double Gap,
    double[] Speeds, double Reach, double Seconds, int Rows, double Step, double Softness, double Grip)
{
    private static readonly JsonSerializerOptions Format = new(JsonSerializerDefaults.Web);

    public static OutsideGroundCase[] Read(string text) => JsonSerializer.Deserialize<OutsideGroundCase[]>(text, Format)!;

    // The case and the model of the judge as one number. A result of another input has another number, so nobody compares with it.
    public string Inputs() => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(this, Format) + Model(1))));

    public Vector3D Normal => new(Math.Sin(Slope * Math.PI / 180), 0, Math.Cos(Slope * Math.PI / 180));

    public UnitQuaternion StartTurn => Turn is { } turn ? UnitQuaternion.About(new Vector3D(turn[0], turn[1], turn[2]).Unit(), turn[3] * Math.PI / 180) : new(1, 0, 0, 0);

    // The mass centre at the start: over the origin, along the normal of the floor.
    public Vector3D Place => Normal * (Gap - Points().Min(point =>
        (StartTurn * point.Centre).Dot(Normal) - point.Radius * (point.Axis is { } axis ? (StartTurn * axis).Cross(Normal).Length() : 1)));

    // The machine for our calculation.
    public GroundStep Machine() => new(
        [new(new LinkedParts([new(new BodyMass(Mass, default, new(Inertia[0], Inertia[1], Inertia[2], 0, 0, 0)), ValueState.Standard)], [], 0, new(Place, StartTurn), new(0, 0, -9.81)), true)],
        Points(), []);

    private GroundPoint[] Points()
    {
        double[] sides = [-0.5, 0.5];
        if (Box is { } box)
            return [.. from x in sides from y in sides from z in sides select Point(new(x * box[0], y * box[1], z * box[2]), 0, null)];
        return Rim is { } rim ? [.. sides.Select(side => Point(new(0, 0, side * rim[1]), rim[0], new(0, 0, 1)))]
            : [.. Balls!.Select(ball => Point(new(ball[0], ball[1], ball[2]), ball[3], null))];

        GroundPoint Point(Vector3D centre, double radius, Vector3D? axis) =>
            new(FormattableString.Invariant($"{centre}"), new(0, 0), centre, radius, new(null, default, Normal), Friction, ValueState.Standard, axis, Bounce);
    }

    // The same machine for the judge, with a part of its step: the round cone, and a friction that is a hundred times harder than the push up.
    public string Model(int parts)
    {
        string Text(params double[] numbers) => string.Join(" ", numbers.Select(number => number.ToString("R", CultureInfo.InvariantCulture)));
        var count = 0;
        string Shape(string type, string size) => $"      <geom name=\"part {++count}\" type=\"{type}\" {size}/>\n";
        var shape = Box is { } box ? Shape("box", $"size=\"{Text(box[0] / 2, box[1] / 2, box[2] / 2)}\"")
            : Rim is { } rim ? Shape("cylinder", $"size=\"{Text(rim[0], rim[1] / 2)}\"")
            : string.Concat(Balls!.Select(ball => Shape("sphere", $"pos=\"{Text(ball[..3])}\" size=\"{Text(ball[3])}\"")));
        return "<mujoco model=\"ground\">\n"
            + "  <compiler angle=\"radian\" autolimits=\"true\" inertiafromgeom=\"false\" balanceinertia=\"false\" boundmass=\"0\" boundinertia=\"0\"/>\n"
            + $"  <option integrator=\"implicitfast\" timestep=\"{Text(Step / parts)}\" gravity=\"0 0 -9.81\" cone=\"elliptic\" impratio=\"100\" solver=\"Newton\" iterations=\"100\" tolerance=\"1e-14\"/>\n"
            + "  <worldbody>\n"
            + $"    <geom name=\"floor\" type=\"plane\" size=\"0 0 1\" zaxis=\"{Text(Normal.X, Normal.Y, Normal.Z)}\"/>\n"
            + $"    <body>\n      <freejoint/>\n      <inertial pos=\"0 0 0\" mass=\"{Text(Mass)}\" diaginertia=\"{Text(Inertia)}\"/>\n"
            + shape + "    </body>\n  </worldbody>\n  <contact>\n"
            + string.Concat(Enumerable.Range(1, count).Select(part => $"    <pair geom1=\"floor\" geom2=\"part {part}\" condim=\"3\" friction=\"{Text(Friction, Friction)}\" "
                + $"solref=\"{Text(Softness / parts, Damping(Bounce))}\" solreffriction=\"{Text(Grip / parts, 1)}\" solimp=\"0.9999 0.9999 0.001 0.5 2\"/>\n"))
            + "  </contact>\n</mujoco>\n";
    }

    // The contact of the judge is a spring with a damper, and it only pushes. This is the damping that gives back this part of the speed. A contact that gives
    // back nothing does not exist there: 10 gives back 1/400.
    private static double Damping(double bounce)
    {
        var (low, high) = (0.0, 0.99);
        for (var i = 0; i < 60; i++)
        {
            var (middle, turns) = ((low + high) / 2, Math.Sqrt(1 - (low + high) * (low + high) / 4));
            var back = Math.Exp(-middle / turns * Math.Atan2(2 * middle * turns, 2 * middle * middle - 1));
            (low, high) = back > bounce ? (middle, high) : (low, middle);
        }
        return bounce == 0 ? 10 : Math.Round(low, 9);
    }

    // The numbers of the comparison for one instant: the moves of the three points, then their speeds.
    public double[] Numbers(Vector3D place, UnitQuaternion turn, Vector3D speed, Vector3D turnRate)
    {
        Vector3D[] points = [default, new(Reach, 0, 0), new(0, Reach, 0)];
        return [.. points.Select(point => place + turn * point - Place - StartTurn * point).Concat(points.Select(point => speed + turnRate.Cross(turn * point)))
            .SelectMany(one => new[] { one.X, one.Y, one.Z })];
    }
}
