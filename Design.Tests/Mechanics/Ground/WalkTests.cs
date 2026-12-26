using System.Text.Json;
using Design.Mechanics;
using Design.Tests.Governance;
using Design.Values;

namespace Design.Tests.Mechanics.Ground;

// The walk of the test robot (row S7.14). The full walks of GND-26 to GND-33 and GND-51 take some seconds each, so eng/long-cases runs them.
public class WalkTests
{
    private const double Degree = Math.PI / 180;

    private static void Holds(string file, string name, double value)
    {
        using var text = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", "Ground", file + ".json"));
        var answer = text.RootElement.GetProperty("answers").EnumerateArray().Single(answer => answer.GetProperty("name").GetString() == name);
        var (wanted, tolerance) = (answer.GetProperty("value").GetDouble(), answer.GetProperty("tolerance").GetDouble());
        Assert.InRange(value, wanted - tolerance, wanted + tolerance);
    }

    // The word is "good" only when the person accepts the gap to the distance of the orders.
    [Fact]
    public void The_Robot_Walks_For_One_Second()
    {
        var walk = new WalkRobot().Go(1, 50);
        Holds("GND-27", "distance after 1 s", walk.Distance);
        Assert.Equal((1, false), (walk.Time, walk.IsTouching));
        Assert.InRange(walk.Tilt, 0, 0.01);
        Assert.InRange(walk.Slips.Max(), 0, 3);
        Assert.Equal((Verdict.Depends, Verdict.Good), (walk.Word(80), walk.Word(80, 0.75, 0.02)));
    }

    // Three feet that hold and the motors have more pushes than the robot has motions. Each size of the step has an answer when the feet change (R-0708).
    [Theory]
    [InlineData(false, 0.52, 104)]
    [InlineData(false, 0.52, 78)]
    [InlineData(true, 0.02, 20)]
    public void The_Feet_Change_With_Each_Size_Of_The_Step(bool hasPointFeet, double duration, int steps) =>
        Assert.Equal(duration, new WalkRobot { HasPointFeet = hasPointFeet }.Go(duration, steps).Time);

    // GND-31: the last steps before the robot brakes the most. At 22 mm the robot does not tip, but it has less than 1 mm, so the word is not "good".
    [Fact]
    public void A_Mass_Centre_Too_Far_Forward_Is_Refused()
    {
        var limit = new WalkRobot { HasPointFeet = true }.ForwardLimit(50);
        Holds("GND-31", "limit before it tips", limit);
        Assert.Equal([Verdict.Good, Verdict.Depends, Verdict.Refused], new[] { 20, 22, 26 }.Select(forward => new Walk { Distance = 320, Margin = limit - forward }.Word(320)));
    }

    // GND-51, fault 6.
    [Fact]
    public void A_Belly_Under_Its_Feet_Is_Refused_At_The_Start() => Assert.Equal((0, Verdict.Refused), (new WalkRobot { Belly = 0.081 }.Go(1, 1) is var walk ? walk.Time : 1, walk.Word(80, 80, 180)));

    // GND-35: the foot goes along an arc about the first joint. Variant B is the leg with two joints at its orders.
    [Fact]
    public void A_Foot_That_Turns_About_Its_Hip_Goes_To_The_Side()
    {
        var (lift, knee) = WalkRobot.Bend(0.08, 0.05);
        var (start, middle, end) = (Foot([-20 * Degree, lift, knee]), Foot([0, lift, knee]), Foot([20 * Degree, lift, knee]));
        Holds("GND-35", "A: move to the side", 1000 * Math.Abs(middle.Y - start.Y));
        Holds("GND-35", "A: move forward", 1000 * Math.Abs(end.X - start.X));

        var two = new WalkRobot { IsKneeFixed = true };
        var (first, second) = (two.Build().Pose, two.Build(0.25).Pose);
        Holds("GND-35", "B: turn", 2 * Math.Abs(first[0]) / Degree);
        Holds("GND-35", "B: move to the side", 1000 * Math.Abs(Foot(second[..3], two).Y - Foot(first[..3], two).Y));

        static Vector3D Foot(double[] leg, WalkRobot? robot = null)
        {
            var (step, pose, _) = (robot ?? new()).Build();
            var last = step.Bodies(step.Start([[.. leg, .. pose[3..]]]))[0][3];
            return last.Position + last.Turn * new Vector3D(0.08, 0, 0);
        }
    }
}
