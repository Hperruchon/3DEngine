using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Tests.Governance;

namespace Design.Tests.Mechanics;

// Our motion on the floor against the numbers of MuJoCo (row S7.11, docs/design/sheets/sol-chocs-marche.md, section 8). The program eng/mujoco-judge wrote them on
// the PC, and MuJoCo does not run here. A difference asks a question; it never changes our answer.
public sealed class OutsideGroundTests(Xunit.Abstractions.ITestOutputHelper output)
{
    // The largest part of the largest move, and of the largest speed, that a difference can have (section 8).
    private const double Tolerance = 0.05;

    private static readonly OutsideGroundCase[] Cases = OutsideGroundCase.Read(File("cases.json"));
    private static readonly OutsideResults Judge = OutsideResults.Read(File("results.json"));

    public static TheoryData<string> Names => [.. Cases.Select(one => one.Case)];

    private static string File(string name) => RepositoryFiles.Read("eng", "judges", "cases", "ground", name);

    // Nine numbers of places, then nine of speeds. The three numbers of a point have the length of the point as their size.
    private static double[] Margins(OutsideResult judge)
    {
        double Largest(int first) => judge.Numbers.Max(row => Enumerable.Range(0, 3).Max(i => new Vector3D(row[first + 3 * i], row[first + 3 * i + 1], row[first + 3 * i + 2]).Length()));
        return [.. Enumerable.Repeat(Tolerance * Largest(0), 9), .. Enumerable.Repeat(Tolerance * Largest(9), 9)];
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void Our_motion_on_the_floor_agrees_with_the_outside_judge(string name)
    {
        var (one, judge) = (Cases.Single(item => item.Case == name), Judge.Results.Single(item => item.Case == name));
        Assert.Equal(one.Inputs(), judge.Inputs);
        var margins = Margins(judge);
        var doubt = judge.Changes.Zip(margins, (change, margin) => change / margin).Max();

        var machine = one.Machine();
        var run = GroundRun.Of(machine, machine.Start([[]], [one.Speeds]), one.Seconds, one.Seconds, [.. judge.Numbers.SelectMany(_ => margins)], (piece, numbers) =>
        {
            var row = (int)Math.Round(piece.End.Time / one.Seconds * one.Rows) - 1;
            if (row < 0 || Math.Abs(piece.End.Time - one.Seconds * (row + 1) / one.Rows) > 1e-9)
                return;
            var body = machine.Bodies(piece.End)[0][0];
            one.Numbers(body.Position, body.Turn, body.Velocity, body.TurnRate).CopyTo(numbers, 18 * row);
        });
        output.WriteLine($"{name}: {run.Fault} steps {run.Steps}, doubt of the judge {doubt:F3}");
        Assert.Null(run.Fault);

        var differences = run.Numbers!.Chunk(18).Zip(judge.Numbers, (ours, theirs) => ours.Zip(theirs).Select((pair, i) => Math.Abs(pair.First - pair.Second) / margins[i]).Max()).ToArray();
        output.WriteLine($"the differences are {string.Join(" ", differences.Select(part => part.ToString("F3")))} times the margin");
        Assert.True(doubt <= 1.0 / 3, $"the judge is not sure: {doubt}");
        Assert.True(differences.All(part => part <= 1), $"the largest difference is {differences.Max()} times the margin");
    }

    // The closed formula decides when the judge does not agree (section 8). The friction takes its part of the push, or the ball rolls. MuJoCo misses it from a friction of 0.2.
    [Theory]
    [InlineData(0.1)]
    [InlineData(0.2)]
    [InlineData(0.4)]
    public void A_ball_that_slides_in_its_bounce_follows_the_closed_formula(double friction)
    {
        var one = Cases.Single(item => item.Case == "ball thrown on the floor, that slips") with { Friction = friction };
        var machine = one.Machine();
        var run = GroundRun.Of(machine, machine.Start([[]], [one.Speeds]), 0.1, 0.1, [1e-6], (piece, numbers) => numbers[0] = machine.Bodies(piece.End)[0][0].Velocity.Length());

        var down = Math.Sqrt(one.Speeds[2] * one.Speeds[2] + 2 * 9.81 * one.Gap);
        var along = double.Hypot(one.Speeds[0], one.Speeds[1]);
        var after = Math.Max(along - friction * (1 + one.Bounce) * down, along * 5 / 7);
        var up = one.Bounce * down - 9.81 * (0.1 - (down + one.Speeds[2]) / 9.81);
        Assert.Equal(double.Hypot(after, up), run.Numbers![0], 1e-6);
    }
}
