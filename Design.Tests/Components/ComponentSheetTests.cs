using Design.Contracts;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Queries;

namespace Design.Tests.Components;

// ADR-0812 item 5 (row S5.5, TASK-1634): the data sheet of an electric part.
public sealed class ComponentSheetTests
{
    private const string Known = "\"state\":\"sheet\",\"source\":\"Written for the test.\"";

    private static string Sheet(string kind, string parts = "", string values = "")
        => $$"""{"format":1,"family":"component","kind":"{{kind}}","key":"k","version":1,"name":"Test","values":[{{values}}]{{(parts.Length > 0 ? "," + parts : "")}}}""";

    private static string Value(string key, string rest, string unit, string state = "sheet")
        => $$"""{"key":"{{key}}",{{rest}}"unit":"{{unit}}","state":"{{state}}","source":"Written for the test."}""";

    private static DataSheetText.Content Read(string sheet)
    {
        var (content, _, fault) = DataSheetText.Read(sheet);
        Assert.Null(fault);
        return content!;
    }

    private static string Reason(string sheet)
    {
        var (content, _, fault) = DataSheetText.Read(sheet);
        Assert.Null(content);
        return fault!;
    }

    // A card with one plug, a pin with no plug and one link.
    private const string Parts = $$"""
        "connectors":[{"id":"J1","name":"Bus","family":"JST-PH","pinIds":["sda","scl"],"viewSide":"mating","contactAmpMax":"2.0","removable":true,{{Known}}}],
        "pins":[{"id":"scl","number":"2","role":"scl","highInMin":"2.31","lowInMax":"0.99",{{Known}}},
        {"id":"sda","number":"1","name":"SDA","role":"sda","connectorId":"J1","voltsMin":"-0.3","voltsMax":"3.60","pullUpOhm":"10000","addressDefault":"104","addressChoices":["104","105"],{{Known}}},
        {"id":"vin","role":"plus","state":"unknown","source":"The maker does not print it."}],
        "links":[{"fromPin":"vin","toPin":"sda","ohm":"0",{{Known}}}]
        """;

    [Fact]
    public async Task The_Sheet_Gives_Each_Number_As_It_Was_Typed()
    {
        var session = new DocumentSession(DesignHosting.CreateDefault(new InProcessMeshBackend()));
        var added = await session.Apply(new AddDataSheetCommand { Sheet = Sheet("card", Parts, Value("amps", "\"high\":\"0.5\",", "A") + "," + Value("watts", "", "W", "unknown")) });
        Assert.True(added.Status == CommandStatus.Applied, added.Error?.Message);
        await session.Apply(new AddComponentCommand { ComponentName = "Card", SheetId = added.Outputs.TryGet<Guid>("sheetId", out var sheet) ? sheet : default });
        var entry = Assert.Single((await session.Query<ComponentsInfo>(new GetComponentsQuery())).Result!.Components);
        Assert.Equal(["J1", "J1", null], entry.Parts.Pins.Select(pin => pin.ConnectorId));
        Assert.Equal(("-0.3", "3.60", "104", null), (entry.Parts.Pins[1].VoltsMin, entry.Parts.Pins[1].VoltsMax, entry.Parts.Pins[1].AddressDefault, entry.Parts.Pins[1].AmpsMax));
        Assert.Equal(("unknown", null), (entry.Parts.Pins[2].State, entry.Parts.Pins[2].VoltsMax));
        Assert.Equal((true, "2.0"), (entry.Parts.Connectors[0].Removable, entry.Parts.Connectors[0].ContactAmpMax));
        Assert.Equal(new SheetLink("vin", "sda", "0", null, "sheet", "Written for the test."), Assert.Single(entry.Parts.Links));

        // The state "unknown" is not a number: the key stays in the list of what nobody knows.
        Assert.Equal(["watts"], entry.NotKnown);
        await session.Apply(new SetDataValueCommand { SheetId = sheet, Key = "watts", Value = "2", Unit = "W", State = "typed", Source = "Measured." });
        Assert.Empty(Assert.Single((await session.Query<ComponentsInfo>(new GetComponentsQuery())).Result!.Components).NotKnown);

        // A key of a motor is not one of a card, also for a value that a person types.
        var wrong = await session.Apply(new SetDataValueCommand { SheetId = sheet, Key = "stallTorque", Value = "2", Unit = "N.m", State = "typed", Source = "Measured." });
        Assert.Contains("'card': amps, watts", wrong.Error!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Two_Texts_Of_One_Number_Give_One_Hash()
    {
        var hash = Read(Sheet("card", Parts)).Hash;
        Assert.Equal(hash, Read(Sheet("card", Parts.Replace("3.60", "3.6", StringComparison.Ordinal).Replace("\"2.0\"", "\"2\"", StringComparison.Ordinal))).Hash);
        Assert.NotEqual(hash, Read(Sheet("card", Parts.Replace("3.60", "3.61", StringComparison.Ordinal))).Hash);
        Assert.NotEqual(hash, Read(Sheet("card", Parts.Replace("\"removable\":true", "\"removable\":false", StringComparison.Ordinal))).Hash);

        // The sizes of a shape too (ADR-0409 item 1).
        static string Shape(string size) => Sheet("card", $$"""
            "shape":[{"form":"box","x":"0","y":"-1.50","z":"0","sizeX":"{{size}}","sizeY":"2","sizeZ":"3",{{Known}}}]
            """);
        Assert.Equal(Read(Shape("5.0")).Hash, Read(Shape("5")).Hash);
        Assert.NotEqual(Read(Shape("5.1")).Hash, Read(Shape("5")).Hash);
        Assert.Equal(("5.0", "-1.50"), (Read(Shape("5.0")).Parts.Shape[0].SizeX, Read(Shape("5.0")).Parts.Shape[0].Y));
    }

    // Each kind has its keys. One value of each kind, and one key of another kind.
    [Theory]
    [InlineData("battery", "voltsFull", "V", "stallTorque", "N.m")]
    [InlineData("supply", "ampsLimitMax", "A", "voltsFull", "V")]
    [InlineData("regulator", "dropVolts", "V", "ohmPath", "ohm")]
    [InlineData("driver", "ohmPath", "ohm", "dropVolts", "V")]
    [InlineData("card", "watts", "W", "ampsLong", "A")]
    [InlineData("sensor", "amps", "A", "ampsLong", "A")]
    [InlineData("switch", "ampMin", "A", "amps", "A")]
    [InlineData("fuse", "breakingAmps", "A", "ohmMax", "ohm")]
    [InlineData("wire", "ohmPerMetre20", "ohm/m", "amps", "A")]
    [InlineData("cable", "bendRadius", "mm", "amps", "A")]
    [InlineData("stepper", "stallTorque", "N.m", "voltsFull", "V")]
    public void A_Kind_Has_Its_Own_Keys(string kind, string key, string unit, string other, string otherUnit)
    {
        Assert.Equal(key, Assert.Single(Read(Sheet(kind, values: Value(key, "\"value\":\"1\",", unit))).Values).Key);
        Assert.Contains($"'{other}'", Reason(Sheet(kind, values: Value(other, "\"value\":\"1\",", otherUnit))), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("resistor", "", "'resistor' of a component is not in the list")]
    [InlineData("connector", "\"position\":[]", "'position'")]
    [InlineData("connector", "\"shape\":[{\"form\":\"ball\",\"x\":\"0\",\"y\":\"0\",\"z\":\"0\",\"sizeX\":\"1\",\"sizeY\":\"2\",\"sizeZ\":\"3\",\"state\":\"sheet\",\"source\":\"x\"}]", "the form 'ball'")]
    [InlineData("connector", "\"shape\":[\"box\"]", "the form ''")]
    [InlineData("connector", "\"shape\":[{\"form\":\"box\",\"x\":\"0\",\"y\":\"0\",\"z\":\"0\",\"sizeX\":\"1\",\"sizeZ\":\"3\",\"state\":\"sheet\",\"source\":\"x\"}]", "needs the member 'sizeY'")]
    [InlineData("connector", "\"shape\":[{\"form\":\"box\",\"x\":\"0\",\"y\":\"0\",\"z\":\"0\",\"sizeX\":\"1\",\"sizeY\":\"0\",\"sizeZ\":\"3\",\"state\":\"sheet\",\"source\":\"x\"}]", "'sizeY'")]
    [InlineData("connector", "\"shape\":[{\"form\":\"box\",\"x\":\"0\",\"y\":\"0\",\"z\":\"0\",\"sizeX\":\"1\",\"sizeY\":\"2\",\"sizeZ\":\"3\",\"state\":\"sheet\",\"source\":\"x\",\"diameter\":\"4\"}]", "'diameter'")]
    [InlineData("connector", "\"shape\":[{\"form\":\"box\",\"x\":\"0\",\"y\":\"0\",\"z\":\"0\",\"sizeX\":\"1\",\"sizeY\":\"2\",\"sizeZ\":\"3\",\"state\":\"sheet\"}]", "source")]
    [InlineData("connector", "\"shape\":[{\"form\":\"box\",\"x\":\"0\",\"y\":\"0\",\"z\":\"0\",\"sizeX\":\"1\",\"sizeY\":\"2\",\"sizeZ\":\"3\",\"state\":\"unknown\",\"source\":\"x\"}]", "'unknown' has no number")]
    [InlineData("connector", "\"shape\":[{\"form\":\"cylinder\",\"x\":\"0\",\"y\":\"0\",\"z\":\"0\",\"axis\":\"w\",\"diameter\":\"1\",\"height\":\"2\",\"state\":\"sheet\",\"source\":\"x\"}]", "the axis 'w'")]
    [InlineData("connector", "\"shape\":[{\"form\":\"box\",\"x\":\"0\",\"y\":\"0\",\"z\":\"0\",\"sizeX\":\"1\",\"sizeY\":\"2\",\"sizeZ\":\"3\",\"state\":\"sheet\",\"source\":\"x\"},{\"form\":\"hole\",\"x\":\"0\",\"y\":\"0\",\"axis\":\"z\",\"diameter\":\"1\",\"state\":\"sheet\",\"source\":\"x\",\"z\":\"1\"}]", "'z'")]
    [InlineData("connector", "\"shape\":[{\"form\":\"hole\",\"x\":\"0\",\"y\":\"0\",\"axis\":\"z\",\"diameter\":\"1\",\"state\":\"sheet\",\"source\":\"x\"}]", "no box and no cylinder")]
    [InlineData("connector", "\"pins\":[{\"id\":\"a\",\"role\":\"plus\",\"ampMax\":\"1\"}]", "'ampMax'")]
    [InlineData("connector", "\"pins\":[{\"id\":\"a\",\"role\":\"signal\"}]", "the role 'signal'")]
    [InlineData("connector", "\"pins\":[{\"role\":\"plus\"}]", "'id' is absent")]
    [InlineData("connector", "\"pins\":[{\"id\":\"a\",\"role\":\"plus\"},{\"id\":\"a\",\"role\":\"minus\"}]", "the pin 'a' two times")]
    [InlineData("connector", "\"pins\":[{\"id\":\"a\",\"role\":\"plus\",\"voltsMax\":\"5\"}]", "'voltsMax'")]
    [InlineData("connector", "\"pins\":[{\"id\":\"a\",\"role\":\"plus\",\"voltsMax\":\"5\",\"state\":\"sheet\"}]", "source")]
    [InlineData("connector", "\"pins\":[{\"id\":\"a\",\"role\":\"plus\",\"voltsMax\":\"5\",\"state\":\"unknown\",\"source\":\"x\"}]", "'unknown' has no number")]
    [InlineData("connector", "\"pins\":[{\"id\":\"a\",\"role\":\"plus\",\"state\":\"perhaps\",\"source\":\"x\"}]", "'perhaps'")]
    [InlineData("connector", "\"pins\":[{\"id\":\"a\",\"role\":\"plus\",\"voltsMax\":5}]", "'voltsMax'")]
    [InlineData("connector", "\"pins\":[{\"id\":\"a\",\"role\":\"sda\",\"addressDefault\":\"0x68\"}]", "'0x68'")]
    [InlineData("connector", "\"pins\":[{\"id\":\"a\",\"role\":\"sda\",\"addressDefault\":\"64\",\"addressChoices\":[\"65\"]}]", "'64' is not in 'addressChoices'")]
    [InlineData("connector", "\"pins\":[{\"id\":\"a\",\"role\":\"sda\",\"addressChoices\":[\"65\",\"65\"]}]", "'65' two times")]
    [InlineData("connector", "\"pins\":[{\"id\":\"a\",\"role\":\"plus\",\"voltsMin\":\"6\",\"voltsMax\":\"5\",\"state\":\"sheet\",\"source\":\"x\"}]", "'voltsMin' is above 'voltsMax'")]
    [InlineData("connector", "\"connectors\":[{\"id\":\"J1\",\"pinIds\":[\"a\"]}]", "the pin 'a', and the sheet does not have it")]
    [InlineData("connector", "\"pins\":[{\"id\":\"a\",\"role\":\"plus\",\"connectorId\":\"J1\"}]", "'J1'")]
    [InlineData("connector", "\"pins\":[{\"id\":\"a\",\"role\":\"plus\"}],\"connectors\":[{\"id\":\"J1\",\"pinIds\":[\"a\"]},{\"id\":\"J2\",\"pinIds\":[\"a\"]}]", "'a' is two times")]
    [InlineData("connector", "\"connectors\":[{\"id\":\"J1\",\"removable\":\"yes\"}]", "'removable'")]
    [InlineData("connector", "\"connectors\":[{\"id\":\"J1\",\"viewSide\":\"top\"}]", "'top'")]
    [InlineData("connector", "\"pins\":[{\"id\":\"a\",\"role\":\"plus\"}],\"links\":[{\"fromPin\":\"a\",\"toPin\":\"a\"}]", "to the same pin")]
    [InlineData("connector", "\"pins\":[{\"id\":\"a\",\"role\":\"plus\"},{\"id\":\"b\",\"role\":\"plus\"}],\"links\":[{\"fromPin\":\"a\",\"toPin\":\"b\"},{\"fromPin\":\"b\",\"toPin\":\"a\"}]", "two times")]
    [InlineData("motor", "\"tables\":[{\"key\":\"voltages\"}]", "has no table 'voltages'")]
    public void A_Wrong_Part_Of_A_Sheet_Is_Refused_By_Its_Name(string kind, string parts, string reason)
        => Assert.Contains(reason, Reason(Sheet(kind, parts)), StringComparison.Ordinal);

    [Fact]
    public void Only_A_Component_Has_Pins()
        => Assert.Contains("'pins'", Reason("""{"format":1,"family":"spring","key":"k","version":1,"name":"Test","values":[],"pins":[]}"""), StringComparison.Ordinal);

    [Theory]
    [InlineData("supply", "takesCurrentBack", "no", "perhaps")]
    [InlineData("regulator", "type", "switching", "buck")]
    public void A_Text_With_A_List_Takes_Only_Its_Words(string kind, string key, string word, string other)
    {
        Assert.Equal(word, Assert.Single(Read(Sheet(kind, values: Value(key, $"\"text\":\"{word}\",", "1"))).Values).Text);
        Assert.Contains($"'{other}' is not in the list", Reason(Sheet(kind, values: Value(key, $"\"text\":\"{other}\",", "1"))), StringComparison.Ordinal);
    }

    // The pins that a cable connects have one place.
    [Fact]
    public async Task A_Cable_Has_Its_Links_Or_The_Text_Of_Its_Pins()
    {
        var links = """ "pins":[{"id":"a","role":"none"},{"id":"b","role":"none"}],"links":[{"fromPin":"a","toPin":"b"}]""";
        var map = Value("pinMap", "\"text\":\"a=b\",", "1");
        Assert.Single(Read(Sheet("cable", values: map)).Values);
        Assert.Contains("a second place", Reason(Sheet("cable", links, map)), StringComparison.Ordinal);

        var session = new DocumentSession(DesignHosting.CreateDefault(new InProcessMeshBackend()));
        var added = await session.Apply(new AddDataSheetCommand { Sheet = Sheet("cable", links) });
        var typed = await session.Apply(new SetDataValueCommand
        {
            SheetId = added.Outputs.TryGet<Guid>("sheetId", out var sheet) ? sheet : default, Key = "pinMap", Text = "a=b", Unit = "1", State = "typed", Source = "Test.",
        });
        Assert.Contains("a second place", typed.Error?.Message, StringComparison.Ordinal);
    }

    private static string Fuse(string rows, string columns = """{"key":"percent","unit":"%"},{"key":"shortestSeconds","unit":"s"},{"key":"longestSeconds","unit":"s"}""")
        => Sheet("fuse", $$""" "tables":[{"key":"rows","columns":[{{columns}}],"rows":[{{rows}}],{{Known}}}]""");

    [Fact]
    public void A_Fuse_Has_Its_Times()
    {
        var table = Assert.Single(Read(Fuse("""["135","0.75","1800"],["200","","5"]""")).Parts.Tables);
        Assert.Equal(["135", "0.75", "1800"], table.Rows[0]);
        Assert.Equal(["200", "", "5"], table.Rows[1]);
        foreach (var (sheet, reason) in new[]
        {
            (Fuse("""["135","0.75",""]"""), "has no number in the column 'longestSeconds'"),
            (Fuse("""["135","2","1"]"""), "shortest time above its longest"),
            (Fuse("""["200","","5"],["135","","1800"]"""), "must rise"),
            (Fuse("""["135","0.75"]"""), "2 cells for 3 columns"),
            (Fuse("""["135","0,75","1800"]"""), "'0,75'"),
            (Fuse(""), "has no row"),
            (Fuse("""["135","1800"]""", """{"key":"percent","unit":"1"},{"key":"longestSeconds","unit":"s"}"""), "needs '%'"),
            (Fuse("""["1800"]""", """{"key":"longestSeconds","unit":"s"}"""), "needs the columns"),
            (Fuse("""["135","1800"]""", """{"key":"percent","unit":"%"},{"key":"seconds","unit":"s"}"""), "'seconds'"),
        })
            Assert.Contains(reason, Reason(sheet), StringComparison.Ordinal);
    }

    private static string Curve(string rows, string volts = "24 V", string columns = """{"key":"speed","unit":"1/min"},{"key":"torque","unit":"N.mm"}""")
        => $$"""{"key":"curve","condition":"{{volts}}","columns":[{{columns}}],"rows":[{{rows}}],{{Known}}}""";

    private static string Stepper(params string[] curves) => Sheet("stepper", $""" "tables":[{string.Join(',', curves)}]""");

    // ADR-0412 item 1.
    [Fact]
    public void A_Stepper_Has_One_Curve_For_Each_Voltage()
    {
        const string rows = """["0","40"],["300","40"],["600","10"]""";
        var tables = Read(Stepper(Curve(rows), Curve(rows, "12 V"))).Parts.Tables;
        Assert.Equal(["24 V", "12 V"], tables.Select(table => table.Condition));
        var last = ComponentParts.LineOf(tables[0]).Points[^1];
        Assert.Equal((20 * Math.PI, 0.01), (last.Speed, last.Effort), (a, b) => Math.Abs(a.Item1 - b.Item1) < 1e-9 && Math.Abs(a.Item2 - b.Item2) < 1e-12);
        foreach (var (sheet, reason) in new[]
        {
            (Stepper(Curve(rows), Curve(rows, "24.0 V")), "two times"),
            (Stepper(Curve(rows, "")), "needs the voltage"),
            (Stepper(Curve(rows, "hot")), "needs the voltage"),
            (Stepper(Curve("""["0","40"]""")), "two rows"),
            (Stepper(Curve("""["10","40"],["300","20"]""")), "starts at the speed 0"),
            (Stepper(Curve("""["0","40"],["300","41"]""")), "torques never rise"),
            (Stepper(Curve("""["0","40"],["300","30"],["300","20"]""")), "speeds rise"),
            (Stepper(Curve("""["0","0"],["300","0"]""")), "two rows"),
            (Stepper(Curve("""["0","40"],["300",""]""")), "needs a speed and a torque"),
            (Stepper(Curve("""["0","40"],["300","-1"]""")), "0 or more"),
            (Stepper(Curve(rows, columns: """{"key":"speed","unit":"s"},{"key":"torque","unit":"N.m"}""")), "'speed'"),
            (Stepper(Curve(rows, columns: """{"key":"speed","unit":"deg/s"}""")), "needs the columns"),
            (Sheet("servo", $""" "tables":[{Curve(rows)}]"""), "has no table 'curve'"),
        })
            Assert.Contains(reason, Reason(sheet), StringComparison.Ordinal);
    }
}
