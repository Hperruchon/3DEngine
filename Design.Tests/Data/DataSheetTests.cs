using System.Text;
using System.Text.Json;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Tests.Governance;
using Design.Values;

namespace Design.Tests.Data;

// ADR-0604 items 1 to 4 (row B2.1, TASK-1205): the data sheets of the project, against the expected answers of B2.0 (TASK-0649).
public sealed class DataSheetTests
{
    private static readonly string Good = RepositoryFiles.Read("Design.Tests", "Data", "Cases", "sheets", "DAT-10.json");

    private static JsonElement Cases(string file) => JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Data", "Cases", file)).RootElement;

    private static DocumentSession Session() => new(DesignHosting.CreateDefault(new InProcessMeshBackend()));

    private static async Task<Guid> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>("sheetId", out var id) ? id : Guid.Empty;
    }

    private static async Task<string> Refused(DocumentSession session, Command command, string code)
    {
        var version = await session.Read((document, _) => document.Version);
        var result = await session.Apply(command);
        Assert.Equal((CommandStatus.Rejected, code), (result.Status, result.Error?.Code));
        Assert.Equal(version, await session.Read((document, _) => document.Version));
        return result.Error!.Message;
    }

    private static async Task<IReadOnlyList<DataSheetEntry>> Sheets(DocumentSession session) => (await session.Query<DataSheetsInfo>(new GetDataSheetsQuery())).Result!.Sheets;

    private static SetDataValueCommand Typed(Guid sheet, string key, string value, string unit, string? condition = null)
        => new() { SheetId = sheet, Key = key, Value = value, Unit = unit, Condition = condition, State = "typed", Source = "Weighed.", Date = "2026-12-25" };

    [Fact]
    public async Task Each_Bad_Sheet_Of_The_Cases_Is_Refused_And_Each_Good_One_Is_Accepted()
    {
        var cases = Cases("bad-data-sheets.json").GetProperty("cases").EnumerateArray().ToList();
        Assert.Equal(7, cases.Count);
        foreach (var item in cases)
        {
            var text = item.TryGetProperty("file", out var file)
                ? RepositoryFiles.Read(["Design.Tests", "Data", "Cases", .. file.GetString()!.Split('/')])
                : RepositoryFiles.Read(["Design.Tests", "Data", "Cases", .. item.GetProperty("base").GetString()!.Split('/')])
                    .Replace("Test material", "Test material" + new string('a', item.GetProperty("lettersToAdd").GetInt32()), StringComparison.Ordinal);
            if (item.TryGetProperty("bytes", out var bytes))
                Assert.Equal(bytes.GetInt32(), Encoding.UTF8.GetByteCount(text));

            var session = Session();
            if (item.GetProperty("accepted").GetBoolean())
            {
                await Applied(session, new AddDataSheetCommand { Sheet = text });
                Assert.Equal(text, Assert.Single(await Sheets(session)).Sheet.Text);
                continue;
            }

            var message = await Refused(session, new AddDataSheetCommand { Sheet = text }, item.GetProperty("code").GetString()!);
            Assert.Empty(await Sheets(session));
            if (item.TryGetProperty("line", out var line))
                Assert.StartsWith($"Line {line.GetInt32()}, the key '{item.GetProperty("key").GetString()}'", message, StringComparison.Ordinal);
        }
    }

    // The list of the keys of the family, and one value for each case of a unit, in a sheet and in SetDataValue.
    [Fact]
    public async Task Each_Key_Takes_Its_Dimension_Only()
    {
        var units = Cases("units.json");
        foreach (var line in units.GetProperty("keys").EnumerateArray().Where(line => line.GetProperty("family").GetString() == "material"))
        {
            foreach (var key in line.GetProperty("keys").EnumerateArray())
                Assert.Equal(line.TryGetProperty("unit", out var unit) ? Units.DimensionOf(unit.GetString()!) : null,
                    DataKeys.Of("material", key.GetString()!)!.Unit is { } own ? Units.DimensionOf(own) : null);
        }

        Assert.Equal(
            units.GetProperty("keys").EnumerateArray().Where(line => line.GetProperty("family").GetString() == "material")
                .SelectMany(line => line.GetProperty("keys").EnumerateArray()).Select(key => key.GetString()!).Order(StringComparer.Ordinal),
            DataKeys.Of("material").Order(StringComparer.Ordinal));

        var session = Session();
        var sheet = await Applied(session, new AddDataSheetCommand { Sheet = Good });
        var version = 1;
        foreach (var item in units.GetProperty("keyCases").EnumerateArray())
        {
            var (key, unit) = (item.GetProperty("key").GetString()!, item.GetProperty("unit").GetString()!);
            var isText = key == "colour";
            var set = new SetDataValueCommand { SheetId = sheet, Key = key, Value = isText ? null : "1.10", Text = isText ? "black" : null, Unit = unit, State = "typed", Source = "Test." };
            var member = isText ? "\"text\":\"black\"" : "\"value\":\"1.10\"";
            var add = new AddDataSheetCommand
            {
                Sheet = $$"""{"format":1,"family":"material","key":"m","version":{{++version}},"name":"M","values":[{"key":"{{key}}",{{member}},"unit":"{{unit}}","state":"typed","source":"Test."}]}""",
            };
            if (item.GetProperty("accepted").GetBoolean())
            {
                await Applied(session, set);
                await Applied(session, add);
            }
            else
            {
                await Refused(session, set, DiagnosticCodes.DataValueInvalid);
                await Refused(session, add, DiagnosticCodes.DataSheetInvalid);
            }
        }
    }

    // Each unit of the five dimensions of a material comes back with its number as typed, and each other unit of the table is refused.
    [Fact]
    public async Task Each_Unit_Comes_Back_Exactly()
    {
        var session = Session();
        var sheet = await Applied(session, new AddDataSheetCommand { Sheet = Good });
        var kept = 0;
        foreach (var unit in Cases("units.json").GetProperty("units").EnumerateArray().Select(line => line.GetProperty("unit").GetString()!))
        {
            foreach (var key in new[] { "density", "stiffnessBending", "strainBreak", "useUpTo", "expansion" })
            {
                var set = Typed(sheet, key, "1.10", unit, "in " + unit);
                if (Units.DimensionOf(unit) != Units.DimensionOf(DataKeys.Of("material", key)!.Unit!))
                {
                    Assert.NotNull(DataValues.Fault("material", new DataValue(key, "1.10", null, null, null, unit, null, "typed", "T", null)));
                    continue;
                }

                await Applied(session, set);
                kept++;
                Assert.Contains(new DataValue(key, "1.10", null, null, null, unit, set.Condition, "typed", set.Source, set.Date), (await Sheets(session)).Single().Values);
            }
        }

        Assert.True(kept > 8, $"{kept} units");
    }

    // Each unit of a material comes back with its text, through the log, the file and the query.
    [Fact]
    public async Task A_Typed_Value_Comes_Back_Exactly_And_A_Missing_One_Stays_Missing()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}{DocumentFile.Extension}");
        try
        {
            var session = Session();
            DocumentFile.Create(session, path);
            var sheet = await Applied(session, new AddDataSheetCommand { Sheet = Good });
            string[] typed = ["1.10", "1.100", "0.1", "0.30000000000000004", "12345678901234567890.123456789"];
            foreach (var text in typed)
                await Applied(session, Typed(sheet, "stiffnessInPlane", text, "MPa", "case " + text));
            await Applied(session, new SetDataValueCommand { SheetId = sheet, Key = "useUpTo", High = "-40.0", Unit = "C", State = "measured", Source = "Freezer." });
            session.Close();

            var opened = Session();
            Assert.Empty(await DocumentFile.Open(opened, path));
            var values = Assert.Single(await Sheets(opened)).Values;
            Assert.Equal(typed.Order(StringComparer.Ordinal), values.Where(value => value.Key == "stiffnessInPlane").Select(value => value.Value).Order(StringComparer.Ordinal));
            Assert.Equal(new DataValue("useUpTo", null, null, "-40.0", null, "C", null, "measured", "Freezer.", null), values.Single(value => value.Key == "useUpTo"));

            // The sheet gives no high side for this value and no value for the strength.
            Assert.Null(values.Single(value => value.Key == "strainMany").High);
            Assert.DoesNotContain(values, value => value.Key == "strengthInPlane");
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }

    // A value of the person with a condition takes the place of this condition, and one with no condition takes the place of the key.
    [Fact]
    public async Task A_Typed_Value_Replaces_The_Value_Of_The_Text_Until_It_Is_Removed()
    {
        var session = Session();
        var sheet = await Applied(session, new AddDataSheetCommand
        {
            Sheet = """
                {"format":1,"family":"material","key":"m","version":1,"name":"M","values":[
                {"key":"density","value":"1240","unit":"kg/m3","condition":"full","state":"sheet","source":"T"},
                {"key":"density","value":"600","unit":"kg/m3","condition":"part","state":"sheet","source":"T"}]}
                """,
        });
        async Task<string> Values() => string.Join(" ", (await Sheets(session)).Single().Values.Select(value => $"{value.Condition}={value.Value}"));
        Assert.Equal("full=1240 part=600", await Values());

        await Applied(session, Typed(sheet, "density", "1250", "kg/m3", "full"));
        Assert.Equal("full=1250 part=600", await Values());
        await Applied(session, Typed(sheet, "density", "1.26", "g/cm3", "full"));
        Assert.Equal("full=1.26 part=600", await Values());
        await Applied(session, Typed(sheet, "density", "900", "kg/m3"));
        Assert.Equal("=900 full=1.26", await Values());

        await Applied(session, new RemoveDataValueCommand { SheetId = sheet, Key = "density" });
        Assert.Equal("full=1.26 part=600", await Values());
        await Refused(session, new RemoveDataValueCommand { SheetId = sheet, Key = "density" }, DiagnosticCodes.DataNotFound);
        await Applied(session, new RemoveDataValueCommand { SheetId = sheet, Key = "density", Condition = "full" });
        Assert.Equal("full=1240 part=600", await Values());
        await Applied(session, new UndoCommand());
        Assert.Equal("full=1.26 part=600", await Values());
        await Applied(session, new RedoCommand());
        Assert.Equal("full=1240 part=600", await Values());
    }

    // Two texts with other spaces, another order of the members and other texts of the same numbers are one sheet. The hash comes from another program (Node.js), so each
    // platform and each later version must give it.
    [Fact]
    public async Task One_Content_Has_One_Hash()
    {
        const string sheet = """{"format":1,"family":"material","key":"m","version":1,"name":"É \"x\"","values":[{"key":"density","value":"1.10","unit":"g/cm3","state":"typed","source":"T"}]}""";
        const string same = """
            { "values":[ {"value":"01.1","key":"density","source":"T","unit":"g/cm3","state":"typed","condition":""} ],
              "name":"\u00c9 \u0022x\u0022", "version":1, "key":"m", "family":"material", "format":1 }
            """;
        var hash = DataSheetText.Read(sheet).Sheet!.Hash;
        Assert.Equal("0940563ff967db157dd51670cef3c5be15a3318b32b80ed81668c1b332b1f552", hash);
        Assert.Equal(hash, DataSheetText.Read(same).Sheet!.Hash);
        Assert.NotEqual(hash, DataSheetText.Read(sheet.Replace("1.10", "1.11", StringComparison.Ordinal)).Sheet!.Hash);

        var session = Session();
        var id = await Applied(session, new AddDataSheetCommand { Sheet = sheet });
        Assert.Contains($"already holds this data sheet, with the id '{id}'", await Refused(session, new AddDataSheetCommand { Sheet = same }, DiagnosticCodes.DataSheetInvalid), StringComparison.Ordinal);

        // The size of the text as given counts too, and not only that of the canonical text.
        await Refused(session, new AddDataSheetCommand { Sheet = sheet.Replace("\"m\"", "\"n\"", StringComparison.Ordinal).PadRight(65600) }, DiagnosticCodes.DataSheetTooLarge);
        Assert.Contains("new version", await Refused(session, new AddDataSheetCommand { Sheet = sheet.Replace("1.10", "1.11", StringComparison.Ordinal) }, DiagnosticCodes.DataSheetInvalid), StringComparison.Ordinal);
    }

    // <v> is a value of the list. Each text differs from a good sheet in one place.
    [Theory]
    [InlineData("not json", "Line 1: the text is not JSON")]
    [InlineData("""[]""", "not a JSON object")]
    [InlineData("""{"format":1,"format":1,"family":"material","key":"m","version":1,"name":"M","values":[]}""", "one member two times")]
    [InlineData("""{"format":2,"family":"material","key":"m","version":1,"name":"M","values":[]}""", "'format' must be 1")]
    [InlineData("""{"format":1,"family":"process","key":"m","version":1,"name":"M","values":[]}""", "The family 'process'")]
    [InlineData("""{"format":1,"family":"material","key":"M","version":1,"name":"M","values":[]}""", "small letters")]
    [InlineData("""{"format":1,"family":"material","key":"m","version":0,"name":"M","values":[]}""", "'version'")]
    [InlineData("""{"format":1,"family":"material","key":"m","version":1,"name":" ","values":[]}""", "no name")]
    [InlineData("""{"format":1,"family":"material","key":"m","version":1,"name":"M"}""", "no list 'values'")]
    [InlineData("""{"format":1,"family":"material","key":"m","version":1,"name":"M","values":{}}""", "'values' is not a list")]
    [InlineData("""{"format":1,"family":"material","key":"m","version":1,"name":"M","values":[],"tables":[]}""", "'tables' is not known")]
    [InlineData("""{"format":1,"family":"material","key":"m","version":1,"name":"M","values":[],"sources":[{"title":"T","reader":"A"}]}""", "'reader' is not known")]
    [InlineData("""{"format":1,"family":"material","key":"m","version":1,"name":"M","values":[],"sources":[{"link":"T"}]}""", "no title")]
    [InlineData("""{"format":1,"family":"material","key":"m","version":1,"name":"M","values":[],"sources":[{"title":"T","date":"2026-13-01"}]}""", "2026-13-01")]
    [InlineData("""{"format":1,"family":"material","key":"m","version":1,"name":"\ud800","values":[]}""", "not JSON")]
    [InlineData("<v>\"value\":1240,\"state\":\"sheet\",\"source\":\"T\"", "'value' is not a text")]
    [InlineData("<v>\"value\":\"1240\",\"state\":\"sheet\"", "needs its source")]
    [InlineData("<v>\"value\":\"1240\",\"state\":\"sheet\",\"source\":\" \"", "needs its source")]
    [InlineData("<v>\"state\":\"sheet\",\"source\":\"T\"", "only the state 'unknown'")]
    [InlineData("<v>\"value\":\"\",\"state\":\"sheet\",\"source\":\"T\"", "only the state 'unknown'")]
    [InlineData("<v>\"value\":\"1240\",\"state\":\"unknown\",\"source\":\"T\"", "has no number")]
    [InlineData("<v>\"value\":\"0\",\"state\":\"sheet\",\"source\":\"T\"", "above 0")]
    [InlineData("<v>\"low\":\"-1\",\"value\":\"1240\",\"state\":\"sheet\",\"source\":\"T\"", "above 0")]
    [InlineData("<v>\"value\":\"1240\",\"high\":\"1239.9\",\"state\":\"sheet\",\"source\":\"T\"", "is above 1239.9")]
    [InlineData("<v>\"value\":\"1,2\",\"state\":\"sheet\",\"source\":\"T\"", "decimal number")]
    [InlineData("<v>\"text\":\"heavy\",\"state\":\"sheet\",\"source\":\"T\"", "a number and no text")]
    [InlineData("<v>\"value\":\"1240\",\"condition\":\"full \",\"state\":\"sheet\",\"source\":\"T\"", "a space")]
    [InlineData("<v>\"value\":\"1240\",\"state\":\"sheet\",\"source\":\"T\",\"date\":\"25/12/2026\"", "yyyy-mm-dd")]
    [InlineData("<v>\"value\":\"1240\",\"state\":\"sheet\",\"source\":\"T\"},{\"key\":\"density\",\"unit\":\"kg/m3\",\"value\":\"9\",\"state\":\"sheet\",\"source\":\"T\"", "two times with the same condition")]
    public void A_Wrong_Sheet_Is_Refused(string text, string words)
    {
        if (text.StartsWith("<v>", StringComparison.Ordinal))
            text = $$"""{"format":1,"family":"material","key":"m","version":1,"name":"M","values":[{"key":"density","unit":"kg/m3",{{text[3..]}}}]}""";
        var (sheet, code, fault) = DataSheetText.Read(text);
        Assert.Null(sheet);
        Assert.Equal(DiagnosticCodes.DataSheetInvalid, code);
        Assert.Contains(words, fault, StringComparison.Ordinal);
    }

    // The limits of the numbers: a dry wood has the moisture 0, and a material can become shorter when it is warm.
    [Theory]
    [InlineData("moistureLow", "0", "%", true)]
    [InlineData("moistureLow", "-0.1", "%", false)]
    [InlineData("expansion", "-0.000001", "1/K", true)]
    [InlineData("useUpTo", "-273.14", "C", true)]
    [InlineData("useUpTo", "-273.15", "C", false)]
    [InlineData("hardness", "1", "1", false)]
    public void A_Key_Takes_The_Numbers_That_It_Can_Have(string key, string number, string unit, bool accepted)
        => Assert.Equal(accepted, DataValues.Fault("material", new DataValue(key, number, null, null, null, unit, null, "typed", "T", null)) is null);

    [Fact]
    public async Task An_Unknown_Sheet_And_A_Change_Of_Nothing_Are_Refused()
    {
        var session = Session();
        var missing = Guid.NewGuid();
        await Refused(session, Typed(missing, "density", "1", "kg/m3"), DiagnosticCodes.DataNotFound);
        await Refused(session, new RemoveDataValueCommand { SheetId = missing, Key = "density" }, DiagnosticCodes.DataNotFound);
        await Refused(session, new RemoveDataSheetCommand { SheetId = missing }, DiagnosticCodes.DataNotFound);
        var sheet = await Applied(session, new AddDataSheetCommand { Sheet = Good });
        await Applied(session, Typed(sheet, "density", "1250", "kg/m3", "full"));
        await Refused(session, Typed(sheet, "density", "1250", "kg/m3", "full"), DiagnosticCodes.DataValueInvalid);

        // A sheet takes the identifier of its command. Refused commands fill the cache of the results first, as for a function of a gap.
        for (var i = 0; i < 1024; i++)
            await session.Apply(new RedoCommand());

        // Another command with the identifier of the sheet gives the sheet one time only.
        var box = await session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 });
        Assert.True(box.Outputs.TryGet<Guid>("bodyId", out var body));
        await Applied(session, new SetBodyMaterialCommand { CommandId = sheet, BodyId = body, MaterialId = sheet });
        Assert.Single(await Sheets(session));
        Assert.Single((await session.Query<MakingInfo>(new GetMakingQuery())).Result!.Materials);
        for (var i = 0; i < 1024; i++)
            await session.Apply(new RedoCommand());
        Assert.Equal(DiagnosticCodes.DataIdInUse, (await session.Apply(new AddDataSheetCommand { CommandId = sheet, Sheet = Good.Replace("\"version\": 1", "\"version\": 2", StringComparison.Ordinal) })).Error!.Code);
    }

    [Fact]
    public async Task A_Sheet_Has_At_Most_100_Typed_Values()
    {
        var session = Session();
        var sheet = await Applied(session, new AddDataSheetCommand { Sheet = Good });
        for (var i = 0; i < 100; i++)
            await Applied(session, Typed(sheet, "density", "1", "kg/m3", $"case {i}"));
        await Refused(session, Typed(sheet, "density", "1", "kg/m3", "case 100"), DiagnosticCodes.DataValueInvalid);
        await Applied(session, Typed(sheet, "density", "2", "kg/m3", "case 99"));
    }

    [Theory]
    [InlineData("1.10", "1.1")]
    [InlineData("007", "7")]
    [InlineData("-0.00", "0")]
    [InlineData("-01.50", "-1.5")]
    [InlineData("100", "100")]
    public void A_Number_Has_One_Shortest_Text(string text, string shortest) => Assert.Equal(shortest, DecimalText.Read(text)!.Shortest);

    // The nine words are the names of the states with a small first letter, in the same order.
    [Fact]
    public void Each_State_Has_Its_Word()
    {
        Assert.Equal(Enum.GetNames<ValueState>().Select(name => name.ToLowerInvariant()), ValueStates.Words);
        Assert.All(ValueStates.Words, word => Assert.Equal(word, ValueStates.Read(word)?.ToString().ToLowerInvariant()));
        Assert.Null(ValueStates.Read("guess"));
    }
}
