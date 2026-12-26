using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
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

// ADR-0604 items 9 and 10 (row B5.4, TASK-1207): the data sheets of the app, and the values of a sheet that a body can use.
public sealed partial class SheetLibraryTests
{
    private static DocumentSession Session() => new(DesignHosting.CreateDefault(new InProcessMeshBackend()));

    private static async Task<IReadOnlyList<LibrarySheet>> Library(DocumentSession session) => (await session.Query<LibraryInfo>(new GetLibraryQuery())).Result!.Sheets;

    private static async Task<Guid> Applied(DocumentSession session, Command command, string output)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(output, out var id) ? id : Guid.Empty;
    }

    private static async Task<Dictionary<(string Key, string? Condition), DataValue>> Pla()
        => (await Library(Session())).Single(sheet => sheet.Key == "pla-basic").Values.ToDictionary(value => (value.Key, value.Condition));

    private static JsonElement Case(string name) => JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", name + ".json")).RootElement;

    private static double Number(string? text) => double.Parse(text!, CultureInfo.InvariantCulture);

    [Fact]
    public async Task Each_File_Of_The_Library_Is_A_Sheet_That_A_Project_Takes()
    {
        var session = Session();
        var sheets = await Library(session);
        var folder = RepositoryFiles.Path("Design.Values", "Library");
        Assert.Equal(
            Directory.EnumerateFiles(folder, "*.json", SearchOption.AllDirectories).Select(file => Path.GetRelativePath(folder, file).Replace('\\', '/')).Order(StringComparer.Ordinal),
            sheets.Select(sheet => $"{sheet.Family}/{sheet.Key}.json"));
        foreach (var sheet in sheets)
        {
            // The text goes into the log, so it is the same on each system.
            Assert.DoesNotContain('\r', sheet.Text);
            await Applied(session, new AddDataSheetCommand { Sheet = sheet.Text }, "sheetId");
            Assert.All(sheet.Values, value => Assert.True(value.Date is not null, value.Key));
        }

        Assert.Equal(sheets.Select(sheet => sheet.Hash), (await session.Query<DataSheetsInfo>(new GetDataSheetsQuery())).Result!.Sheets.Select(entry => entry.Sheet.Hash));
    }

    // The keys of a pair of surfaces are those of the list of B2.0.
    [Fact]
    public void A_Pair_Of_Surfaces_Has_The_Keys_Of_The_List()
    {
        var line = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Data", "Cases", "units.json")).RootElement
            .GetProperty("keys").EnumerateArray().Single(item => item.GetProperty("family").GetString() == DataSheetRecord.SurfacePair);
        Assert.Equal(line.GetProperty("keys").EnumerateArray().Select(key => key.GetString()), DataKeys.Of(DataSheetRecord.SurfacePair));
        Assert.All(DataKeys.Of(DataSheetRecord.SurfacePair), key => Assert.Equal(line.GetProperty("unit").GetString(), DataKeys.Of(DataSheetRecord.SurfacePair, key)!.Unit));
    }

    [GeneratedRegex(@"\bn (?<n>\d+), deviation (?<deviation>\d+(\.\d+)?)")]
    private static partial Regex Deviation();

    // The rule for the low side of a study with a mean (faits-a-confirmer.md, section 3.2 A). The factor is for 95 % of the parts with 95 %
    // confidence, and only 5 bars have a factor in the plan. The low side is rounded down, by 0.1 % at most. Null when the value is right.
    private static string? StudyFault(DataValue value)
    {
        // The source of the friction gives the two ends of its results, and no mean.
        if (value.State != "published" || value.Low is null || (value.Key == "friction" && value.Value is null))
            return null;
        var match = Deviation().Match(value.Source);
        if (!match.Success || match.Groups["n"].Value != "5" || value.Value is null)
            return "the source does not give the deviation of 5 bars";
        var low = Number(value.Value) - 4.203 * Number(match.Groups["deviation"].Value);
        return Number(value.Low) <= low && Number(value.Low) >= low * 0.999 ? null : $"the low side is {low} and not {value.Low}";
    }

    // DAT-105, with its planted errors: the mean and the mean less one deviation are no low side.
    [Fact]
    public async Task The_Low_Side_Of_A_Study_Is_Calculated_Again()
    {
        Assert.All((await Library(Session())).SelectMany(sheet => sheet.Values), value => Assert.Null(StudyFault(value)));

        var pla = await Pla();
        var file = Case("DAT-105");
        foreach (var (key, given) in new[] { ("stiffnessBending", "stiffness"), ("strengthInPlane", "strength") })
        {
            var value = pla[(key, "part")];
            Assert.Equal($"mean {value.Value}, deviation {Deviation().Match(value.Source).Groups["deviation"].Value}, 5 bars",
                file.GetProperty("given").EnumerateArray().Single(item => item.GetProperty("name").GetString() == given).GetProperty("value").GetString());
            var answer = file.GetProperty("answers").EnumerateArray().Single(item => item.GetProperty("name").GetString() == "low " + given);
            Assert.Equal(answer.GetProperty("value").GetDouble(), Number(value.Low), answer.GetProperty("tolerance").GetDouble());
            Assert.NotNull(StudyFault(value with { Low = value.Value }));
        }

        Assert.All(file.GetProperty("plantedErrors").EnumerateArray().Where(error => error.TryGetProperty("value", out _)),
            error => Assert.NotNull(StudyFault(pla[("stiffnessBending", "part")] with { Low = error.GetProperty("value").GetRawText() })));
        Assert.NotNull(StudyFault(pla[("strengthInPlane", "part")] with { Source = "A study." }));
        Assert.NotNull(StudyFault(pla[("strengthInPlane", "part")] with { Value = null, Low = "26.24" }));
    }

    // Each other side that the sheet of the PLA calculates, from the numbers of resistance.md, sections A4 and B5, and faits-a-confirmer.md, row 9.
    // A low side is never above its calculation, and a high side is never below it.
    [Theory]
    [InlineData("stiffnessInPlane", "full", "sheet", "MPa", "2580", 2580.0 - 220.0, 2580.0 + 220.0)]
    [InlineData("stiffnessAcross", "full", "sheet", "MPa", "2060", 2060.0 - 170.0, 2060.0 + 170.0)]
    [InlineData("stiffnessBending", "full", "sheet", "MPa", "2750", 2580.0 - 220.0, 2750.0 + 160.0)]
    [InlineData("stiffnessBending", "part", "published", "MPa", "1245.41", 1245.41 - 4.203 * 83.79, 2750.0 + 160.0)]
    [InlineData("strengthInPlane", "full", "sheet", "MPa", "35", 35.0 - 4.0, 35.0 + 4.0)]
    [InlineData("strengthInPlane", "part", "published", "MPa", "26.24", 26.24 - 4.203 * 0.77, null)]
    [InlineData("strengthAcross", "full", "sheet", "MPa", "31", 31.0 - 3.0, 31.0 + 3.0)]
    [InlineData("strengthAcross", "part", "chosen", "MPa", null, 0.644 * 23.0, null)]
    [InlineData("strengthSlip", "full", "chosen", "MPa", null, 0.463 * 31.0, null)]
    [InlineData("strengthSlip", "part", "chosen", "MPa", null, 0.463 * 23.0, null)]
    [InlineData("strainBreak", "full", "chosen", "%", null, null, 100 * (76 + 5) / (2750.0 - 160))]
    [InlineData("strainBreak", "part", "chosen", "%", null, null, 100 * (76 + 5) / (2750.0 - 160))]
    [InlineData("density", "full", "chosen", "kg/m3", "1240", null, 1240.0)]
    [InlineData("density", "part", "chosen", "kg/m3", null, null, 1240.0)]
    [InlineData("sideContraction", "full", "chosen", "1", null, 0.37, 0.43)]
    [InlineData("sideContraction", "part", "chosen", "1", null, 0.37, 0.43)]
    [InlineData("softening", null, "sheet", "C", null, 54.0, 57.0)]
    [InlineData("strainMany", "full", "chosen", "%", null, 100 * 0.42 * 31 / 2800, null)]
    [InlineData("strainMany", "part", "chosen", "%", null, 100 * 0.42 * 31 / 2800, null)]
    [InlineData("useUpTo", null, "chosen", "C", null, null, 40.0)]
    public async Task Each_Side_Of_The_PLA_Is_Calculated_Again(string key, string? condition, string state, string unit, string? typical, double? low, double? high)
    {
        var pla = await Pla();
        Assert.Equal(20, pla.Count);
        var value = pla[(key, condition)];
        Assert.Equal((state, unit, typical), (value.State, value.Unit, value.Value));
        Assert.Equal((low is null, high is null), (value.Low is null, value.High is null));
        if (low is { } least)
            Assert.InRange(Number(value.Low), least * 0.995, least + 1e-9);
        if (high is { } most)
            Assert.InRange(Number(value.High), most - 1e-9, most * 1.0005);
    }

    // The limit of the strain takes the strength and the stiffness of one test. The stiffness of the bending test, 2910, gives 0.447 %.
    [Fact]
    public async Task The_Limit_Of_The_Strain_Comes_From_One_Test()
    {
        var pla = await Pla();
        var (strength, stiffness) = (pla[("strengthInPlane", "full")], pla[("stiffnessInPlane", "full")]);
        Assert.All([strength, stiffness], value => Assert.Contains("Tension test", value.Source, StringComparison.Ordinal));
        foreach (var condition in new[] { "full", "part" })
            Assert.Equal(100 * 0.42 * Number(strength.Low) / Number(stiffness.High), Number(pla[("strainMany", condition)].Low), 1e-9);
    }

    [Fact]
    public async Task The_Friction_Of_PLA_On_PLA_Is_No_Material()
    {
        var session = Session();
        var sheet = (await Library(session)).Single(item => item.Family == DataSheetRecord.SurfacePair && item.Key == "pla+pla");
        var friction = Assert.Single(sheet.Values);
        Assert.Equal(("friction", "0.12", null, "0.38", "published"), (friction.Key, friction.Low, friction.Value, friction.High, friction.State));
        var id = await Applied(session, new AddDataSheetCommand { Sheet = sheet.Text }, "sheetId");
        var body = await Applied(session, new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 }, "bodyId");
        Assert.Equal(DiagnosticCodes.DataSheetInvalid, (await session.Apply(new SetBodyMaterialCommand { BodyId = body, MaterialId = id })).Error?.Code);
    }

    // DAT-111: a filling of 25 % has the low stiffness of the study, and one of 15 % has no value. With no material, each value is missing.
    [Fact]
    public async Task A_Body_Has_The_Values_Of_Its_Filling_And_No_Other_One()
    {
        var session = Session();
        var library = await Library(session);
        async Task<Guid> Add(string key) => await Applied(session, new AddDataSheetCommand { Sheet = library.Single(item => item.Key == key).Text }, "sheetId");
        var (pla, other) = (await Add("pla-basic"), await Add("other"));
        var body = await Applied(session, new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 }, "bodyId");
        async Task<(string? Condition, string? Missing)> Of(Guid? material, string? filling)
        {
            await Applied(session, new SetBodyMaterialCommand { BodyId = body, MaterialId = material, Filling = filling }, "bodyId");
            var line = (await session.Query<MakingInfo>(new GetMakingQuery())).Result!.Bodies.Single();
            return (line.Condition, line.Missing);
        }

        Assert.Equal((null, MakingMissing.NoMaterial), await Of(null, "full"));
        Assert.Equal(("full", null), await Of(pla, "full"));
        Assert.Equal(("part", null), await Of(pla, null));
        foreach (var filling in new[] { "25", "25.0", "100" })
            Assert.Equal(("part", null), await Of(pla, filling));
        foreach (var filling in new[] { "0", "15", "24.999" })
            Assert.Equal((null, MakingMissing.LowFilling), await Of(pla, filling));

        // The empty sheet has no value for any filling. A sheet with "full" only says so for each other filling, and a metal has no filling.
        foreach (var filling in new[] { "full", "15", null })
            Assert.Equal((null, MakingMissing.EmptySheet), await Of(other, filling));
        SetDataValueCommand Density(string? condition) => new() { SheetId = other, Key = "density", Value = "1270", Unit = "kg/m3", Condition = condition, State = "typed", Source = "Test." };
        await Applied(session, Density(null), "sheetId");
        Assert.Equal((null, null), await Of(other, "15"));
        await Applied(session, Density("full"), "sheetId");
        Assert.Equal(("full", null), await Of(other, "full"));
        foreach (var filling in new[] { "30", "15", null })
            Assert.Equal((null, MakingMissing.OtherFilling), await Of(other, filling));

        var expected = Case("DAT-111").GetProperty("answers").EnumerateArray().Single(item => item.GetProperty("name").GetString() == "25 %: low stiffness");
        Assert.Equal(expected.GetProperty("value").GetDouble(), Number((await Pla())[("stiffnessBending", "part")].Low), expected.GetProperty("tolerance").GetDouble());
    }

    // A row "full" and a row "part" for each number of a print.
    [Fact]
    public async Task Each_Number_Of_The_PLA_Says_Its_Filling()
    {
        var pla = await Pla();
        string[] both = ["density", "sideContraction", "stiffnessBending", "strainBreak", "strainMany", "strengthAcross", "strengthInPlane", "strengthSlip"];
        Assert.Equal(both, pla.Keys.Where(place => place.Condition == "part").Select(place => place.Key).Order(StringComparer.Ordinal));
        Assert.Equal([.. both, "stiffnessAcross", "stiffnessInPlane"], pla.Keys.Where(place => place.Condition == "full").Select(place => place.Key).OrderBy(key => !both.Contains(key)).ThenBy(key => key, StringComparer.Ordinal));
        Assert.Equal(["softening", "useUpTo"], pla.Keys.Where(place => place.Condition is null).Select(place => place.Key).Order(StringComparer.Ordinal));
    }
}
