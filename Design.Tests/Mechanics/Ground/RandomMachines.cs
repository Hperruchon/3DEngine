using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Tests.Mechanics.Ground;

// Random machines at the instant of a shock: one or two groups of parts with pivots and sliders, and one to four places that touch a plane in the world or on
// another part. The same shock is there in a second way, with free bodies and a line for each speed that a joint holds.
internal sealed class RandomMachines(int seed)
{
    private readonly Random _random = new(seed);

    public (GroundStep Step, GroundState State, TouchingBodies Second, BodyMass[][] Masses) Next()
    {
        var (masses, links) = (new List<BodyMass[]>(), new List<LinkedJoint[]>());
        var groups = new List<GroundGroup>();
        var (values, speeds) = (new List<double[]>(), new List<double[]>());
        for (var i = 0; i < 1 + _random.Next(2); i++)
        {
            var count = 1 + _random.Next(4);
            BodyMass[] own = [.. Enumerable.Range(0, count).Select(_ => GroundScenes.Solid(0.02 + _random.NextDouble(), new(Size(), Size(), Size()), Three(0.03)))];
            LinkedJoint[] joints = [.. Enumerable.Range(1, count - 1).Select(child =>
                new LinkedJoint($"joint {child}", _random.Next(2) == 0 ? JointKind.Pivot : JointKind.Slider, _random.Next(child), child, Frame(0.08), Frame(0.08)))];
            groups.Add(new(new([.. own.Select(mass => new LinkedPart(mass, ValueState.Measured))], joints, 0, Frame(0.1), GroundScenes.Weight), true));
            masses.Add(own);
            links.Add(joints);
            values.Add([.. joints.Select(joint => joint.Kind == JointKind.Pivot ? Signed(3) : Signed(0.05))]);
            speeds.Add([.. joints.Select(joint => joint.Kind == JointKind.Pivot ? Signed(10) : Signed(0.5)), Signed(1), Signed(1), Signed(1), Signed(10), Signed(10), Signed(10)]);
        }

        var bare = new GroundStep([.. groups], [], []);
        var state = bare.Start([.. values], [.. speeds]);
        var bodies = bare.Bodies(state);
        var (second, firsts) = (new TouchingBodies(), new List<int>());
        for (var i = 0; i < groups.Count; i++)
        {
            firsts.Add(second.Bodies.Count);
            foreach (var (mass, body) in masses[i].Zip(bodies[i]))
            {
                // A block with no joint: the inverse in its own axes.
                var (own, turned) = (mass.Inertia, mass.Inertia.TurnedBy(body.Turn));
                second.Bodies.Add(new(mass.Mass, turned, new SymmetricMatrix(1 / own.XX, 1 / own.YY, 1 / own.ZZ, 0, 0, 0).TurnedBy(body.Turn),
                    body.Velocity + body.TurnRate.Cross(body.Turn * mass.Centre), body.TurnRate));
            }
            foreach (var joint in links[i])
            {
                var place = bodies[i][joint.Child].Position + bodies[i][joint.Child].Turn * joint.InChild.Position;
                var axis = bodies[i][joint.Child].Turn * (joint.InChild.Turn * new Vector3D(0, 0, 1));
                second.Join(firsts[i] + joint.Child, firsts[i] + joint.Parent, axis, place - Centre(new(i, joint.Child)), place - Centre(new(i, joint.Parent)), joint.Kind == JointKind.Pivot);
            }
        }

        var points = new List<GroundPoint>();
        for (var i = 0; i < 1 + _random.Next(4); i++)
        {
            var of = Part();
            GroundPart? on = _random.Next(3) == 0 && Part() is var other && other != of ? other : null;
            var (motion, centre, radius, normal) = (bodies[of.Group][of.Part], Three(0.08), _random.Next(2) * 0.005, Frame(1).Turn * new Vector3D(0, 0, 1));
            var place = motion.Position + motion.Turn * centre - normal * radius;
            var plane = new GroundPlane(null, place, normal);
            if (on is { } carrier && bodies[carrier.Group][carrier.Part] is var held && new UnitQuaternion(held.Turn.W, -held.Turn.X, -held.Turn.Y, -held.Turn.Z) is var back)
                plane = new(on, back * (place - held.Position), back * normal);
            var (friction, bounce) = (_random.Next(4) == 0 ? 0 : _random.NextDouble(), _random.Next(4) == 0 ? 0 : 0.9 * _random.NextDouble());
            points.Add(new($"point {i}", of, centre, radius, plane, friction, ValueState.Measured, Bounce: bounce));
            second.Places.Add(new(firsts[of.Group] + of.Part, on is { } to ? firsts[to.Group] + to.Part : -1, normal, place - Centre(of), on is { } at ? place - Centre(at) : default, friction, bounce));
        }
        var step = new GroundStep([.. groups], [.. points], []);
        return (step, step.Start([.. values], [.. speeds]), second, [.. masses]);

        GroundPart Part() => _random.Next(groups.Count) is var group ? new(group, _random.Next(masses[group].Length)) : default;
        Vector3D Centre(GroundPart part) => bodies[part.Group][part.Part].Position + bodies[part.Group][part.Part].Turn * masses[part.Group][part.Part].Centre;
    }

    private double Signed(double most) => most * (2 * _random.NextDouble() - 1);

    private double Size() => 0.02 + 0.1 * _random.NextDouble();

    private Vector3D Three(double most) => new(Signed(most), Signed(most), Signed(most));

    private JointFrame Frame(double most)
    {
        var (w, x, y, z) = (Signed(1), Signed(1), Signed(1), Signed(1));
        var length = Math.Sqrt(w * w + x * x + y * y + z * z);
        return new(Three(most), length < 0.1 ? GroundScenes.NoTurn : new(w / length, x / length, y / length, z / length));
    }
}
