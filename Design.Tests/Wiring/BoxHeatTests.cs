using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Electric;
using Design.Tests.Electric;
using Design.Tests.Geometry;
using Design.Values;

namespace Design.Tests.Wiring;

// ADR-0828 items 6 to 8 (row S5.12, TASK-1661): the air in a closed box, from its bodies.
public sealed class BoxHeatTests
{
    private static async Task<Guid> Box(WiringProject project, double[] size, double[] centre)
        => await project.Applied(new TranslateCommand { BodyId = await project.Applied(new CreateBoxCommand { SizeX = size[0], SizeY = size[1], SizeZ = size[2] }, "bodyId"), Dx = centre[0], Dy = centre[1], Dz = centre[2] }, "bodyId");

    // A box with one corner at the origin and the walls -x, +x, -y, +y, -z and +z. With a lid, the wall +z is a body of its own.
    internal static async Task<string> Hollow(WiringProject project, double[] size, double[] walls, double? lidAt = null)
    {
        var top = lidAt is null ? size[2] : size[2] - walls[5];
        var body = await Box(project, [size[0], size[1], top], [size[0] / 2, size[1] / 2, top / 2]);
        double[] high = [size[0] - walls[1], size[1] - walls[3], lidAt is null ? size[2] - walls[5] : size[2] + 5];
        var inside = await Box(project, [high[0] - walls[0], high[1] - walls[2], high[2] - walls[4]], [(high[0] + walls[0]) / 2, (high[1] + walls[2]) / 2, (high[2] + walls[4]) / 2]);
        body = await project.Applied(new SubtractCommand { MinuendBodyId = body, SubtrahendBodyId = inside }, "bodyId");
        return lidAt is not { } at ? $"{body}" : $"{body},{await Box(project, [size[0], size[1], walls[5]], [size[0] / 2, size[1] / 2, at + (walls[5] / 2)])}";
    }

    private static async Task<BoxHeatInfo> Ask(WiringProject project, string bodies, double? watts = null)
        => (await project.Session.Query<BoxHeatInfo>(new CheckBoxHeatQuery { BodyIds = bodies, Watts = watts })).Result!;

    [NativeManifoldFact]
    public async Task Case_31_Has_Its_Answers()
    {
        var project = WiringProject.WithRealBodies();
        var box = await Hollow(project, [100, 60, 30], [2, 2, 2, 2, 2, 2], lidAt: 28);
        var thick = await Hollow(project, [100, 60, 30], [5, 2, 2, 2, 2, 2]);
        var (one, two, five) = (await Ask(project, box, 1), await Ask(project, box, 2), await Ask(project, thick, 1));
        Dictionary<string, object> results = new()
        {
            ["area for the high side"] = one.Areas!.Small,
            ["area for the low side"] = one.Areas!.Large,
            ["U for the high side"] = 1 / (one.AirHigh!.Value - 25) / one.Areas!.Small,
            ["U for the low side"] = 1 / (one.AirLow!.Value - 25) / one.Areas!.Large,
            ["1 W: low rise"] = one.AirLow.Value - 25,
            ["1 W: high rise"] = one.AirHigh.Value - 25,
            ["2 W: low rise"] = two.AirLow!.Value - 25,
            ["2 W: high rise"] = two.AirHigh!.Value - 25,
            ["largest heat that is good for PLA"] = one.GoodWatts!.Value,
            ["smallest heat that is refused for PLA"] = one.RefusedWatts!.Value,
            ["31b, one wall of 5 mm: U for the high side"] = 1 / (five.AirHigh!.Value - 25) / five.Areas!.Small,
            ["31b, one wall of 5 mm: 1 W, high rise"] = five.AirHigh.Value - 25,
            ["31b, one wall of 5 mm: 1 W, low rise"] = five.AirLow!.Value - 25,
        };
        foreach (var watts in new[] { "1", "1.13", "1.14", "1.32", "1.33", "4.89", "4.9" })
            results[$"{watts} W: word against PLA"] = Verdicts.Of((await Ask(project, box, double.Parse(watts, System.Globalization.CultureInfo.InvariantCulture))).Verdict);
        foreach (var air in new[] { 25, 45 })
        {
            var wires = WireHeat.Temperature(new(0.05315, 0.3255, 0.76, 1.7), [new(1, 4.05)], 2, air, air)!.Value;
            var name = $"two wires AWG 22, 4.05 A, air of {air} C: ";
            (results[name + "low temperature"], results[name + "high temperature"], results[name + "word"]) = (wires.Low!.Value, wires.High!.Value, WireHeat.Word(wires, ClosedBoxHeat.PlaKeeps, ClosedBoxHeat.PlaBends));
        }

        ElectricCase.Check("ELE-31", results, "2 W: rise of a published formula");
        // A turned box has the same answer, and a turned box with a wall in its middle has none.
        foreach (var reason in new[] { "calculated", "walls-unknown" })
        {
            List<Guid> turned = [];
            var body = await Hollow(project, [100, 60, 30], [5, 2, 2, 2, 2, 2]) + (reason == "calculated" ? "" : $",{await Box(project, [2, 56, 26], [50, 30, 15])}");
            foreach (var id in body.Split(',').Select(Guid.Parse))
                turned.Add(await project.Applied(new RotateCommand { BodyId = id, Qw = 0.75, Qx = 0.25, Qy = 0.5, Qz = -0.375 }, "bodyId"));
            var answer = await Ask(project, string.Join(',', turned), 1);
            Assert.Equal(reason, answer.Reason);
            if (reason == "calculated")
                Assert.Equal(five.AirHigh.Value, answer.AirHigh!.Value, 1e-6);
        }

        // The air of the project counts, and no heat gives no word.
        var none = await Ask(project, box);
        Assert.Equal(("not-verified", "no-watts", true, 25.0), (none.Verdict, none.Reason, none.RoomIsDefault, none.RoomCelsius));
        await project.Applied(new SetElectricConditionsCommand { AmbientCelsius = "35" });
        Assert.Equal(("depends", false), ((await Ask(project, box, 1)).Verdict, (await Ask(project, box, 1)).RoomIsDefault));
    }

    // The judge: the areas and the walls of the numbers that made the box, and the heat through each side added one by one.
    [NativeManifoldFact]
    public async Task Random_Boxes_Have_The_Answer_Of_Their_Numbers()
    {
        Random random = new(512);
        for (var i = 0; i < 12; i++)
        {
            var project = WiringProject.WithRealBodies();
            double[] size = [random.Next(40, 120), random.Next(40, 120), random.Next(40, 120)];
            double[] walls = [.. Enumerable.Range(0, 6).Select(_ => random.Next(2, 9) / 2.0)];
            var watts = random.Next(1, 40) / 4.0;
            var answer = await Ask(project, await Hollow(project, size, walls, i % 2 == 0 ? size[2] - walls[5] : null), watts);
            double[] sides = [size[1] * size[2], size[0] * size[2], size[0] * size[1]];
            double weak = 0, strong = 0;
            var (x, y, z) = (size[0] - walls[0] - walls[1], size[1] - walls[2] - walls[3], size[2] - walls[4] - walls[5]);
            foreach (var side in new[] { y * z, y * z, x * z, x * z, x * y, x * y }.Order().Take(5))
                weak += side / (200_000 + (walls.Max() * 1000 / 0.13) + 125_000);
            foreach (var side in sides)
                strong += 2 * side / ((walls.Min() * 1000 / 0.25) + (2_000_000 / 15.0));
            var (low, high) = (25 + (watts / strong), 25 + (watts / weak));
            Assert.Equal((low, high), (answer.AirLow!.Value, answer.AirHigh!.Value), Near);
            Assert.Equal(high <= 54 ? "good" : low > 57 ? "refused" : "depends", answer.Verdict);
        }
    }

    private static readonly IEqualityComparer<(double, double)> Near = EqualityComparer<(double, double)>.Create((a, b) => Math.Abs(a.Item1 - b.Item1) + Math.Abs(a.Item2 - b.Item2) < 1e-6, _ => 0);

    [NativeManifoldFact]
    public async Task What_Is_Not_One_Closed_Box_Is_Never_A_Sure_Word()
    {
        var project = WiringProject.WithRealBodies();
        double[] size = [60, 50, 40], walls = [2, 2, 2, 2, 2, 2];
        async Task Expect(string bodies, double watts, string verdict, string reason)
        {
            var answer = await Ask(project, bodies, watts);
            Assert.Equal((verdict, reason), (answer.Verdict, answer.Reason));
        }

        // The lid is 5 mm above its place. With no lid the box is open: much heat depends, and a little heat is good because the open box is colder.
        var apart = await Hollow(project, size, walls, lidAt: 43);
        await Expect(apart, 0.1, "not-verified", "bodies-apart");
        await Expect(apart.Split(',')[0], 0.1, "good", "not-closed");
        await Expect(apart.Split(',')[0], 50, "depends", "not-closed");
        // Thick walls: the outside area gives 53.6 °C and "good", and the area of the space gives 81.8 °C.
        await Expect(await Hollow(project, [40, 40, 40], [5.8, 5.8, 5.8, 5.8, 5.8, 5.8]), 0.62, "depends", "calculated");
        // A full block, a box with two spaces, and a box on a plate that is much larger.
        await Expect($"{await Box(project, size, [0, 0, 0])}", 0.1, "not-verified", "walls-unknown");
        var closed = await Hollow(project, size, walls);
        await Expect($"{closed},{await Box(project, [2, 46, 36], [30, 25, 20])}", 0.1, "not-verified", "walls-unknown");
        await Expect($"{closed},{await Box(project, [200, 200, 2], [30, 25, -1])}", 0.1, "not-verified", "walls-unknown");
        // The inputs of the reviewer: a small space in one corner, a wall in the middle of thick walls, a pocket in a thick floor, and a large opening in the top and the bottom.
        size = [100, 60, 30];
        var corner = $"{await Box(project, [2, 28, 26], [29, 16, 15])},{await Box(project, [26, 2, 26], [15, 29, 15])}";
        await Expect($"{await Hollow(project, size, walls)},{corner}", 1.3, "not-verified", "walls-unknown");
        await Expect($"{await Hollow(project, size, [5, 5, 5, 5, 5, 5])},{await Box(project, [2, 50, 20], [50, 30, 15])}", 1.2, "not-verified", "walls-unknown");
        var pocket = await project.Applied(new SubtractCommand { MinuendBodyId = Guid.Parse(await Hollow(project, [100, 60, 60], [2, 2, 2, 2, 16, 2])), SubtrahendBodyId = await Box(project, [30, 25, 10], [50, 29.5, 7]) }, "bodyId");
        await Expect($"{pocket}", 1.5, "not-verified", "walls-unknown");
        var open = new SubtractCommand { MinuendBodyId = Guid.Parse(await Hollow(project, size, walls)), SubtrahendBodyId = await Box(project, [35, 40, 50], [50, 30, 15]) };
        await Expect($"{await project.Applied(open, "bodyId")}", 8.5, "depends", "not-closed");
    }
}
