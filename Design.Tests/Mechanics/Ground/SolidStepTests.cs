using System.Text.Json;
using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Tests.Governance;
using Design.Values;
using static Design.Tests.Mechanics.Ground.GroundScenes;
using static Design.Tests.Mechanics.Ground.SolidScenes;

namespace Design.Tests.Mechanics.Ground;

// The real faces of the parts that touch (docs/design/sheets/sol-chocs-marche.md, section 6.6; row S7.7).
public class SolidStepTests
{
    private static void Holds(string name, string answer, double found)
    {
        using var file = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", "Ground", name + ".json"));
        var expected = file.RootElement.GetProperty("answers").EnumerateArray().Single(one => one.GetProperty("name").GetString() == answer);
        Assert.Equal(expected.GetProperty("value").GetDouble(), found, expected.GetProperty("tolerance").GetDouble());
    }

    // GND-37 and GND-39: the front of the cube comes over the hole after 0.29 s, and its back leaves it after 0.57 s. eng/long-cases runs the whole slides.
    [Theory]
    [InlineData(0, 1, 0, 0.32)]
    [InlineData(0, 1, 0.5, 0.62)]
    [InlineData(30, 1, 0.24, 0.32)]
    [InlineData(30, 1, 0.5, 0.62)]
    [InlineData(0, 5, 0.26, 0.32)]
    [InlineData(0, 5, 0.52, 0.62)]
    public void A_Cube_Slides_Over_The_Hole_Of_A_Plate(double turned, int holes, double from, double to)
    {
        Holds("GND-37", "side along x: move", 1000 * SlideOf(0.62));
        var (down, across, shocks) = Slide(turned, holes, from, to);
        Assert.Equal(1000 * (SlideOf(to) - SlideOf(from)), down, 0.001);
        Assert.Equal(0, across, 0.001);
        Assert.Equal(0, shocks);
    }

    // GND-22. eng/long-cases runs the 1,000 starts.
    [Fact]
    public void A_Fast_Thin_Block_Never_Goes_Through_A_Wall()
    {
        var next = Row(271828);
        for (var i = 0; i < 20; i++)
        {
            var (touches, depth, stops) = Wall(next());
            Assert.True(stops, $"start {i}");
            Assert.InRange(touches!.Value, 0.00225, 0.00326);
            Assert.InRange(1000 * depth, -0.0001, 0.0001);
        }
    }

    // GND-41. eng/long-cases runs the 150 throws. In throw 56, a shock has four contacts along one edge, and only two of them push.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(56, 0.001)]
    public void A_Cube_That_Is_Thrown_On_A_Plate_Lies_Still_Or_Falls_Over_The_Side(int number, double step = 0.004)
    {
        var (ends, gain, correction) = Throw(Throws(number + 1)[number], step);
        Assert.True(ends);
        Assert.InRange(gain, 0, 1e-5);
        Assert.InRange(correction, 0, 1e-5);
    }

    // The feet of a machine on the slope: the force on each one, in N, and on the corners of the body.
    private static (double[] Feet, double Body) Forces(GroundState state)
    {
        Slope(5, 0, out var normal);
        var own = state.Groups[0].Base;
        var (feet, body) = (new double[3], 0.0);
        foreach (var (contact, name) in state.Contacts.Zip(state.Names!).Where(contact => contact.Second.Pair == 0))
        {
            var at = contact.Place - own.Position;
            var force = (name.IsOnFirst ? 1 : -1) * contact.Force.Dot(normal);
            if (Math.Abs(at.Y) < 0.1)
                body += force;
            else
                feet[at.Y < 0 ? 1 : at.X < 0 ? 0 : 2] += force;
        }
        return (feet, body);
    }

    // GND-51, level 3b: the words and the forces of level 3a, with a free plate between the machine and the slope.
    [Fact]
    public void A_Machine_On_A_Free_Plate_Has_The_Same_Feet_As_On_The_Slope()
    {
        var motion = OnFreePlate();
        var start = Start(motion);
        var end = Run(motion, start, 0.1, 5);
        var (feet, body) = Forces(end);
        Holds("GND-51", "3a: foot (-100, 120)", feet[0]);
        Holds("GND-51", "3a: foot (0, -120)", feet[1]);
        Holds("GND-51", "3a: foot (100, 120)", feet[2]);
        Holds("GND-51", "3a: effort of the motor of the foot (0, -120)", feet[1] * 0.055);
        Assert.Equal(0, body);
        Assert.All(new[] { 0, 1 }, group => Assert.InRange((Place(end, group) - Place(start, group)).Length(), 0, 1e-6));

        // The fourth fault: the motor has half of its force.
        Assert.True(feet[1] * 0.055 > 1.1 * 0.24516625);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(6)]
    public void Each_Fault_Of_A_Machine_On_A_Free_Plate_Shows_Itself(int fault)
    {
        var motion = fault switch
        {
            1 => OnFreePlate(shorter: 0.002),
            2 => OnFreePlate(forward: 0.06),
            3 => OnFreePlate(friction: 0.05),
            5 => OnFreePlate(lastFoot: 0.12),
            _ => OnFreePlate(belly: -0.001, over: 0.001),
        };
        var start = Start(motion);
        var end = Run(motion, start, 0.2, 10);
        Slope(5, 0, out var normal);
        var up = end.Groups[0].Base.Turn * new Vector3D(0, 0, 1);
        var (lean, move, (feet, body)) = (Math.Acos(Math.Min(1, up.Dot(normal))) * 180 / Math.PI, (Place(end) - Place(start)).Length(), Forces(end));
        Assert.InRange((Place(end, 1) - Place(start, 1)).Length(), 0, 1e-6);
        switch (fault)
        {
            case 1:
                Assert.Equal(0.477, lean, 0.001);
                Assert.All(feet, force => Assert.True(force > 1));
                break;
            case 2:
                Assert.True(lean > 3, $"{lean}");
                break;
            case 5:
                // It falls on its body: the lower corner is 170 mm behind the two feet and 4 mm over the plate.
                Assert.Equal(Math.Atan(4 / 170.0) * 180 / Math.PI, lean, 0.01);
                Assert.True(body > 1);
                break;
            case 3:
                // Down the slope: (sin 5 - 0.05 cos 5) g t t / 2.
                Assert.Equal(9.81 * (Math.Sin(Math.PI / 36) - 0.05 * Math.Cos(Math.PI / 36)) * 0.02, move, 1e-6);
                break;
            default:
                Assert.Equal(1.5 * 9.81 * Math.Cos(Math.PI / 36), body, 0.001);
                Assert.All(feet, force => Assert.Equal(0, force, 1e-9));
                break;
        }
    }

    // Two cubes, one with an edge up and one with an edge down across it. No corner is near the other cube.
    private static (SolidStep Step, double Touch) Edges(double gap)
    {
        var (half, touch) = (Math.PI / 8, Side * Math.Sqrt(2));
        var (cube, mass) = (SolidScenes.Block(new(Side, Side, Side)), Solid(0.1, new(Side, Side, Side)));
        return (new(
            [new(Alone(mass, default, new(Math.Cos(half), Math.Sin(half), 0, 0)), true), new(Alone(mass, new(0, 0, touch + gap), new(Math.Cos(half), 0, Math.Sin(half), 0)), true)],
            [new("lower", new(0, 0), cube), new("upper", new(1, 0), cube)], [new(1, 0, 0.3, ValueState.Standard, 0)], []), touch);
    }

    [Fact]
    public void An_Edge_That_Falls_Across_An_Edge_Stops_There()
    {
        var (motion, touch) = Edges(0.001);
        var end = Run(motion, motion.Start([[], []], [new double[6], [0, 0, -1, 0, 0, 0]]), 0.01, 2);
        Assert.Equal(touch, Place(end, 1).Z - Place(end).Z, 1e-7);

        // The two cubes fall together, and each one has half of the speed.
        Assert.All(end.Groups, group => Assert.Equal(-0.5 - 9.81 * 0.01, group.Speeds[2], 1e-6));
    }

    [Theory]
    [InlineData(-0.00005)]
    [InlineData(-0.005)]
    public void An_Edge_Inside_An_Edge_Gives_No_Number_And_The_Names_Of_The_Parts(double gap)
    {
        var (motion, _) = Edges(gap);
        Assert.Null(motion.Next(Start(motion), 0.01, out var fault));
        Assert.Equal(MotionFault.Limits, fault);
        Assert.Equal(new("upper", "lower", null), motion.Unknown);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(14)]
    [InlineData(16)]
    public void A_Ball_Falls_Through_A_Hole_That_Is_Larger(double radius)
    {
        var motion = BallOnPlate(radius / 1000);
        var end = Run(motion, Start(motion), 0.15, 30);
        if (radius < 15)
            Assert.True(Place(end, 1).Z < -0.03);
        else
            Holds("GND-38", "radius 16 mm: height of its centre", 1000 * Place(end, 1).Z + 5);
    }

    [Fact]
    public void Three_Turned_Cubes_Stand_On_Each_Other()
    {
        var motion = Cubes(5, (0, 0, 0), (0.005, 0.003, 30), (-0.004, 0.006, -20));
        var start = Start(motion);
        var end = Run(motion, start, 1, 50);
        for (var cube = 0; cube < 3; cube++)
            Holds("GND-40", "move of each cube", 1000 * (Place(end, cube) - Place(start, cube)).Length());
        Slope(5, 0, out var normal);
        Holds("GND-40", "force on the slope", SolidScenes.ForceOf(end, 0).Dot(normal));
        Holds("GND-40", "force between the first and the second cube", SolidScenes.ForceOf(end, 1).Dot(normal));
        Holds("GND-40", "force between the second and the third cube", SolidScenes.ForceOf(end, 2).Dot(normal));
    }

    // No corner is in the other part: the four upright edges of the cube go through the plate.
    [Fact]
    public void A_Part_That_Goes_Through_Another_One_Gives_No_Number()
    {
        var motion = OnPlate(0, Plate(), Solid(0.1, new(Side, Side, Side)), Block(new(Side, Side, Side)), new(0.01, 0, -0.005), 10);
        Assert.Null(motion.Next(Start(motion), 0.01, out var fault));
        Assert.NotNull(fault);
    }

    // The cube starts 0.05 mm inside the plate, and it is out before the end of the step.
    [Fact]
    public void A_Part_That_Starts_Inside_And_Goes_Out_Gives_No_Number()
    {
        var motion = OnPlate(0, Plate(), Solid(0.1, new(Side, Side, Side)), Block(new(Side, Side, Side)), new(0.01, 0, Side / 2 - 0.00005), 0);
        Assert.Null(motion.Next(motion.Start([[], []], [[], [0, 0, 0.3, 0, 0, 0]]), 0.01, out var fault));
        Assert.Equal(MotionFault.Limits, fault);
    }

    // A ball in the middle of a block is far from each face and from each edge.
    [Fact]
    public void A_Ball_That_Is_Wholly_Inside_A_Block_Gives_No_Number()
    {
        var motion = OnPlate(0, Block(new(1, 1, 1)), Solid(0.1, new(Side, Side, Side)), new([], [], [new("ball", default, 0.01)]), new(0, 0, 0.005), 0);
        Assert.Null(motion.Next(Start(motion), 0.01, out var fault));
        Assert.NotNull(fault);
    }

    // The edges of the two cubes lie exactly in the faces of each other, so no edge has its middle inside.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(20)]
    [InlineData(39)]
    public void Two_Equal_Cubes_That_Start_In_Each_Other_Give_No_Number(double along)
    {
        Refuses(Block(new(Side, Side, Side)), new(Side, Side, Side), default, new(along / 1000, 0, 0), NoTurn, [0.5, 0, 0, 0, 0, 0]);
    }

    // Two equal parts at one place. A rounding of 1e-17 m puts each edge outside the box of the other part.
    [Theory]
    [InlineData(40, 40, 35, 0, 0, 0, true)]
    [InlineData(25, 30, 20, 170.98160142590368, 185.35589314315277, -44.85622637199993, false)]
    public void Two_Equal_Boxes_At_One_Place_Give_No_Number(double along, double across, double high, double x, double y, double z, bool isTurned)
    {
        var (size, place) = (new Vector3D(along, across, high) * 0.001, new Vector3D(x / 1000, y / 1000, z / 1000));
        Refuses(Block(size), size, place, place, isTurned ? new(Math.Sqrt(0.5), 0, 0, Math.Sqrt(0.5)) : NoTurn, [0, 0, 0.1, 0, 0, 0]);
    }

    // The faces of a sharp edge look almost in opposite ways, so a small move along both normals goes only a little deeper.
    [Fact]
    public void Two_Equal_Parts_With_Sharp_Edges_That_Start_In_Each_Other_Give_No_Number()
    {
        Vector3D[] corners = [new(-0.025, 0, -0.015), new(0.025, 0, -0.015), new(0, -0.02, 0.015), new(0, 0.02, 0.015)];
        int[][] sides = [[0, 1, 2], [1, 0, 3], [2, 3, 0], [3, 2, 1]];
        SolidShape sharp = new(corners, [.. sides.Select((side, i) => new ShapeFace($"side {i}", (corners[side[1]] - corners[side[0]]).Cross(corners[side[2]] - corners[side[0]]).Unit(), [side]))]);
        Refuses(sharp, new(0.05, 0.04, 0.03), default, new(-0.005, 0, 0), NoTurn, [-0.15, 0, 0, 0, 0, 0]);
    }

    private static void Refuses(SolidShape shape, Vector3D size, Vector3D first, Vector3D second, UnitQuaternion turn, double[] speeds)
    {
        var mass = Solid(0.1, size);
        var motion = new SolidStep([new(Alone(mass, first, NoTurn, new(0, 0, 0)), false), new(Alone(mass, second, turn, new(0, 0, 0)), true)],
            [new("first", new(0, 0), shape), new("second", new(1, 0), shape)], [new(1, 0, 0.3, ValueState.Standard, 0)], []);
        Assert.Null(motion.Next(motion.Start([[], []], [[], speeds]), 0.001, out var fault));
        Assert.Equal(MotionFault.Limits, fault);
        Assert.Equal(new("second", "first", null), motion.Unknown);
    }

    // The two rims of the wheel lie exactly in the two sides of the plate, or one of them does.
    [Theory]
    [InlineData(0.01)]
    [InlineData(0.02)]
    public void A_Wheel_With_A_Rim_In_A_Side_Of_A_Plate_That_It_Goes_Through_Gives_No_Number(double width)
    {
        SolidShape wheel = new([], [], [new("rim 1", new(0, 0, -width / 2), 0.02, new(0, 0, 1)), new("rim 2", new(0, 0, width / 2), 0.02, new(0, 0, 1))], [new("side", default, 0.023)]);
        var motion = OnPlate(0, Plate(), Solid(0.1, new(Side, Side, width)), wheel, new(0, 0, width / 2 - 0.01), 0);
        Assert.Null(motion.Next(Start(motion), 0.001, out var fault));
        Assert.NotNull(fault);
    }

    // An edge of the box comes 2e-10 m from the end of an edge of the other part, so it is not a real place, and the box went 0.12 mm in. The places come from a random run.
    [Fact]
    public void An_Edge_That_Goes_In_Almost_At_The_End_Of_Another_Edge_Gives_No_Number()
    {
        var open = Prism([[new(-0.025, -0.025, 0), new(0.025, -0.025, 0), new(0.025, 0.025, 0), new(0.01, 0.025, 0), new(0.01, -0.01, 0), new(-0.01, -0.01, 0), new(-0.01, 0.025, 0),
            new(-0.025, 0.025, 0)]], 0.02);
        var motion = new SolidStep(
            [new(Alone(Solid(0.05, new(0.05, 0.05, 0.02)), default, new(0.7071194037285098, 0.0010256692958842846, -0.0010256709582168548, 0.7070926706395833)), true),
                new(Alone(Solid(0.006, new(0.03, 0.01, 0.02)), new(-0.00999999555883538, 8.053490956694135E-11, 0.026076249130918404),
                    new(0.7069740928146071, -1.723843020279717E-07, 0.7072394446641799, -1.8953649525193932E-07)), true)],
            [new("open", new(0, 0), open), new("box", new(1, 0), Block(new(0.03, 0.01, 0.02)))], [new(1, 0, 0.25, ValueState.Standard, 0.6)], []);
        var state = motion.Start([[], []], [new double[6], [0.5, -0.5, -1, -1.1269674128999878E-08, -6.79770091988441E-05, 3.992317494649111E-06]]);
        MotionFault? fault = null;
        while (fault is null && state.Time < 0.0225)
            state = motion.Next(state, state.Time + 0.001, out fault)?[^1].End ?? state;
        Assert.Equal(MotionFault.Limits, fault);
        Assert.Equal(new("box", "open", null), motion.Unknown);
    }

    [Fact]
    public void An_Stl_Wheel_Gives_No_Word_Until_A_Person_Says_What_It_Is()
    {
        var sides = Wheel(false, true);
        Assert.Null(sides.Next(Start(sides), 0.01, out var fault));
        Assert.Equal(MotionFault.LooksRound, fault);
        Assert.Equal(("wheel", "floor"), (sides.Unknown!.First, sides.Unknown.Second));
        Assert.StartsWith("side", sides.Unknown.Face);

        var wheel = Wheel(true, false);
        var start = Start(wheel);
        Holds("GND-43", "after 'C'est une roue': move of the centre", 1000 * (Place(Run(wheel, start, 0.5, 50)) - Place(start)).Length());
    }
}
