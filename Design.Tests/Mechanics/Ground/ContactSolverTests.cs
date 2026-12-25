using System.Security.Cryptography;
using System.Text.Json;
using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Tests.Governance;

namespace Design.Tests.Mechanics.Ground;

// The pushes of the ground (row S7.1) against the cases GND-09 and GND-19. The program eng/long-cases runs the 30,000 shocks.
public class ContactSolverTests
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

    // Blocks of 40 x 40 x 20 mm with four corners in each joint, one step of 1 ms from rest. Each result is the normal force and the friction force.
    private static (double Normal, double Side)[] Stack(double degrees, params double[] masses)
    {
        var stack = new TouchingBodies();
        for (var i = 0; i < masses.Length; i++)
        {
            stack.Bodies.Add(TouchingBodies.Block(masses[i], new(0.04, 0.04, 0.02), new(1, 0, 0, 0)));
            foreach (var (x, y) in new[] { (-0.02, -0.02), (0.02, -0.02), (-0.02, 0.02), (0.02, 0.02) })
                stack.Places.Add(new(i, i - 1, new(0, 0, 1), new(x, y, -0.01), new(x, y, 0.01), 0.3));
        }
        const double step = 0.001;
        var angle = degrees * Math.PI / 180;
        var (answers, speeds, pushes) = stack.Rows(new Vector3D(Math.Sin(angle), 0, -Math.Cos(angle)) * (9.81 * step));
        var answer = ContactSolver.Solve(answers, speeds, pushes);
        Assert.True(answer.IsSolved);
        Assert.Null(ContactLaw.Fault(answers, speeds, pushes, answer.Pushes));
        double Sum(int joint, int axis) => Enumerable.Range(0, 4).Sum(corner => answer.Pushes[12 * joint + 3 * corner + axis]) / step;
        return [.. masses.Select((_, joint) => (Sum(joint, 0), Math.Sqrt(Sum(joint, 1) * Sum(joint, 1) + Sum(joint, 2) * Sum(joint, 2))))];
    }

    [Fact]
    public void Each_Joint_Of_A_Stack_Has_The_Weight_Above_It()
    {
        var ten = Stack(0, [.. Enumerable.Repeat(0.1, 10)]);
        for (var joint = 0; joint < 10; joint++)
            Holds("GND-09", $"stack A: joint {joint + 1} from the floor", ten[joint].Normal);
        var heavy = Stack(0, 0.1, 10);
        Holds("GND-09", "stack B: on the floor", heavy[0].Normal);
        Holds("GND-09", "stack B: between the blocks", heavy[1].Normal);
        var three = Stack(0, 0.01, 0.01, 0.01, 10);
        Holds("GND-09", "stack C: on the floor", three[0].Normal);
        for (var joint = 1; joint < 4; joint++)
            Holds("GND-09", $"stack C: joint {joint + 1} from the floor", three[joint].Normal);
        var slope = Stack(10, 0.1, 10);
        Holds("GND-09", "stack D: on the slope, normal force", slope[0].Normal);
        Holds("GND-09", "stack D: on the slope, friction force", slope[0].Side);
        Holds("GND-09", "stack D: between the blocks, normal force", slope[1].Normal);
    }

    [Fact]
    public void The_First_Shocks_Follow_The_Law_And_Give_No_Energy()
    {
        var shocks = new RandomShocks();
        var open = 0;
        var found = new List<double>();
        for (var i = 1; i <= 500; i++)
        {
            var shock = shocks.Next();
            if (i == 1)
            {
                Assert.Equal(Answer("GND-19", "row of random numbers after the first shock").GetProperty("property").GetString(), $"x = {shocks.State}");
                Holds("GND-19", "energy before the first shock", shock.Bodies.Sum(body => body.Energy));
            }
            var fault = shock.Fault(out var isSolved, found);
            Assert.True(fault is null, $"shock {i}: {fault}");
            open += isSolved ? 0 : 1;
        }
        Assert.Equal(Answer("GND-19", "row of random numbers after 500 shocks").GetProperty("property").GetString(), $"x = {shocks.State}");
        Assert.True(open <= Answer("GND-19", "first 500 shocks: shocks with no solution").GetProperty("atMost").GetDouble());
        // The same bits on each system of the pipeline.
        Assert.Equal("B973A82CFD297317", Convert.ToHexString(SHA256.HashData(found.SelectMany(BitConverter.GetBytes).ToArray()))[..16]);
    }

    // One row that gives 2 m/s for each N.s. Without a push it has the speed b.
    [Theory]
    [InlineData(PushKind.OneSided, 0, -4, 2)]
    [InlineData(PushKind.OneSided, 0, 4, 0)]
    [InlineData(PushKind.Bounded, 3, -4, 2)]
    [InlineData(PushKind.Bounded, 3, -10, 3)]
    [InlineData(PushKind.Bounded, 3, 10, -3)]
    [InlineData(PushKind.Bounded, 0, 10, 0)]
    public void A_Stop_And_A_Motor_Have_Their_Limits(PushKind kind, double limit, double speed, double push)
        => Assert.Equal(push, ContactSolver.Solve(new double[,] { { 2 } }, [speed], [new(kind, limit)]).Pushes[0], 1e-9);

    // A part of 4 kg on a floor with the friction 0.3, and a motor that pulls it along the floor to 1 m/s. The weight gives 4 N.s in this step.
    [Theory]
    [InlineData(0.8, 0.8, 0)]
    [InlineData(2, 2, 0.2)]
    [InlineData(20, 5.2, 1)]
    public void A_Motor_Pulls_A_Part_That_Slips_Or_Holds(double limit, double pull, double speed)
    {
        double[,] answers = { { 0.25, 0, 0, 0 }, { 0, 0.25, 0, 0.15 }, { 0, 0, 0.25, 0.2 }, { 0, 0.15, 0.2, 0.25 } };
        Push[] pushes = [new(PushKind.Contact, 0.3), new(PushKind.Bounded, limit)];
        double[] speeds = [-1, 0, 0, -1];
        var answer = ContactSolver.Solve(answers, speeds, pushes);
        Assert.Equal([4, pull], [answer.Pushes[0], answer.Pushes[3]], (one, two) => Math.Abs(one - two) < 1e-7);
        Assert.Equal(speed, ContactLaw.SpeedsAfter(answers, speeds, answer.Pushes)[3] + 1, 1e-8);
        Assert.Null(ContactLaw.Fault(answers, speeds, pushes, answer.Pushes));
        Assert.InRange(answer.Rounds, 0, 10);
        // The pushes of the last step are a good start, and they change nothing.
        var again = ContactSolver.Solve(answers, speeds, pushes, answer.Pushes);
        Assert.Equal(0, again.Rounds);
        Assert.Equal(answer.Pushes, again.Pushes, (one, two) => Math.Abs(one - two) < 1e-7);
    }

    // Two walls come together on a part at 0.1 m/s each. No push can stop them.
    [Fact]
    public void A_Machine_With_No_Right_Push_Says_So()
    {
        var answer = ContactSolver.Solve(new double[,] { { 1, -1 }, { -1, 1 } }, [-0.1, -0.1], [new(PushKind.OneSided), new(PushKind.OneSided)]);
        Assert.False(answer.IsSolved);
        Assert.InRange(answer.Error, 0.09, 1);
    }

    [Fact]
    public void A_Row_That_Nothing_Can_Move_Has_No_Answer()
    {
        Assert.False(ContactSolver.Solve(new double[,] { { 0 } }, [-1], [new(PushKind.OneSided)]).IsSolved);
        Assert.False(ContactSolver.Solve(new double[,] { { 1 } }, [double.NaN], [new(PushKind.OneSided)]).IsSolved);
        Assert.True(ContactSolver.Solve(new double[0, 0], [], []).IsSolved);
        Assert.Throws<ArgumentException>(() => ContactSolver.Solve(new double[,] { { 1 } }, [0], [new(PushKind.Contact, 0.3)]));
        Assert.Throws<ArgumentException>(() => ContactSolver.Solve(new double[,] { { 1 } }, [0], [new(PushKind.OneSided)], [0, 0]));
    }
}
