using System.Globalization;
using System.Text.Json;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Tests.Governance;

namespace Design.Tests.Data;

// ADR-0610 items 3, 4 and 7 (row B7.1, TASK-1216): the family "process", its list of errors, and the sheets of the processes and of the materials.
public sealed class ProcessSheetTests
{
    private static async Task<IReadOnlyList<LibrarySheet>> Library()
        => (await new DocumentSession(DesignHosting.CreateDefault(new InProcessMeshBackend())).Query<LibraryInfo>(new GetLibraryQuery())).Result!.Sheets;

    private static double Number(string? text) => double.Parse(text!, CultureInfo.InvariantCulture);

    private static async Task<Dictionary<(string Key, string? Condition), DataValue>> Values(string key)
        => (await Library()).Single(sheet => sheet.Key == key).Values.ToDictionary(value => (value.Key, value.Condition));

    private static string Process(string values = "", string errors = "")
        => $"{{ \"format\": 1, \"family\": \"process\", \"key\": \"test\", \"version\": 1, \"name\": \"Test\", \"values\": [{values}], \"errors\": [{errors}] }}";

    private static string Line(string feature = "hole", string? from = "3", string? to = "6", string low = "0.05", string high = "0.10", string unit = "mm")
        => $"{{ \"feature\": \"{feature}\", {(from is null ? "" : $"\"sizeFrom\": \"{from}\", ")}{(to is null ? "" : $"\"sizeTo\": \"{to}\", ")}\"low\": \"{low}\", \"high\": \"{high}\", \"unit\": \"{unit}\", \"state\": \"typed\", \"source\": \"Test.\" }}";

    [Fact]
    public void A_Print_Has_The_Keys_Of_The_List()
    {
        var root = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Data", "Cases", "units.json")).RootElement;
        var lines = root.GetProperty("keys").EnumerateArray()
            .Where(item => item.GetProperty("family").GetString() == DataSheetRecord.Process && item.GetProperty("kind").GetString() == "print").ToList();
        Assert.Equal(lines.SelectMany(line => line.GetProperty("keys").EnumerateArray()).Select(key => key.GetString()), DataKeys.Of(DataSheetRecord.Process));
        foreach (var line in lines)
            Assert.All(line.GetProperty("keys").EnumerateArray(), key => Assert.Equal(line.GetProperty("unit").GetString(), DataKeys.Of(DataSheetRecord.Process, key.GetString()!)!.Unit));
        var features = root.GetProperty("keys").EnumerateArray().Where(item => item.TryGetProperty("kind", out var kind) && kind.GetString() == "errors[]").ToList();
        Assert.Equal(DataKeys.FeatureNames.Concat(["sizeFrom", "sizeTo"]).Order(StringComparer.Ordinal),
            features.SelectMany(line => line.GetProperty("keys").EnumerateArray()).Select(key => key.GetString()!).Order(StringComparer.Ordinal));
        foreach (var line in features)
            Assert.All(line.GetProperty("keys").EnumerateArray().Where(key => DataKeys.Feature(key.GetString()) is not null),
                key => Assert.Equal(line.GetProperty("unit").GetString(), DataKeys.Feature(key.GetString())!.Unit));
    }

    // A number that is not a grade from 6 to 14 has no width, so no later check can use it.
    [Theory]
    [InlineData("gradeBestInside", "\"value\": \"6\"", null)]
    [InlineData("gradeWorstOutside", "\"value\": \"14.0\"", null)]
    [InlineData("gradeBestInside", "\"value\": \"5\"", "grade")]
    [InlineData("gradeBestOutside", "\"value\": \"15\"", "grade")]
    [InlineData("gradeWorstInside", "\"value\": \"9.5\"", "grade")]
    [InlineData("gradeWorstInside", "\"low\": \"9\", \"high\": \"16\"", "grade")]
    [InlineData("insideLow", "\"value\": \"-0.3\"", null)]
    [InlineData("lipDrop", "\"value\": \"0\"", null)]
    [InlineData("lipDrop", "\"value\": \"-1\"", "0 or more")]
    [InlineData("minWall", "\"value\": \"0\"", "above 0")]
    [InlineData("density", "\"value\": \"1\"", "density")]
    public void A_Value_Of_A_Process_Has_Its_Range(string key, string number, string? fault)
    {
        var unit = key.StartsWith("grade", StringComparison.Ordinal) ? "1" : "mm";
        var (sheet, _, message) = DataSheetText.Read(Process($"{{ \"key\": \"{key}\", {number}, \"unit\": \"{unit}\", \"state\": \"typed\", \"source\": \"Test.\" }}"));
        Assert.Equal(fault is null, sheet is not null);
        Assert.Contains(fault ?? string.Empty, message ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Wrong_Error_Of_A_Size_Is_Refused()
    {
        foreach (var good in new[] { Line(), Line("angle", null, null, "0.5", "1", "deg"), Line(from: null), Line(to: null), Line(from: "0"), Line() + "," + Line(from: "6", to: "10"), Line() + "," + Line("inside") })
            Assert.True(DataSheetText.Read(Process(errors: good)).Sheet is not null, good);
        foreach (var (bad, reason) in new[]
        {
            (Line("width"), "feature"), (Line(unit: "deg"), "unit"), (Line("angle"), "unit"), (Line(low: "0"), "above 0"), (Line(low: "0.2"), "order"),
            (Line(from: "6"), "above"), (Line(from: "-1"), "size"), (Line(from: "a"), "size"), (Line() + "," + Line(from: "5", to: "10"), "same size"),
            (Line() + "," + Line(from: null, to: null), "same size"), (Line().Replace("\"feature\"", "\"part\"", StringComparison.Ordinal), "part"),
            (Line().Replace("\"source\": \"Test.\"", "\"date\": \"2026-12-25\"", StringComparison.Ordinal), "source"),
            (Line().Replace("typed", "unknown", StringComparison.Ordinal), "known"),
        })
        {
            var (sheet, _, message) = DataSheetText.Read(Process(errors: bad));
            Assert.True(sheet is null && message!.StartsWith("Line 1, the error", StringComparison.Ordinal) && message.Contains(reason, StringComparison.Ordinal), $"{bad}: {message}");
        }

        // Only a process has this list.
        Assert.Contains("errors", DataSheetText.Read(Process(errors: Line()).Replace("\"process\"", "\"material\"", StringComparison.Ordinal)).Fault!, StringComparison.Ordinal);

        // One text for one content.
        Assert.Equal(DataSheetText.Read(Process(errors: Line(low: "0.05"))).Sheet!.Hash, DataSheetText.Read(Process(errors: Line(from: "3.0", low: "0.050"))).Sheet!.Hash);
    }

    // ISO 2768-1, table 1, typed a second time from the copy of the standard: the class fine and the class medium.
    [Fact]
    public async Task The_Common_Machining_Has_The_Two_Classes_Of_ISO_2768()
    {
        string[] table = ["0.5 3 0.05 0.1", "3 6 0.05 0.1", "6 30 0.1 0.2", "30 120 0.15 0.3", "120 400 0.2 0.5", "400 1000 0.3 0.8", "1000 2000 0.5 1.2"];
        var errors = DataSheetText.Read((await Library()).Single(sheet => sheet.Key == "common-machining").Text).Sheet!.Errors;
        foreach (var feature in new[] { "outside", "inside", "hole" })
            Assert.Equal(table, errors.Where(line => line.Error.Key == feature).Select(line => $"{line.SizeFrom} {line.SizeTo} {line.Error.Low} {line.Error.High}"));
        Assert.Equal(table.Length * 3, errors.Count);
    }

    [Fact]
    public async Task The_Six_Processes_Have_The_Values_Of_The_Plan()
    {
        var processes = (await Library()).Where(sheet => sheet.Family == DataSheetRecord.Process).ToDictionary(sheet => sheet.Key);
        Assert.Equal(["bought", "common-machining", "desktop-print", "measured-print", "other-process", "precise-machining"], processes.Keys);
        Assert.Equal(["Acheté", "Usinage courant", "Impression de bureau, sans mesure", "Impression avec ta mesure", "Autre procédé", "Usinage précis"], processes.Values.Select(sheet => sheet.Name));
        string Of(string key, string? condition = null) => string.Join(" ", processes[key].Values.Where(value => value.Condition == condition).Select(value => $"{value.Key}={value.Value}"));
        Assert.Equal("gradeBestInside=9 gradeBestOutside=9 gradeWorstInside=14 gradeWorstOutside=14 firstLayer=0.2 minWall=1.2", Of("desktop-print"));
        Assert.Equal("firstLayer=0.2 minWall=1.2", Of("measured-print"));
        Assert.Equal("gradeBestInside=7 gradeWorstInside=7 gradeBestOutside=6 gradeWorstOutside=6", Of("precise-machining"));
        Assert.Equal(["", "", ""], new[] { "bought", "common-machining", "other-process" }.Select(key => Of(key)));
        foreach (var key in new[] { "desktop-print", "measured-print" })
        {
            Assert.Equal("plateX=256 plateY=256 plateZ=250 cornerX=18 cornerY=28", Of(key, "Bambu Lab P1S, nozzle 0.4"));
            Assert.Equal("plateX=180 plateY=180 plateZ=180", Of(key, "Bambu Lab A1 mini, nozzle 0.4"));
            Assert.Equal("plateX=250 plateY=210 plateZ=220", Of(key, "Prusa MK4, nozzle 0.4"));
        }
    }

    // DAT-112. The judge starts from the numbers of the case, and the sheets must give the same limits. A product that is not known has the widest
    // sides of the two sheets, and no sheet has the name "PETG" alone.
    [Fact]
    public async Task The_Two_PETG_Have_The_Limits_Of_DAT_112()
    {
        var answers = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Making", "Cases", "DAT-112.json")).RootElement.GetProperty("answers").EnumerateArray()
            .ToDictionary(item => item.GetProperty("name").GetString()!);
        double Value(string name) => answers[name].GetProperty("value").GetDouble();
        double Give(string name) => answers[name].GetProperty("tolerance").GetDouble();
        var (basic, hf) = (await Values("petg-basic"), await Values("petg-hf"));
        double Low(Dictionary<(string Key, string? Condition), DataValue> sheet, string key) => Number(sheet[(key, "full")].Low);
        double High(Dictionary<(string Key, string? Condition), DataValue> sheet, string key) => Number(sheet[(key, "full")].High);

        // The largest stiffness of a sheet that the limit uses: the one of the tension test.
        double Limit(params Dictionary<(string Key, string? Condition), DataValue>[] sheets)
            => 42 * sheets.Min(sheet => Low(sheet, "strengthInPlane")) / sheets.Max(sheet => High(sheet, "stiffnessInPlane"));
        Assert.Equal(Value("not known: stiffness, low"), Math.Min(Low(basic, "stiffnessBending"), Low(hf, "stiffnessBending")), Give("not known: stiffness, low"));
        Assert.Equal(Value("not known: stiffness, high"), Math.Max(High(basic, "stiffnessBending"), High(hf, "stiffnessBending")), Give("not known: stiffness, high"));
        Assert.Equal(Value("not known: strain limit"), Limit(basic, hf), Give("not known: strain limit"));
        foreach (var (name, sheet) in new[] { ("Basic", basic), ("HF", hf) })
        {
            Assert.Equal(Value($"{name}: strain limit"), Limit(sheet), Give($"{name}: strain limit"));
            // The number of the sheet is on the side of a refusal, and near.
            Assert.InRange(Low(sheet, "strainMany"), Limit(sheet) - 0.0005, Limit(sheet) + 1e-9);
            Assert.Equal(Value($"{name}: breaking strain"), High(sheet, "strainBreak"), Give($"{name}: breaking strain"));
            Assert.True(High(sheet, "strainBreak") >= Value($"{name}: breaking strain") - 0.00001);
        }

        string Word(double strain, double limit, double end) => strain <= limit ? "good" : strain > end ? "refused" : "depends";
        string Of(double strain, params Dictionary<(string Key, string? Condition), DataValue>[] sheets)
            => Word(strain, sheets.Length == 1 ? Low(sheets[0], "strainMany") : Limit(sheets), sheets.Max(sheet => High(sheet, "strainBreak")));
        Assert.Equal(answers["strain 0.68 %, Basic"].GetProperty("verdict").GetString(), Of(0.68, basic));
        Assert.Equal(answers["strain 0.68 %, HF"].GetProperty("verdict").GetString(), Of(0.68, hf));
        Assert.Equal(answers["strain 0.68 %, not known"].GetProperty("verdict").GetString(), Of(0.68, basic, hf));
        Assert.Equal(answers["strain 3.6 %, HF"].GetProperty("verdict").GetString(), Of(3.6, hf));
        Assert.Equal(answers["strain 3.6 %, Basic"].GetProperty("verdict").GetString(), Of(3.6, basic));

        // Each number is for a full print only, so a part that is not full has no value: not verified.
        Assert.All(basic.Keys.Concat(hf.Keys), place => Assert.Equal("full", place.Condition));
        Assert.DoesNotContain(await Library(), sheet => sheet.Name == "PETG" || sheet.Key == "petg");
    }

    // The numbers of the sheets of the makers, typed a second time: density, tension in and across the layers, bending in and across.
    [Theory]
    [InlineData("petg-basic", 1250, "2780 65", "2550 100", "51 1", "35 6", "1950 50", "1740 40")]
    [InlineData("petg-hf", 1280, "1810 190", "1540 130", "34 4", "23 4", "2050 120", "1810 140")]
    public async Task Each_Side_Of_A_PETG_Is_Calculated_Again(string key, double density, string inPlane, string across, string strong, string strongAcross, string bend, string bendAcross)
    {
        var sheet = await Values(key);
        (double Low, double High) Sides(string text) => (Number(text.Split(' ')[0]) - Number(text.Split(' ')[1]), Number(text.Split(' ')[0]) + Number(text.Split(' ')[1]));
        foreach (var (name, text) in new[] { ("stiffnessInPlane", inPlane), ("stiffnessAcross", across), ("strengthInPlane", strong), ("strengthAcross", strongAcross) })
        {
            var value = sheet[(name, "full")];
            Assert.Equal((Sides(text).Low, Number(text.Split(' ')[0]), Sides(text).High), (Number(value.Low), Number(value.Value), Number(value.High)));
        }

        // A bend takes the widest sides of the four tests of the stiffness.
        double[] each = [.. new[] { inPlane, across, bend, bendAcross }.SelectMany(text => new[] { Sides(text).Low, Sides(text).High })];
        var bending = sheet[("stiffnessBending", "full")];
        Assert.Equal((each.Min(), Number(bend.Split(' ')[0])), (Number(bending.Low), Number(bending.Value)));
        Assert.Equal(key == "petg-hf" ? 2170 : each.Max(), Number(bending.High));
        var dense = sheet[("density", "full")];
        Assert.Equal((null, density, density), (dense.Low, Number(dense.Value), Number(dense.High)));
    }

    // Our strength of the wood has the two factors of a load that stays, so the sheet must not give them again.
    [Fact]
    public async Task The_Wood_And_The_Metals_Have_The_Weakest_Numbers_Of_Their_Source()
    {
        var wood = await Values("c24");
        foreach (var (place, strength) in new[] { (("strengthInPlane", (string?)null), 14.5), (("strengthInPlane", "bending"), 24), (("strengthAcross", null), 0.4) })
            Assert.InRange(Number(wood[place].Low), (strength * 0.60 / 1.3) - 0.01, strength * 0.60 / 1.3);
        Assert.DoesNotContain(wood.Keys, place => place.Key is "loadFactor" or "partFactor");
        Assert.Equal(("7400", "11000", "350"), (wood[("stiffnessInPlane", null)].Low, wood[("stiffnessInPlane", null)].Value, wood[("density", null)].Low));
        foreach (var (key, strength, stiffness, density) in new[] { ("6082-t6", "250", "70000", "2710"), ("s235jr", "225", "210000", "7800") })
        {
            var metal = await Values(key);
            Assert.Equal((strength, stiffness, density), (metal[("strengthInPlane", null)].Low, metal[("stiffnessInPlane", null)].Value, metal[("density", null)].Value));

            // The maker gives a typical value with no sides, so a check that needs a side has none.
            Assert.All(metal.Values.Where(value => value.Key != "strengthInPlane"), value => Assert.True(value.Low is null && value.High is null, value.Key));
            Assert.DoesNotContain(metal.Keys, place => place.Key == "strengthAcross");
        }
    }
}
