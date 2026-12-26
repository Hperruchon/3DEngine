using System.Text.Json;
using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Tests.Governance;
using Design.Values;
using static Design.Tests.Mechanics.Ground.GroundScenes;

namespace Design.Tests.Mechanics.Ground;

// The walker with two stiff legs and no motor, on a slope (GND-18, row S7.9). The feet of the case have no mass, and our solver refuses that. So the equations of
// the case give the way between two shocks here, and our solver gives the same shock with feet that are almost without mass.
public class SlopeWalkerTests
{
    private readonly record struct Legs(double A, double TurnA, double B, double TurnB)
    {
        public Legs Plus(Legs other, double times) => new(A + other.A * times, TurnA + other.TurnA * times, B + other.B * times, TurnB + other.TurnB * times);
    }

    private static Legs Change(Legs at, double slope) => new(at.TurnA, Math.Sin(at.A - slope), at.TurnB,
        Math.Sin(at.A - slope) + at.TurnA * at.TurnA * Math.Sin(at.B) - Math.Cos(at.A - slope) * Math.Sin(at.B));

    private static Legs Next(Legs at, double slope, double step)
    {
        var first = Change(at, slope);
        var second = Change(at.Plus(first, step / 2), slope);
        var third = Change(at.Plus(second, step / 2), slope);
        var last = Change(at.Plus(third, step), slope);
        return at.Plus(first, step / 6).Plus(second, step / 3).Plus(third, step / 3).Plus(last, step / 6);
    }

    private static Legs Shock(Legs at) => new(-at.A, at.TurnA * Math.Cos(2 * at.A), -2 * at.A, (1 - Math.Cos(2 * at.A)) * at.TurnA * Math.Cos(2 * at.A));

    // One step of the walker, from just after a shock to just before the next one.
    private static (Legs End, double Time) Step(double a, double turnA, double slope)
    {
        const double Size = 0.005;
        var at = new Legs(a, turnA, 2 * a, (1 - Math.Cos(2 * a)) * turnA);
        for (var i = 0; i < 2000; i++)
        {
            var next = Next(at, slope, Size);
            if (next.A < 0 && next.B - 2 * next.A >= 0 && at.B - 2 * at.A < 0)
            {
                var (low, high) = (0.0, Size);
                for (var j = 0; j < 50; j++)
                {
                    var middle = (low + high) / 2;
                    var there = Next(at, slope, middle);
                    (low, high) = there.B - 2 * there.A < 0 ? (middle, high) : (low, middle);
                }
                return (Next(at, slope, high), i * Size + high);
            }
            at = next;
        }
        throw new InvalidOperationException("The walker makes no step.");
    }

    private static (double A, double TurnA) After(double a, double turnA, double slope) => Shock(Step(a, turnA, slope).End) is var end ? (end.A, end.TurnA) : default;

    // The step that repeats, and the change of its end for the change of its start. The search starts near one of another slope.
    private static (double A, double TurnA, double[] Change) Repeats(double slope, double a, double turn)
    {
        var change = new double[4];
        for (var i = 0; i < 8; i++)
        {
            const double Near = 1e-5;
            var (more, less) = (After(a + Near, turn, slope), After(a - Near, turn, slope));
            var (faster, slower) = (After(a, turn + Near, slope), After(a, turn - Near, slope));
            change = [(more.A - less.A) / (2 * Near), (faster.A - slower.A) / (2 * Near), (more.TurnA - less.TurnA) / (2 * Near), (faster.TurnA - slower.TurnA) / (2 * Near)];
            var end = After(a, turn, slope);
            var (errorA, errorTurn) = (end.A - a, end.TurnA - turn);
            var size = (change[0] - 1) * (change[3] - 1) - change[1] * change[2];
            a -= ((change[3] - 1) * errorA - change[1] * errorTurn) / size;
            turn -= ((change[0] - 1) * errorTurn - change[2] * errorA) / size;
        }
        return (a, turn, change);
    }

    private static double LargestFactor(double[] change)
    {
        var (half, size) = ((change[0] + change[3]) / 2, change[0] * change[3] - change[1] * change[2]);
        var under = half * half - size;
        return under < 0 ? Math.Sqrt(size) : Math.Abs(half) + Math.Sqrt(under);
    }

    [Fact]
    public void A_Walker_With_Two_Legs_Repeats_Its_Step_On_A_Slope()
    {
        using var file = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", "Ground", "GND-18.json"));
        var answers = file.RootElement.GetProperty("answers").EnumerateArray().ToDictionary(one => one.GetProperty("name").GetString()!);
        void Holds(string name, double found) => Assert.True(
            Math.Abs(found - answers[name].GetProperty("value").GetDouble()) <= answers[name].GetProperty("tolerance").GetDouble(), $"{name}: {found:R}");
        var (a, turn, change) = Repeats(0.009, 0.2, -0.2);
        var (end, time) = Step(a, turn, 0.009);
        Holds("0.009: angle at the start of a step", a);
        Holds("0.009: time of a step", time);
        Holds("0.009: turning speed at the start of a step", turn);
        Holds("0.009: largest factor", LargestFactor(change));
        var steeper = (A: a, TurnA: turn, Change: change);
        for (var slope = 0.010; slope < 0.0149; slope += 0.001)
            steeper = Repeats(slope, steeper.A, steeper.TurnA);
        steeper = Repeats(0.0150, steeper.A, steeper.TurnA);
        Holds("0.0150: largest factor", LargestFactor(steeper.Change));
        Holds("0.0152: largest factor", LargestFactor(Repeats(0.0152, steeper.A, steeper.TurnA).Change));

        // Our solver, with the state of the case just before the shock.
        var (after, expected) = (Landing(end), Shock(end));
        Assert.Equal(expected.TurnA, after.TurnA, 2e-5);
        Assert.Equal(expected.TurnB, after.TurnB, 2e-5);
    }

    private static (double TurnA, double TurnB) Landing(Legs before)
    {
        // The first leg has the hip and its foot, so its mass centre is a very small distance under the hip.
        const double Foot = 1e-5, Under = Foot / (1 + Foot), Height = 1 - Under;
        var across = new UnitQuaternion(Math.Sqrt(0.5), -Math.Sqrt(0.5), 0, 0);
        var legs = new LinkedParts(
            [
                new(new(1 + Foot, new(0, 0, -Under), new(Foot * Height, Foot * Height, Foot * 1e-4, 0, 0, 0)), ValueState.Standard),
                new(new(Foot, new(0, 0, -1), new(Foot * 1e-4, Foot * 1e-4, Foot * 1e-4, 0, 0, 0)), ValueState.Standard),
            ],
            [new("hip", JointKind.Pivot, 0, 1, new(default, across), new(default, across))], 0,
            new(new(-Math.Sin(before.A), 0, Math.Cos(before.A)), new(Math.Cos(before.A / 2), 0, -Math.Sin(before.A / 2), 0)), default);
        var walker = new GroundStep([new(legs, true)],
            [.. new[] { 0, 1 }.Select(leg => new GroundPoint($"foot {leg}", new(0, leg), new(0, 0, -1), 0, Floor, 5, ValueState.Standard, Bounce: 0))], []);
        var start = walker.Start([[before.B]], [[before.TurnB, -Height * Math.Cos(before.A) * before.TurnA, 0, -Height * Math.Sin(before.A) * before.TurnA, 0, -before.TurnA, 0]]);
        var landing = walker.Next(start, 1e-6, out var fault)?.First(piece => piece.IsLanding) ?? throw new InvalidOperationException(fault.ToString());
        var speeds = landing.End.Groups[0].Speeds;
        var (old, front) = (speeds[5], speeds[5] + speeds[0]);
        return (-front, old - front);
    }
}
