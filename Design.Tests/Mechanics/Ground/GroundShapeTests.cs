using System.Text.Json;
using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Tests.Governance;
using Design.Values;
using static Design.Tests.Mechanics.Ground.GroundScenes;

namespace Design.Tests.Mechanics.Ground;

// The shapes on the floor (row S7.3) against the cases GND-05, 06, 08, 10 and 42. The program eng/long-cases runs the whole times.
public class GroundShapeTests(Xunit.Abstractions.ITestOutputHelper output)
{
    private static JsonElement Answer(string name, string answer)
    {
        using var file = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", "Ground", name + ".json"));
        return file.RootElement.GetProperty("answers").EnumerateArray().Single(one => one.GetProperty("name").GetString() == answer).Clone();
    }

    private static Vector3D At(double[] numbers, int first) => new(numbers[first], numbers[first + 1], numbers[first + 2]);

    private static Vector3D Turning(GroundState state) => At(state.Groups[0].Speeds, 3);

    private void Holds(string name, string answer, double found)
    {
        output.WriteLine($"{name} {answer}: {found:R}");
        var expected = Answer(name, answer);
        Assert.Equal(expected.GetProperty("value").GetDouble(), found, expected.GetProperty("tolerance").GetDouble());
    }

    [Fact]
    public void A_Ball_Rolls_Down_A_Slope()
    {
        foreach (var (friction, name) in new[] { (0.3, "0.3"), (0.05, "0.05") })
        {
            var ball = RoundOnSlope(15, 0, 0.1, 0.02, 0, 0.4, 0.4, friction);
            var end = Run(ball, ball.Start([[]]), 1, 200);
            Holds("GND-05", name + ": move of the centre", 1000 * Place(end).Dot(Downhill(15, 0)));
            // The top of the ball goes down the slope, so the turn is about the +Y axis.
            Holds("GND-05", name + ": turning speed", Turning(end).Y);
        }

        var (slips, rolls) = (0.05, 0.1);
        while (rolls - slips > 1e-6)
        {
            var friction = (slips + rolls) / 2;
            var ball = RoundOnSlope(15, 0, 0.1, 0.02, 0, 0.4, 0.4, friction);
            var end = Run(ball, ball.Start([[]]), 0.1, 10);
            (slips, rolls) = At(end.Groups[0].Speeds, 0).Dot(Downhill(15, 0)) - 0.02 * Turning(end).Y > 1e-6 ? (friction, rolls) : (slips, friction);
        }
        Holds("GND-05", "rolls with no slip from a friction of", rolls);
    }

    // A hole for an axle is a rim too, 16 mm over the floor.
    [Fact]
    public void A_Wheel_Rolls_At_Each_Slope()
    {
        foreach (var (degrees, name) in new[] { (1, "1 degree: move of the centre"), (15, "15 degrees: move of the centre") })
            foreach (var hole in new[] { 0, 0.004 })
                foreach (var direction in new[] { 0.0, 30, 200 })
                {
                    var wheel = RoundOnSlope(degrees, direction, 0.1, 0.02, 0.01, 0.5, 0.25 + 0.01 * 0.01 / (12 * 0.02 * 0.02), 0.3, hole);
                    var end = Run(wheel, wheel.Start([[]]), 0.5, 50);
                    Holds("GND-06", name, 1000 * Place(end).Dot(Downhill(degrees, direction)));
                    Assert.Equal(new[] { true, true, false, false }.Take(hole > 0 ? 4 : 2), end.Contacts.Select(contact => contact.IsClosed));
                }
    }

    // A bar of 0.3 m with a ball at its low end. It goes over its foot from 20 degrees on one side to 20 degrees on the other side.
    [Fact]
    public void A_Ball_Foot_Rolls_Under_Its_Leg()
    {
        const double radius = 0.006, half = 0.15;
        var turn = Slope(-20, 0, out var up);
        var centre = new Vector3D(0, 0, radius) + up * half;
        var leg = new GroundStep([new(Alone(Solid(0.2, new(0.01, 0.01, 0.3)), centre, turn), true)],
            [new("foot", new(0, 0), new(0, 0, -half), radius, Floor, 1, ValueState.Standard)], []);
        var spin = new Vector3D(0, 5, 0);
        var speed = spin.Cross(centre);
        var (start, turned, moved, found) = (leg.Start([[]], [[speed.X, speed.Y, speed.Z, 0, 5, 0]]), 0.0, 0.0, 0.0);
        Run(leg, start, 0.2, 200, piece =>
        {
            Assert.True(piece.End.Contacts[0].IsClosed);
            var axis = piece.End.Groups[0].Base.Turn * new Vector3D(0, 0, 1);
            var (angle, move) = (Math.Atan2(axis.X, axis.Z) * 180 / Math.PI + 20, 1000 * piece.End.Contacts[0].Place.X);
            if (turned < 40 && angle >= 40)
                found = moved + (move - moved) * (40 - turned) / (angle - turned);
            (turned, moved) = (angle, move);
            return true;
        });
        Holds("GND-08", "move of the contact on the floor", found);
    }

    [Fact]
    public void A_Cylinder_On_Its_End_Stands()
    {
        var force = (Least: double.PositiveInfinity, Most: 0.0);
        var move = Lean(0, 0, 10, 1000, piece =>
        {
            Assert.All(piece.End.Groups[0].Speeds.Concat(piece.End.Contacts.Select(contact => contact.Place.Length())), number => Assert.True(double.IsFinite(number)));
            var push = piece.End.Contacts[0].Force.Z;
            force = (Math.Min(force.Least, push), Math.Max(force.Most, push));
            return piece.End.Contacts[0].IsFlat;
        });
        Holds("GND-42", "0 degrees: force on the floor", force.Least);
        Holds("GND-42", "0 degrees: force on the floor", force.Most);
        Holds("GND-42", "0 degrees: move in 10 s", move);
    }

    // Its axis stays exactly along the normal in the air, so its rims have no lowest point.
    [Fact]
    public void A_Cylinder_That_Falls_Upright_Lands_On_Its_Whole_End()
    {
        var cylinder = Cylinder(0, 0);
        var start = cylinder.Start([[]]);
        var high = start with { Groups = [start.Groups[0] with { Base = start.Groups[0].Base with { Position = new(0, 0, 0.085) } }] };
        var landings = 0;
        var end = Run(cylinder, high, 0.05, 10, piece =>
        {
            Assert.All(piece.End.Contacts, contact => Assert.True(double.IsFinite(contact.Place.Length())));
            landings += piece.IsLanding ? 1 : 0;
            return true;
        });
        Assert.Equal((1, true), (landings, end.Contacts[0].IsFlat));
        Assert.Equal(0.08, Place(end).Z, 1e-6);
        Assert.Equal(0.981, end.Contacts[0].Force.Z, 1e-3);
    }

    // A disc on its flat end, 40 mm wide, with a friction of 0.3. The numbers: its place along X in m, and how much it turned in radians.
    private static SettledMotion Disc(double speed, double turning, double hole = 0, double holeFriction = 0.3, Func<double, BodyMotion>? floor = null)
    {
        var plane = Floor with { Motion = floor };
        GroundPoint[] points = [.. Rims(new(0, 0), default, new(0, 0, 1), 0.02, 0.01, plane, 0.3)];
        if (hole > 0)
            points = [.. points, .. Rims(new(0, 0), default, new(0, 0, 1), hole, 0.01, plane, holeFriction).Select(rim => rim with { Id = "hole " + rim.Id })];
        const double across = 0.1 * (3 * 0.0004 + 0.0001) / 12;
        var disc = new GroundStep([new(Alone(new(0.1, default, new(across, across, 0.1 * 0.0002, 0, 0, 0)), new(0, 0, 0.005), NoTurn), true)], points, []);
        return GroundRun.Of(disc, disc.Start([[]], [[speed, 0, 0, 0, 0, turning]]), 0.02, 0.02, [1e-4, 1e-2], (piece, numbers) =>
        {
            numbers[0] = Place(piece.End).X;
            numbers[1] += (Turning(piece.Start).Z + Turning(piece.End).Z) / 2 * (piece.End.Time - piece.Start.Time);
        });
    }

    // The friction of a flat end that turns depends on how the load goes around it. Nobody knows this, except when it only slides or when one rim only turns.
    [Theory]
    [InlineData(0, 0, 0, true)]
    [InlineData(0.1, 0, 0, true)]
    [InlineData(0, 40, 0, true)]
    [InlineData(0.1, 0, 0.01, true)]
    [InlineData(0.1, 5, 0, false)]
    [InlineData(0.001, 40, 0, false)]
    [InlineData(0, 40, 0.01, false)]
    public void A_Flat_End_That_Turns_While_It_Slides_Gives_No_Number(double speed, double turning, double hole, bool isKnown)
    {
        var run = Disc(speed, turning, hole);
        Assert.Equal((isKnown ? null : MotionFault.Twist, isKnown), (run.Fault, run.Numbers is not null));
        if (!isKnown)
            return;
        // The friction slows the disc down by 0.3 x 9.81 m/s2, and its turn by this value x the radius / (the radius squared / 2).
        const double slower = 0.3 * 9.81, time = 0.02;
        Assert.Equal(speed > 0 ? speed * time - slower * time * time / 2 : 0, run.Numbers![0], 1e-4);
        Assert.Equal(turning > 0 ? turning * time - slower * 2 / 0.02 * time * time / 2 : 0, run.Numbers[1], 1e-2);
    }

    // The two rims of one end are not of one material, and nobody knows which one carries.
    [Fact]
    public void Two_Frictions_Under_One_Flat_End_Give_No_Number() => Assert.Equal(MotionFault.Twist, Disc(0.1, 0, 0.01, 0.1).Fault);

    // The floor starts to move and to turn below the disc. Each load holds it when the force and the twist are together below the friction. A load that is the
    // same around the whole rim lets it slide from 0.954 of the friction. The three spots of the engine hold it up to 1.000.
    [Theory]
    [InlineData(0.65, true)]
    [InlineData(0.97, false)]
    public void A_Side_Force_And_A_Twist_Near_The_Friction_Give_No_Number(double part, bool isKnown)
    {
        var force = part * Math.Sqrt(0.5) * 0.3 * 9.81;
        var twist = force * 2 / 0.02;
        var run = Disc(0, 0, floor: time => new(new(force * time * time / 2, 0, 0), new(Math.Cos(twist * time * time / 4), 0, 0, Math.Sin(twist * time * time / 4)),
            new(force * time, 0, 0), new(0, 0, twist * time)));
        Assert.Equal((isKnown ? null : MotionFault.Twist, isKnown), (run.Fault, run.Numbers is not null));
        if (isKnown)
            Assert.Equal(force * 0.0004 / 2, run.Numbers![0], 1e-5);
    }

    // Two round feet of one part, on two pieces of floor with two frictions. The floor speeds up. Another load on the same rims lets the part slide at 1.32 m/s2.
    [Theory]
    [InlineData(0.5, true)]
    [InlineData(1.354, false)]
    public void Two_Feet_On_Two_Frictions_Give_No_Number_Near_The_Limit(double faster, bool isKnown)
    {
        BodyMotion Moves(double time) => new(new(faster * time * time / 2, 0, 0), NoTurn, new(faster * time, 0, 0), default);
        Func<double, BodyMotion> motion = Moves;
        GroundPoint Foot(double x, double friction) => new($"foot {x}", new(0, 0), new(x, 0, -0.002), 0.0315, new(null, new(x, 0, 0), new(0, 0, 1), motion), friction, ValueState.Standard, new(0, 0, 1));
        var part = new GroundStep([new(Alone(Solid(0.1, new(0.137, 0.063, 0.004)), new(0, 0, 0.002), NoTurn), true)], [Foot(-0.0297, 0.074), Foot(0.0447, 0.254)], []);
        var run = GroundRun.Of(part, part.Start([[]]), 0.02, 0.02, [1e-5], (piece, numbers) => numbers[0] = Place(piece.End).X);
        Assert.Equal((isKnown ? null : MotionFault.Twist, isKnown), (run.Fault, run.Numbers is not null));
        if (isKnown)
            Assert.Equal(faster * 0.0004 / 2, run.Numbers![0], 1e-5);
    }

    // A slider links two flat feet, and nobody knows which foot carries. They stand with a number. A floor that speeds up needs friction, and gives none.
    [Theory]
    [InlineData(0, true)]
    [InlineData(0.5, false)]
    public void Two_Linked_Flat_Feet_With_A_Friction_Give_No_Number(double faster, bool isKnown)
    {
        var plane = Floor with { Motion = time => new(new(0, faster * time * time / 2, 0), NoTurn, new(0, faster * time, 0), default) };
        var foot = new LinkedPart(Solid(0.1, new(0.04, 0.04, 0.01)), ValueState.Standard);
        // The axis z of the joint lies along the X axis of the feet.
        var along = new UnitQuaternion(Math.Sqrt(0.5), 0, Math.Sqrt(0.5), 0);
        var feet = new LinkedParts([foot, foot], [new("slider", JointKind.Slider, 0, 1, new(default, along), new(default, along))], 0, new(new(0, 0, 0.005), NoTurn), Weight);
        GroundPoint Rim(int of) => new($"foot {of}", new(0, of), new(0, 0, -0.005), 0.02, plane, 0.3, ValueState.Standard, new(0, 0, 1));
        var motion = new GroundStep([new(feet, true)], [Rim(0), Rim(1)], [new(0, 0, 0, null, ValueState.Standard)]);
        var run = GroundRun.Of(motion, motion.Start([[0.1]]), 0.02, 0.02, [1e-5], (piece, numbers) => numbers[0] = Place(piece.End).Y);
        Assert.Equal((isKnown ? null : MotionFault.Twist, isKnown), (run.Fault, run.Numbers is not null));
    }

    // The slope goes along a spot of the rim, between two of them, and in directions that have nothing to do with them.
    // The program eng/long-cases tries 64 directions.
    [Theory]
    [InlineData(0)]
    [InlineData(2.8125)]
    [InlineData(100)]
    public void A_Cylinder_On_Its_End_Tips_In_Each_Direction(double direction)
    {
        var stands = Tips(direction);
        foreach (var name in new[] { "GND-10", "GND-42" })
        {
            var highest = Answer(name, "highest slope with the answer \"it stands\"").GetProperty("atMost").GetDouble();
            Holds(name, "slope where it tips", stands);
            Assert.True(stands <= highest && Lean(highest, direction, 0.2, 20) > StillStands, $"{direction}: {stands}");
        }
    }

    // The three first spots of this rim share the load in many ways, and the solve finds no end. The rim then goes on with two spots.
    [Fact]
    public void A_Rim_With_Too_Many_Ways_To_Share_Its_Load_Still_Has_An_Answer() => Assert.InRange(Lean(15, 90.65, 0.01, 1), 0, StillStands);

    [Fact]
    public void A_State_That_Was_Kept_Goes_On_With_The_Same_Bits()
    {
        var cylinder = Cylinder(10, 20);
        var half = Run(cylinder, cylinder.Start([[]]), 0.05, 5);
        var kept = JsonSerializer.Deserialize<GroundState>(JsonSerializer.Serialize(half))!;
        Assert.True(kept.Contacts[0].IsFlat && kept.Contacts[0].Place != default);
        Assert.Equal(JsonSerializer.Serialize(Run(cylinder, half, 0.05, 5)), JsonSerializer.Serialize(Run(cylinder, kept, 0.05, 5)));
    }

    [Theory]
    [InlineData(0.02, 0)]
    [InlineData(0.02, 1.001)]
    [InlineData(0.02, double.NaN)]
    [InlineData(0.00001, 1)]
    [InlineData(0, 1)]
    public void A_Rim_With_No_Circle_Is_Refused(double radius, double axis) => Assert.Throws<ArgumentException>(() => new GroundStep(
        [new(Alone(Solid(0.1, new(0.04, 0.04, 0.04)), new(0, 0, 0.02), NoTurn), true)],
        [new("rim", new(0, 0), new(0, 0, -0.02), radius, Floor, 1, ValueState.Standard, new(0, 0, axis))], []));

    // The judge: a disc that rolls on a circle and leans to its centre. The equation of the turning speed of the circle comes from the momentum about the mass
    // centre, not from a step. The tilt, the circle and the speed then stay the same. The law of a contact holds at the end of the step and its push acts in the
    // middle, so half of the step has less than half of the error.
    [Theory]
    [InlineData(10, 0.2)]
    [InlineData(25, 0.1)]
    [InlineData(3, 0.5)]
    public void A_Disc_Rolls_On_A_Circle(double lean, double path)
    {
        const double mass = 0.1, radius = 0.02;
        var turn = Slope(90 - lean, 0, out var axis);
        var (sine, cosine, about, across) = (axis.Z, axis.X, mass * radius * radius / 2, mass * radius * radius / 4);
        var around = Math.Sqrt(mass * 9.81 * radius * sine / (cosine * (mass * radius * path + about * path / radius + across * sine)));
        var spin = new Vector3D(0, 0, around) + axis * (-around * path / radius - around * sine);
        var disc = new GroundStep([new(Alone(new(mass, default, new(across, across, about, 0, 0, 0)), new(path, 0, radius * cosine), turn), true)],
            [new("rim", new(0, 0), default, radius, Floor, 1, ValueState.Standard, new(0, 0, 1))], []);
        var right = new Vector3D(path * Math.Cos(around * 0.3), path * Math.Sin(around * 0.3), radius * cosine);
        Vector3D Off(int steps) => Place(Run(disc, disc.Start([[]], [[0, around * path, 0, spin.X, spin.Y, spin.Z]]), 0.3, steps)) - right;
        var (rough, fine) = (Off(150), Off(300));
        var found = $"{lean}, {path}: {rough.Length():E3} {fine.Length():E3}";
        output.WriteLine(found);
        Assert.True(rough.Length() < 1.3e-4 && fine.Length() < 0.45 * rough.Length(), found);
    }

    // Cylinders and flat discs that fall on a slope, roll, tip and come to lie flat. In each step the pushes at the places of the contacts and the weight explain
    // the change of the two momenta, each push obeys the friction, no rim goes into the slope and the energy does not grow. The judge looks at the whole circle.
    [Fact]
    public void The_Pushes_At_The_Rims_Explain_The_Motion()
    {
        var random = new Random(73);
        double Next(double low, double high) => low + (high - low) * random.NextDouble();
        Vector3D Any(double size) => new(Next(-size, size), Next(-size, size), Next(-size, size));
        var (flat, edge, landings, worst) = (0, 0, 0, 0.0);
        for (var machine = 0; machine < 5; machine++)
        {
            var (radius, height, friction) = (Next(0.01, 0.03), machine % 6 == 0 ? 0.002 : Next(0.01, 0.06), Next(0.05, 1));
            var (degrees, direction) = (Next(1, 25), Next(0, 360));
            Slope(degrees, direction, out var normal);
            var down = Downhill(degrees, direction);
            // Half of the machines have no motion to the side, so they come to lie flat. The others fall with a turn in any direction.
            var inPlane = machine % 2 == 0;
            var axis = inPlane ? (normal + down * Next(-1, 1)).Unit() : Any(1).Unit();
            var across = 0.1 * (3 * radius * radius + height * height) / 12;
            var more = 0.1 * radius * radius / 2 - across;
            var mass = new BodyMass(0.1, default, new(across + more * axis.X * axis.X, across + more * axis.Y * axis.Y, across + more * axis.Z * axis.Z, more * axis.X * axis.Y, more * axis.X * axis.Z, more * axis.Y * axis.Z));
            var rims = Rims(new(0, 0), default, axis, radius, height, new(null, default, normal), friction);
            var motion = new GroundStep([new(Alone(mass, normal * 0.045, NoTurn), true)], rims, []);
            var (push, turn) = inPlane ? (down * Next(-0.3, 0.3), normal.Cross(down) * Next(-5, 5)) : (Any(0.3), Any(8));
            var start = motion.Start([[]], [[push.X, push.Y, push.Z, turn.X, turn.Y, turn.Z]]);
            // A step of 1 ms gives machine 1 a gain of 4e-5 J in one piece, and half of the step 20 times less: its rim turns fast, and the law holds at the end of the step.
            Run(motion, start, 0.3, 600, piece =>
            {
                var (from, to) = (piece.Start.Groups[0], piece.End.Groups[0]);
                double Energy(GroupState at) => 0.05 * At(at.Speeds, 0).Dot(At(at.Speeds, 0)) + At(at.Speeds, 3).Dot(Spin(at)) / 2 - 0.1 * Weight.Dot(at.Base.Position);
                Vector3D Spin(GroupState at) => mass.Inertia.TurnedBy(at.Base.Turn) * At(at.Speeds, 3);
                Assert.True(Energy(to) < Energy(from) + 2e-6, $"{machine} {piece.End.Time}: {Energy(to) - Energy(from)}");
                foreach (var rim in rims)
                    Assert.True(Lowest(rim, to.Base, normal) > -1e-6, $"{machine} {piece.End.Time}: {Lowest(rim, to.Base, normal)}");
                landings += piece.IsLanding ? 1 : 0;
                if (piece.IsLanding)
                    return true;

                var (time, force, moment) = (piece.End.Time - piece.Start.Time, Weight * 0.1, default(Vector3D));
                var ((x, a), (y, b)) = (from.Base, to.Base);
                var (w, length) = (a.W + b.W, Math.Sqrt(Square(a.W + b.W) + Square(a.X + b.X) + Square(a.Y + b.Y) + Square(a.Z + b.Z)));
                var middle = new UnitQuaternion(w / length, (a.X + b.X) / length, (a.Y + b.Y) / length, (a.Z + b.Z) / length);
                foreach (var (contact, rim) in piece.End.Contacts.Zip(rims).Where(both => both.First.IsClosed))
                {
                    // The step acts at its middle. A load on a flat rim turns with the part, and a rim on its edge has the place that a straight line finds.
                    var inward = normal - middle * axis * normal.Dot(middle * axis);
                    var arm = middle * (contact.IsFlat ? new UnitQuaternion(b.W, -b.X, -b.Y, -b.Z) * (contact.Place - y) : rim.Centre) - (contact.IsFlat ? default : inward * (rim.Radius / inward.Length()));
                    var up = contact.Force.Dot(normal);
                    // The part weighs 1 N. A shock in a piece that is no landing would give thousands of N.
                    Assert.InRange(up, -1e-6, 100);
                    Assert.InRange((contact.Force - normal * up).Length(), 0, friction * up + 1e-6);
                    (force, moment) = (force + contact.Force, moment + arm.Cross(contact.Force));
                    (flat, edge) = contact.IsFlat ? (flat + 1, edge) : (flat, edge + 1);
                }
                var pushed = ((At(to.Speeds, 0) - At(from.Speeds, 0)) * 0.1 - force * time).Length();
                Assert.True(pushed < 1e-9, $"{machine} {piece.End.Time}: {pushed}");
                // A flat rim also holds against a turn on its face, and the state does not say with how much.
                var turned = Spin(to) - Spin(from) - moment * time;
                if (piece.End.Contacts.Any(contact => contact.IsFlat))
                    turned -= normal * turned.Dot(normal);
                var angle = Math.Max(At(from.Speeds, 3).Length(), At(to.Speeds, 3).Length()) * time;
                var most = Math.Max(Spin(from).Length(), Spin(to).Length());
                // The step also puts the rim back on its plane, and this turns the part a little with no push.
                var went = a.Turned((At(from.Speeds, 3) + At(to.Speeds, 3)) * 0.5, time);
                var back = new UnitQuaternion(went.W, -went.X, -went.Y, -went.Z) * b;
                var corrected = 2 * Math.Sqrt(Square(back.X) + Square(back.Y) + Square(back.Z));
                var fault = Math.Max(0, turned.Length() - corrected * most);
                // The place of the contact goes around a rim that is almost flat much faster than the part turns.
                var around = piece.End.Contacts.Any(contact => contact.IsFlat) ? angle : (angle + corrected) / Math.Min((a * axis).Cross(normal).Length(), (b * axis).Cross(normal).Length());
                // The spots of a flat rim are not all at one height: a contact begins 0.01 mm before it touches.
                var low = piece.End.Contacts.Any(contact => contact.IsFlat) ? 1e-5 * (force - Weight * 0.1).Length() * time : 0;
                worst = Math.Max(worst, (fault - 1e-9 - low) / (moment.Length() * time + most) / (around * around));
                Assert.True(fault < 1e-9 + low + 0.1 * around * around * (moment.Length() * time + most), $"{machine} {piece.End.Time}: {turned.Length()} {moment.Length() * time} {Spin(from).Length()}");
                return true;
            });
        }
        output.WriteLine($"{flat} {edge} {landings} {worst}");
        Assert.True(flat > 100 && edge > 100 && landings > 5, $"{flat} {edge} {landings}");
    }

    private static double Square(double number) => number * number;

    private static readonly (double Along, double Across)[] Circle = [.. Enumerable.Range(0, 720).Select(i => (Math.Cos(i * Math.PI / 360), Math.Sin(i * Math.PI / 360)))];

    // The lowest of many points of a circle, with a sine and a cosine. The step uses neither.
    private static double Lowest(GroundPoint rim, JointFrame place, Vector3D normal)
    {
        var x = rim.Axis!.Value.Cross(Math.Abs(rim.Axis.Value.Z) < 0.9 ? new(0, 0, 1) : new(1, 0, 0)).Unit();
        var up = new UnitQuaternion(place.Turn.W, -place.Turn.X, -place.Turn.Y, -place.Turn.Z) * normal;
        var (along, across) = (up.Dot(x) * rim.Radius, up.Dot(rim.Axis.Value.Cross(x)) * rim.Radius);
        return normal.Dot(place.Position) + up.Dot(rim.Centre) + Circle.Min(at => at.Along * along + at.Across * across);
    }
}
