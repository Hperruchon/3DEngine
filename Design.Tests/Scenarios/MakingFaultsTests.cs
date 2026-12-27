using System.Globalization;
using Design.Contracts.Fits;
using Design.Core.Queries;
using Design.Tests.Fits;
using Design.Tests.Queries.PlantedFaults;
using static Design.Tests.Making.CheckMakingTests;

namespace Design.Tests.Scenarios;

// Row B7.11 (TASK-1718): parts with a fault, and good parts, for the check of the making. The answers were calculated by hand from
// docs/design/sheets/nervures-fabrication.md, sections 7.4 to 7.7, and committed before the first run.
public sealed class MakingFaultsTests
{
    // An expected text is the whole word, then the lines that must be there. "0" is the part with the fault.
    [Theory]
    // Faults that must have a word other than "good".
    [InlineData("thin wall", "refused", "0 wall|refused|wall below the limit|1.3/1.5")]
    [InlineData("groove through a wall", "refused", "0 wall|refused|wall below the limit|0.8/1")]
    [InlineData("too large", "refused", "0 plate|refused|larger than the plate|235x60x10")]
    [InlineData("too high", "refused", "0 plate|refused|higher than the machine|40x30x95")]
    [InlineData("too long straight", "depends", "0 plate|depends|turn the part on the plate|200x30x10")]
    [InlineData("closed corner", "depends", "0 plate|depends|closed corner|195x190x10")]
    [InlineData("gap closed by layers", "refused", "gap 0-1|refused|the layers decide|0.22|worst -0.01..0.01|printed 0")]
    [InlineData("errors too large", "refused", "gap 0-1|refused|errors larger than the range|0.25|worst 0.09..0.41")]
    [InlineData("two classes", "depends", "gap 0-1|depends|the made parts decide|0.25|worst 0.09..0.41")]
    [InlineData("no plate height", "not-verified", "0 plate|not-verified|missing value", "0 plate needs plateZ")]
    [InlineData("no wall limit", "not-verified", "0 wall|not-verified|missing value", "0 wall needs minWall")]
    [InlineData("no material", "not-verified", "gap 0-1|not-verified|missing value|0.25|worst 0.188..0.312")]
    [InlineData("no process", "not-verified", "0 plate|not-verified|no process", "0 wall|not-verified|no process")]
    [InlineData("no opposite side", "not-verified", "0 wall|not-verified|no opposite side")]
    // The sheet makes a surface in the air an information that changes no word (section 7.7).
    [InlineData("overhang", "good", "0 air 1056", "0 foot 144")]
    [InlineData("bridge", "good", "0 air 880", "0 foot 320")]
    [InlineData("small foot", "good", "0 air 884", "0 foot 16")]
    // Good parts.
    [InlineData("good tray", "good", "0 plate|good||60x40x25", "0 wall|good||2.4/1.2", "0 air 0")]
    [InlineData("as large as the plate", "good", "0 plate|good||180x120x90")]
    [InlineData("good gap", "good", "gap 0-1|good||0.25|worst 0.188..0.312")]
    public async Task Each_part_has_the_word_the_place_and_the_number(string part, string word, params string[] lines)
    {
        using var objects = new PlantedObjects();
        var bodies = await Build(objects, part);
        var check = await objects.Asked<MakingCheckInfo>(new CheckMakingQuery());
        var said = Say(check, bodies);
        Assert.True(word == check.Verdict && lines.All(line => said.Any(one => one.StartsWith(line, StringComparison.Ordinal))), $"{check.Verdict}\n{string.Join('\n', said)}");
    }

    private static async Task<Guid[]> Build(PlantedObjects objects, string part)
    {
        Task<Guid> Block(double x, double y, double z) => objects.Block(0, x, 0, y, 0, z);
        async Task<Guid[]> Printed(Guid body, double wall = 1, string[]? values = null)
        {
            await Way(objects, body, await Own(objects, values ?? [Value("minWall", N(wall)), .. Plate(180, 180, 90)]), (0, 0, -1));
            return [body];
        }

        async Task<Guid[]> Gap(string[] grades, double low, double high, bool material = true)
        {
            var (box, lid) = await Slide(objects, 40, 39.75, FitRecord.SlideWide, low, high);
            var process = await Own(objects, [Value("minWall", "1"), .. Plate(180, 180, 90), .. grades]);
            await Way(objects, box, process, (0, 0, -1));
            await Way(objects, lid, process, (0, 0, -1));
            if (material)
                await Material(objects, box, lid);
            return [lid, box];
        }

        switch (part)
        {
            case "thin wall": return await Printed(await objects.Cut(await Block(50, 30, 20), await objects.Block(1.3, 48, 3, 27, 4, 25)), 1.5);
            case "groove through a wall":
                var tray = await objects.Cut(await Block(60, 30, 20), await objects.Block(4, 56, 4, 26, 4, 25));
                return await Printed(await objects.Cut(tray, await objects.Block(10, 50, -1, 3.2, 8, 12)));
            case "too large": return await Printed(await Block(235, 60, 10));
            case "too high": return await Printed(await Block(40, 30, 95));
            case "too long straight": return await Printed(await Block(200, 30, 10));
            case "closed corner": return await Printed(await Block(195, 190, 10), values: [Value("minWall", "1"), .. Plate(200, 200, 90, 20, 15)]);
            case "gap closed by layers":
                var slot = await objects.Cut(await Block(30, 30, 20), await objects.Block(-1, 31, 5, 31, 8.26, 11.24));
                var tongue = await objects.Block(0, 30, 6, 40, 8.37, 11.13);
                await CheckFitsTests.Fit(objects, FitRecord.SlideWide, 0.1, 0.4,
                    await CheckFitsTests.Face(objects, tongue, 'z', -1, 8.37), await CheckFitsTests.Face(objects, slot, 'z', 1, 8.26),
                    await CheckFitsTests.Face(objects, tongue, 'z', 1, 11.13), await CheckFitsTests.Face(objects, slot, 'z', -1, 11.24));
                var layers = await Own(objects, [Value("minWall", "1"), .. Plate(180, 180, 90), .. Grade(7), Value("firstLayer", "0.3"), Value("layer", "0.3"), Value("lipDrop", "0.02")]);
                await Way(objects, slot, layers, (0, 0, -1));
                await Way(objects, tongue, layers, (0, 0, -1));
                await Material(objects, slot, tongue);
                return [tongue, slot];
            case "errors too large": return await Gap(Grade(11), 0.2, 0.3);
            case "two classes": return await Gap(Grades(9, 11, 9, 11), 0.15, 0.35);
            case "no material": return await Gap(Grade(9), 0.15, 0.35, material: false);
            case "good gap": return await Gap(Grade(9), 0.15, 0.35);
            case "no plate height": return await Printed(await Block(40, 30, 20), values: [Value("minWall", "1"), .. Plate(180, 180, 90).Where(value => !value.Contains("plateZ"))]);
            case "no wall limit": return await Printed(await Block(40, 30, 20), values: Plate(180, 180, 90));
            case "no process": return [await Block(40, 30, 20)];
            case "no opposite side":
                float[] o = [0, 0, 0], x = [30, 0, 0], y = [0, 30, 0], z = [0, 0, 30];
                return await Printed(await objects.Mesh([[.. o, .. y, .. x], [.. o, .. x, .. z], [.. o, .. z, .. y], [.. x, .. y, .. z]]));
            case "overhang": return await Printed(await objects.Joined(await objects.Block(14, 26, 9, 21, 0, 20), await objects.Block(0, 40, 0, 30, 20, 26)));
            case "bridge": return await Printed(await objects.Cut(await Block(60, 20, 30), await objects.Block(8, 52, -1, 21, -1, 25)));
            case "small foot": return await Printed(await objects.Joined(await objects.Block(13, 17, 13, 17, 0, 4), await objects.Block(0, 30, 0, 30, 4, 24)));
            case "good tray": return await Printed(await objects.Cut(await Block(60, 40, 25), await objects.Block(2.4, 57.6, 2.4, 37.6, 2.4, 30)), 1.2);
            case "as large as the plate": return await Printed(await Block(180, 120, 90));
            default: throw new ArgumentException(part);
        }
    }

    private static string[] Plate(double x, double y, double z, double cornerX = 0, double cornerY = 0) =>
        [Value("plateX", N(x)), Value("plateY", N(y)), Value("plateZ", N(z)), Value("cornerX", N(cornerX)), Value("cornerY", N(cornerY))];

    // The zero that is added takes the sign off a zero.
    private static string N(double value) => (Math.Round(value, 3) + 0.0).ToString("0.###", CultureInfo.InvariantCulture);

    // What the check says, one text for each line. A body has its place in the list of the case.
    private static List<string> Say(MakingCheckInfo check, Guid[] bodies)
    {
        string Of(Guid? body) => $"{Array.IndexOf(bodies, body ?? Guid.Empty)}";
        List<string> said = [];
        foreach (var line in check.Lines)
            said.Add($"{(line.SurfaceBodyId is null ? "gap" : "lip")} {Of(line.BodyIdA)}-{Of(line.BodyIdB)}|{line.Verdict}|{line.Reason}|{N(line.TotalGap ?? line.Size ?? double.NaN)}"
                + $"|worst {N(line.Worst?.Low ?? double.NaN)}..{N(line.Worst?.High ?? double.NaN)}|printed {string.Join(',', line.PrintedGaps.Select(N))}");
        foreach (var part in check.Parts)
        {
            var (at, plate, wall) = (Of(part.BodyId), part.Plate, part.Wall);
            double[] sides = [plate.Length ?? double.NaN, plate.Width ?? double.NaN];
            said.Add($"{at} plate|{plate.Verdict}|{plate.Reason}|{N(sides.Max())}x{N(sides.Min())}x{N(plate.Height ?? double.NaN)}");
            said.Add($"{at} wall|{wall.Verdict}|{wall.Reason}|{N(wall.Thickness ?? double.NaN)}/{N(wall.Limit ?? double.NaN)}");
            said.AddRange(plate.Missing.Select(missing => $"{at} plate needs {missing.Key}"));
            said.AddRange(wall.Missing.Select(missing => $"{at} wall needs {missing.Key}"));
            said.Add($"{at} air {N(part.InAir?.Area ?? double.NaN)}");
            said.Add($"{at} foot {N(part.PlateFace?.Area ?? double.NaN)}");
        }

        return said;
    }
}
