using System.Text.Json;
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

    [Theory]
    [InlineData("GND-37", "side along x: move", 0, 1)]
    [InlineData("GND-37", "turned by 30 degrees: move", 30, 1)]
    [InlineData("GND-39", "move", 0, 5)]
    public void A_Cube_Slides_Over_The_Hole_Of_A_Plate(string name, string answer, double turned, int holes)
    {
        var motion = CubeOnPlate(turned, [.. new[] { (0.0, 0.0), (0.06, 0.06), (0.06, -0.06), (-0.06, 0.06), (-0.06, -0.06) }.Take(holes)]);
        var (start, shocks) = (Start(motion), 0);
        var end = Run(motion, start, 0.62, 31, piece => (shocks += piece.IsFast ? 1 : 0) >= 0);
        var move = Place(end, 1) - Place(start, 1);
        Holds(name, answer, 1000 * move.Dot(Downhill(20, 0)));
        Assert.Equal(0, move.Y * 1000, 0.001);
        Assert.Equal(0, shocks);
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
        Holds("GND-40", "force on the slope", SolidStep.ForceOf(end, 0).Dot(normal));
        Holds("GND-40", "force between the first and the second cube", SolidStep.ForceOf(end, 1).Dot(normal));
        Holds("GND-40", "force between the second and the third cube", SolidStep.ForceOf(end, 2).Dot(normal));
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

    [Fact]
    public void An_Stl_Wheel_Gives_No_Word_Until_A_Person_Says_What_It_Is()
    {
        var sides = Wheel(false, true);
        Assert.Null(sides.Next(Start(sides), 0.01, out var fault));
        Assert.Equal(MotionFault.LooksRound, fault);
        Assert.StartsWith("side", sides.Face);

        var wheel = Wheel(true, false);
        var start = Start(wheel);
        Holds("GND-43", "after 'C'est une roue': move of the centre", 1000 * (Place(Run(wheel, start, 0.5, 50)) - Place(start)).Length());
    }
}
