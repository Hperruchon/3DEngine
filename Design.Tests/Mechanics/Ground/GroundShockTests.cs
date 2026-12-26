using System.Text.Json;
using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Tests.Governance;
using Design.Values;
using static Design.Tests.Mechanics.Ground.GroundScenes;

namespace Design.Tests.Mechanics.Ground;

// The shocks (row S7.9) against the cases GND-14 to GND-21, GND-36 and GND-45. The program eng/long-cases has all the shocks of GND-19 and GND-20.
public class GroundShockTests(Xunit.Abstractions.ITestOutputHelper output)
{
    private static readonly double Spoke = Math.PI / 8;
    private static readonly Vector3D BoxSize = new(0.04, 0.01, 0.02);

    private static JsonElement Answer(string name, string answer)
    {
        using var file = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", "Ground", name + ".json"));
        return file.RootElement.GetProperty("answers").EnumerateArray().Single(one => one.GetProperty("name").GetString() == answer).Clone();
    }

    private void Holds(string name, string answer, double found)
    {
        output.WriteLine($"{name} {answer}: {found:R}");
        var expected = Answer(name, answer);
        Assert.Equal(expected.GetProperty("value").GetDouble(), found, expected.GetProperty("tolerance").GetDouble());
    }

    // A ball with the bounce 0.8 falls from 1 m, and it comes to rest.
    private static GroundStep Ball()
    {
        const double inertia = 0.4 * 0.1 * 0.02 * 0.02;
        return new([new(Alone(new(0.1, default, new(inertia, inertia, inertia, 0, 0, 0)), new(0, 0, 1.02), NoTurn), true)],
            [new("ball", new(0, 0), default, 0.02, Floor, 0.3, ValueState.Measured, Bounce: 0.8)], []);
    }

    [Fact]
    public void A_Ball_Bounces_And_Comes_To_Rest()
    {
        var ball = Ball();
        var (instants, highest, top) = (new List<double>(), new List<double>(), 0.0);
        var end = Run(ball, ball.Start([[]]), 4.3, 860, piece =>
        {
            top = Math.Max(top, Place(piece.End).Z - 0.02);
            if (!piece.IsLanding)
                return true;
            instants.Add(piece.End.Time);
            highest.Add(top);
            top = 0;
            return true;
        });
        Holds("GND-14", "instant of the fifth contact", instants[4]);
        Holds("GND-14", "instant of the rest", instants[^1]);
        Assert.InRange(highest[2] / highest[1], 0.6399, 0.6401);
        Assert.Equal(0.02, Place(end).Z, 1e-8);
        Assert.True(end.Contacts[0].IsClosed);
        Holds("GND-14", "height of a bounce for the height before", Math.Pow(instants[2] - instants[1], 2) / Math.Pow(instants[1] - instants[0], 2));
    }

    [Fact]
    public void A_Ball_That_Bounces_Has_A_Number()
    {
        // The ball is in its third jump after 1.5 s.
        var ball = Ball();
        var run = GroundRun.Of(ball, ball.Start([[]]), 1.5, 1.5, [1e-3], (piece, numbers) => numbers[0] = Place(piece.End).Z);
        var fall = Math.Sqrt(2 / 9.81);
        var (left, speed) = (1.5 - fall * (1 + 1.6), 0.64 * fall * 9.81);
        Assert.InRange(left, 0, 1.28 * fall);
        Assert.Equal(0.02 + speed * left - 9.81 * left * left / 2, run.Numbers![0], 1e-6);
    }

    // The weight ends the bounces, and the slow ones change nothing: the ball that lies still has a number.
    [Theory]
    [InlineData(0.5)]
    [InlineData(0.8)]
    [InlineData(0.9)]
    public void A_Ball_That_Came_To_Rest_Has_A_Number(double bounce)
    {
        var ball = new GroundStep([new(Alone(Solid(0.1, new(0.02, 0.02, 0.02)), new(0, 0, 0.022), NoTurn), true)],
            [new("ball", new(0, 0), default, 0.02, Floor, 0.3, ValueState.Measured, Bounce: bounce)], []);
        var run = GroundRun.Of(ball, ball.Start([[]]), 0.5, 0.5, [1e-3], (piece, numbers) => numbers[0] = Place(piece.End).Z);
        Assert.True(run.Numbers is [var height] && Math.Abs(height - 0.02) < 1e-6, $"{run.Numbers?[0]} {run.Fault}");
    }

    // A bar with a small tilt falls on one end and then on the other. Its last slow bounces are never the same in two runs, and they change nothing.
    [Fact]
    public void Slow_Bounces_Before_The_Rest_Leave_The_Number()
    {
        GroundPoint[] ends = [.. new[] { -1, 1 }.Select(side => new GroundPoint($"end {side}", new(0, 0), new(side * 0.02, 0, -0.01), 0, Floor, 0, ValueState.Measured, Bounce: 0.1))];
        var bar = new GroundStep([new(Alone(Solid(0.1, BlockSize), new(0, 0, 0.0103), new UnitQuaternion(Math.Cos(0.0025), 0, Math.Sin(0.0025), 0)), true)], ends, []);
        var run = GroundRun.Of(bar, bar.Start([[]]), 0.03, 0.03, [1e-2], (piece, numbers) => numbers[0] = Place(piece.End).Z);
        Assert.True(run.Numbers is [var height] && Math.Abs(height - 0.01) < 1e-6, $"{run.Fault}");
    }

    // A round foot that stands gets a push of rounding when another machine lands far away. It is no hit.
    [Fact]
    public void A_Round_Foot_That_Stands_Keeps_Its_Number()
    {
        const double Side = 0.1 * (3 * 0.02 * 0.02 + 0.04 * 0.04) / 12;
        var scene = new GroundStep(
            [new(Alone(new(0.1, default, new(Side, Side, 2e-5, 0, 0, 0)), new(0, 0, 0.02), NoTurn), true), new(Alone(Solid(0.1, new(0.02, 0.02, 0.02)), new(1, 0, 0.03), NoTurn), true)],
            [new("foot", new(0, 0), new(0, 0, -0.02), 0.02, Floor, 0.3, ValueState.Measured, new(0, 0, 1), 0), new("ball", new(1, 0), default, 0.02, Floor, 0.3, ValueState.Measured, Bounce: 0.5)], []);
        var run = GroundRun.Of(scene, scene.Start([[], []]), 0.1, 0.1, [1e-3], (piece, numbers) => numbers[0] = piece.End.Groups[0].Base.Position.Z);
        Assert.True(run.Numbers is [var height] && Math.Abs(height - 0.02) < 1e-9, $"{run.Fault}");
    }

    // The second way looks for another answer of the press from other starts. It finds some with much friction, and never where the proof says that there is none.
    // On a face: a block lands on the four corners of one side, so its load on each corner has many answers.
    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, false)]
    public void A_Shock_With_A_Proof_Has_No_Second_Answer(bool isOnFace, bool hasBounce)
    {
        var shocks = new RandomShocks();
        var (proved, open, others) = (0, 0, 0);
        for (var i = 1; i <= 600; i++)
        {
            var shock = shocks.Next();
            if (isOnFace)
            {
                // The corners of a square around the first place. In one of two shocks, the block does not turn before it.
                var place = shock.Places[0] with { Other = -1 };
                var side = place.Normal.Cross(Math.Abs(place.Normal.X) < 0.5 ? new(1, 0, 0) : new(0, 1, 0)).Unit() * 0.05;
                shock.Places.Clear();
                shock.Places.AddRange(new[] { side, -side, place.Normal.Cross(side), side.Cross(place.Normal) }.Select(arm => place with { Arm = place.Arm + arm }));
                if (i % 2 == 0)
                    shock.Bodies[place.Body] = shock.Bodies[place.Body] with { TurnRate = default };
            }
            var (answers, speeds, contacts) = shock.Rows();
            if (contacts.Length == 1 || ContactSolver.Solve(answers, speeds, contacts, ValueState.Typed) is not { IsSolved: true } first)
                continue;
            double[] After(double[] pushes) => [.. speeds.Select((speed, row) => speed + pushes.Select((push, column) => answers[row, column] * push).Sum())];
            var after = After(first.Pushes);
            var size = first.Pushes.Max(Math.Abs);
            var hasOther = Enumerable.Range(0, 2 * contacts.Length).Any(start =>
            {
                // One contact gets most of the load.
                double[] from = [.. speeds.Select((_, row) => row % 3 == 0 ? size * (row / 3 == start / 2 ? 3 : start % 2) : 0)];
                return ContactSolver.Solve(answers, speeds, contacts, ValueState.Typed, from) is { IsSolved: true } found && After(found.Pushes).Zip(after, (one, two) => Math.Abs(one - two)).Max() > 1e-4;
            });
            var isProved = GroundShock.HasOneAnswer(answers, speeds, contacts, [.. contacts.Select(_ => hasBounce ? 0.5 : 0)], first.Pushes, [.. contacts.Select((_, i) => isOnFace ? 0 : i)], ValueState.Typed, 0);
            Assert.False(isProved && hasOther, $"shock {i}");
            (proved, open, others) = (proved + (isProved ? 1 : 0), open + (isProved ? 0 : 1), others + (hasOther ? 1 : 0));
        }
        Assert.True(proved > 50 && open > 50 && others > 0, $"{proved} {open} {others}");
    }

    // A block of 0.1 kg lands flat and slides, and one corner bounces. The press can go around this corner, so its push is 0 in one answer and not in another one: the
    // return then differs. A slower shock has no bounce, and its speeds are the only ones.
    [Theory]
    [InlineData(0.5, false)]
    [InlineData(0.005, true)]
    public void A_Corner_That_Bounces_Has_No_Proof_When_Its_Push_Is_Zero(double speed, bool isProved)
    {
        (double X, double Y)[] corners = [(-0.03, 0.02), (0.03, 0.02), (0.03, -0.02), (-0.03, -0.02)];
        double[][] rows = [.. corners.SelectMany(at => new[] { new Vector3D(0, 0, 1), new(1, 0, 0), new(0, 1, 0) }.Select(axis =>
        {
            var turn = new Vector3D(at.X, at.Y, -0.01).Cross(axis);
            return new[] { axis.X, axis.Y, axis.Z, turn.X, turn.Y, turn.Z };
        }))];
        double[] one = [10, 10, 10, 60000, 30000, 23000];
        var answers = new double[12, 12];
        for (var row = 0; row < 12; row++)
            for (var column = 0; column < 12; column++)
                answers[row, column] = Enumerable.Range(0, 6).Sum(at => rows[row][at] * one[at] * rows[column][at]);
        double[] speeds = [.. rows.Select(row => 0.3 * row[0] - speed * row[2])];
        Push[] contacts = [.. corners.Select(_ => new Push(PushKind.Contact, 0.05))];

        var even = ContactSolver.Solve(answers, speeds, contacts, ValueState.Typed);
        Assert.True(even.IsSolved);
        // The load that goes from corner to corner takes the push of the first corner away. The four corners slide in the same way, so the friction goes with it.
        double[] press = [.. even.Pushes.Select((push, row) => push - (row / 3 % 2 == 0 ? 1 : -1) * even.Pushes[row % 3])];
        Assert.True(press[0] == 0 && new[] { 3, 6, 9 }.All(row => press[row] > 0));
        Assert.Equal(isProved, GroundShock.HasOneAnswer(answers, speeds, contacts, [0.5, 0, 0, 0], press, [0, 0, 0, 0], ValueState.Typed));
        Assert.True(GroundShock.HasOneAnswer(answers, speeds, contacts, [0, 0, 0, 0], press, [0, 0, 0, 0], ValueState.Typed));
    }

    // Nothing brings the block back to the wall, so also a bounce of a slow shock changes its place: the word cannot forget it.
    [Theory]
    [InlineData(0.0099)]
    [InlineData(0.0101)]
    public void A_Slow_Bounce_From_A_Wall_Is_Not_Forgotten(double speed)
    {
        var size = new Vector3D(0.04, 0.04, 0.04);
        GroundStep Block(double? bounce) => new([new(Alone(Solid(1, size), default, NoTurn, new Vector3D(0, 0, 0)), true)],
            [new("front", new(0, 0), new(0.02, 0, 0), 0, new(null, new(0.022, 0, 0), new(-1, 0, 0)), 0, ValueState.Measured, Bounce: bounce)], []);
        SettledMotion Way(double? bounce) => GroundRun.Of(Block(bounce), Block(bounce).Start([[]], [[speed, 0, 0, 0, 0, 0]]), 0.3, 0.3, [1e-4], (piece, numbers) => numbers[0] = Place(piece.End).X);
        var exact = 0.002 - 0.9 * speed * (0.3 - 0.002 / speed);
        var run = Way(0.9);
        Assert.True(run.Numbers is null ? speed < GroundShock.Slow : Math.Abs(run.Numbers[0] - exact) < 1e-6, $"{run.Numbers?[0]} for {exact}");
        Assert.Null(Way(null).Numbers);
    }

    // A round foot that is almost flat falls on its end. Two of its places that hit one after the other make it turn, and all of them together do not.
    [Theory]
    [InlineData(0)]
    [InlineData(2e-4)]
    public void A_Round_End_That_Falls_Flat_Has_No_Number(double tilt)
    {
        var size = new Vector3D(0.04, 0.04, 0.04);
        var foot = new GroundStep([new(Alone(Solid(0.1, size), new(0, 0, 0.04), new UnitQuaternion(Math.Cos(tilt / 2), 0, Math.Sin(tilt / 2), 0)), true)],
            [new("end", new(0, 0), new(0, 0, -0.02), 0.02, Floor, 0.3, ValueState.Measured, Axis: new(0, 0, 1), Bounce: 0.5)], []);
        var run = GroundRun.Of(foot, foot.Start([[]]), 0.09, 0.09, [5e-4], (piece, numbers) => numbers[0] = Place(piece.End).Z);
        Assert.Equal((null, MotionFault.Twist), (run.Numbers, run.Fault));
    }

    // A block tips back from one edge, and comes to stand on its foot.
    [Fact]
    public void A_Block_Tips_Back_On_Its_Foot()
    {
        const double Tilt = 5.6549662370 * Math.PI / 180;
        var size = new Vector3D(0.04, 0.04, 0.2);
        var turn = new UnitQuaternion(Math.Cos(Tilt / 2), 0, Math.Sin(Tilt / 2), 0);
        var edge = turn * new Vector3D(0.02, 0, -0.1);
        var block = new GroundStep([new(Alone(Solid(1, size), -edge, turn), true)], [.. Corners(0, size, Floor, 0.6)], []);
        GroundPiece? shock = null;
        Run(block, block.Start([[]]), 0.2, 200, piece => (shock ??= piece.IsLanding ? piece : null) is null);
        Holds("GND-15", "instant of the first flat contact", shock!.End.Time);
        Holds("GND-15", "turning speed after the shock for the speed before", shock.End.Groups[0].Speeds[4] / shock.Start.Groups[0].Speeds[4]);

        // Another order of the corners makes the block rock, so it depends on the order.
        Assert.True(shock.DependsOnOrder);
    }

    // The wheel of the cases: eight spokes of 1 m and no rim, on a slope of 0.08 rad. The weight has the slope in it, so the floor is level.
    private static GroundStep Wheel(double inertia) => new(
        [new(Alone(new(1, default, new(inertia, inertia, inertia, 0, 0, 0)), new(0, 0, Math.Cos(Spoke)), NoTurn, new Vector3D(Math.Sin(0.08), 0, -Math.Cos(0.08)) * 9.8), true)],
        [.. Enumerable.Range(0, 8).Select(i => new GroundPoint($"spoke {i}", new(0, 0), new Vector3D(Math.Sin((2 * i + 1) * Spoke), 0, -Math.Cos((2 * i + 1) * Spoke)), 0, Floor, 0.6,
            ValueState.Measured, Bounce: 0))], []);

    // Just after a shock: the wheel turns around its front spoke, which touches the floor.
    private static GroundState Rolls(GroundStep wheel, double speed) =>
        wheel.Start([[]], [[speed * Math.Cos(Spoke), 0, speed * Math.Sin(Spoke), 0, speed, 0]]);

    private static List<double> Shocks(GroundStep wheel, double speed, double duration, int most, int steps = 500)
    {
        var found = new List<double>();
        Run(wheel, Rolls(wheel, speed), duration, (int)(duration * steps), piece =>
        {
            if (piece.IsLanding)
                found.Add(piece.End.Groups[0].Speeds[4]);
            return found.Count < most;
        });
        return found;
    }

    [Fact]
    public void A_Wheel_With_No_Rim_Rolls_Down()
    {
        var speeds = Shocks(Wheel(0.25), 1.2, 4, 5, 1000);
        for (var i = 1; i <= 5; i++)
            Holds("GND-16", $"0.25: speed after shock {i}", speeds[i - 1]);
    }

    [Theory]
    [InlineData("0.25", -1)]
    [InlineData("0.25", 1)]
    [InlineData("0.02", -1)]
    [InlineData("0.02", 1)]
    public void A_Wheel_With_No_Rim_Has_A_Final_Speed(string inertia, int side)
    {
        var wheel = Wheel(double.Parse(inertia, System.Globalization.CultureInfo.InvariantCulture));

        // A step makes a speed below the final speed larger, and a speed above it smaller. The error goes with the size of the steps, so two sizes remove it.
        var final = Answer("GND-16", inertia + ": final speed");
        var speed = final.GetProperty("value").GetDouble() + side * final.GetProperty("tolerance").GetDouble();
        Assert.Equal(-side, Math.Sign(2 * Shocks(wheel, speed, 3, 1, 1000)[0] - Shocks(wheel, speed, 3, 1)[0] - speed));
    }

    [Fact]
    public void A_Wheel_With_No_Rim_Needs_A_Speed_To_Roll()
    {
        var wheel = Wheel(0.02);
        var smallest = Answer("GND-16", "0.02: smallest speed at the start that rolls");
        var (middle, error) = (smallest.GetProperty("value").GetDouble(), smallest.GetProperty("tolerance").GetDouble());
        foreach (var (speed, rolls) in new[] { (0.95, false), (middle - error, false), (middle + error, true), (1.0, true) })
            Assert.Equal(rolls, Shocks(wheel, speed, 3, 1) is [> 0]);
    }

    [Fact]
    public void A_Wheel_With_No_Inertia_Is_Refused()
    {
        var wheel = Wheel(0);
        Assert.Null(wheel.Next(Rolls(wheel, 1), 0.001, out var fault));
        Assert.Equal(MotionFault.AlmostNoMass, fault);
        Assert.Equal(Verdict.NotVerified, GroundRun.WordWithout(MotionFault.AlmostNoMass));

        // The formula is the limit of the wheels with an inertia. A wheel with almost none agrees with it.
        double Smallest(double inertia) => Math.Sqrt(2 * 9.8 * (1 - Math.Cos(Spoke - 0.08)) / (1 + inertia));
        Holds("GND-17", "smallest speed at the start that rolls", Smallest(0));
        Holds("GND-16", "0.02: smallest speed at the start that rolls", Smallest(0.02));
        var light = Wheel(1e-6);
        Assert.Equal((false, true), (Shocks(light, Smallest(0) - 0.00145, 3, 1) is [> 0], Shocks(light, Smallest(0) + 0.00145, 3, 1) is [> 0]));
    }

    [Fact]
    public void The_First_Shocks_Of_The_Whole_Law_Give_No_Energy()
    {
        var shocks = new RandomShocks();
        var (open, most) = (0, 0.0);
        var found = new List<double>();
        for (var i = 1; i <= 500; i++)
        {
            var fault = shocks.Next().ShockFault(out var isSolved, out var closing, found);
            Assert.True(fault is null, $"shock {i}: {fault}");
            (open, most) = (open + (isSolved ? 0 : 1), isSolved ? Math.Max(most, closing) : most);
        }
        Assert.True(open <= Answer("GND-19", "first 500 shocks: shocks with no solution").GetProperty("atMost").GetDouble());
        Assert.True(most <= Answer("GND-20", "largest closing speed of a contact after a solved shock").GetProperty("atMost").GetDouble());
        // The same bits on each system of the pipeline.
        Assert.Equal("D692EF509C86C786", Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(found.SelectMany(BitConverter.GetBytes).ToArray()))[..16]);
    }

    // A flat box falls on two corners at one instant. Nobody knows which shock comes first.
    [Fact]
    public void Two_Shocks_At_One_Instant_Depend_On_Their_Order()
    {
        GroundPoint[] corners = [.. new[] { -1, 1 }.Select(side => new GroundPoint($"corner {side}", new(0, 0), new(side * 0.02, 0, -0.01), 0, Floor, 0, ValueState.Measured, Bounce: 0.5))];
        var box = new GroundStep([new(Alone(Solid(0.1, BoxSize), new(0, 0, 0.01), NoTurn, new Vector3D(0, 0, 0)), true)], corners, []);
        var start = box.Start([[]], [[0, 0, -1, 0, 0, 0]]);
        (double Up, double Turning) After(ShockOrder order)
        {
            var landing = box.InOrder(order).Next(start, 1e-5, out _)![0];
            Assert.Equal((true, order == ShockOrder.Together), (landing.IsLanding, landing.DependsOnOrder));
            return (landing.End.Groups[0].Speeds[2], landing.End.Groups[0].Speeds[4]);
        }
        var (together, left, right) = (After(ShockOrder.Together), After(ShockOrder.FirstToLast), After(ShockOrder.LastToFirst));
        Holds("GND-21", "two corners together: speed up", together.Up);
        Holds("GND-21", "two corners together: turning speed", together.Turning);
        Holds("GND-21", "one after the other: speed up", left.Up);
        Assert.Equal(left.Up, right.Up, 1e-9);
        // The case counts a turn as positive when the right corner goes up.
        Holds("GND-21", "one after the other, left corner first: turning speed", -left.Turning);
        Holds("GND-21", "one after the other, right corner first: turning speed", -right.Turning);

        SettledMotion Up(double margin) => GroundRun.Of(box, start, 0.005, 0.005, [margin], (piece, numbers) => numbers[0] = piece.End.Groups[0].Speeds[2]);
        var run = Up(0.1);
        Assert.Equal((null, MotionFault.Shock), (run.Numbers, run.Fault));
        Assert.Equal(Answer("GND-21", "the choice of the order decides: word").GetProperty("verdict").GetString(), GroundRun.WordWithout(run.Fault!.Value).ToString().ToLowerInvariant());
        // Far from its limit, each order gives the same word.
        Assert.Equal(0.5, Up(0.2).Numbers![0], 1e-9);
    }
}
