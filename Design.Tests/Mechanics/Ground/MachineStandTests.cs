using System.Text.Json;
using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Tests.Governance;
using Design.Values;
using static Design.Tests.Mechanics.Ground.GroundScenes;

namespace Design.Tests.Mechanics.Ground;

// Does a machine stand, and the friction that it needs (row S7.4), against the cases GND-03, 04, 12, 25, 46, 47 and 51.
public class MachineStandTests(Xunit.Abstractions.ITestOutputHelper output)
{
    private static readonly Vector3D HighBlock = new(0.04, 0.04, 0.2);

    private static JsonElement Expected(string name, string answer)
    {
        using var file = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", "Ground", name + ".json"));
        return file.RootElement.GetProperty("answers").EnumerateArray().Single(one => one.GetProperty("name").GetString() == answer).Clone();
    }

    private void Holds(string name, string answer, double? found)
    {
        output.WriteLine($"{name} {answer}: {found:R}");
        var expected = Expected(name, answer);
        Assert.Equal(expected.GetProperty("value").GetDouble(), found!.Value, expected.GetProperty("tolerance").GetDouble());
    }

    private static void Says(string name, string answer, Verdict word) =>
        Assert.Equal(Expected(name, answer).GetProperty("verdict").GetString(), word.ToString().ToLowerInvariant());

    private static StandPoint Foot(GroundPoint point, double? most) => new(point, most, true);

    // A block that stands on its four lower corners. With a value that the person typed, the friction is not lower and not higher.
    private static StandAnswer Block(double mass, Vector3D size, double friction, double degrees = 0, ValueState status = ValueState.Typed, double? most = null, ForceRecord? push = null)
    {
        var turn = Slope(degrees, 0, out var normal);
        return MachineStand.Of(Alone(Solid(mass, size), normal * (size.Z / 2), turn), [],
            [.. Corners(0, size, new(null, default, normal), friction).Select(point => Foot(point with { Status = status }, most))], [], push is { } one ? [one] : []);
    }

    private static double Changes(double low, double high, Func<double, bool> isLow)
    {
        while (high - low > 1e-9)
            (low, high) = (low + high) / 2 is var middle && isLow(middle) ? (middle, high) : (low, middle);
        return low;
    }

    [Fact]
    public void A_High_Block_Tips_Before_It_Slips()
    {
        var tips = Changes(0, 45, degrees => Block(1, HighBlock, 0.3, degrees).Margin > 0);
        var slips = Changes(0, 45, degrees => Block(1, HighBlock, 0.3, degrees).Friction < 0.3);
        Holds("GND-03", "slope where it tips", tips);
        Holds("GND-03", "slope where it would slip", slips);
        Assert.Equal((Verdict.Good, StandLimit.None), Word(Block(1, HighBlock, 0.3, tips - 0.3, most: 0.3)));
        Assert.Equal((Verdict.Refused, StandLimit.Tips), Word(Block(1, HighBlock, 0.3, tips + 0.3, most: 0.3)));
        Assert.Equal((Verdict.Refused, StandLimit.Slips), Word(Block(1, HighBlock, 0.15, tips - 0.3, most: 0.15)));
    }

    private static (Verdict, StandLimit) Word(StandAnswer answer) => (answer.Word, answer.Limit);

    private static ForceRecord Push(double size, double height, ValueState status = ValueState.Typed) =>
        new(0, null, new(-0.02, 0, height - 0.1), new(size, 0, 0), default, null, null, null, "push", status);

    [Fact]
    public void A_Push_Slides_Or_Tips_A_Block()
    {
        StandAnswer Pushed(double size, double height) => Block(1, HighBlock, 0.3, most: 0.3, push: Push(size, height));
        Holds("GND-04", "50 mm: slips above", Changes(0, 9, size => Pushed(size, 0.05).Friction < 0.3));
        Holds("GND-04", "50 mm: would tip above", Changes(0, 9, size => Pushed(size, 0.05).Margin > 0));
        Holds("GND-04", "150 mm: tips above", Changes(0, 9, size => Pushed(size, 0.15).Margin > 0));
        Assert.Equal((Verdict.Good, StandLimit.None), Word(Pushed(2.9, 0.05)));
        Assert.Equal((Verdict.Refused, StandLimit.Slips), Word(Pushed(3.0, 0.05)));
        Assert.Equal((Verdict.Good, StandLimit.None), Word(Pushed(1.25, 0.15)));
        Assert.Equal((Verdict.Refused, StandLimit.Tips), Word(Pushed(1.40, 0.15)));
    }

    // The step says the same as the word, and the work of the push is in its account.
    [Fact]
    public void The_Step_Moves_The_Block_That_A_Push_Moves()
    {
        (double Move, double Lean, double Error) Run(double size, double height)
        {
            var block = new GroundStep([new(Alone(Solid(1, HighBlock), new(0, 0, 0.1), NoTurn), true)], [.. Corners(0, HighBlock, Floor, 0.3)], [], [new(0, Push(size, height))]);
            var work = 0.0;
            var kinetic = 0.0;
            var end = GroundScenes.Run(block, block.Start([[]]), 0.3, 300, piece =>
            {
                (work, kinetic) = (work + piece.Work.Weight + piece.Work.Pushes + piece.Work.Landings + piece.Work.Corrections, piece.Kinetic);
                return true;
            });
            return (1000 * Place(end).X, (end.Groups[0].Base.Turn * new Vector3D(0, 0, 1)).X, work - kinetic);
        }

        var (stays, slides, tips) = (Run(2.9, 0.05), Run(3.0, 0.05), Run(1.40, 0.15));
        Holds("GND-04", "50 mm, 2.9 N: move in 0.3 s", stays.Move);
        Holds("GND-04", "50 mm, 3.0 N: move in 0.3 s", slides.Move);
        Assert.InRange(slides.Lean, -1e-9, 1e-9);
        Assert.InRange(Run(1.25, 0.15).Lean, -1e-6, 1e-6);
        Assert.True(tips.Lean > 0.01);
        Assert.All(new[] { stays, slides, tips }, run => Assert.InRange(run.Error, -2e-5, 2e-5));
    }

    [Fact]
    public void Nobody_Knows_How_Four_Feet_Share_A_Load()
    {
        var points = Corners(0, new(0.2, 0.24, 0), Floor, 0.3).Select(point => Foot(point, null)).ToArray();
        var table = MachineStand.Of(Alone(Solid(1.5, new(0.2, 0.2, 0.1), new(0, 0, 0.1)), default, NoTurn), [], points, [], []);
        Assert.Equal(4, table.Feet.Count);
        Assert.All(table.Feet, foot =>
        {
            Assert.InRange(foot.Low!.Value, 0, 1e-9);
            Assert.InRange(foot.High!.Value, 7.3575 - 1e-9, 7.3575 + 1e-9);
        });
    }

    // The robot of GND-25: a body with no size, and three legs with no mass. The axis of each motor is at the height of the feet and goes forward.
    private static StandAnswer Robot(double lever, double degrees = 0, double shorter = 0, double forward = 0, double friction = 0.30, double rated = 0.4903325, double middleFoot = 0,
        double lastFoot = -0.12, double belly = 0.004)
    {
        var turn = Slope(degrees, 0, out var normal);
        var plane = new GroundPlane(null, default, normal);
        var axis = UnitQuaternion.About(new(0, 1, 0), Math.PI / 2);
        (double X, double Y)[] feet = [(-0.1, 0.12), (middleFoot, lastFoot), (0.1, 0.12)];
        var legs = feet.Select((foot, i) => new LinkedJoint("leg " + i, JointKind.Pivot, 0, i + 1, new(new(foot.X, foot.Y - Math.Sign(foot.Y) * lever, 0), axis), new(default, axis)));
        var machine = new LinkedParts([new(Solid(1.5, new(0.1, 0.1, 0.05), new(forward, 0, 0.08)), ValueState.Typed), .. feet.Select(_ => new LinkedPart(new(0, default, default), ValueState.Typed))],
            [.. legs], 0, new(default, turn), Weight);
        StandPoint[] points =
        [
            .. feet.Select((foot, i) => Foot(new("foot " + i, new(0, i + 1), new(0, Math.Sign(foot.Y) * lever, i == 1 ? shorter : 0), 0, plane, friction, ValueState.Typed), friction)),
            .. Corners(0, new(0.1, 0.1, 0), plane, friction).Select(point => new StandPoint(point with { Centre = point.Centre + new Vector3D(0, 0, belly) }, friction, false)),
        ];
        return MachineStand.Of(machine, [0, 0, 0], points, [.. feet.Select((_, i) => new StandMotor(i, new(0.9 * rated, null, 1.1 * rated, ValueState.Sheet)))], []);
    }

    [Fact]
    public void A_Robot_Stands_On_Three_Feet()
    {
        var (longer, shorter) = (Robot(0.06), Robot(0.055));
        string[] feet = ["foot (-100, 120)", "foot (0, -120)", "foot (100, 120)"];
        for (var i = 0; i < 3; i++)
        {
            Holds("GND-25", feet[i], longer.Feet[i].Low);
            Holds("GND-25", feet[i], longer.Feet[i].High);
        }
        Holds("GND-25", "margin before it tips", 1000 * longer.Margin);
        Holds("GND-25", "60 mm: effort of the motor", longer.Efforts[1].High);
        Holds("GND-25", "55 mm: effort of the motor", shorter.Efforts[1].High);
        Says("GND-25", "60 mm: word", longer.Word);
        Says("GND-25", "55 mm: word", shorter.Word);
        Assert.Equal((StandLimit.Motor, 1), (longer.Limit, longer.Place));
    }

    [Fact]
    public void One_Good_Machine_And_Six_Faults()
    {
        var good = Robot(0.055, 5);
        Holds("GND-51", "3a: foot (-100, 120)", good.Feet[0].High);
        Holds("GND-51", "3a: foot (0, -120)", good.Feet[1].High);
        Holds("GND-51", "3a: foot (100, 120)", good.Feet[2].High);
        Holds("GND-51", "3a: margin before it tips", 1000 * good.Margin);
        Holds("GND-51", "3a: effort of the motor of the foot (0, -120)", good.Efforts[1].High);
        Says("GND-51", "3a, good version: word", good.Word);

        (StandAnswer Answer, StandLimit Limit, int? Place)[] faults =
        [
            (Robot(0.055, 5, shorter: 0.002), StandLimit.Lifted, 1), (Robot(0.055, 5, forward: 0.06), StandLimit.Tips, null), (Robot(0.055, 5, friction: 0.05), StandLimit.Slips, 0),
            (Robot(0.055, 5, rated: 0.24516625), StandLimit.Motor, 1), (Robot(0.055, 5, lastFoot: 0.12), StandLimit.Tips, null), (Robot(0.055, 5, belly: -0.001), StandLimit.Touches, 3),
        ];
        for (var i = 0; i < faults.Length; i++)
        {
            Says("GND-51", $"3a, fault {i + 1}: word", faults[i].Answer.Word);
            Assert.Equal((faults[i].Limit, faults[i].Place), (faults[i].Answer.Limit, faults[i].Answer.Place));
        }
        Assert.Equal(0.477, Math.Asin(faults[0].Answer.Tilt!.Value) * 180 / Math.PI, 0.001);
    }

    // The tap "My floor grips enough" writes the number of the card. It says that the friction is not lower, and not how high it is.
    [Fact]
    public void The_Card_Gives_The_Friction_That_The_Machine_Needs()
    {
        var before = Block(0.1, BlockSize, 0, 5.5, ValueState.Supposed, 1.0);
        Assert.Equal(0.0962890481975, before.Friction!.Value, 1e-12);
        Assert.Equal((0.10, Verdict.Depends, StandLimit.Slips), (before.FrictionToType!.Value, before.Word, before.Limit));
        var after = Block(0.1, BlockSize, before.FrictionToType.Value, 5.5);
        Assert.Equal((Verdict.Good, StandLimit.None), Word(after));

        var later = Block(0.1, BlockSize, before.FrictionToType.Value, 8.5);
        Assert.Equal((0.15, Verdict.Depends, StandLimit.Slips), (later.FrictionToType!.Value, later.Word, later.Limit));

        // A published value is not for this floor, so it needs 1.2 times the need: 0.1155.
        Assert.Equal(Verdict.Depends, Block(0.1, BlockSize, 0.115, 5.5, ValueState.Published).Word);
        Assert.Equal(Verdict.Good, Block(0.1, BlockSize, 0.116, 5.5, ValueState.Published).Word);
        Assert.Equal(Verdict.NotVerified, Block(0.1, BlockSize, 1, 5.5, ValueState.Unknown).Word);
    }

    [Fact]
    public void One_Run_Is_Enough_When_Nothing_Slides()
    {
        var (word, moves) = OnSlope(0.2, 0.3, 0.6, 1.0);
        Assert.Equal((Verdict.Good, 1), (word, moves.Count));
        Holds("GND-47", "A: move at each friction", moves[0.2]);
    }

    [Fact]
    public void Each_Friction_Runs_When_The_Lowest_Slides()
    {
        var (word, moves) = OnSlope(0.1, 0.3, 0.6, 1.0);
        Says("GND-47", "B: word", word);
        Assert.Equal(4, moves.Count);
        Holds("GND-47", "B: move at 0.1", moves[0.1]);
        foreach (var friction in new[] { 0.3, 0.6, 1.0 })
            Holds("GND-47", "B: move at 0.3, 0.6 and 1.0", moves[friction]);
    }

    // The word of the frictions, and the move of the block in mm at each one that ran.
    private static (Verdict Word, Dictionary<double, double> Moves) OnSlope(params double[] frictions)
    {
        var moves = new Dictionary<double, double>();
        (Verdict, bool) Run(double friction)
        {
            var (motion, slips) = (BlockOnSlope(10, 0, friction), false);
            var end = GroundScenes.Run(motion, motion.Start([[]]), 1, friction < 0.3 ? 1000 : 250, piece =>
            {
                slips |= piece.HasSlip;
                return true;
            });
            moves[friction] = 1000 * (Place(end) - Place(motion.Start([[]]))).Dot(Downhill(10, 0));
            return (moves[friction] < 0.001 ? Verdict.Good : Verdict.Refused, slips);
        }

        return (FrictionRuns.Of(frictions, ValueState.Typed, Run).Word, moves);
    }

    // A flat face can touch only near its middle, where it does not stop a turn on itself. Four balls cannot.
    [Fact]
    public void A_Flat_Face_That_Is_Turned_Is_Not_Good()
    {
        var turns = new ForceRecord(0, null, default, default, new(0, 0, 0.08), null, null, null, "turns", ValueState.Typed);
        var size = new Vector3D(0.04, 0.04, 0.04);
        var body = Alone(Solid(1, size), new(0, 0, 0.02), NoTurn);
        StandPoint[] round = [.. Rims(new(0, 0), default, new(0, 0, 1), 0.03, 0.04, Floor, 0.6).Select(rim => Foot(rim with { Status = ValueState.Typed }, 0.6)).Take(1)];
        StandPoint[] square = [.. Corners(0, size, Floor, 0.6).Select(point => Foot(point with { Status = ValueState.Typed }, 0.6))];
        StandPoint[] balls = [.. square.Select(foot => foot with { Point = foot.Point with { Centre = foot.Point.Centre + new Vector3D(0, 0, 0.005), Radius = 0.005 } })];
        foreach (var (feet, word) in new[] { (round, Verdict.Depends), (square, Verdict.Depends), (balls, Verdict.Good) })
        {
            Assert.Equal(word, MachineStand.Of(body, [], feet, [], [turns]).Word);
            Assert.Equal(Verdict.Good, MachineStand.Of(body, [], feet, [], []).Word);
        }

        // A push that is almost at the middle gives a twist of nothing.
        var push = new ForceRecord(0, null, new(0, 1e-12, 0), new(0.5, 0, 0), default, null, null, null, "push", ValueState.Typed);
        Assert.Equal(Verdict.Good, MachineStand.Of(body, [], round, [], [push]).Word);

        // Almost no load: the twist is small, but the friction does not hold it.
        var lifts = new ForceRecord(0, null, new(0, 0, 1), new(0, 0, 9.81 * (1 - 1e-7)), new(0, 0, 2.5e-8), null, null, null, "lifts", ValueState.Typed);
        Assert.NotEqual(Verdict.Good, MachineStand.Of(body, [], balls, [], [lifts]).Word);
    }

    // Two parts that each touch along an edge. The load can be at the middle of each edge, 20 mm from the middle of the machine.
    [Fact]
    public void An_Edge_That_Is_Turned_Is_Not_Good()
    {
        var machine = new LinkedParts([new(Solid(0.5, BlockSize, new(-0.02, 0, 0.05)), ValueState.Typed), new(Solid(0.5, BlockSize, new(0.02, 0, 0.05)), ValueState.Typed)],
            [new("holds", JointKind.Fixed, 0, 1, new(default, NoTurn), new(default, NoTurn))], 0, new(default, NoTurn), Weight);
        StandPoint Point(int part, double x, double y) => Foot(new("foot", new(0, part), new(x, y, 0), 0, Floor, 0.3, ValueState.Typed), 0.3);
        StandAnswer Turned(double twist, params StandPoint[] feet) =>
            MachineStand.Of(machine, [0], feet, [], [new(0, null, default, default, new(0, 0, twist), null, null, null, "turns", ValueState.Typed)]);
        StandPoint[] edge = [Point(0, -0.02, -0.1), Point(0, -0.02, 0.1)];
        Assert.Equal((Verdict.Depends, StandLimit.Slips), Word(Turned(0.2, [.. edge, Point(1, 0.02, -0.1), Point(1, 0.02, 0.1)])));
        Assert.Equal((Verdict.Depends, StandLimit.Slips), Word(Turned(0.1, [.. edge, Point(1, 0.02, 0)])));
    }

    // Two legs push against each other as hard as the friction permits. Nobody knows how hard, so no motor is surely strong enough.
    [Fact]
    public void An_Unknown_Highest_Friction_Is_Not_Good_For_A_Motor()
    {
        StandAnswer Leg(double? most, double lowest = 1.1)
        {
            var axis = UnitQuaternion.About(new(0, 1, 0), Math.PI / 2);
            var machine = new LinkedParts([new(Solid(1, HighBlock, new(0, 0, 0.1)), ValueState.Typed), new(new(0, default, default), ValueState.Typed)],
                [new("leg", JointKind.Pivot, 0, 1, new(new(0, 0.05, 0.1), axis), new(default, axis))], 0, new(default, NoTurn), Weight);
            StandPoint Point(int part, Vector3D place, double friction) => Foot(new("foot", new(0, part), place, 0, Floor, friction, ValueState.Typed), most);
            return MachineStand.Of(machine, [0], [Point(0, new(-0.1, -0.1, 0), lowest), Point(0, new(0.1, -0.1, 0), lowest), Point(1, new(0, 0.05, -0.1), 0.3)],
                [new(0, new(0.8, null, 0.9, ValueState.Sheet))], []);
        }
        Assert.Equal((Verdict.Depends, StandLimit.Motor), Word(Leg(null)));
        Assert.Equal((Verdict.Depends, StandLimit.Motor), Word(Leg(1.5)));
        Assert.Equal((Verdict.Good, StandLimit.None), Word(Leg(0.3, 0.3)));
        Assert.Throws<ArgumentException>(() => Leg(double.PositiveInfinity));
    }

    // A foot that is 0.009 mm up lets the machine rock, and a place 1 m away goes down 0.2 mm. The number of the card counts this gap too.
    [Fact]
    public void A_Machine_That_Rocks_Touches_Far_Away()
    {
        var body = Alone(Solid(1, HighBlock), new(0, 0, 0.1), NoTurn);
        StandAnswer Rocks(double up, double friction = 0.3)
        {
            var feet = Corners(0, HighBlock, Floor, friction).Select(point => Foot(point with { Status = ValueState.Typed }, null)).ToArray();
            feet[0] = feet[0] with { Point = feet[0].Point with { Centre = feet[0].Point.Centre + new Vector3D(0, 0, up) } };
            return MachineStand.Of(body, [], [.. feet, new(new("belly", new(0, 0), new(1, 0, -0.09989), 0, Floor, 0.3, ValueState.Typed), null, false)], [], [new(0, null, new(0, 0, -0.1), new(0.979, 0, 0), default, null, null, null, "push", ValueState.Typed)]);
        }
        Assert.Equal((Verdict.Good, StandLimit.None), Word(Rocks(0)));
        Assert.Equal((Verdict.Depends, StandLimit.Touches), Word(Rocks(9e-6)));
        Assert.Equal((0.10, 0.11), (Rocks(0).FrictionToType!.Value, Rocks(9e-6).FrictionToType!.Value));
    }

    // The distance that counts is from the middle of the load, and not from the middle of the mass.
    [Fact]
    public void A_Load_Far_From_The_Mass_Rocks_The_Machine()
    {
        var presses = new ForceRecord(0, null, new(1, 0, 0), new(0, 0, -9 * 9.81), default, null, null, null, "presses", ValueState.Typed);
        StandAnswer Loaded(double down) => MachineStand.Of(Alone(Solid(1, BlockSize), default, NoTurn), [],
            [.. Corners(0, new(0.02, 0.02, 0), Floor, 0.3).Select((point, i) => Foot(point with { Centre = point.Centre + new Vector3D(0.9, 0, i == 0 ? 9e-6 : 0) }, 0.3)),
                new(new("belly", new(0, 0), new(-1, 0, down), 0, Floor, 0.3, ValueState.Typed), null, false)], [], [presses]);
        Assert.Equal((Verdict.Depends, StandLimit.Touches), Word(Loaded(0.0022)));
        Assert.Equal((Verdict.Good, StandLimit.None), Word(Loaded(0.01)));
    }

    // A twist on itself does not move the middle of the load, so it does not tip a machine with a foot that is a little up.
    [Theory]
    [InlineData(0.6)]
    [InlineData(-0.6)]
    public void A_Twist_Does_Not_Tip_A_Machine(double twist)
    {
        var feet = Corners(0, new(0.2, 0.2, 0), Floor, 1.2).Select(point => Foot(point.Centre is { X: > 0, Y: > 0 } ? point with { Centre = point.Centre + new Vector3D(0, 0, 2e-5) } : point, 1.2)).ToArray();
        var body = Alone(Solid(1, BlockSize, new(-0.02, 0.097, 0.1)), default, NoTurn);
        var answer = MachineStand.Of(body, [], feet, [], [new(0, null, new(-0.02, 0.097, 0.1), new(3, 0, 0), new(0, 0, twist), null, null, null, "turns", ValueState.Typed)]);
        Assert.Equal(Verdict.Depends, answer.Word);
        Assert.NotNull(answer.Tilt);
    }

    [Theory]
    [InlineData(ValueState.Typed, false, Verdict.Good, Verdict.Good)]
    [InlineData(ValueState.Supposed, false, Verdict.Good, Verdict.Depends)]
    [InlineData(ValueState.Unconfirmed, false, Verdict.Good, Verdict.NotVerified)]
    [InlineData(ValueState.Typed, true, Verdict.Good, Verdict.Depends)]
    [InlineData(ValueState.Typed, true, Verdict.Refused, Verdict.Refused)]
    public void Frictions_With_No_Run_Give_No_Good_Word(ValueState state, bool slides, Verdict each, Verdict word) =>
        Assert.Equal(word, FrictionRuns.Of([0.1, 0.5], state, _ => (each, slides)).Word);

    // A cylinder on its flat end stands, and a machine with two floors, a free joint, an unknown mass or no foot gives no word.
    [Fact]
    public void A_Limit_Or_A_Missing_Number_Does_Not_Give_Good()
    {
        StandAnswer Cylinder(double lean, double hold) => MachineStand.Of(Alone(Solid(0.2, new(0.03, 0.03, 0.06)), new(0, 0, 0.03), UnitQuaternion.About(new(1, 0, 0), lean)), [],
            [.. Rims(new(0, 0), default, new(0, 0, 1), 0.02, 0.06, Floor, hold).Select((rim, i) => Foot(rim with { Status = ValueState.Typed }, hold)).Take(1)], [], []);
        Assert.Equal(Verdict.Good, Cylinder(0, 0.3).Word);
        Assert.NotEqual(Verdict.Good, Cylinder(0.002, 0.3).Word);
        Assert.NotEqual(Verdict.Good, Cylinder(0, 0).Word);

        var block = Corners(0, BlockSize, Floor, 0.3).Select(point => Foot(point, 0.3)).ToArray();
        var body = Alone(Solid(0.1, BlockSize), new(0, 0, 0.01), NoTurn);
        StandPoint[] stairs = [.. block.Take(3), block[3] with { Point = block[3].Point with { Plane = new(null, new(0, 0, -0.1), new(0, 0, 1)) } }];
        Assert.Equal((Verdict.NotVerified, StandLimit.UnknownPoint), Word(MachineStand.Of(body, [], stairs, [], [])));
        Assert.Equal((Verdict.NotVerified, StandLimit.UnknownPoint), Word(MachineStand.Of(Alone(Solid(0.1, BlockSize), new(0, 0, 1), NoTurn), [], block, [], [])));
        Assert.Equal((Verdict.NotVerified, StandLimit.UnknownPoint), Word(MachineStand.Of(Alone(Solid(0.1, BlockSize), new(0, 0, 0.009), NoTurn), [], block, [], [])));
        var unknown = new LinkedParts([new(Solid(0.1, BlockSize), ValueState.Unknown)], [], 0, new(new(0, 0, 0.01), NoTurn), Weight);
        Assert.Equal((Verdict.NotVerified, StandLimit.UnknownMass), Word(MachineStand.Of(unknown, [], block, [], [])));
        var arm = new LinkedParts([new(Solid(0.1, BlockSize), ValueState.Typed), new(Solid(0.01, new(0.01, 0.01, 0.01)), ValueState.Typed)],
            [new("arm", JointKind.Pivot, 0, 1, new(new(0, 0, 0.01), NoTurn), new(default, NoTurn))], 0, new(new(0, 0, 0.01), NoTurn), Weight);
        Assert.Equal((Verdict.NotVerified, StandLimit.UnknownJoint), Word(MachineStand.Of(arm, [0], block, [], [])));
        Assert.Equal((Verdict.Refused, StandLimit.Tips), Word(MachineStand.Of(body, [], block, [], [new(0, null, default, new(0, 0, 2), default, null, null, null, "lifts", ValueState.Typed)])));
    }
}
