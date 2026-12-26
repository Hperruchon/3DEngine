using System.Security.Cryptography;
using System.Text.Json;
using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Tests.Governance;
using Design.Values;
using static Design.Tests.Mechanics.Ground.GroundScenes;

namespace Design.Tests.Mechanics.Ground;

// The step with contact and a free base (row S7.2) against the cases GND-01, 02, 07, 09, 11, 32 and 34. The program eng/long-cases runs the whole times.
public class GroundStepTests
{
    private static JsonElement Answer(string name, string answer)
    {
        using var file = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", "Ground", name + ".json"));
        return file.RootElement.GetProperty("answers").EnumerateArray().Single(one => one.GetProperty("name").GetString() == answer).Clone();
    }

    private static void Holds(string name, string answer, double found)
    {
        var expected = Answer(name, answer);
        Assert.Equal(expected.GetProperty("value").GetDouble(), found, expected.GetProperty("tolerance").GetDouble());
    }

    // How far the block goes from rest, in mm.
    private static double Slide(double degrees, double direction, double duration, int steps)
    {
        var motion = BlockOnSlope(degrees, direction, 0.3);
        var start = motion.Start([[]]);
        return 1000 * (Place(Run(motion, start, duration, steps)) - Place(start)).Length();
    }

    [Fact]
    public void A_Block_On_A_Slope_Holds_Or_Slides()
    {
        Holds("GND-01", "move down the slope", Slide(10, 0, 2, 500));
        Holds("GND-02", "20 degrees: move", Slide(20, 0, 1, 500));
        Holds("GND-02", "16.8 degrees: move", Slide(16.8, 0, 1, 250));
        Holds("GND-02", "16.6 degrees: move", Slide(16.6, 0, 1, 250));

        var (holds, slides) = (15.0, 18.0);
        while (slides - holds > 0.001)
        {
            var middle = (holds + slides) / 2;
            (holds, slides) = Slide(middle, 0, 0.02, 5) < 1e-6 ? (middle, slides) : (holds, middle);
        }
        Holds("GND-02", "slope where the block starts to slide", holds);
    }

    // The friction is a round cone. A square one would hold more along its corners.
    [Fact]
    public void A_Block_Slides_The_Same_Way_In_Eight_Directions()
    {
        for (var direction = 0; direction < 360; direction += 45)
            Holds("GND-02", "20 degrees: move", Slide(20, direction, 1, 250));
    }

    // A ball that slides, then rolls. The settled run decides the numbers.
    [Fact]
    public void A_Ball_Slides_Then_Rolls()
    {
        var ball = new GroundStep(
            [new(Alone(new(0.1, default, new(1.6e-5, 1.6e-5, 1.6e-5, 0, 0, 0)), new(0, 0, 0.02), NoTurn), true)], [new("ball", new(0, 0), default, 0.02, Floor, 0.2, ValueState.Measured)], []);
        var run = GroundRun.Of(ball, ball.Start([[]], [[1, 0, 0, 0, 0, 0]]), 0.5, 0.5, [1e-5, 1e-4, 1e-3], (piece, numbers) =>
        {
            var force = piece.End.Contacts[0].Force;
            var part = Math.Abs(force.X) / (0.2 * force.Z);
            if (numbers[0] == 0 && part < 1 - 1e-9)
                numbers[0] = piece.Start.Time + (piece.End.Time - piece.Start.Time) * part;
            (numbers[1], numbers[2]) = (piece.End.Groups[0].Speeds[0], Place(piece.End).X);
        });
        Assert.Equal((null, ValueState.Measured), (run.Fault, run.Status));
        Holds("GND-07", "time until it rolls", run.Numbers![0]);
        Holds("GND-07", "speed when it rolls", run.Numbers[1]);
        Holds("GND-07", "move after 0.5 s", 1000 * run.Numbers[2]);
    }

    private static (double Slip, double Radius, double Speed) OnPlate(int steps)
    {
        const double radius = 0.0253302959, turns = 4 * Math.PI, speed = 0.156130999;
        static BodyMotion Plate(double time) => new(
            new Vector3D(Math.Cos(turns * time), Math.Sin(turns * time), 0) * radius, NoTurn, new Vector3D(-Math.Sin(turns * time), Math.Cos(turns * time), 0) * (radius * turns), default);
        var motion = new GroundStep([new(Alone(Solid(0.1, BlockSize), new(0, 0, 0.01), NoTurn), true)], [.. Corners(0, BlockSize, Floor with { Motion = Plate }, 0.2)], []);
        var behind = -60.6257 * Math.PI / 180;
        var (slip, over, places) = (0.0, 0.0, new List<Vector3D>());
        Run(motion, motion.Start([[]], [[-speed * Math.Sin(behind), speed * Math.Cos(behind), 0, 0, 0, 0]]), 0.75, steps, piece =>
        {
            if (piece.End.Time > 0.25)
            {
                var (own, plate) = (piece.End.Groups[0].Speeds, Plate(piece.End.Time));
                var velocity = new Vector3D(own[0], own[1], own[2]);
                (slip, over) = (slip + (velocity - plate.Velocity).Length(), over + velocity.Length());
                places.Add(Place(piece.End) - plate.Position);
            }
            return true;
        });
        var middle = places.Aggregate((one, two) => one + two) * (1.0 / places.Count);
        return (slip / places.Count, 1000 * places.Average(place => (place - middle).Length()), over / places.Count);
    }

    // The error is in proportion to the step: the friction acts on the speed at its end.
    [Fact]
    public void A_Block_Slips_On_A_Plate_That_Moves_On_A_Circle()
    {
        var (whole, half) = (OnPlate(750), OnPlate(1500));
        foreach (var (slip, radius, speed) in new[] { whole, half })
        {
            Holds("GND-11", "slip speed on the plate", slip);
            Holds("GND-11", "radius of the path on the plate", radius);
            Holds("GND-11", "speed of the block over the floor", speed);
        }
        var exact = Answer("GND-11", "slip speed on the plate").GetProperty("value").GetDouble();
        Holds("GND-11", "error at 1 ms divided by the error at 0.5 ms", (whole.Slip - exact) / (half.Slip - exact));
    }

    private static GroundStep Turner(GroundMotor motor) => new(
        [new(new LinkedParts([new(Solid(1, new(0.1, 0.1, 0.1)), ValueState.Measured), new(new(0.1, default, new(1e-4, 1e-4, 1e-4, 0, 0, 0)), ValueState.Measured)],
            [new("axis", JointKind.Pivot, 0, 1, new(default, NoTurn), new(default, NoTurn))], 0, new(default, NoTurn), Weight), false)], [], [new(0, 0, 0, motor, ValueState.Measured)]);

    [Fact]
    public void A_Motor_Turns_Its_Axis_And_Its_Brake_Acts_On_The_End_Of_The_Step()
    {
        const double free = 312.5 * Math.PI / 180;
        var motor = new GroundMotor(1.91, free, null, 0.955);
        Holds("GND-32", "B", motor.Brake);
        var axis = Turner(motor);
        Holds("GND-32", "speed after 20 steps", Run(axis, axis.Start([[0]]), 0.02, 20).Groups[0].Speeds[0]);

        // An order that no motor follows: the motor gives all that it has. Each step divides what is missing to the free speed by 1 + h B / J.
        axis = Turner(new(1.91, free, time => new(100 * time, 100, 0)));
        var end = Run(axis, axis.Start([[0]]), 0.003, 3);
        Assert.Equal(1.91, end.Efforts[1], 1e-9);
        Assert.Equal(free * (1 - 1 / Math.Pow(1 + 0.001 * motor.Brake / 1e-4, 3)), end.Groups[0].Speeds[0], 1e-9);
    }

    // A motor pushes a table of 0.4 kg with 1 m/s2, and a block of 0.1 kg stands on it. The friction 0.3 is sufficient, so the two go as one.
    [Fact]
    public void A_Motor_Follows_Its_Order_And_The_Table_Carries_The_Block()
    {
        var turn = new UnitQuaternion(Math.Sqrt(0.5), 0, Math.Sqrt(0.5), 0);
        var table = new LinkedParts([new(Solid(1, new(1, 1, 0.1)), ValueState.Measured), new(Solid(0.4, new(0.2, 0.2, 0.02)), ValueState.Measured)],
            [new("table", JointKind.Slider, 0, 1, new(default, turn), new(default, turn))], 0, new(default, NoTurn), Weight);
        var motion = new GroundStep(
            [new(table, false), new(Alone(Solid(0.1, BlockSize), new(0, 0, 0.02), NoTurn), true)], [.. Corners(1, BlockSize, new(new GroundPart(0, 1), new(0, 0, 0.01), new(0, 0, 1)), 0.3)],
            [new(0, 0, 0.05, new(5, 2, time => new(time * time / 2, time, 1)), ValueState.Measured)]);
        var end = Run(motion, motion.Start([[0], []]), 0.2, 200);
        Assert.Equal(0.02, end.Groups[0].Values[0], 1e-9);
        Assert.Equal(0.02, Place(end, 1).X, 1e-9);
        Assert.Equal(0.02, Place(end, 1).Z, 1e-9);
        Assert.Equal((0.05, 0.5 * 1 + 0.05 + 2.5 * 0.2), (-end.Efforts[0], end.Efforts[1]), (one, two) => Math.Abs(one.Item1 - two.Item1) + Math.Abs(one.Item2 - two.Item2) < 1e-6);
        Assert.Equal(0.1, end.Contacts.Sum(contact => contact.Force.X), 1e-6);
    }

    [Fact]
    public void A_Robot_With_Its_Motors_Off_Stands_On_The_Friction_Of_Its_Joints()
    {
        var (move, touches) = Release(0.3, 0.25, 250);
        Assert.Null(touches);
        Holds("GND-34", "0.3 N.m: move of the trunk in 10 s", move);
        Holds("GND-34", "0.05 N.m: the trunk touches the floor after", Release(0.05, 0.3, 300).Touches!.Value);
    }

    [Fact]
    public void A_Stack_Stands()
    {
        Holds("GND-09", "each stack: largest move in 1 s", StackMove(100, 0.1, 0, [.. Enumerable.Repeat(0.1, 10)]));
        Holds("GND-09", "each stack: largest move in 1 s", StackMove(200, 0.2, 0, 0.1, 10));
        Holds("GND-09", "each stack: largest move in 1 s", StackMove(200, 0.2, 0, 0.01, 0.01, 0.01, 10));
        Holds("GND-09", "each stack: largest move in 1 s", StackMove(200, 0.2, 10, 0.1, 10));
    }

    // The masses of all the parts with their speeds: what goes along, and what turns about the origin of the world. It uses no matrix of the step.
    internal static (Vector3D Push, Vector3D Turn, double Energy) Momentum(IReadOnlyList<BodyMass> masses, BodyMotion[] bodies)
    {
        var (push, turn, energy) = (default(Vector3D), default(Vector3D), 0.0);
        foreach (var (mass, body) in masses.Zip(bodies))
        {
            var centre = body.Turn * mass.Centre;
            var speed = body.Velocity + body.TurnRate.Cross(centre);
            var spin = mass.Inertia.TurnedBy(body.Turn) * body.TurnRate;
            push += speed * mass.Mass;
            turn += (body.Position + centre).Cross(speed * mass.Mass) + spin;
            energy += (mass.Mass * speed.Dot(speed) + spin.Dot(body.TurnRate)) / 2;
        }
        return (push, turn, energy);
    }

    // Three parts with a pivot and a slider that turn in the air, with no weight. Nothing outside acts, so the two momenta and the energy stay.
    [Fact]
    public void A_Free_Machine_Keeps_Its_Momentum_And_Its_Energy()
    {
        BodyMass[] masses = [Solid(0.5, new(0.1, 0.06, 0.04), new(0.03, -0.02, 0.01)), Solid(0.2, new(0.02, 0.12, 0.02), new(0, 0.06, 0)), Solid(0.1, new(0.03, 0.03, 0.05), new(0.01, 0, 0.02))];
        var linked = new LinkedParts([.. masses.Select(mass => new LinkedPart(mass, ValueState.Measured))],
            [
                new("pivot", JointKind.Pivot, 0, 1, new(new(0.05, 0, 0), new(0.8, 0.6, 0, 0)), new(default, NoTurn)),
                new("slider", JointKind.Slider, 0, 2, new(new(-0.05, 0, 0), new(0.6, 0, 0.8, 0)), new(default, NoTurn)),
            ], 0, new(new(1, 2, 3), new(0.5, 0.5, -0.5, 0.5)), default);
        var motion = new GroundStep([new(linked, true)], [], []);
        var start = motion.Start([[0.4, 0.01]], [[5, 0.1, 0.3, -0.2, 0.5, 3, -2, 4]]);
        var before = Momentum(masses, motion.Bodies(start)[0]);

        double[] Errors(int steps)
        {
            var end = Run(motion, start, 0.25, steps);
            var after = Momentum(masses, motion.Bodies(end)[0]);
            Assert.Equal(after.Energy, motion.Kinetic(end), 1e-12);
            return [(after.Push - before.Push).Length() / before.Push.Length(), (after.Turn - before.Turn).Length() / before.Turn.Length(), Math.Abs(after.Energy - before.Energy) / before.Energy];
        }
        var (whole, half) = (Errors(250), Errors(500));
        Assert.All(whole, error => Assert.InRange(error, 0, 2e-5));
        Assert.All(whole.Zip(half), pair => Assert.InRange(pair.First / pair.Second, 3.5, 4.5));
    }

    // The robot falls between its legs, and its feet slip. In each step, the momentum of all its parts changes by the weight and the pushes of the floor only, and
    // each push follows the law of friction. The step sees the machine at its middle, so this check does too. The feet stay on the floor, and the trunk comes to it after 0.1405 s.
    [Fact]
    public void The_Pushes_Of_The_Floor_Explain_The_Motion_Of_A_Machine()
    {
        var (motion, pose) = Robot(0.05, 0.1);
        double[] bars = [0.4 / 30, 1.0 / 30, 1.6 / 30];
        BodyMass[] masses = [Solid(0.9, new(0.2, 0.12, 0.06)), .. Enumerable.Range(0, 18).Select(i => Solid(bars[i % 3], new(0.02 + 0.03 * (i % 3), 0.01, 0.01), new(0.01 + 0.015 * (i % 3), 0, 0)))];
        var start = motion.Start([pose]);
        var (before, slips) = (Momentum(masses, motion.Bodies(start)[0]), 0);
        Run(motion, start, 0.14, 280, piece =>
        {
            var after = Momentum(masses, motion.Bodies(piece.End)[0]);
            var ((place, turn), values, _) = piece.Start.Groups[0];
            var end = piece.End.Groups[0];
            var (w, x, y, z) = (turn.W + end.Base.Turn.W, turn.X + end.Base.Turn.X, turn.Y + end.Base.Turn.Y, turn.Z + end.Base.Turn.Z);
            var length = Math.Sqrt(w * w + x * x + y * y + z * z);
            var middle = new GroupState(
                new((place + end.Base.Position) * 0.5, new(w / length, x / length, y / length, z / length)), [.. values.Zip(end.Values, (one, two) => (one + two) / 2)], end.Speeds);
            var bodies = motion.Bodies(piece.End with { Groups = [middle] })[0];
            var (push, moment) = (default(Vector3D), default(Vector3D));
            for (var part = 0; part < masses.Length; part++)
                Add(bodies[part].Position + bodies[part].Turn * masses[part].Centre, Weight * masses[part].Mass);
            for (var foot = 0; foot < 6 && !piece.IsLanding; foot++)
            {
                var (contact, body) = (piece.End.Contacts[foot], bodies[3 * foot + 3]);
                if (!contact.IsClosed)
                    continue;
                var (force, low) = (contact.Force, body.Position + body.Turn * new Vector3D(0.08, 0, 0) - new Vector3D(0, 0, 0.006));
                Add(low, force);

                Assert.InRange(low.Z, -1e-6, 1e-5);
                Assert.InRange(force.Z, -1e-6, 100);
                var side = new Vector3D(force.X, force.Y, 0);
                Assert.InRange(side.Length(), 0, 0.1 * force.Z + 1e-6);
                // The law of a contact holds at the end of the step.
                var last = motion.Bodies(piece.End)[0][3 * foot + 3];
                var slip = last.Velocity + last.TurnRate.Cross(last.Position + last.Turn * new Vector3D(0.08, 0, 0) - new Vector3D(0, 0, 0.006) - last.Position);
                if (slip.Length() < 1e-3 || force.Z < 1e-6)
                    continue;
                slips++;
                Assert.Equal(0.1 * force.Z, side.Length(), 1e-6);
                Assert.Equal(-1, side.Dot(slip) / side.Length() / slip.Length(), 1e-3);
            }
            if (!piece.IsLanding)
            {
                Assert.InRange((after.Push - before.Push - push).Length(), 0, 1e-5);
                Assert.InRange((after.Turn - before.Turn - moment).Length(), 0, 1e-6);
            }
            before = after;
            return true;

            void Add(Vector3D at, Vector3D force)
            {
                var size = piece.End.Time - piece.Start.Time;
                (push, moment) = (push + force * size, moment + at.Cross(force) * size);
            }
        });
        Assert.InRange(slips, 1000, 1400);
    }

    // A block falls flat from 1 mm, slides and stops. The friction acts in the landing too: it takes 0.3 of the speed that the floor takes.
    [Fact]
    public void A_Block_Lands_With_No_Bounce()
    {
        GroundStep Block(double friction) => new([new(Alone(Solid(0.1, BlockSize), new(0, 0, 0.011), NoTurn), true)], [.. Corners(0, BlockSize, Floor, friction)], []);
        var motion = Block(0.3);
        var start = motion.Start([[]], [[0.2, 0, 0, 0, 0, 0]]);
        var landings = new List<GroundPiece>();
        var end = Run(motion, start, 0.1, 100, piece =>
        {
            if (piece.IsLanding)
                landings.Add(piece);
            return true;
        });
        var landing = Assert.Single(landings);
        var fall = Math.Sqrt(0.002 / 9.81);
        Assert.Equal(fall, landing.End.Time, 1e-7);
        var slides = 0.2 - 0.3 * 9.81 * fall;
        Assert.Equal(slides, landing.End.Groups[0].Speeds[0], 1e-7);
        Assert.Equal(0, landing.End.Groups[0].Speeds[2], 1e-9);
        Assert.Equal(-0.1 * (9.81 * 0.001 + (0.04 - slides * slides) / 2), landing.Work.Landings, 1e-8);
        Assert.Equal(0.01, Place(end).Z, 1e-9);
        Assert.Equal(1000 * (0.2 * fall + slides * slides / (2 * 0.3 * 9.81)), 1000 * Place(end).X, 1e-2);
        Assert.Equal(0, end.Groups[0].Speeds[0], 1e-9);

        // Four corners of one face share one push, so the shock has one answer, and the run has the number of the closed formula.
        SettledMotion Way(double friction, double speed) => GroundRun.Of(
            Block(friction), Block(friction).Start([[]], [[speed, 0, 0, 0, 0, 0]]), 0.1, 0.1, [1e-4], (piece, numbers) => numbers[0] = Place(piece.End).X);
        Assert.Equal(0.2 * fall + slides * slides / (2 * 0.3 * 9.81), Way(0.3, 0.2).Numbers![0], 1e-6);
        Assert.Equal(Verdict.Depends, GroundRun.WordWithout(MotionFault.Shock));
        Assert.Equal((0.02, ValueState.Standard), (Way(0, 0.2).Numbers![0], Way(0, 0.2).Status), (one, two) => Math.Abs(one.Item1 - two.Item1) < 1e-9 && one.Item2 == two.Item2);
        Assert.Equal(0, Way(0.3, 0).Numbers![0], 1e-9);
    }

    private static SettledMotion Slope(ValueState state, double margin, Action<GroundPiece, double[]> read, CancellationToken stop = default, double shortest = 0.02)
    {
        var motion = new GroundStep([new(Alone(Solid(0.1, BlockSize), new(0, 0, 0.01), NoTurn, new(1, 0, -9.81)), true)],
            [.. Corners(0, BlockSize, Floor, 0.3).Select(point => point with { Status = state })], []);
        return GroundRun.Of(motion, motion.Start([[]]), 0.02, shortest, [margin], read, stop);
    }

    [Fact]
    public void A_Number_That_Nobody_Knows_Or_That_Does_Not_Settle_Gives_No_Word()
    {
        static void Time(GroundPiece piece, double[] numbers) => numbers[0] = piece.End.Time;
        var good = Slope(ValueState.Supposed, 1, Time);
        Assert.Equal((null, ValueState.Supposed, 80L), (good.Fault, good.Status, good.Steps));
        Assert.Equal([0.0], good.Changes);

        // One number for each step never settles: 20, 40, 80, 160.
        static void Count(GroundPiece piece, double[] numbers) => numbers[0]++;
        var open = Slope(ValueState.Supposed, 199, Count);
        Assert.Equal((null, MotionFault.NotSettled, ValueState.Unknown, 160L), (open.Numbers, open.Fault, open.Status, open.Steps));

        // The size of the last step: it changes by 0.5, 0.25 and 0.125 ms. The last change must be 1/10 of the margin.
        static void Size(GroundPiece piece, double[] numbers) => numbers[0] = 1000 * (piece.End.Time - piece.Start.Time);
        Assert.Equal([(null, 80L), (null, 160L), (null, 160L), (MotionFault.NotSettled, 160L)],
            new[] { 2.51, 2.49, 1.26, 1.24 }.Select(margin => Slope(ValueState.Supposed, margin, Size)).Select(run => (run.Fault, run.Steps)));

        // Two runs that agree by accident, then two others that give another number: the change before the last one is above the margin.
        var runs = 0;
        void Accident(GroundPiece piece, double[] numbers)
        {
            runs += piece.Start.Time == 0 ? 1 : 0;
            numbers[0] = runs < 3 ? 1 : 2;
        }
        Assert.Equal((MotionFault.NotSettled, 160L), (Slope(ValueState.Supposed, 0.9, Accident).Fault, (long)20 << runs - 1));

        // Eight steps in the shortest time in which something changes: 0.25 ms here.
        Assert.Equal(320, Slope(ValueState.Supposed, 1, Time, default, 0.002).Steps);

        Assert.Equal((null, MotionFault.UnknownValue), (Slope(ValueState.Unknown, 1, Time).Numbers, Slope(ValueState.Unknown, 1, Time).Fault));
        Assert.Equal(MotionFault.Stopped, Slope(ValueState.Supposed, 1, Time, new CancellationToken(true)).Fault);
        Assert.Equal((null, MotionFault.TooLarge), (Slope(ValueState.Supposed, 1, (_, numbers) => numbers[0] = double.NaN).Numbers, Slope(ValueState.Supposed, 1, (_, numbers) => numbers[0] = double.NaN).Fault));
    }

    // The three rules that make the step smaller. The robot falls on low friction: at 40 ms the correction is too large even after
    // three halvings, and at 10 ms the step cuts itself.
    [Fact]
    public void A_Large_Correction_Makes_The_Step_Smaller()
    {
        var (motion, pose) = Robot(0.05, 0.1);
        var state = motion.Start([pose]);
        MotionFault? fault = null;
        for (var i = 1; i <= 4 && fault is null; i++)
            state = motion.Next(state, 0.04 * i, out fault) is { } pieces ? pieces[^1].End : state;
        Assert.Equal(MotionFault.TooFast, fault);

        var cut = 0;
        state = motion.Start([pose]);
        for (var i = 1; i <= 6; i++)
        {
            var pieces = motion.Next(state, 0.01 * i, out _)!;
            cut += pieces.Any(piece => piece.IsLanding) ? 0 : pieces.Count - 1;
            state = pieces[^1].End;
        }
        Assert.True(cut > 0);
    }

    // A body turns in the air with no weight. Its energy must stay. The number that it gives is the same at each step size, so
    // only the energy asks for smaller steps: at 0.25 ms it is wrong by more than 1 %, at 0.125 ms by less. The speed of the whole body hides
    // nothing. The work of its weight counts: 29 J, when it goes up fast.
    [Theory]
    [InlineData(0, 0, 2400)]
    [InlineData(10, 0, 2400)]
    [InlineData(100, -9.81, 1200)]
    public void A_Wrong_Energy_Asks_For_Smaller_Steps(double speed, double gravity, long steps)
    {
        var body = new GroundStep([new(Alone(new(0.1, default, new(1.92e-5, 2.04e-6, 1.75e-5, 0, 0, 0)), default, NoTurn, new Vector3D(0, 0, gravity)), true)], [], []);
        var start = body.Start([[]], [[0, 0, speed, 156, 297, 10]]);
        const double Turning = (1.92e-5 * 156 * 156 + 2.04e-6 * 297 * 297 + 1.75e-5 * 10 * 10) / 2;
        double Error(int steps)
        {
            var (error, work) = (0.0, 0.0);
            Run(body, start, 0.3, steps, piece =>
            {
                work += piece.Work.Weight;
                error = Math.Max(error, Math.Abs(piece.Kinetic - body.Kinetic(start) - work) / Turning);
                return true;
            });
            return error;
        }
        Assert.InRange(Error(1200), 0.0102, 0.03);
        Assert.InRange(Error(2400), 0, 0.009);
        var run = GroundRun.Of(body, start, 0.3, 0.3, [1], (_, _) => { });
        Assert.Equal((null, steps), (run.Fault, run.Steps));
    }

    // A block starts 5 micrometres in the floor. The correction lifts it: a work that no force gave, larger than the limit.
    [Theory]
    [InlineData(5e-6, MotionFault.Energy)]
    [InlineData(5e-7, null)]
    public void The_Work_Of_The_Corrections_Has_A_Limit(double depth, MotionFault? fault)
    {
        var motion = new GroundStep([new(Alone(Solid(0.1, BlockSize), new(0, 0, 0.01 - depth), NoTurn), true)], [.. Corners(0, BlockSize, Floor, 0.3)], []);
        Assert.Equal(fault, GroundRun.Of(motion, motion.Start([[]]), 0.02, 0.02, [1], (_, _) => { }).Fault);
    }

    // A ball rolls on a table that turns with 7 rad/s. It goes on a circle with 2/7 of this rate, about any point.
    [Fact]
    public void A_Ball_Rolls_In_A_Circle_On_A_Table_That_Turns()
    {
        var table = new GroundPlane(null, default, new(0, 0, 1), time => new(default, new(Math.Cos(3.5 * time), 0, 0, Math.Sin(3.5 * time)), default, new(0, 0, 7)));
        var ball = new GroundStep(
            [new(Alone(new(0.1, default, new(1.6e-5, 1.6e-5, 1.6e-5, 0, 0, 0)), new(0.05, 0, 0.02), NoTurn), true)],
            [new("ball", new(0, 0), default, 0.02, table, 0.5, ValueState.Measured)], []);
        var end = Run(ball, ball.Start([[]], [[0, 0.1, 0, (0.35 - 0.1) / 0.02, 0, 0]]), 0.5, 500);
        Assert.Equal(0, (Place(end) - new Vector3D(0.05 * Math.Cos(1), 0.05 * Math.Sin(1), 0.02)).Length(), 1e-4);
    }

    // The floor goes up with 1 m/s2, and the block goes with it.
    [Fact]
    public void A_Floor_That_Goes_Up_Lifts_The_Block()
    {
        var lift = new GroundPlane(null, default, new(0, 0, 1), time => new(new(0, 0, time * time / 2), NoTurn, new(0, 0, time), default));
        var block = new GroundStep([new(Alone(Solid(0.1, BlockSize), new(0, 0, 0.01), NoTurn), true)], [.. Corners(0, BlockSize, lift, 0.3)], []);
        var end = Run(block, block.Start([[]]), 0.2, 200);
        Assert.Equal(0.01 + 0.02, Place(end).Z, 1e-8);
        Assert.Equal(0.1 * (9.81 + 1), end.Contacts.Sum(contact => contact.Force.Z), 1e-6);
    }

    // The floor shakes with 5 Hz and 1.1 g at the top. The block leaves it when the floor slows down by more than 1 g, and it flies.
    [Theory]
    [InlineData(200)]
    [InlineData(1600)]
    public void A_Floor_That_Shakes_Throws_The_Block(int steps)
    {
        const double Rate = 10 * Math.PI, Size = 1.1 * 9.81 / (Rate * Rate);
        var floor = new GroundPlane(null, default, new(0, 0, 1), time => new(new(0, 0, Size * (1 - Math.Cos(Rate * time))), NoTurn, new(0, 0, Size * Rate * Math.Sin(Rate * time)), default));
        var block = new GroundStep([new(Alone(Solid(0.1, BlockSize), new(0, 0, 0.01), NoTurn), true)], [.. Corners(0, BlockSize, floor, 0.3)], []);
        double Height(double time) => Size * (1 - Math.Cos(Rate * time));
        var (highest, lands) = (0.0, 0.0);
        Run(block, block.Start([[]]), 0.2, steps, piece =>
        {
            highest = Math.Max(highest, Place(piece.End).Z - 0.01 - Height(piece.End.Time));
            lands = piece.IsLanding ? piece.End.Time : 0;
            return lands == 0;
        });

        // The second way: a free flight that starts at the instant when the floor has -1 g.
        var leaves = (Math.PI - Math.Acos(1 / 1.1)) / Rate;
        double Gap(double time) => Height(leaves) + Size * Rate * Math.Sin(Rate * leaves) * (time - leaves) - 9.81 / 2 * (time - leaves) * (time - leaves) - Height(time);
        var flight = Enumerable.Range(1, 100_000).Select(i => leaves + i * 1e-6).TakeWhile(time => Gap(time) > 0).ToList();
        Assert.Equal(414.3e-6, flight.Max(Gap), 1e-7);
        Assert.Equal(flight.Max(Gap), highest, 0.02 * 200 / steps * 414e-6 + 1e-6);
        Assert.Equal(flight[^1], lands, 0.2 / steps + 1e-5);
    }

    // A wheel with its weight 1.06 mm from its axis turns with 876 rad/s: it pulls with 16.3 N, and the cart weighs 6.4 N. The cart is hard to
    // turn, so its four corners leave together. It jumps 0.063 mm, and it lands. A floor with friction gives no number: the cart slides on four corners.
    [Fact]
    public void A_Wheel_Out_Of_Balance_Throws_Its_Cart()
    {
        var axis = new UnitQuaternion(Math.Sqrt(0.5), -Math.Sqrt(0.5), 0, 0);
        var size = new Vector3D(0.1, 0.1, 0.02);
        var linked = new LinkedParts(
            [new(new(0.63, default, new(1, 1, 1, 0, 0, 0)), ValueState.Measured), new(new(0.02, new(0.00106, 0, 0), new(1e-6, 1e-6, 2e-6, 0, 0, 0)), ValueState.Measured)],
            [new("wheel", JointKind.Pivot, 0, 1, new(default, axis), new(default, axis))], 0, new(new(0, 0, 0.01), NoTurn), Weight);
        var cart = new GroundStep([new(linked, true)], [.. Corners(0, size, Floor, 0)], []);
        var start = cart.Start([[0]], [[876, 0, 0, 0, 0, 0, 0]]);
        var run = GroundRun.Of(cart, start, 0.012, 0.002, [1e-6], (piece, numbers) => numbers[0] = Math.Max(numbers[0], Place(piece.End).Z - 0.01));

        // The second way: the wheel keeps its speed, and it pulls the cart up in the second half of its turn.
        var (part, rate) = (0.02 * 0.00106 / 0.65, 876);
        var leaves = Math.PI + Math.Asin(9.81 / (part * rate * rate));
        double Height(double time) => part * (Math.Sin(leaves + rate * time) - Math.Sin(leaves) - rate * Math.Cos(leaves) * time) - 9.81 / 2 * time * time;
        Assert.Equal(Enumerable.Range(0, 10_000).Max(i => Height(i * 1e-6)), run.Numbers![0], 5e-7);
    }

    // A bead slides with no friction on a floor that turns about a line in it: r'' = w2 r - g sin(w t).
    [Fact]
    public void A_Bead_Slides_On_A_Floor_That_Tilts()
    {
        const double Rate = 2;
        var floor = new GroundPlane(null, default, new(0, 0, 1), time => new(default, new(Math.Cos(Rate * time / 2), 0, -Math.Sin(Rate * time / 2), 0), default, new(0, -Rate, 0)));
        var bead = new GroundStep([new(Alone(Solid(0.1, new(0.01, 0.01, 0.01)), new(0.1, 0, 0), NoTurn), true)], [new("bead", new(0, 0), default, 0, floor, 0, ValueState.Measured)], []);
        double Error(int steps)
        {
            var place = Place(Run(bead, bead.Start([[]], [[0, 0, 0.2, 0, 0, 0]]), 0.2, steps));
            return Math.Sqrt(place.X * place.X + place.Z * place.Z) - (0.1 * Math.Cosh(0.4) + 9.81 / 8 * (Math.Sin(0.4) - Math.Sinh(0.4)));
        }
        Assert.Equal(0, Error(200), 5e-6);
        Assert.Equal(0, Error(400), 2.5e-6);
    }

    // A motor pushes the tip of an arm on the plate that carries the arm, in the air with no weight. The forces stay in the machine, so it does not move.
    [Fact]
    public void An_Arm_That_Pushes_On_Its_Own_Plate_Moves_Nothing()
    {
        var down = new UnitQuaternion(Math.Sqrt(0.5), -Math.Sqrt(0.5), 0, 0);
        var linked = new LinkedParts(
            [new(Solid(0.5, new(0.3, 0.3, 0.02), new(0, 0, -0.01)), ValueState.Measured), new(Solid(0.1, new(0.1, 0.01, 0.01), new(0.05, 0, 0)), ValueState.Measured)],
            [new("arm", JointKind.Pivot, 0, 1, new(new(0, 0, 0.02), down), new(default, down))], 0, new(default, NoTurn), new(0, 0, 0));
        var motion = new GroundStep([new(linked, true)],
            [new("tip", new(0, 1), new(0.1, 0, 0), 0.02, new(new GroundPart(0, 0), default, new(0, 0, 1)), 0, ValueState.Measured)],
            [new(0, 0, 0, new(1, 10, null, 0.05), ValueState.Measured)]);
        var end = Run(motion, motion.Start([[0]]), 0.1, 100);
        Assert.Equal(0, (Place(end) - new Vector3D(0, 0, -0.01)).Length(), 1e-9);
        Assert.Equal(0, end.Groups[0].Values[0], 1e-9);
        Assert.Equal(0, (end.Contacts[0].Force - new Vector3D(0, 0, 0.5)).Length(), 1e-6);
    }

    // The block comes to the floor between two steps, with the speed of a free fall.
    [Fact]
    public void A_Fall_Of_1_M_Ends_At_Its_Instant()
    {
        var motion = new GroundStep([new(Alone(Solid(0.1, BlockSize), new(0, 0, 1.01), NoTurn), true)], [.. Corners(0, BlockSize, Floor, 0.3)], []);
        var start = motion.Start([[]]);
        Holds("GND-13", "height after 451 full steps", 1000 * (Place(Run(motion, start, 0.451, 451)).Z - 0.01));
        GroundPiece? landing = null;
        Run(motion, start, 0.452, 452, piece => (landing ??= piece.IsLanding ? piece : null) is null);
        Holds("GND-13", "instant of the contact", landing!.Start.Time);
        Holds("GND-13", "speed at the contact", -landing.Start.Groups[0].Speeds[2]);
    }

    // A small ball on a wheel goes through the floor and out again in less than one step. The step must see it at each start angle.
    [Theory]
    [InlineData(1e-4)]
    [InlineData(1e-5)]
    [InlineData(1e-6)]
    public void A_Fast_Point_Does_Not_Jump_Through_The_Floor(double depth)
    {
        var axis = new UnitQuaternion(Math.Sqrt(0.5), -Math.Sqrt(0.5), 0, 0);
        var linked = new LinkedParts([new(Solid(1, new(0.1, 0.1, 0.1)), ValueState.Measured), new(Solid(0.1, new(0.02, 0.02, 0.02)), ValueState.Measured)],
            [new("wheel", JointKind.Pivot, 0, 1, new(default, axis), new(default, axis))], 0, new(default, NoTurn), Weight);
        GroundStep Wheel(double floor, double? bounce = null) => new(
            [new(linked, false)], [new("ball", new(0, 1), new(0.1, 0, 0), 0.002, new(null, new(0, 0, floor), new(0, 0, 1)), 0.3, ValueState.Measured, Bounce: bounce)], []);
        var motion = Wheel(-0.102 + depth);
        for (var i = 0; i < 40; i++)
            Assert.Equal(MotionFault.UnknownValue, GroundRun.Of(motion, motion.Start([[Math.PI / 2 + 0.05 + 0.1 * i]], [[300]]), 0.022, 0.022, [3], (_, _) => { }).Fault);

        // The lowest place is in the middle of one step. The curve through the ends is then 2 micrometres too high there.
        var known = Wheel(-0.102 + depth, 0);
        Assert.Contains(known.Next(known.Start([[Math.PI / 2 - 0.15]], [[300]]), 0.001, out _)!, piece => piece.IsLanding);

        // It passes 0.01 mm over the floor.
        var over = Wheel(-0.102 - 1e-5);
        Assert.Null(GroundRun.Of(over, over.Start([[1]], [[300]]), 0.022, 0.022, [3], (_, _) => { }).Fault);

        // It passes 1 nanometre over the floor. No step sees a landing, but the error of the way is larger than this, so there is no number.
        var near = Wheel(-0.102 - 1e-9);
        var run = GroundRun.Of(near, near.Start([[1.01]], [[300]]), 0.022, 0.022, [3], (_, _) => { });
        Assert.Equal((MotionFault.NotSettled, null), (run.Fault, run.Numbers));

        // The same when the face moves and a free ball with no weight stands: a face on the wheel, then a floor that comes up and goes down.
        var still = new GroundGroup(Alone(Solid(0.1, new(0.02, 0.02, 0.02)), new(0.1, 0, 0), NoTurn, new Vector3D(0, 0, 0)), true);
        var face = new GroundStep([new(linked, false), still],
            [new("ball", new(1, 0), default, 0.002, new(new GroundPart(0, 1), new(0.102 - depth, 0, 0), new(-1, 0, 0)), 0.3, ValueState.Measured)], []);
        for (var i = 0; i < 20; i++)
        {
            Assert.Equal(MotionFault.UnknownValue, GroundRun.Of(face, face.Start([[0.5 + 0.007 * i], []], [[-300], new double[6]]), 0.004, 0.004, [3], (_, _) => { }).Fault);
            var top = 0.002 + 0.0001 * i;
            var floor = new GroundPlane(null, default, new(0, 0, 1), time => new(new(0, 0, depth - 0.002 - 4500 * (time - top) * (time - top)), NoTurn, new(0, 0, -9000 * (time - top)), default));
            var shaken = new GroundStep([still], [new("ball", new(0, 0), default, 0.002, floor, 0.3, ValueState.Measured)], []);
            Assert.Equal(MotionFault.UnknownValue, GroundRun.Of(shaken, shaken.Start([[]]), 0.006, 0.006, [3], (_, _) => { }).Fault);
        }

        // A turn of more than 1/16 of a turn in 1/8 of a step has no answer: the wheel, then a free body.
        Assert.Null(over.Next(over.Start([[1]], [[3300]]), 0.001, out var fault));
        Assert.Equal(MotionFault.TooFast, fault);
        var free = new GroundStep([new(Alone(Solid(0.1, new(0.02, 0.02, 0.02)), default, NoTurn), true)], [], []);
        Assert.Null(free.Next(free.Start([[]], [[0, 0, 0, 0, 0, 3300]]), 0.001, out fault));
        Assert.Equal(MotionFault.TooFast, fault);
    }

    // An order starts at a place where the axis is not. The motor also makes up the missing place.
    [Fact]
    public void A_Motor_Goes_To_The_Place_Of_Its_Order()
    {
        var axis = Turner(new(1.91, 312.5 * Math.PI / 180, _ => new(0.001, 0, 0)));
        Assert.Equal(0.001, Run(axis, axis.Start([[0]]), 0.04, 40).Groups[0].Values[0], 1e-9);

        // A motor with an order does not use its command.
        var both = Turner(new(1.91, 312.5 * Math.PI / 180, _ => new(0.001, 0, 0), 1.9));
        Assert.Equal(Run(axis, axis.Start([[0]]), 0.003, 3).Efforts, Run(both, both.Start([[0]]), 0.003, 3).Efforts);
    }

    // One step of a turn: the mean speed 0.2 rad/s for 1 s turns by 2 atan(0.1). The turn of the world comes on the left.
    [Fact]
    public void A_Turn_Goes_On_With_Its_Speed()
    {
        var turn = new UnitQuaternion(0.5, 0.5, 0.5, 0.5).Turned(new(0, 0, 0.2), 1);
        Assert.Equal(1, turn.W * turn.W + turn.X * turn.X + turn.Y * turn.Y + turn.Z * turn.Z, 1e-15);
        var angle = 2 * Math.Atan(0.1);
        Assert.Equal(0, (turn * new Vector3D(0, 0, 1) - new Vector3D(Math.Cos(angle), Math.Sin(angle), 0)).Length(), 1e-15);
    }

    // The same bits on each platform. The scene finds its pose with functions of the system, whose last bit can differ. Thus the pose is rounded first.
    [Fact]
    public void The_Steps_Give_The_Same_Bits_Everywhere()
    {
        var (motion, pose) = Robot(0.05);
        var end = Run(motion, motion.Start([[.. pose.Select(angle => Math.Round(angle, 9))]]), 0.05, 50);
        double[] numbers = [.. end.Groups[0].Values, .. end.Groups[0].Speeds, .. end.Efforts, .. end.Contacts.SelectMany(contact => new[] { contact.Force.X, contact.Force.Y, contact.Force.Z })];
        var bits = SHA256.HashData([.. numbers.SelectMany(number => BitConverter.GetBytes(number))]);
        Assert.Equal("E0320E9BBE79AA20", Convert.ToHexString(bits)[..16]);
    }

    // A wheel with a rim of 400 m turns 0.2 micrometres over the floor. Its gap does not change, but the limit of its acceleration is large: the walk needs too many tests.
    [Fact]
    public void A_Walk_With_Too_Many_Tests_Gives_No_State()
    {
        var wheel = new GroundStep([new(Alone(Solid(1, new(1, 1, 1)), new(0, 0, 400 + 2e-7), NoTurn, default(Vector3D)), true)],
            [new("rim", new(0, 0), default, 400, Floor, 0.3, ValueState.Measured, new(0, 1, 0))], []);
        Assert.Null(wheel.Next(wheel.Start([[]], [[0, 0, 0, 0, 10, 0]]), 0.038, out var fault));
        Assert.Equal(MotionFault.Limits, fault);
        Assert.NotNull(wheel.Next(wheel.Start([[]], [[0, 0, 0, 0, 10, 0]]), 0.0038, out _));
    }
}
