using System.Text.Json;
using Design.Mechanics;
using Design.Mechanics.Bars;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Tests.Governance;
using Design.Values;
using static Design.Tests.Mechanics.Ground.GroundScenes;

namespace Design.Tests.Mechanics.Ground;

// What a shock says to a person (row S7.9): its force (GND-36), the lid of a box that falls (GND-45), a bounce that nobody knows, and the shocks with no number.
public class ShockWordTests
{
    private static Dictionary<string, JsonElement> Answers(string name) => JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", "Ground", name + ".json"))
        .RootElement.GetProperty("answers").EnumerateArray().ToDictionary(one => one.GetProperty("name").GetString()!);

    private static void Holds(JsonElement answer, double found) =>
        Assert.True(Math.Abs(found - answer.GetProperty("value").GetDouble()) <= answer.GetProperty("tolerance").GetDouble(), $"{answer.GetProperty("name")}: {found:R}");

    [Fact]
    public void The_Force_Of_A_Shock_Depends_On_How_Soft_The_Leg_Is()
    {
        var answers = Answers("GND-36");
        foreach (var softness in new[] { 1000, 10000, 100000, 1000000 })
            Holds(answers[$"k {softness}: force"], ShockForce.OnSpring(1.5, 0.2, 9.81, softness));
        Holds(answers["Hertz, low side of PLA: force"], ShockForce.OnBall(1.5, 0.2, 0.006, 2360e6, 0.37));
        Holds(answers["Hertz, high side of PLA: force"], ShockForce.OnBall(1.5, 0.2, 0.006, 2910e6, 0.43));

        // The strength check takes the high end.
        var pla = new LowHigh(2360e6, null, 2910e6, ValueState.Published);
        LowHigh Force(double speed, LowHigh young) => ShockForce.Of(1.5, speed, 9.81, 1000, 0.006, young, new(0.37, null, 0.43, ValueState.Typed));
        var force = Force(0.2, pla);
        foreach (var speed in new[] { 0.02, 0.05, 0.2 })
        {
            // The true force with the weight, from small steps of m x'' = m g - K x^1.5.
            var (stiffness, depth, down, most) = (4.0 / 3 * 2910e6 / (1 - 0.43 * 0.43) * Math.Sqrt(0.006), 0.0, speed, 0.0);
            for (; down > 0; depth += down * 1e-8)
            {
                most = stiffness * depth * Math.Sqrt(depth);
                down += (9.81 - most / 1.5) * 1e-8;
            }
            Assert.InRange(Force(speed, pla).High!.Value, most, most + 2 * 1.5 * 9.81);
        }
        Holds(answers["k 1000: force"], force.Low!.Value);
        Assert.Equal(Verdict.Depends, Bar.Word(force, LowHigh.Exact(500)));

        // With no stiffness, or when the weight decides, there is no high end, and no word is good.
        foreach (var open in new[] { Force(0.2, new(2360e6, null, null, ValueState.Published)), Force(1e-6, pla) })
        {
            Assert.Null(open.High);
            Assert.NotEqual(Verdict.Good, Bar.Word(open, LowHigh.Exact(1e9)));
        }
    }

    // The box of GND-44 falls on its front side, and its lid slides to the front. The scene has the front down.
    [Fact]
    public void The_Lid_Of_A_Box_That_Falls_On_Its_Front_Stays_Shut()
    {
        var answers = Answers("GND-45");
        const double Lid = 0.018711;
        var size = new Vector3D(0.08, 0.06, 0.1064);
        LinkedParts parts = new([new(Solid(0.09, size), ValueState.Typed), new(Solid(Lid, size), ValueState.Typed)],
            [new("lid", JointKind.Slider, 0, 1, new(default, NoTurn), new(default, NoTurn))], 0, new(new(0, 0, 1 + size.Z / 2), NoTurn), Weight);
        GroundStep Box(double bounce) => new([new(parts, true)], [.. Enumerable.Range(0, 2).SelectMany(part =>
            Corners(0, size, Floor, 0.3, bounce: bounce).Select(corner => corner with { Of = new(0, part) }))], []);

        // The speed of the lid out of the box just after the shock, in m/s.
        double Opening(double bounce, ShockOrder order, out GroundPiece landing)
        {
            GroundPiece? shock = null;
            var box = Box(bounce).InOrder(order);
            Run(box, box.Start([[0]]), 0.46, 20, piece => (shock ??= piece.IsLanding ? piece : null) is null);
            landing = shock!;
            return Math.Abs(landing.End.Groups[0].Speeds[0]);
        }

        Assert.Equal(0, Opening(0.9, ShockOrder.Together, out var hit), 1e-9);
        var speed = -hit.Start.Groups[0].Speeds[3];
        Holds(answers["speed at the floor"], speed);
        Holds(answers["energy of the lid at the floor"], 1000 * Lid * speed * speed / 2);
        Holds(answers["way that is free in front of the lid"], 1000 * Math.Abs(hit.Start.Groups[0].Values[0]));

        // The lowest speed that opens the lid, from GND-44.
        var opens = LowHigh.Exact(Answers("GND-44")["filled: stays shut below"].GetProperty("value").GetDouble());
        var word = BounceRuns.Of(null, bounce => (new[] { ShockOrder.Together, ShockOrder.FirstToLast, ShockOrder.LastToFirst }
            .Select(order => Bar.Word(LowHigh.Exact(Opening(bounce, order, out _)), opens)).Max(), true));
        Assert.NotEqual(Verdict.Refused, word);
        Assert.NotEqual(Verdict.Good, word);
    }

    private static GroundStep Ball(double? bounce) => new([new(Alone(new(0.1, default, new(1.6e-5, 1.6e-5, 1.6e-5, 0, 0, 0)), new(0, 0, 0.07), NoTurn), true)],
        [new("ball", new(0, 0), default, 0.02, Floor, 0.3, ValueState.Measured, Bounce: bounce)], []);

    // The ball falls from 50 mm. The word: it does not jump higher than a limit, in m.
    private static (Verdict Word, bool HasShock) Jumps(double bounce, double limit, double duration = 0.2)
    {
        var (ball, hits, top) = (Ball(bounce), false, 0.0);
        Run(ball, ball.Start([[]]), duration, 50, piece =>
        {
            hits |= piece.IsLanding;
            top = hits ? Math.Max(top, Place(piece.End).Z - 0.02) : 0;
            return true;
        });
        return (top <= limit ? Verdict.Good : Verdict.Refused, hits);
    }

    [Fact]
    public void A_Bounce_That_Nobody_Knows_Is_A_Range()
    {
        // With no bounce, a shock has no number. A run with no shock needs none.
        var ball = Ball(null);
        SettledMotion Height(double duration) => GroundRun.Of(ball, ball.Start([[]]), duration, duration, [1e-3], (piece, numbers) => numbers[0] = Place(piece.End).Z);
        var hit = Height(0.2);
        Assert.Equal((null, MotionFault.UnknownValue), (hit.Numbers, hit.Fault));
        Assert.Equal(Verdict.NotVerified, GroundRun.WordWithout(hit.Fault!.Value));
        Assert.NotNull(Height(0.02).Numbers);

        // The bounce 0.9 gives 40.5 mm, and 0 gives 0 mm. The word follows the worst end, and it is never good for a range.
        Verdict Word(LowHigh? bounce, double limit, double duration = 0.2) => BounceRuns.Of(bounce, one => Jumps(one, limit, duration));
        Assert.Equal(Verdict.Depends, Word(null, 0.03));
        Assert.Equal(Verdict.Depends, Word(null, 0.045));
        Assert.Equal(Verdict.Refused, Word(null, -1));
        Assert.Equal(Verdict.Good, Word(null, 0.03, 0.05));
        Assert.Equal(Verdict.Good, Word(new(0.5, 0.5, 0.5, ValueState.Measured), 0.03));
        Assert.Equal(Verdict.Depends, Word(new(0.5, 0.5, 0.5, ValueState.Supposed), 0.03));
        Assert.Equal(Verdict.Refused, Word(new(0.8, null, 0.9, ValueState.Measured), 0.03));

        // Here the high end decides alone: it must jump at least 10 mm, or the run has no number.
        Assert.Equal(Verdict.Depends, BounceRuns.Of(null, bounce => (Jumps(bounce, 0.01).Word == Verdict.Good ? Verdict.Refused : Verdict.Good, true)));
        Assert.Equal(Verdict.NotVerified, BounceRuns.Of(null, bounce => (bounce > 0.5 ? Verdict.NotVerified : Verdict.Refused, true)));

        // Nobody confirmed the 0.5, so the bounce goes from 0 to 0.9. A side that is absent goes to its end.
        Assert.Equal(Verdict.Depends, Word(new(0.5, 0.5, 0.5, ValueState.Unconfirmed), 0.03));
        Assert.Equal(Verdict.Depends, Word(new(0.5, null, null, ValueState.Measured), 0.03));
        Assert.Throws<ArgumentException>(() => Word(new(0.5, null, 1.1, ValueState.Measured), 0.03));
    }

    // A heavy plate comes down on a small ball that jumps between the plate and the floor: there are too many shocks for one step.
    [Fact]
    public void Many_Shocks_In_A_Short_Time_Give_No_Number()
    {
        var size = new Vector3D(0.1, 0.1, 0.02);
        var squeezed = new GroundStep(
            [new(Alone(Solid(1, size), new(0, 0, 0.0315), NoTurn, new Vector3D(0, 0, 0)), true), new(Alone(new(1e-5, default, new(1e-10, 1e-10, 1e-10, 0, 0, 0)), new(0, 0, 0.0105), NoTurn, new Vector3D(0, 0, 0)), true)],
            [
                new("floor", new(1, 0), default, 0.01, Floor, 0, ValueState.Measured, Bounce: 1),
                new("plate", new(1, 0), default, 0.01, new(new GroundPart(0, 0), new(0, 0, -0.01), new(0, 0, -1)), 0, ValueState.Measured, Bounce: 1),
            ], []);
        var start = squeezed.Start([[], []], [[0, 0, -1, 0, 0, 0], [0, 0, 0, 0, 0, 0]]);
        Assert.Null(squeezed.Next(start, 0.01, out var fault));
        Assert.Equal(MotionFault.Limits, fault);
        Assert.Equal(Verdict.NotVerified, GroundRun.WordWithout(fault!.Value));
    }
}
