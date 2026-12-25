using System.Globalization;
using System.Xml.Linq;
using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Values;

namespace Design.Tests.Mechanics;

// A model file of the outside judge as the linked parts of our code, so the two calculate with the same numbers (row S2.7). It reads only what our code
// also has, and it refuses each other element and attribute: a part of the model that we do not read would make the comparison false.
//
// A joint with an armature has a motor. With no line in the file, the motor is released. With a line, its order is a speed that it never has, so it gives
// all that it has.
internal sealed record OutsideModel(
    LinkedParts Linked, IReadOnlyList<int> Moving, IReadOnlyList<JointSpring> Springs, IReadOnlyList<JointFriction> Frictions, IReadOnlyList<JointRange> Ranges, IReadOnlyList<JointMotor> Motors)
{
    // The integrator and the solver of the judge, and how stiff its frictions and its stops are. Our code has none of them.
    private static readonly string[] OfTheJudge =
        ["integrator", "timestep", "cone", "impratio", "solver", "iterations", "tolerance", "solreffriction", "solimpfriction", "solreflimit", "solimplimit"];

    private const double NeverReached = 1e4;

    public MotionStep Motion => new(Linked, Springs, [], frictions: Frictions, ranges: Ranges, motors: Motors);

    // The numbers of the joints that move, in the list of all the joints. A fixed joint has 0.
    public double[] ForEachJoint(double[] moving)
    {
        var all = new double[Linked.Moves.Count];
        foreach (var (joint, i) in Moving.Select((joint, i) => (joint, i)))
            all[joint] = moving[i];
        return all;
    }

    private const string Compiler = "angle=\"radian\" autolimits=\"true\" inertiafromgeom=\"false\" balanceinertia=\"false\" boundmass=\"0\" boundinertia=\"0\"";

    public static OutsideModel Read(string text)
    {
        var root = XDocument.Parse(text).Root!;
        Only(root, ["model"], ["compiler", "option", "worldbody", "actuator"]);
        var compiler = root.Element("compiler")!;
        if (compiler.HasElements || string.Join(" ", compiler.Attributes()) != Compiler)
            throw new FormatException("The model has its angles in rad, its masses and inertias as the file gives them, and a stop where it has a range.");
        var option = root.Element("option")!;
        Only(option, ["gravity"], []);
        Numbers(option, "gravity", 3);

        var parts = new List<LinkedPart> { new(default, ValueState.Typed) };
        var joints = new List<LinkedJoint>();
        var (moving, springs, frictions, ranges, motors) = (new List<int>(), new List<JointSpring>(), new List<JointFriction>(), new List<JointRange>(), new List<JointMotor>());
        var lines = (root.Element("actuator")?.Elements() ?? []).ToDictionary(line => (string)line.Attribute("joint")!);
        var world = root.Element("worldbody")!;
        Only(world, [], ["body"]);
        foreach (var body in world.Elements())
            Add(body, 0);
        if (lines.Count > 0)
            throw new FormatException($"No joint has the motor {string.Join(", ", lines.Keys)}.");
        return new(new(parts, joints, 0, new(default, new(1, 0, 0, 0)), Vector(option, "gravity")), moving, springs, frictions, ranges, motors);

        void Add(XElement body, int parent)
        {
            Only(body, ["name", "pos", "quat"], ["inertial", "joint", "body"]);
            var inertial = body.Elements("inertial").Single();
            Only(inertial, ["pos", "quat", "mass", "diaginertia", "fullinertia"], []);
            var inertia = inertial.Attribute("fullinertia") is null
                ? new SymmetricMatrix(Numbers(inertial, "diaginertia", 3)[0], Numbers(inertial, "diaginertia", 3)[1], Numbers(inertial, "diaginertia", 3)[2], 0, 0, 0).TurnedBy(Turn(inertial))
                : Numbers(inertial, "fullinertia", 6) is var m && inertial.Attribute("quat") is null ? new(m[0], m[1], m[2], m[3], m[4], m[5]) : throw new FormatException("A full inertia has no turn.");
            var (part, number) = (parts.Count, joints.Count);
            parts.Add(new(new(Number(inertial, "mass"), Vector(inertial, "pos"), inertia), ValueState.Typed));

            // The joint is in the body, at pos, and turns or slides along axis. Our axis is z of the frame of the joint.
            var joint = body.Elements("joint").SingleOrDefault();
            var frame = joint is null ? new(default, new(1, 0, 0, 0)) : new JointFrame(Vector(joint, "pos"), FromZTo(Vector(joint, "axis").Unit()));
            var turn = Turn(body);
            var kind = (string?)joint?.Attribute("type") switch { null when joint is null => JointKind.Fixed, "hinge" => JointKind.Pivot, "slide" => JointKind.Slider, _ => throw new FormatException("Another joint.") };
            joints.Add(new((string)body.Attribute("name")!, kind, parent, part, new(Vector(body, "pos") + turn * frame.Position, turn * frame.Turn), frame));
            if (joint is not null)
                AddJoint(joint, number);
            foreach (var child in body.Elements("body"))
                Add(child, part);
        }

        void AddJoint(XElement joint, int number)
        {
            Only(joint, ["name", "type", "axis", "pos", "range", "stiffness", "springref", "damping", "frictionloss", "armature"], []);
            moving.Add(number);
            if (joint.Attribute("stiffness") is not null || joint.Attribute("damping") is not null)
                springs.Add(new(number, Number(joint, "stiffness"), Number(joint, "springref"), Number(joint, "damping"), ValueState.Typed));
            if (joint.Attribute("range") is not null)
                ranges.Add(new(number, Numbers(joint, "range", 2)[0], Numbers(joint, "range", 2)[1], ValueState.Typed));
            var (friction, inertia) = (Number(joint, "frictionloss"), Number(joint, "armature"));
            if (inertia > 0)
                motors.Add(Motor(number, inertia, friction, lines.Remove((string)joint.Attribute("name")!, out var line) ? line : null));
            else if (friction > 0)
                frictions.Add(new(number, friction, friction, ValueState.Typed));
        }
    }

    // gear: the turns of the motor for one turn of the joint. The effort of the motor is biasprm[0] + biasprm[2] x its speed, and never more
    // than biasprm[0] on each side.
    private static JointMotor Motor(int joint, double inertia, double friction, XElement? line)
    {
        const double NoEnd = 1000;
        if (line is null)
            return new(joint, new(inertia, friction), SpeedLine.Of(1, 1), JointOrder.Hold(0).Release(NoEnd), ValueState.Typed);
        Only(line, ["name", "joint", "gear", "gainprm", "biastype", "biasprm", "forcerange"], []);
        var (gear, bias, range) = (Number(line, "gear"), Numbers(line, "biasprm", 3), Numbers(line, "forcerange", 2));
        if (line.Name != "general" || (string?)line.Attribute("biastype") != "affine" || Number(line, "gainprm") != 0 || bias[1] != 0 || range[0] != -bias[0] || range[1] != bias[0])
            throw new FormatException("Another motor.");
        var (side, atJoint) = new Transmission(1 / gear).AtJoint(SpeedLine.Of(bias[0], -bias[0] / bias[2]), inertia / (gear * gear), friction / Math.Abs(gear));
        return new(joint, side, atJoint, JointOrder.Hold(0).Turn(Math.Sign(gear) * NeverReached, NoEnd), ValueState.Typed);
    }

    // The shortest turn from z to the axis, which is not -z.
    private static UnitQuaternion FromZTo(Vector3D axis)
    {
        var length = Math.Sqrt(2 * (1 + axis.Z));
        return new(length / 2, -axis.Y / length, axis.X / length, 0);
    }

    private static UnitQuaternion Turn(XElement element) =>
        element.Attribute("quat") is null ? new(1, 0, 0, 0) : Numbers(element, "quat", 4) is var q ? new(q[0], q[1], q[2], q[3]) : default;

    private static Vector3D Vector(XElement element, string name) => element.Attribute(name) is null ? default : Numbers(element, name, 3) is var v ? new(v[0], v[1], v[2]) : default;

    private static double Number(XElement element, string name) => element.Attribute(name) is null ? 0 : Numbers(element, name, 1)[0];

    private static double[] Numbers(XElement element, string name, int count)
    {
        double[] numbers = [.. ((string?)element.Attribute(name) ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(text => double.Parse(text, CultureInfo.InvariantCulture))];
        return numbers.Length == count ? numbers : throw new FormatException($"{element.Name} needs {count} numbers in {name}.");
    }

    // MuJoCo puts two sections with one name together, and we read the first one only.
    private static void Only(XElement element, string[] attributes, string[] children)
    {
        var others = element.Attributes().Select(attribute => attribute.Name.LocalName).Except(attributes).Except(OfTheJudge)
            .Concat(element.Elements().Select(child => child.Name.LocalName).Except(children))
            .Concat(element.Elements().Select(child => child.Name.LocalName).Where(name => name is not ("body" or "general")).GroupBy(name => name).Where(same => same.Count() > 1).Select(same => same.Key)).ToList();
        if (others.Count > 0)
            throw new FormatException($"We do not read {string.Join(", ", others)} of {element.Name}.");
    }
}
