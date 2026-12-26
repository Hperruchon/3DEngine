using System.Text.Json;
using Design.Mechanics;
using Design.Mechanics.Solid;
using Design.Tests.Governance;

namespace Design.Tests.Mechanics.Solids;

// How far the loads can grow before a part goes out to the side (row S8.12, ADR-0844), against case 22 and against CalculiX 2.24 (*BUCKLE, C3D20R, run by hand on the PC).
public sealed class BucklingTests
{
    // Each part is held at x = 0 and pressed with 0.1 MPa on its other end. By symmetry, half of a column with two hinges is a column that is held in the middle.
    // The case, the lines of the first grid, the stiffness, the expected number of times with its tolerance, and what the errors and a push that turns leave of it at least and at most.
    public static TheoryData<string, double[], double[], double[], double, double, double, double> Parts => new()
    {
        { "held and free", [0, 60, 120], [0, 10], [0, 4], 2060, 0.02, 0.71, 0.746 },
        { "hinged at both ends", [0, 30, 60], [0, 10], [0, 4], 2060, 0.02, 0.72, 0.746 },
        { "thin wall", [0, 20, 40], [0, 10, 20], [0, 1], 2000, 0.02, 0.70, 0.746 },
        { "thin angle, large bricks", [0, 20], [0, 0.5, 20.5], [0, 0.5, 20.5], 2000, 0.05, 0.52, 0.69 },
    };

    // CalculiX, at 1605 and 3181 nodes, in times of the same load.
    private static readonly Dictionary<string, double> Judge = new() { ["thin wall"] = 2.6638, ["thin angle, large bricks"] = 6.8120 };

    private static double Case(string name) => JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", "STR-22.json")).RootElement
        .GetProperty("answers").EnumerateArray().Single(one => one.GetProperty("name").GetString() == name).GetProperty("value").GetDouble();

    [Theory]
    [MemberData(nameof(Parts))]
    public void A_pressed_part_goes_out_to_the_side_at_the_number_of_the_case(string name, double[] x, double[] y, double[] z, double stiffness, double tolerance, double least, double most)
    {
        var first = name == "thin angle, large bricks" ? new Grid(x, y, z, Shapes.Pulled([[(0, 0), (20.5, 0), (20.5, 0.5), (0.5, 0.5), (0.5, 20.5), (0, 20.5)]], 20, default, new(0, 1, 0), new(0, 0, 1))) : new Grid(x, y, z);
        var expected = Judge.TryGetValue(name, out var times) ? times : Case(name) / (0.1 * 40);

        var found = Study(first, stiffness, 0.1).Buckling.Lowest(8, out var fault);

        Assert.Null(fault);
        Assert.InRange(found!.Value.Factor / expected, 1 - tolerance, 1 + tolerance);
        Assert.InRange(found.Value.AtLeast / expected, least, most);
        // Half of the number is for a real form. The stress of a part that is near its end grows without a limit.
        var real = found.Value.AtLeast / 2;
        Assert.Equal(real > 1 ? real / (real - 1) : null, found.Value.StressGrowth);
    }

    // A pull holds a part straight, so the number is the largest one that the search gives. The part is then 60 mm long and gets 0.0029 mm longer: a quarter of its 4 mm is 343 times that, and a push that turns leaves 3 / 4.
    [Fact]
    public void A_pulled_part_never_goes_out_to_the_side()
    {
        var found = Study(new([0, 30, 60], [0, 10], [0, 4]), 2060, -0.1).Buckling.Lowest(8, out _);
        Assert.Equal(1000, found!.Value.Factor);
        Assert.InRange(found.Value.AtLeast, 250, 265);
    }

    // A coarse grid gives more than the largest number, 1000, and the finest one less (review of the row).
    [Fact]
    public void A_part_near_the_largest_number_keeps_its_number()
    {
        var found = Study(new([0, 30, 60], [0, 10], [0, 4]), 2060, Case("hinged at both ends") / 40 / 992).Buckling.Lowest(8, out _);
        Assert.InRange(found!.Value.Factor, 980, 1000);
    }

    [Fact]
    public void A_part_that_nothing_holds_has_no_number()
    {
        Assert.Null(Study(new([0, 20, 40], [0, 5], [0, 5]), 2000, 0.1, isFree: true).Buckling.Lowest(8, out var fault));
        Assert.Equal(SolidFault.EndsNotKnown, fault);
    }

    private static GridStudy Study(Grid first, double stiffness, double pressure, bool isFree = false)
    {
        var study = GridStudy.Of([On(first), On(first.Halved()), On(first.Halved().Halved())], 8, out var fault);
        Assert.Null(fault);
        return study!;

        SolidQuestion On(Grid grid)
        {
            var pressed = grid.Surface((_, outward) => outward.X > 0.99 || isFree && outward.X < -0.99).ToList();
            return new(grid, stiffness, 0.3, isFree ? [] : [new(SupportKind.Fixed, grid.Surface((_, outward) => outward.X < -0.99))], [new PressureLoad(pressed, [.. pressed.Select(_ => pressure)])])
            {
                Free = isFree ? new(1.24e-6, default) : null,
            };
        }
    }
}
